using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
namespace PBZ {
 public sealed partial class UIBridge {
  ItemBrowserWindow itemBrowser;bool closingItemBrowser;
  public void ShowItemBrowser(){
   if(itemBrowser==null){
    itemBrowser=new ItemBrowserWindow(ItemCatalog.Read(runtime),
     delegate{return new ItemBrowserStatus{Ready=(bool)runtime.Call("StandaloneItemReady"),Pending=(bool)runtime.Call("StandaloneItemPending"),Message=Translate((string)runtime.Call("StandaloneItemMessage"))};},
     delegate(CatalogItem item,int quantity){return (string)runtime.Call("RequestStandaloneItems",item.Ordinal,quantity);},
     delegate{return runtime.IsBusy;});
    itemBrowser.IsEnabled=!runtime.IsBusy;
    itemBrowser.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){
     if(closingItemBrowser)return;e.Cancel=true;if(runtime.IsBusy)return;
     itemBrowser.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(delegate{
      if(itemBrowser==null||runtime.IsBusy)return;
      try{runtime.Call("CancelStandaloneItemBatch");var feature=runtime.Features.FirstOrDefault(f=>f.Id==1337142245);if(feature!=null&&feature.Active)runtime.Toggle(feature.Id,false);else CloseItemBrowser();}
      catch(Exception error){MessageBox.Show(error.Message,"物品生成暂不能关闭",MessageBoxButton.OK,MessageBoxImage.Warning);}
     }));
    };
   }
   if(!Headless){itemBrowser.Show();itemBrowser.Activate();}
  }
  void CloseItemBrowser(){if(itemBrowser==null)return;closingItemBrowser=true;try{itemBrowser.Dispose();itemBrowser=null;}finally{closingItemBrowser=false;}}
  void SaveItemBrowserPreview(string directory){if(itemBrowser!=null)itemBrowser.SavePreview(Path.Combine(directory,"1337142245-catalog.png"));}
 }
}
