using System;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace PBZ {
 internal static class Program {
  [STAThread]static int Main(string[] args){
   try{
    Directory.CreateDirectory(AppPaths.Logs);Environment.SetEnvironmentVariable("TEMP",Path.Combine(AppPaths.Root,"temp"));Environment.SetEnvironmentVariable("TMP",Path.Combine(AppPaths.Root,"temp"));Directory.CreateDirectory(Path.Combine(AppPaths.Root,"temp"));
    var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
    app.DispatcherUnhandledException+=delegate(object s,DispatcherUnhandledExceptionEventArgs e){AppPaths.Log("[UNHANDLED] "+e.Exception);MessageBox.Show(e.Exception.Message,"修改器错误",MessageBoxButton.OK,MessageBoxImage.Error);e.Handled=true;};
    app.Resources=(ResourceDictionary)XamlReader.Parse(File.ReadAllText(Path.Combine(AppPaths.Root,"resources","Theme.xaml")));
    bool preview=Array.IndexOf(args,"--preview")>=0;var window=new MainWindow(preview);app.MainWindow=window;
    if(preview){window.Loaded+=delegate{window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(delegate{var content=(FrameworkElement)window.Content;var image=new RenderTargetBitmap((int)content.ActualWidth,(int)content.ActualHeight,96,96,PixelFormats.Pbgra32);image.Render(content);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));using(var stream=File.Create(Path.Combine(AppPaths.Root,"preview.png")))png.Save(stream);window.Close();}));};}
    return app.Run(window);
   }catch(Exception e){AppPaths.Log("[FATAL] "+e);MessageBox.Show(e.ToString(),"启动失败",MessageBoxButton.OK,MessageBoxImage.Error);return 1;}
  }
 }
}
