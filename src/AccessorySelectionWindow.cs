using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Windows;using System.Windows.Controls;using System.Windows.Media;using System.Windows.Media.Imaging;using System.Windows.Threading;
namespace PBZ {
 public sealed class AccessoryChoice {
  public string Id,Name,Description;public bool Owned=true;public bool Equipped,Selected;
 }
 public sealed class AccessorySelectionWindow:Window,IDisposable {
  readonly List<AccessoryChoice> choices;readonly HashSet<string> selected=new HashSet<string>(StringComparer.Ordinal),submitted=new HashSet<string>(StringComparer.Ordinal);
  readonly Action<string[]> apply;readonly Func<string> readStatus;readonly Func<bool> busy;readonly Func<IEnumerable<AccessoryChoice>> refresh;DateTime nextRefresh=DateTime.MinValue;
  readonly TextBox search;readonly ListBox list;readonly TextBlock count,status;readonly Button applyButton,clearButton,multiButton,selectVisibleButton;readonly Dictionary<string,CheckBox> boxes=new Dictionary<string,CheckBox>(StringComparer.Ordinal);bool multiMode,syncing;readonly DispatcherTimer timer=new DispatcherTimer();bool disposed;
  public int OwnedCount{get{return choices.Count(x=>x.Owned);}}
  public bool MultiSelectMode{get{return multiMode;}}
  public int FilteredCount{get{return list.Items.Count;}}
  public string[] SelectedIds{get{return selected.OrderBy(x=>x,StringComparer.Ordinal).ToArray();}}
  public AccessorySelectionWindow(IEnumerable<AccessoryChoice> owned,Action<string[]> submit,Func<string> state,Func<bool> pending,bool preview,Func<IEnumerable<AccessoryChoice>> rows=null){
   choices=owned.OrderBy(x=>x.Name,StringComparer.CurrentCulture).ToList();
   if(choices.Any(x=>String.IsNullOrEmpty(x.Id)||String.IsNullOrEmpty(x.Name))||choices.Select(x=>x.Id).Distinct(StringComparer.Ordinal).Count()!=choices.Count)throw new Exception("饰品列表有缺失或重复的ID");
   foreach(var item in choices)if(item.Selected){selected.Add(item.Id);submitted.Add(item.Id);}
   multiMode=selected.Count>1;
   refresh=rows;apply=submit;readStatus=state;busy=pending;Title=preview?"饰品多选 · 离线预览":"饰品多选";Width=920;Height=740;MinWidth=760;MinHeight=550;WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=Theme.Background;Foreground=Theme.Text;FontFamily=new FontFamily("Microsoft YaHei UI");FontSize=13;
   var grid=new Grid{Margin=new Thickness(26)};Content=grid;grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});grid.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
   var heading=new StackPanel();grid.Children.Add(heading);heading.Children.Add(Theme.Label("选择同时生效的饰品",24,Theme.Text));heading.Children.Add(new TextBlock{Text="扫描完整饰品目录；点击“多选”后勾选多件，再点击“应用所选”。原本已装备的饰品保留。",Foreground=Theme.Muted,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,14)});
   if(preview)heading.Children.Add(new Border{Background=Theme.Panel,BorderBrush=Theme.Accent,BorderThickness=new Thickness(1),Padding=new Thickness(12,9,12,9),Margin=new Thickness(0,0,0,12),Child=Theme.Label("离线界面预览：下方为示例饰品，不代表当前存档；不会向游戏写入。",12,Theme.Accent)});
   heading.Children.Add(new TextBlock{Text="未获得的饰品应用时会加入背包；取消选择只撤销额外效果；游戏内删除后不会自动补回。",Foreground=Theme.Accent,TextWrapping=TextWrapping.Wrap,FontSize=12,Margin=new Thickness(0,0,0,12)});
   var filter=new StackPanel{Margin=new Thickness(0,0,0,12)};Grid.SetRow(filter,1);grid.Children.Add(filter);search=new TextBox{Padding=new Thickness(10,8,10,8),Foreground=Theme.Text,Background=Theme.Panel,BorderBrush=Theme.Line,CaretBrush=Theme.Accent,ToolTip="按饰品中文名称或ID搜索"};filter.Children.Add(Theme.Label("搜索饰品中文名称或 ID",12,Theme.Muted));search.Margin=new Thickness(0,6,0,0);filter.Children.Add(search);count=Theme.Label("",12,Theme.Muted);count.Margin=new Thickness(0,9,0,0);filter.Children.Add(count);var modes=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,10,0,0)};multiButton=Theme.Button(multiMode?"完成多选":"多选");selectVisibleButton=Theme.Button("全选当前结果");selectVisibleButton.Margin=new Thickness(10,0,0,0);modes.Children.Add(multiButton);modes.Children.Add(selectVisibleButton);filter.Children.Add(modes);
   list=new ListBox{Background=Theme.Background,Foreground=Theme.Text,BorderBrush=Theme.Line,BorderThickness=new Thickness(1),HorizontalContentAlignment=HorizontalAlignment.Stretch,Padding=new Thickness(5)};ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);ScrollViewer.SetCanContentScroll(list,false);Grid.SetRow(list,2);grid.Children.Add(list);
   var footer=new StackPanel{Margin=new Thickness(0,14,0,0)};Grid.SetRow(footer,3);grid.Children.Add(footer);status=new TextBlock{Text="尚未应用选择。",FontSize=12,Foreground=Theme.Accent,TextWrapping=TextWrapping.Wrap};footer.Children.Add(status);
   var actions=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,12,0,9)};footer.Children.Add(actions);applyButton=Theme.Button("应用所选");clearButton=Theme.Button("清空勾选");clearButton.Margin=new Thickness(10,0,0,0);actions.Children.Add(applyButton);actions.Children.Add(clearButton);
   footer.Children.Add(new TextBlock{Text="取消勾选后再次应用可撤销额外效果。关闭窗口会保留选择；关闭主界面的功能才会清理额外效果。",FontSize=11,Foreground=Theme.Muted,TextWrapping=TextWrapping.Wrap});
   multiButton.Click+=delegate{ToggleMultiSelect();};selectVisibleButton.Click+=delegate{SelectVisible();};
   search.TextChanged+=delegate{RenderList();};applyButton.Click+=delegate{ApplySelection();};clearButton.Click+=delegate{if(IsBusy())return;selected.Clear();RenderList();};
   timer.Interval=TimeSpan.FromMilliseconds(250);timer.Tick+=delegate{UpdateStatus();};Closed+=delegate{disposed=true;timer.Stop();};RenderList();UpdateStatus();timer.Start();
  }
  bool IsBusy(){return disposed||(busy!=null&&busy());}
  void UpdateCount(){count.Text="完整目录 "+choices.Count+" 件 · 已拥有 "+choices.Count(x=>x.Owned)+" 件 · 显示 "+list.Items.Count+" 件 · 已勾选 "+selected.Count+" 件";}
  void UpdateStatus(){if(disposed)return;try{bool waiting=IsBusy();foreach(var box in boxes.Values)box.IsEnabled=!waiting;applyButton.IsEnabled=!waiting&&apply!=null;clearButton.IsEnabled=!waiting;multiButton.IsEnabled=!waiting;selectVisibleButton.IsEnabled=!waiting&&multiMode;if(waiting)status.Text="正在处理，请稍候…";else{if(refresh!=null&&DateTime.UtcNow>=nextRefresh){RefreshCatalogue();nextRefresh=DateTime.UtcNow.AddSeconds(1);}if(readStatus!=null)status.Text=readStatus();}}catch(Exception e){status.Text=e.Message;applyButton.IsEnabled=false;}}
  IEnumerable<AccessoryChoice> VisibleChoices(){var terms=(search.Text??"").Split((char[])null,StringSplitOptions.RemoveEmptyEntries);return choices.Where(x=>terms.All(t=>x.Name.IndexOf(t,StringComparison.OrdinalIgnoreCase)>=0||x.Id.IndexOf(t,StringComparison.OrdinalIgnoreCase)>=0));}
  void SyncChecks(){syncing=true;try{foreach(var item in boxes)item.Value.IsChecked=selected.Contains(item.Key);}finally{syncing=false;}UpdateCount();}
  public void ToggleMultiSelect(){if(IsBusy())return;multiMode=!multiMode;multiButton.Content=multiMode?"完成多选":"多选";UpdateStatus();}
  public void SelectVisible(){if(IsBusy()||!multiMode)return;foreach(var item in VisibleChoices())selected.Add(item.Id);SyncChecks();}
  public void SelectChoice(string id,bool check){if(!choices.Any(x=>x.Id==id))throw new Exception("饰品不在完整目录中");if(IsBusy()){SyncChecks();return;}if(check){if(!multiMode)selected.Clear();selected.Add(id);}else selected.Remove(id);SyncChecks();}
  public void RefreshCatalogue(){
   if(IsBusy()||refresh==null)return;var items=refresh().OrderBy(x=>x.Name,StringComparer.CurrentCulture).ToList();
   if(items.Any(x=>String.IsNullOrEmpty(x.Id)||String.IsNullOrEmpty(x.Name))||items.Select(x=>x.Id).Distinct(StringComparer.Ordinal).Count()!=items.Count)throw new Exception("饰品刷新结果无效");
   bool selectionChanged=items.Any(x=>x.Selected!=submitted.Contains(x.Id));
   if(!selectionChanged&&items.Count==choices.Count&&items.Select((x,i)=>x.Id==choices[i].Id&&x.Owned==choices[i].Owned&&x.Equipped==choices[i].Equipped&&x.Name==choices[i].Name&&x.Description==choices[i].Description).All(x=>x))return;
   foreach(var item in items)if(selected.Contains(item.Id)==submitted.Contains(item.Id)){if(item.Selected)selected.Add(item.Id);else selected.Remove(item.Id);}
   submitted.Clear();foreach(var item in items)if(item.Selected)submitted.Add(item.Id);
   choices.Clear();choices.AddRange(items);selected.IntersectWith(choices.Select(x=>x.Id));RenderList();
  }
  void RenderList(){
   if(disposed)return;boxes.Clear();list.Items.Clear();
   foreach(var item in VisibleChoices()){
    var box=new CheckBox{IsChecked=selected.Contains(item.Id),Foreground=Theme.Text,VerticalContentAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Stretch,HorizontalContentAlignment=HorizontalAlignment.Stretch,Margin=new Thickness(8,9,8,9),Tag=item.Id};
    var text=new StackPanel();text.Children.Add(new TextBlock{Text=item.Name,FontSize=15,Foreground=Theme.Text,TextWrapping=TextWrapping.Wrap});text.Children.Add(new TextBlock{Text=item.Id+(item.Equipped?"    ·    游戏内已装备":item.Owned?"    ·    已拥有":"    ·    未获得（应用时获取）"),Foreground=item.Equipped?Theme.Accent:Theme.Muted,FontSize=11,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,4)});
    string description=item.Description??"";text.Children.Add(new TextBlock{Text=description,Foreground=Theme.Muted,FontSize=12,TextWrapping=TextWrapping.Wrap});box.Content=text;box.ToolTip=new TextBlock{Text=description,TextWrapping=TextWrapping.Wrap,MaxWidth=650};
    boxes[item.Id]=box;box.Checked+=delegate{if(!syncing)SelectChoice(item.Id,true);};box.Unchecked+=delegate{if(!syncing)SelectChoice(item.Id,false);};
    list.Items.Add(new ListBoxItem{Content=box,HorizontalContentAlignment=HorizontalAlignment.Stretch,Padding=new Thickness(5,1,5,1)});
   }
   UpdateCount();
  }
  public void SetFilter(string query){search.Text=query??"";}
  public void SetSelected(IEnumerable<string> ids){var next=new HashSet<string>(ids,StringComparer.Ordinal);if(next.Any(id=>!choices.Any(x=>x.Id==id)))throw new Exception("选择包含目录中不存在的饰品");selected.Clear();selected.UnionWith(next);if(selected.Count>1)multiMode=true;multiButton.Content=multiMode?"完成多选":"多选";RenderList();UpdateStatus();}
  public void ApplySelection(){if(IsBusy()||apply==null)return;try{var ids=SelectedIds;apply(ids);submitted.Clear();submitted.UnionWith(ids);UpdateStatus();}catch(Exception e){status.Text=e.Message;}}
  public void SavePreview(string path){
   bool shown=IsVisible;if(!shown){WindowStartupLocation=WindowStartupLocation.Manual;Left=-10000;Top=-10000;ShowInTaskbar=false;Show();}
   Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));var content=(FrameworkElement)Content;content.UpdateLayout();
   if(content.ActualWidth<1||content.ActualHeight<1){double width=Math.Max(700,Width-70),height=Math.Max(500,Height-95);content.Measure(new Size(width,height));content.Arrange(new Rect(0,0,width,height));content.UpdateLayout();}
   var bitmap=new RenderTargetBitmap((int)Math.Ceiling(content.ActualWidth)+52,(int)Math.Ceiling(content.ActualHeight)+52,96,96,PixelFormats.Pbgra32);var visual=new DrawingVisual();using(var dc=visual.RenderOpen()){dc.DrawRectangle(Theme.Background,null,new Rect(0,0,bitmap.PixelWidth,bitmap.PixelHeight));dc.DrawRectangle(new VisualBrush(content),null,new Rect(26,26,content.ActualWidth,content.ActualHeight));}bitmap.Render(visual);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using(var file=File.Create(path))png.Save(file);if(!shown)Hide();
  }
  public void Dispose(){if(disposed)return;disposed=true;timer.Stop();Close();}
 }
}
