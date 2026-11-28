using System;using System.Collections.Generic;using System.Linq;using System.Windows;
namespace PBZ {public sealed partial class MainWindow {
 AccessorySelectionWindow accessoryWindow;
 void CloseAccessorySettings(){var window=accessoryWindow;accessoryWindow=null;if(window!=null)window.Dispose();}
 void AccessorySettings(){
  if(OperationBusy)return;var feature=features.First(x=>x.Id==1337142264);if(runtime==null||!feature.Active||feature.RecoveryRequired){MessageBox.Show("请先开启饰品多选并完成恢复操作。","饰品多选");return;}
  if(accessoryWindow!=null){accessoryWindow.Activate();return;}
  try{var window=new AccessorySelectionWindow(AccessoryCatalog.Read(runtime),delegate(string[] ids){if(OperationBusy||runtime==null||!feature.Active||feature.RecoveryRequired)throw new Exception("饰品功能未就绪");runtime.Call("SelectAccessoryIDs",String.Join("\n",ids));},delegate{return (string)runtime.Call("AccessoryUIMessage");},delegate{return OperationBusy||runtime==null||!feature.Active||(bool)runtime.Call("AccessoryPending");},false,delegate{return AccessoryCatalog.Read(runtime);});
   accessoryWindow=window;window.Owner=this;window.Closed+=delegate{if(Object.ReferenceEquals(accessoryWindow,window))accessoryWindow=null;};window.Show();
  }catch(Exception e){MessageBox.Show(e.Message,"无法读取饰品",MessageBoxButton.OK,MessageBoxImage.Warning);}
 }
 }
 public static class AccessoryCatalog {
  static string Text(IntPtr s,string key){L.lua_getfield(s,-1,key);string value=L.Text(s,-1);L.lua_settop(s,-2);return value;}
  static bool Flag(IntPtr s,string key){L.lua_getfield(s,-1,key);bool value=L.lua_toboolean(s,-1)!=0;L.lua_settop(s,-2);return value;}
  public static List<AccessoryChoice> Read(ScriptRuntime runtime){runtime.Call("RefreshAccessoryRows");IntPtr s=runtime.State;int top=L.lua_gettop(s);var result=new List<AccessoryChoice>();try{
   if(L.lua_getglobal(s,"PBZ_AccessoryRows")!=L.Table)throw new Exception("饰品列表尚未就绪");int count=checked((int)L.lua_rawlen(s,-1).ToUInt64());if(count>4096)throw new Exception("饰品列表数量异常");
   for(int i=1;i<=count;i++){L.lua_rawgeti(s,-1,i);result.Add(new AccessoryChoice{Id=Text(s,"id"),Name=Text(s,"name"),Description=Text(s,"description"),Owned=Flag(s,"owned"),Equipped=Flag(s,"equipped"),Selected=Flag(s,"selected")});L.lua_settop(s,-2);}
   return result;
  }finally{L.lua_settop(s,top);}}
 }
}
