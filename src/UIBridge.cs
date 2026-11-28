using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace PBZ {
 public static class Theme {
  public static readonly Brush Background=Brush("#111416"),Panel=Brush("#191E21"),Line=Brush("#30383C"),Text=Brush("#EDEBE5"),Muted=Brush("#9DA6AA"),Accent=Brush("#D6B47A"),Danger=Brush("#E69389");
  public static Brush Brush(string s){return (Brush)new BrushConverter().ConvertFromString(s);}
  public static Button Button(string text){return new Button{Content=text,Foreground=Text,Background=Panel,BorderBrush=Line,BorderThickness=new Thickness(1),Padding=new Thickness(14,8,14,8),Cursor=Cursors.Hand,FontSize=13,MinHeight=34};}
  public static TextBlock Label(string text,double size,Brush color){return new TextBlock{Text=text,FontSize=size,Foreground=color,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap};}
 }
 public sealed partial class UIBridge:IDisposable {
  readonly ScriptRuntime runtime;readonly Dictionary<int,Node> nodes=new Dictionary<int,Node>();int serial;bool disposing;public bool Headless;
  sealed class Node {
   public int Id;public string Kind;public long Owner;public FrameworkElement Element;public Canvas Canvas;public Window Window;public bool Closing,Overlay;public readonly Dictionary<string,object> Props=new Dictionary<string,object>();public readonly Dictionary<string,int> Events=new Dictionary<string,int>();public readonly List<TextDraw> Draw=new List<TextDraw>();
  }
  sealed class TextDraw{public double X,Y;public string Text;public Brush Color;}
  sealed class PaintSurface:FrameworkElement {
   public Action<DrawingContext> Draw;
   protected override void OnRender(DrawingContext dc){base.OnRender(dc);if(Draw!=null)Draw(dc);}
  }
  public UIBridge(ScriptRuntime rt){runtime=rt;}
  public void SetBusy(bool busy){foreach(var n in nodes.Values)if(n.Window!=null)n.Window.IsEnabled=!busy;if(itemBrowser!=null)itemBrowser.IsEnabled=!busy;}
  string S(int i){return L.Text(runtime.State,i);}long N(int i){return L.lua_tointegerx(runtime.State,i,IntPtr.Zero);}double D(int i){return L.lua_tonumberx(runtime.State,i,IntPtr.Zero);}
  Node Get(int id){Node n;if(!nodes.TryGetValue(id,out n))throw new Exception("工具窗口已关闭");return n;}
  public object Dispatch(string op){
   int id=(int)N(2);switch(op){
    case "uiCreate":return Create(S(2),(int)N(3));
    case "uiSet":{Node node=Get(id);string key=S(3);object value=runtime.Value(4);runtime.Defer(delegate{Set(node,key,value);},key.StartsWith("On",StringComparison.Ordinal)&&value!=null?(Action)delegate{runtime.Unref(Convert.ToInt32(value));}:null);return true;}
    case "uiGet":return Read(Get(id),S(3));
    case "uiItem":((ComboBox)Get(id).Element).Items.Add(S(3));return true;
    case "uiItemsClear":((ComboBox)Get(id).Element).Items.Clear();return true;
    case "uiDestroy":runtime.Defer(delegate{Destroy(id);},null);return true;
    case "uiShow":{var n=Get(id);if(n.Window!=null){if(n.Owner==1337142245)ShowItemBrowser();else if(!Headless)n.Window.Show();}return true;}
    case "uiCenter":{var n=Get(id);if(n.Window!=null)n.Window.WindowStartupLocation=WindowStartupLocation.CenterScreen;return true;}
    case "uiDrag":{var n=Get(id);if(n.Window!=null&&Mouse.LeftButton==MouseButtonState.Pressed)n.Window.DragMove();return true;}
    case "uiPaint":{var n=Get(id);n.Draw.Clear();Fire(n,"OnPaint");n.Element.InvalidateVisual();return true;}
    case "canvasClear":Get(id).Draw.Clear();return true;
    case "canvasText":{var n=Get(id);object color;n.Props.TryGetValue("Canvas.Font.Color",out color);n.Draw.Add(new TextDraw{X=D(3),Y=D(4),Text=S(5),Color=Color(color)});return true;}
    case "canvasWidth":return Formatted(S(3),Theme.Text).Width;
    default:throw new Exception("Unknown UI operation: "+op);
   }
  }
  public int Create(string kind,int parent){
   var n=new Node{Id=++serial,Kind=kind,Owner=runtime.Owner};nodes[n.Id]=n;
   if(kind=="form"){
    var w=new Window{Title="影之刃零",Width=500,Height=400,Background=Theme.Background,Foreground=Theme.Text,FontFamily=new FontFamily("Microsoft YaHei UI"),FontSize=13,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,ShowInTaskbar=true,IsEnabled=!runtime.IsBusy};
    var canvas=new Canvas{Background=Theme.Background};var border=new Border{CornerRadius=new CornerRadius(12),BorderBrush=Theme.Line,BorderThickness=new Thickness(1),Background=Theme.Background,Child=canvas};w.Content=border;n.Window=w;n.Canvas=canvas;n.Element=canvas;
    w.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){if(!n.Closing&&!disposing&&n.Events.ContainsKey("OnClose")){e.Cancel=true;Fire(n,"OnClose");}};
    w.SizeChanged+=delegate{foreach(var child in nodes.Values.Where(x=>x.Props.ContainsKey("Parent")&&Convert.ToInt32(x.Props["Parent"])==n.Id).ToArray()){object align;if(child.Props.TryGetValue("Align",out align)&&Convert.ToString(align)=="alClient"){child.Element.Width=Math.Max(1,w.ActualWidth);child.Element.Height=Math.Max(1,w.ActualHeight);}}};
   }else{
    if(kind=="label")n.Element=Theme.Label("",13,Theme.Text);
    else if(kind=="button")n.Element=Theme.Button("");
    else if(kind=="edit"||kind=="memo")n.Element=new TextBox{Foreground=Theme.Text,Background=Theme.Panel,BorderBrush=Theme.Line,Padding=new Thickness(8,5,8,5),FontFamily=new FontFamily("Microsoft YaHei UI"),FontSize=13,AcceptsReturn=kind=="memo",TextWrapping=kind=="memo"?TextWrapping.Wrap:TextWrapping.NoWrap,VerticalScrollBarVisibility=kind=="memo"?ScrollBarVisibility.Auto:ScrollBarVisibility.Hidden};
    else if(kind=="combo")n.Element=new ComboBox{Foreground=Theme.Text,Background=Theme.Panel,FontSize=13,Padding=new Thickness(6),IsTextSearchEnabled=true};
    else if(kind=="slider")n.Element=new Slider{Minimum=1,Maximum=10000,Foreground=Theme.Accent,IsSnapToTickEnabled=true,TickFrequency=1};
    else if(kind=="paint"){
     var paint=new PaintSurface();paint.Draw=delegate(DrawingContext dc){var dpi=VisualTreeHelper.GetDpi(paint);dc.PushTransform(new ScaleTransform(1/dpi.DpiScaleX,1/dpi.DpiScaleY));foreach(var d in n.Draw)dc.DrawText(Formatted(d.Text,d.Color),new Point(d.X,d.Y));dc.Pop();};n.Element=paint;
    }else throw new Exception("Unsupported control "+kind);
    if(n.Element is Button)((Button)n.Element).Click+=delegate{Fire(n,"OnClick");};
    if(n.Element is TextBox)((TextBox)n.Element).TextChanged+=delegate{Fire(n,"OnChange");};
    if(n.Element is ComboBox)((ComboBox)n.Element).SelectionChanged+=delegate{Fire(n,"OnChange");};
    if(n.Element is Slider)((Slider)n.Element).ValueChanged+=delegate{Fire(n,"OnChange");};
    n.Element.MouseLeftButtonDown+=delegate{Fire(n,"OnMouseDown");};
    if(parent!=0)Set(n,"Parent",(double)parent);
   }
   return n.Id;
  }
  void Fire(Node n,string name){int callback;if(n.Events.TryGetValue(name,out callback)&&callback>0)runtime.Invoke(callback,n.Owner);}
  void Set(Node n,string key,object value){
   n.Props[key]=value;double number=value is double?(double)value:0;
   if(key.StartsWith("On",StringComparison.Ordinal)){int old;if(n.Events.TryGetValue(key,out old))runtime.Unref(old);n.Events[key]=value==null?0:Convert.ToInt32(value);return;}
   switch(key){
    case "Parent":{int p=Convert.ToInt32(value);Panel old=n.Element.Parent as Panel;if(old!=null)old.Children.Remove(n.Element);if(p!=0)Get(p).Canvas.Children.Add(n.Element);break;}
    case "Left":if(n.Window!=null)n.Window.Left=number;else Canvas.SetLeft(n.Element,number);break;
    case "Top":if(n.Window!=null)n.Window.Top=number;else Canvas.SetTop(n.Element,number);break;
    case "ClientWidth":case "Width":if(n.Window!=null)n.Window.Width=number;else n.Element.Width=Math.Max(1,number);break;
    case "ClientHeight":case "Height":if(n.Window!=null)n.Window.Height=number;else n.Element.Height=Math.Max(1,number);break;
    case "Enabled":n.Element.IsEnabled=Convert.ToBoolean(value);break;
    case "Visible":n.Element.Visibility=Convert.ToBoolean(value)?Visibility.Visible:Visibility.Hidden;break;
    case "Caption":{
     string text=Translate(Convert.ToString(value));if(n.Window!=null)n.Window.Title=text;else if(n.Element is TextBlock)((TextBlock)n.Element).Text=text;else if(n.Element is Button)((Button)n.Element).Content=text;break;
    }
    case "Text":if(n.Element is TextBox)((TextBox)n.Element).Text=Translate(Convert.ToString(value));break;
    case "ItemIndex":((ComboBox)n.Element).SelectedIndex=Convert.ToInt32(value);break;
    case "Min":((Slider)n.Element).Minimum=number;break;case "Max":((Slider)n.Element).Maximum=number;break;case "Position":((Slider)n.Element).Value=number;break;
    case "ReadOnly":((TextBox)n.Element).IsReadOnly=Convert.ToBoolean(value);break;
    case "Font.Size":case "Font.Height":{double size=key=="Font.Height"?Math.Abs(number):number*1.2;if(size<1)break;Control c=n.Element as Control;if(c!=null)c.FontSize=size;TextBlock t=n.Element as TextBlock;if(t!=null)t.FontSize=size;break;}
    case "Font.Style":{bool bold=Convert.ToString(value).Contains("Bold");Control c=n.Element as Control;if(c!=null)c.FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal;TextBlock t=n.Element as TextBlock;if(t!=null)t.FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal;break;}
    case "Overlay":{
     if(n.Window==null)break;n.Overlay=true;n.Window.Background=Brushes.Transparent;n.Canvas.Background=Brushes.Transparent;Border border=n.Window.Content as Border;if(border!=null){border.Background=Brushes.Transparent;border.BorderThickness=new Thickness(0);}n.Window.Topmost=true;n.Window.ShowInTaskbar=false;n.Window.ShowActivated=false;n.Window.IsHitTestVisible=false;break;
    }
    case "Align":if(Convert.ToString(value)=="alClient"&&n.Element.Parent is Canvas){var parent=(Canvas)n.Element.Parent;n.Element.Width=Math.Max(1,parent.ActualWidth);n.Element.Height=Math.Max(1,parent.ActualHeight);}break;
    // Cosmetic CE-specific flags are replaced by the native WPF theme.
    case "Name":case "DoNotSaveInTable":case "BorderStyle":case "DoubleBuffered":case "AutoSize":case "Color":case "Font.Name":case "Font.Color":case "ScrollBars":case "WordWrap":case "Style":break;
    default:if(key.StartsWith("Canvas.",StringComparison.Ordinal)||key.StartsWith("Brush.",StringComparison.Ordinal))break;throw new Exception("Unsupported UI property: "+key);
   }
  }
  object Read(Node n,string key){switch(key){
   case "Handle":{var window=n.Window??Window.GetWindow(n.Element);return window==null?0L:new WindowInteropHelper(window).EnsureHandle().ToInt64();}
   case "Text":return n.Element is TextBox?((TextBox)n.Element).Text:"";
   case "ItemIndex":return ((ComboBox)n.Element).SelectedIndex;
   case "Position":return ((Slider)n.Element).Value;
   case "Width":return n.Window!=null?n.Window.Width:(!Double.IsNaN(n.Element.Width)?n.Element.Width:n.Element.ActualWidth);
   case "Height":return n.Window!=null?n.Window.Height:(!Double.IsNaN(n.Element.Height)?n.Element.Height:n.Element.ActualHeight);
   default:object v;return n.Props.TryGetValue(key,out v)?v:null;
  }}
  static Brush Color(object value){if(value==null)return Theme.Text;uint bgr=Convert.ToUInt32(value);return new SolidColorBrush(System.Windows.Media.Color.FromRgb((byte)bgr,(byte)(bgr>>8),(byte)(bgr>>16)));}
  static FormattedText Formatted(string text,Brush brush){return new FormattedText(text,CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,new Typeface("Microsoft YaHei UI"),14,brush,1.0);}
  void Destroy(int id){Node n;if(!nodes.TryGetValue(id,out n))return;if(n.Window!=null&&n.Owner==1337142245)CloseItemBrowser();foreach(var child in nodes.Values.Where(x=>x.Props.ContainsKey("Parent")&&Convert.ToInt32(x.Props["Parent"])==id).ToArray())Destroy(child.Id);foreach(int reference in n.Events.Values)runtime.Unref(reference);if(n.Window!=null){n.Closing=true;n.Window.Close();}else{Panel parent=n.Element.Parent as Panel;if(parent!=null)parent.Children.Remove(n.Element);}nodes.Remove(id);}
  public void Cleanup(long owner){foreach(var n in nodes.Values.Where(x=>x.Owner==owner).ToArray())Destroy(n.Id);}
  public void SavePreviews(string directory){Directory.CreateDirectory(directory);SaveItemBrowserPreview(directory);foreach(var n in nodes.Values.Where(n=>n.Window!=null&&!n.Overlay&&(n.Owner!=1337142245||itemBrowser==null))){FrameworkElement content=(FrameworkElement)n.Window.Content;double width=n.Window.Width,height=n.Window.Height;content.Measure(new Size(width,height));content.Arrange(new Rect(0,0,width,height));content.UpdateLayout();var image=new RenderTargetBitmap((int)width,(int)height,96,96,PixelFormats.Pbgra32);image.Render(content);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));using(var stream=File.Create(Path.Combine(directory,n.Owner+"-"+n.Id+".png")))encoder.Save(stream);}}
  public void Dispose(){disposing=true;CloseItemBrowser();foreach(var n in nodes.Values.ToArray())Destroy(n.Id);}
  public static string Translate(string s){
   if(s=="Ready. Adds one item through the game inventory functions.")return "目录已就绪。选择物品与数量，再点击生成。";
   var map=new Dictionary<string,string>{{"PHANTOM BLADE ZERO","影之刃零"},{"ITEM BROWSER","物品生成"},{"ITEM & OBJECT ESP","物品与对象 ESP"},{"REMNANT DUST","残尘编辑"},{"Minimize","最小化"},{"Close","关闭"},{"Apply","应用数量"},{"Add Item","生成物品"},{"New amount","新数量"},{"Inventory","背包物品"},{"Melee Weapons","近战武器"},{"Phantom Edges","副武器"},{"Accessories","饰品"},{"Medicine","药品"},{"Books","书籍"},{"Outfits","服饰"},{"Weapons","武器"},{"Equipment","装备"},{"Items","物品"},{"Chests","宝箱"},{"Bells","钟"},{"Ladders","梯子"},{"Memory Flowers","记忆之花"},{"Interaction Actors","交互对象"},{"Enemies","敌人"},{"NPCs","NPC"},{"Interactables","交互对象"},{"Collectibles","收集物"},{"Enter an amount, then select Apply.","输入新数量，然后点击应用。"},{"Scanning loaded objects...","正在扫描已加载对象…"},{"Load into the game first.","请先进入可操作的游戏场景。"},{"Select an item to read its English description","选择物品查看中文名称与说明"},{"Preparing inventory functions...","正在验证物品生成接口…"},{"Current amount: unavailable","当前数量：暂不可用"},{"Choose a category dropdown, then click Add Item to request one copy.\r\n\r\nEnglish descriptions are unofficial translated summaries. Entries with no recovered description are marked explicitly.","先在分类下拉框中选择物品，再点击生成物品，每次生成一份。\r\n\r\n名称优先使用游戏简体中文文本；未配置显示名称时，使用中文数据行名或保留内部 ID，并在详情中注明。"}};
   string v;if(map.TryGetValue(s,out v))return v;
   foreach(var item in map)if(s.StartsWith(item.Key+"  (",StringComparison.Ordinal))return item.Value+s.Substring(item.Key.Length);
   if(s.StartsWith("Phantom Blade Zero - "))return "影之刃零 — "+s.Substring(21);
   if(s.StartsWith("Queued: "))return "已提交："+s.Substring(8);
   if(s.StartsWith("Select an item in ")&&s.EndsWith(" first."))return "请先在"+Translate(s.Substring(18,s.Length-25))+"中选择物品。";
   if(s.StartsWith("Current amount: "))return "当前数量："+s.Substring(16);
   if(s.StartsWith("Range: "))return "显示距离："+s.Substring(7);
   return s;
  }
 }
}
