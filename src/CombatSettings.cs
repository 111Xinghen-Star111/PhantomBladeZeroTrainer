using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
namespace PBZ {
 public sealed partial class MainWindow {
  void CombatSettings(Feature feature){
   if(OperationBusy)return;
   if(runtime==null||!feature.Active||feature.RecoveryRequired){MessageBox.Show("请先开启对应功能，并完成待恢复操作。",feature.Name);return;}
   if(feature.Id==1337142261){PerfectDodgeSettings(feature);return;}
   bool guard=feature.Id==1337142260;
   string[] current;
   try{current=((string)runtime.Call(guard?"PerfectGuardFrameValues":"ExecutionThresholdValues")).Split(',');}
   catch(Exception e){MessageBox.Show(e.Message,"暂不能读取参数");return;}
   var window=new Window{Title=feature.Name,Owner=this,Width=510,Height=430,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Theme.Background,Foreground=Theme.Text,FontFamily=FontFamily};
   var panel=new StackPanel{Margin=new Thickness(24)};window.Content=panel;panel.Children.Add(Theme.Label(feature.Name,20,Theme.Text));
   panel.Children.Add(new TextBlock{Text=guard?"设置当前难度的窗口帧数。配置为共享资源，对敌方判定的影响仍待实战核对；不要与其他修改器同时修改这项。":"增加玩家作为处决者的生命阈值加成。例如原本按 20% 判断时，额外 10 个百分点会按 30% 参与判断；目标类型、破防、标签与动作等条件仍由游戏判断。",TextWrapping=TextWrapping.Wrap,Foreground=Theme.Muted,Margin=new Thickness(0,10,0,12)});
   var inputs=new TextBox[2];string[] labels=guard?new[]{"普通状态窗口（1–120 帧）","破防状态窗口（1–120 帧）"}:new[]{"普通处决：额外百分点（0–100）","破防处决：额外百分点（0–100）"};
   for(int i=0;i<2;i++){
    panel.Children.Add(Theme.Label(labels[i],12,Theme.Text));inputs[i]=new TextBox{Text=current[i],Padding=new Thickness(9),Margin=new Thickness(0,6,0,12),Background=Theme.Panel,Foreground=Theme.Text,BorderBrush=Theme.Line,CaretBrush=Theme.Accent};panel.Children.Add(inputs[i]);
   }
   panel.Children.Add(new TextBlock{Text=guard?"开启时沿用当前帧数，点击应用后才改变窗口；关闭功能时恢复原值。":"开启时加成为 0；只修改玩家当前属性，关闭功能时恢复。游戏内实际处决效果待验证。",TextWrapping=TextWrapping.Wrap,Foreground=Theme.Muted,FontSize=11});
   var apply=Theme.Button("应用参数");apply.Margin=new Thickness(0,18,0,0);panel.Children.Add(apply);
   apply.Click+=delegate{
    if(OperationBusy)return;
    double a,b;
    if(!Double.TryParse(inputs[0].Text,NumberStyles.Float,CultureInfo.InvariantCulture,out a)||!Double.TryParse(inputs[1].Text,NumberStyles.Float,CultureInfo.InvariantCulture,out b)||Double.IsNaN(a)||Double.IsNaN(b)||Double.IsInfinity(a)||Double.IsInfinity(b)||a<(guard?1:0)||b<(guard?1:0)||a>(guard?120:100)||b>(guard?120:100)||(guard&&(a%1!=0||b%1!=0))){MessageBox.Show(guard?"请输入 1 到 120 之间的整数帧数。":"请输入 0 到 100 之间的有限数值，小数使用英文句点。");return;}
    try{
     if(runtime==null||!memory.Alive||!feature.Active||feature.RecoveryRequired)throw new Exception("功能已停用或当前有待恢复操作。");
     runtime.Call(guard?"SetPerfectGuardFrames":"SetExecutionThresholds",a,b);notice.Text=feature.Name+"参数已应用；关闭功能可恢复。";window.Close();
    }catch(Exception e){MessageBox.Show(e.Message,"参数应用未完成",MessageBoxButton.OK,MessageBoxImage.Warning);}
   };
   window.Show();
  }
  void PerfectDodgeSettings(Feature feature){
   string current;
   try{current=(string)runtime.Call("PerfectDodgeMilliseconds");}catch(Exception e){MessageBox.Show(e.Message,"暂不能读取窗口");return;}
   var window=new Window{Title=feature.Name,Owner=this,Width=510,Height=380,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Theme.Background,Foreground=Theme.Text,FontFamily=FontFamily};
   var panel=new StackPanel{Margin=new Thickness(24)};window.Content=panel;panel.Children.Add(Theme.Label(feature.Name,20,Theme.Text));
   panel.Children.Add(new TextBlock{Text="调整普通闪避起手时的完美判定效果时长，使用共享效果配置。该效果带有闪避免伤标签，延长窗口可能同时延长免伤；动作结束也可能提前终止。特殊闪避未纳入。",TextWrapping=TextWrapping.Wrap,Foreground=Theme.Muted,Margin=new Thickness(0,10,0,14)});
   panel.Children.Add(Theme.Label("完美闪避窗口（50–1000 毫秒）",12,Theme.Text));
   var input=new TextBox{Text=current,Padding=new Thickness(9),Margin=new Thickness(0,7,0,14),Background=Theme.Panel,Foreground=Theme.Text,BorderBrush=Theme.Line,CaretBrush=Theme.Accent};panel.Children.Add(input);
   panel.Children.Add(new TextBlock{Text="当前版本原始值为 150 毫秒。开启时沿用当前值，点击应用后才改变窗口；关闭时恢复开启前的值。",TextWrapping=TextWrapping.Wrap,Foreground=Theme.Muted,FontSize=11});
   var apply=Theme.Button("应用窗口时长");apply.Margin=new Thickness(0,18,0,0);panel.Children.Add(apply);
   apply.Click+=delegate{
    if(OperationBusy)return;double value;
    if(!Double.TryParse(input.Text,NumberStyles.Float,CultureInfo.InvariantCulture,out value)||Double.IsNaN(value)||Double.IsInfinity(value)||value<50||value>1000){MessageBox.Show("请输入 50 到 1000 之间的毫秒数，小数使用英文句点。");return;}
    try{if(runtime==null||!memory.Alive||!feature.Active||feature.RecoveryRequired)throw new Exception("功能已停用或当前有待恢复操作。");runtime.Call("SetPerfectDodgeMilliseconds",value);notice.Text="完美闪避窗口已设为 "+value.ToString("0.##",CultureInfo.InvariantCulture)+" 毫秒。";window.Close();}catch(Exception e){MessageBox.Show(e.Message,"闪避窗口应用未完成",MessageBoxButton.OK,MessageBoxImage.Warning);}
   };
   window.Show();
  }
 }
}
