using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
namespace PBZ {
 public sealed partial class MainWindow:Window {
  readonly List<Feature> features=Feature.All();GameMemory memory=new GameMemory();readonly Dictionary<long,Button> toggles=new Dictionary<long,Button>();readonly Dictionary<long,Border> rows=new Dictionary<long,Border>();readonly List<int> registered=new List<int>();readonly DispatcherTimer timer=new DispatcherTimer();readonly TextBlock status,details,notice,activeCount;ScriptRuntime runtime;IntPtr hwnd;string group="全部功能";bool closing,busy,connecting;readonly bool preview;
  const string WaitingDetails="直接打开游戏即可，修改器会自动识别并连接。";
  readonly Dictionary<int,DateTime> retryAfter=new Dictionary<int,DateTime>();
  readonly Func<Predicate<int>,Process> findGame;
  readonly Action<GameMemory,Process> attachGame;
  public MainWindow(bool previewMode):this(previewMode,GameMemory.FindGame,delegate(GameMemory game,Process process){game.Attach(process,false);}){}
  internal MainWindow(bool previewMode,Func<Predicate<int>,Process> findGame,Action<GameMemory,Process> attachGame){
   this.findGame=findGame;this.attachGame=attachGame;
   preview=previewMode;Title="影之刃零 · 独立修改器";Width=1080;Height=790;MinWidth=940;MinHeight=650;Background=Theme.Background;Foreground=Theme.Text;FontFamily=new FontFamily("Microsoft YaHei UI");FontSize=13;WindowStartupLocation=WindowStartupLocation.CenterScreen;
   var root=new Grid();root.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(206)});root.ColumnDefinitions.Add(new ColumnDefinition());Content=root;
   var side=new Grid{Background=Theme.Panel};side.RowDefinitions.Add(new RowDefinition{Height=new GridLength(148)});side.RowDefinitions.Add(new RowDefinition());side.RowDefinitions.Add(new RowDefinition{Height=new GridLength(148)});root.Children.Add(side);
   var brand=new StackPanel{Margin=new Thickness(25,28,20,0)};brand.Children.Add(Theme.Label("影之刃零",27,Theme.Text));brand.Children.Add(new TextBlock{Text="独立单机修改器",FontSize=12,Foreground=Theme.Accent,Margin=new Thickness(1,9,0,0)});brand.Children.Add(new Border{Height=2,Width=38,Background=Theme.Accent,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,20,0,0)});side.Children.Add(brand);
   var nav=new StackPanel{Margin=new Thickness(12,12,12,0)};Grid.SetRow(nav,1);side.Children.Add(nav);
   foreach(string name in new[]{"全部功能","战斗","资源","探索","工具"}){var b=Theme.Button(name);b.HorizontalContentAlignment=HorizontalAlignment.Left;b.Margin=new Thickness(0,0,0,9);b.Padding=new Thickness(16,12,10,12);b.BorderThickness=new Thickness(0);b.Tag=name;b.Click+=delegate(object sender,RoutedEventArgs e){group=(string)((Button)sender).Tag;ApplyFilter();};nav.Children.Add(b);}
   var foot=new StackPanel{Margin=new Thickness(25,0,18,22),VerticalAlignment=VerticalAlignment.Bottom};Grid.SetRow(foot,2);side.Children.Add(foot);activeCount=Theme.Label("0 项功能已开启",14,Theme.Accent);foot.Children.Add(activeCount);foot.Children.Add(new TextBlock{Text="核心逻辑来源：Send CT\n独立运行，无需启动 CE\n仅用于离线单机",Foreground=Theme.Muted,FontSize=11,Margin=new Thickness(0,14,0,0),LineHeight=21});
   var area=new Grid{Margin=new Thickness(28,24,28,18)};Grid.SetColumn(area,1);root.Children.Add(area);area.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});area.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});area.RowDefinitions.Add(new RowDefinition());area.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
   var title=new Grid{Margin=new Thickness(0,0,0,20)};title.ColumnDefinitions.Add(new ColumnDefinition());title.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});area.Children.Add(title);var t=new StackPanel();t.Children.Add(Theme.Label("掌控这一场交锋",23,Theme.Text));t.Children.Add(new TextBlock{Text="功能按需开启，停用时恢复对应补丁。",FontSize=12,Foreground=Theme.Muted,Margin=new Thickness(0,7,0,0)});title.Children.Add(t);var allOff=Theme.Button("全部关闭并恢复");allOff.Click+=delegate{Restore();};Grid.SetColumn(allOff,1);title.Children.Add(allOff);
   var connection=new Border{Background=Theme.Panel,BorderBrush=Theme.Line,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(8),Padding=new Thickness(17,13,17,13),Margin=new Thickness(0,0,0,16)};Grid.SetRow(connection,1);area.Children.Add(connection);var c=new StackPanel();status=Theme.Label("等待游戏运行",16,Theme.Accent);details=Theme.Label(WaitingDetails,11,Theme.Muted);details.Margin=new Thickness(0,7,0,0);c.Children.Add(status);c.Children.Add(details);connection.Child=c;
   var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};Grid.SetRow(scroll,2);area.Children.Add(scroll);var list=new StackPanel();scroll.Content=list;
   foreach(var f in features){var row=new Border{Padding=new Thickness(13,12,13,12),BorderBrush=Theme.Line,BorderThickness=new Thickness(0,0,0,1),MinHeight=74};rows[f.Id]=row;list.Children.Add(row);var g=new Grid();row.Child=g;g.ColumnDefinitions.Add(new ColumnDefinition());g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(132)});g.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});var text=new StackPanel{VerticalAlignment=VerticalAlignment.Center};var line=new StackPanel{Orientation=Orientation.Horizontal};line.Children.Add(Theme.Label(f.Name,15,Theme.Text));if(f.Id==1337142264||f.Id==1337142250||f.Id==1337142257||f.Id==1337142258||f.Id==1337142260||f.Id==1337142261||f.Id==1337142262){var config=Theme.Button(f.Id==1337142264?"选择饰品":f.Id==1337142250?"设置倍率":f.Id==1337142260||f.Id==1337142261||f.Id==1337142262?"设置参数":"设置速度");config.FontSize=11;config.Padding=new Thickness(9,3,9,3);config.MinHeight=24;config.Margin=new Thickness(12,0,0,0);config.Click+=delegate{if(f.Id==1337142264)AccessorySettings();else if(f.Id==1337142250)DamageSettings();else if(f.Id==1337142260||f.Id==1337142261||f.Id==1337142262)CombatSettings(f);else SpeedSettings(f);};line.Children.Add(config);}text.Children.Add(line);text.Children.Add(new TextBlock{Text=f.Hint,Foreground=Theme.Muted,FontSize=11,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,8,0)});g.Children.Add(text);var key=Theme.Label(f.Key,11,Theme.Muted);key.HorizontalAlignment=HorizontalAlignment.Right;key.Margin=new Thickness(4,0,15,0);Grid.SetColumn(key,1);g.Children.Add(key);var toggle=Theme.Button("OFF");toggle.MinWidth=64;toggle.IsEnabled=false;toggle.Foreground=Theme.Muted;toggle.Tag=f;toggle.Click+=delegate(object sender,RoutedEventArgs e){var feature=(Feature)((Button)sender).Tag;SetFeature(feature,!feature.Active);};Grid.SetColumn(toggle,2);g.Children.Add(toggle);toggles[f.Id]=toggle;}
   var bottom=new StackPanel{Margin=new Thickness(0,17,0,0)};Grid.SetRow(bottom,3);area.Children.Add(bottom);notice=Theme.Label("独立版的游戏内兼容性需要逐项联调。不会自动开启任何功能。",11,Theme.Muted);bottom.Children.Add(notice);var commands=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,12,0,0)};var report=Theme.Button("复制诊断报告");report.Click+=delegate{CopyReport();};commands.Children.Add(report);var logs=Theme.Button("打开日志目录");logs.Margin=new Thickness(8,0,0,0);logs.Click+=delegate{Directory.CreateDirectory(AppPaths.Logs);Process.Start("explorer.exe",AppPaths.Logs);};commands.Children.Add(logs);var admin=Theme.Button("以管理员身份重启");admin.Margin=new Thickness(8,0,0,0);admin.Click+=delegate{RestartAdmin();};commands.Children.Add(admin);bottom.Children.Add(commands);
   SourceInitialized+=delegate{hwnd=new WindowInteropHelper(this).Handle;HwndSource.FromHwnd(hwnd).AddHook(WindowMessage);try{int dark=1;Native.DwmSetWindowAttribute(hwnd,20,ref dark,4);}catch{}if(!preview)RegisterKeys();};Closing+=OnClosing;
   timer.Interval=TimeSpan.FromMilliseconds(100);int tick=0;timer.Tick+=delegate{if(OperationBusy)return;if(runtime!=null)runtime.PollKeys();if(++tick%(runtime==null?10:20)==0)ConnectTick();};if(!preview){timer.Start();Loaded+=delegate{ConnectTick();};}
  }
  bool OperationBusy{get{return busy||(runtime!=null&&runtime.IsBusy);}}
  void RegisterKeys(){int id=1;foreach(var f in features){if(Native.RegisterHotKey(hwnd,id,0x4000|f.Modifiers,f.KeyCode))registered.Add(id);else AppPaths.Log("[WARN] 快捷键被其他程序占用："+f.Key);id++;}}
  IntPtr WindowMessage(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){if(msg==0x312){int i=w.ToInt32()-1;if(i>=0&&i<features.Count&&!OperationBusy&&runtime!=null){SetFeature(features[i],!features[i].Active);handled=true;}}return IntPtr.Zero;}
  void ApplyFilter(){foreach(var f in features)rows[f.Id].Visibility=group=="全部功能"||f.Group==group?Visibility.Visible:Visibility.Collapsed;}
  internal async void ConnectTick(){
   if(preview||closing||OperationBusy||connecting)return;
   if(runtime!=null){
    if(memory.Alive){runtime.PollFeatureHealth();Refresh();var failed=features.FirstOrDefault(f=>!String.IsNullOrEmpty(f.HealthError));if(failed!=null)notice.Text=failed.Name+"出现运行异常，请关闭后重新开启；详情见诊断报告。";return;}
    Disconnect();foreach(var f in features){f.Active=false;f.RecoveryRequired=false;f.HealthError=null;}
    Refresh();status.Text="游戏已退出，等待下次启动";details.Text="所有功能已清为关闭；下次连接后不会自动重新启用。";
   }
   bool hadRetries=retryAfter.Count!=0;
   DateTime now=DateTime.UtcNow;
   if(hadRetries)foreach(int expired in retryAfter.Where(pair=>pair.Value<=now).Select(pair=>pair.Key).ToArray())retryAfter.Remove(expired);
   var process=findGame(pidToTry=>!retryAfter.ContainsKey(pidToTry));
   if(process==null){
    if(hadRetries&&retryAfter.Count==0){status.Text="等待游戏运行";details.Text=WaitingDetails;}
    return;
   }
   int pid=process.Id;
   connecting=true;
   status.Text="已检测到游戏，正在核验版本…";
   details.Text="PID "+pid+"，核验完成后会自动连接。";
   var candidate=new GameMemory();
   try{
    await Task.Run(delegate{attachGame(candidate,process);});
    if(closing)return;
    if(!candidate.Alive)throw new InvalidOperationException("游戏进程已退出，正在等待重新启动。");
    runtime=new ScriptRuntime(candidate,features);
    runtime.UI=new UIBridge(runtime);runtime.Changed+=Refresh;
    memory=candidate;candidate=null;
    status.Text="游戏已连接";details.Text="PID "+pid+"   /   "+memory.Version+"\n"+memory.PathName;
    notice.Text="进入可操作的单机场景后按需开启功能；F7 用于已开启的随地保存。";
    AppPaths.Log("[INFO] Connected "+pid+" "+memory.Version);
   }catch(Exception e){
    if(closing)return;
    Disconnect();
    retryAfter[pid]=DateTime.UtcNow.AddSeconds(e is NotSupportedException?15:2);
    status.Text=e is NotSupportedException?"游戏版本或进程不受支持":"连接未完成，正在自动重试";
    var nativeError=e as System.ComponentModel.Win32Exception;
    if(nativeError!=null&&nativeError.NativeErrorCode==5)status.Text="已找到游戏，访问被拒绝";
    details.Text="PID "+pid+(nativeError==null?"":" · Windows 错误 "+nativeError.NativeErrorCode)+"\n"+e.Message;
    AppPaths.Log("[ERROR] Connect PID "+pid+(nativeError==null?"":" Win32 "+nativeError.NativeErrorCode)+": "+e.Message);
   }finally{
    if(candidate!=null){candidate.Dispose();process.Dispose();}
    connecting=false;if(!closing)Refresh();
   }
  }
  void Disconnect(){
   if(runtime!=null){runtime.Dispose();runtime=null;}
   var process=memory.Process;memory.Dispose();if(process!=null)process.Dispose();
  }
  void SetFeature(Feature f,bool enabled){if(OperationBusy||runtime==null)return;try{busy=true;notice.Text="正在"+(enabled?"开启：":"恢复：")+f.Name;Cursor=Cursors.Wait;Refresh();Dispatcher.Invoke(DispatcherPriority.Render,new Action(delegate{}));runtime.Toggle(f.Id,enabled);notice.Text=f.Name+(enabled?"已开启。":"已关闭并恢复。");if(enabled&&f.Id==1337142250)DamageSettings();}
   catch(Exception e){notice.Text="操作失败，状态保留："+f.Name;MessageBox.Show(e.Message,"无法"+(enabled?"开启":"关闭")+f.Name,MessageBoxButton.OK,MessageBoxImage.Warning);}finally{busy=false;Cursor=Cursors.Arrow;Refresh();}if(f.Id==1337142264){if(enabled&&f.Active&&!f.RecoveryRequired)AccessorySettings();else if(!f.Active)CloseAccessorySettings();}if(enabled&&f.Active&&!f.RecoveryRequired&&(f.Id==1337142257||f.Id==1337142258))SpeedSettings(f);if(enabled&&f.Active&&!f.RecoveryRequired&&(f.Id==1337142260||f.Id==1337142261||f.Id==1337142262))CombatSettings(f);}
  void Refresh(){if(accessoryWindow!=null&&(runtime==null||!features.Any(f=>f.Id==1337142264&&f.Active)))CloseAccessorySettings();foreach(var f in features){var b=toggles[f.Id];bool error=!String.IsNullOrEmpty(f.HealthError);b.Content=f.RecoveryRequired?"待恢复":error?"异常":f.Active?"ON":"OFF";b.ToolTip=error?f.HealthError:f.Hint;b.Foreground=f.Active?Theme.Background:Theme.Muted;b.Background=f.RecoveryRequired||error?Theme.Danger:f.Active?Theme.Accent:Theme.Panel;b.IsEnabled=runtime!=null&&memory.Alive&&!OperationBusy;}activeCount.Text=features.Count(x=>x.Active&&!x.RecoveryRequired&&String.IsNullOrEmpty(x.HealthError))+" 项功能已开启";}
  void Restore(){if(OperationBusy||runtime==null)return;try{busy=true;var errors=runtime.RestoreAll();Refresh();notice.Text=errors.Count==0?"所有已开启功能均已关闭并恢复。":"部分功能未能恢复，请保留游戏与修改器并查看错误。";if(errors.Count>0)MessageBox.Show(String.Join("\n\n",errors),"恢复未完成",MessageBoxButton.OK,MessageBoxImage.Warning);}finally{busy=false;Refresh();}}
  void CopyReport(){string text="影之刃零独立修改器\r\n程序目录："+AppPaths.Root+"\r\n游戏："+(memory.Alive?memory.PathName:"未连接")+"\r\n版本："+memory.Version+"\r\n待恢复事务："+(runtime==null?0:runtime.PendingRecoveryCount)+"\r\n"+String.Join("\r\n",features.Select(x=>x.Name+"："+(x.RecoveryRequired?"待恢复":!String.IsNullOrEmpty(x.HealthError)?"异常 "+x.HealthError:x.Active?"ON":"OFF")));Clipboard.SetText(text);notice.Text="诊断报告已复制到剪贴板。";}
  void DamageSettings(){
   if(runtime!=null&&runtime.IsBusy)return;
   var f=features.First(x=>x.Id==1337142250);if(runtime==null||!f.Active){MessageBox.Show("请先开启伤害倍率功能。","伤害倍率");return;}
   var w=new Window{Title="伤害倍率",Owner=this,Width=420,Height=295,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Theme.Background,Foreground=Theme.Text,FontFamily=FontFamily};var panel=new StackPanel{Margin=new Thickness(24)};w.Content=panel;panel.Children.Add(Theme.Label("分别调整双方造成的伤害",18,Theme.Text));panel.Children.Add(Theme.Label("1 = 原始伤害；0 = 不造成伤害；范围 0–100。",11,Theme.Muted));panel.Children.Add(new TextBlock{Text="玩家造成伤害的倍率",Margin=new Thickness(0,16,0,5),Foreground=Theme.Text});var player=new TextBox{Text=ReadFactor("PBZ_DM_FromPlayer"),Padding=new Thickness(8)};panel.Children.Add(player);panel.Children.Add(new TextBlock{Text="敌人造成伤害的倍率",Margin=new Thickness(0,10,0,5),Foreground=Theme.Text});var enemy=new TextBox{Text=ReadFactor("PBZ_DM_FromEnemy"),Padding=new Thickness(8)};panel.Children.Add(enemy);var apply=Theme.Button("应用倍率");apply.Margin=new Thickness(0,15,0,0);panel.Children.Add(apply);apply.Click+=delegate{
    if(OperationBusy)return;
    float p,e;if(!Single.TryParse(player.Text,NumberStyles.Float,CultureInfo.InvariantCulture,out p)||!Single.TryParse(enemy.Text,NumberStyles.Float,CultureInfo.InvariantCulture,out e)||Single.IsNaN(p)||Single.IsNaN(e)||p<0||p>100||e<0||e>100){MessageBox.Show("请输入 0 到 100 之间的有限数值，小数使用英文句点。");return;}
    try{if(runtime==null||!f.Active)throw new Exception("功能已经停用");long a=Convert.ToInt64(runtime.Call("getAddress","PBZ_DM_FromPlayer")),b=Convert.ToInt64(runtime.Call("getAddress","PBZ_DM_FromEnemy"));byte[] before=memory.Read(a,4);if(before==null||!memory.Write(a,BitConverter.GetBytes(p),false))throw new Exception("玩家倍率写入失败");if(!memory.Write(b,BitConverter.GetBytes(e),false)){memory.Write(a,before,false);throw new Exception("敌人倍率写入失败，已尝试恢复玩家倍率");}notice.Text="伤害倍率已更新：玩家 "+p+"，敌人 "+e;w.Close();}catch(Exception ex){MessageBox.Show(ex.Message,"倍率设置失败");}
   };w.Show();
  }
  string ReadFactor(string name){try{long a=Convert.ToInt64(runtime.Call("getAddress",name));byte[] b=memory.Read(a,4);return b==null?"1":BitConverter.ToSingle(b,0).ToString(CultureInfo.InvariantCulture);}catch{return "1";}}
  void RestartAdmin(){if(OperationBusy)return;if(features.Any(f=>f.Active)){MessageBox.Show("请先全部关闭并恢复，再重新启动。");return;}try{Process.Start(new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName){UseShellExecute=true,Verb="runas",WorkingDirectory=AppPaths.Root});Close();}catch(Exception e){notice.Text="重启未完成："+e.Message;}}
  void OnClosing(object sender,System.ComponentModel.CancelEventArgs e){if(closing)return;if(OperationBusy){e.Cancel=true;return;}if(runtime!=null&&memory.Alive){var errors=runtime.RestoreAll();if(errors.Count>0){e.Cancel=true;Refresh();MessageBox.Show("以下功能尚未恢复，修改器会保持打开：\n\n"+String.Join("\n\n",errors),"暂不能退出",MessageBoxButton.OK,MessageBoxImage.Warning);return;}}closing=true;timer.Stop();foreach(int id in registered)Native.UnregisterHotKey(hwnd,id);Disconnect();AppPaths.Log("[INFO] Closed");}
 }
}
