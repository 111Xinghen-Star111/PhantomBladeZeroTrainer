using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace PBZ {
 public sealed partial class MainWindow {
  void SpeedSettings(Feature feature){
   if(OperationBusy)return;
   if(runtime==null||!feature.Active||feature.RecoveryRequired){MessageBox.Show("请先确保对应速度功能已开启且没有待恢复操作。",feature.Name);return;}
   double current=Double.Parse((string)runtime.Call("PlayerSpeedFactor",feature.Id),CultureInfo.InvariantCulture);
   var window=new Window{Title=feature.Name,Owner=this,Width=465,Height=360,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Theme.Background,Foreground=Theme.Text,FontFamily=FontFamily};
   var panel=new StackPanel{Margin=new Thickness(24)};window.Content=panel;panel.Children.Add(Theme.Label(feature.Name,20,Theme.Text));
   panel.Children.Add(new TextBlock{Text=feature.Id==1337142258?"仅调整行走动画播放倍率；实机未实现攻击、闪避加速。":"调整当前玩家的步行、跑步、冲刺与蹲行；跑步效果待实机验证。",TextWrapping=TextWrapping.Wrap,Foreground=Theme.Muted,Margin=new Thickness(0,10,0,14)});
   panel.Children.Add(Theme.Label("速度倍率（1–5 倍）",12,Theme.Text));
   var input=new TextBox{Text=current.ToString("0.0",CultureInfo.InvariantCulture),Padding=new Thickness(9),Margin=new Thickness(0,7,0,8),Background=Theme.Panel,Foreground=Theme.Text,BorderBrush=Theme.Line,CaretBrush=Theme.Accent};panel.Children.Add(input);
   var slider=new Slider{Minimum=1,Maximum=5,Value=current,TickFrequency=0.1,IsSnapToTickEnabled=true,Margin=new Thickness(0,5,0,12),Foreground=Theme.Accent};slider.ValueChanged+=delegate{input.Text=slider.Value.ToString("0.0",CultureInfo.InvariantCulture);};panel.Children.Add(slider);
   panel.Children.Add(Theme.Label("1 倍为正常速度；关闭功能时恢复原值。",11,Theme.Muted));
   Action<double> apply=delegate(double value){
    if(OperationBusy)return;
    try{if(runtime==null||!memory.Alive||!feature.Active||feature.RecoveryRequired)throw new Exception("对应速度功能未开启或当前需要恢复。");runtime.Call("SetPlayerSpeedFactor",feature.Id,value);notice.Text=feature.Name+"已设置为 "+value.ToString("0.0",CultureInfo.InvariantCulture)+" 倍。";window.Close();}catch(Exception e){MessageBox.Show(e.Message,"速度设置未完成",MessageBoxButton.OK,MessageBoxImage.Warning);}
   };
   var buttons=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,18,0,0)};panel.Children.Add(buttons);
   var confirm=Theme.Button("应用倍率");confirm.Click+=delegate{double value;if(!Double.TryParse(input.Text,NumberStyles.Float,CultureInfo.InvariantCulture,out value)||Double.IsNaN(value)||Double.IsInfinity(value)||value<1||value>5){MessageBox.Show("请输入 1 到 5 之间的倍率，小数使用英文句点。");return;}apply(value);};buttons.Children.Add(confirm);
   var reset=Theme.Button("恢复 1 倍");reset.Margin=new Thickness(10,0,0,0);reset.Click+=delegate{apply(1);};buttons.Children.Add(reset);window.Show();
  }
 }
}
