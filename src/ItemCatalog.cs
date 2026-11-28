using System;
using System.Collections.Generic;
using System.Linq;
namespace PBZ {
 public sealed class CatalogItem {
  public int Ordinal{get;set;}public int Kind{get;set;}public string Id{get;set;}public string Name{get;set;}public string Source{get;set;}public string Description{get;set;}public string Category{get;set;}public string SearchAliases{get;set;}public bool Legacy{get;set;}
  public string Summary{get{return (Description??"").Replace("\r"," ").Replace("\n"," ");}}
  public string Glyph{get{switch(Category){case "武器":return "兵";case "影之武装":return "影";case "药瓶":return "药";case "饰品":return "饰";case "饰品碎片":return "片";case "养成材料":return "材";case "宝藏":return "宝";case "书籍":return "册";case "记忆之花":return "花";case "记忆花瓣":return "瓣";case "外观":return "衣";case "剧情道具":return "钥";default:return "物";}}}
 }
 public static class ItemCatalog {
  public static readonly string[] Categories={"全部","武器","影之武装","药瓶","饰品","剧情道具","饰品碎片","养成材料","宝藏","书籍","记忆花瓣","记忆之花","外观","其他物品"};
  static bool Prefix(string value,string prefix){return value.StartsWith(prefix,StringComparison.OrdinalIgnoreCase);}
  public static string Category(CatalogItem i){
   switch(i.Kind){case 2:return "武器";case 3:return "影之武装";case 4:return "饰品";case 5:return "药瓶";case 6:case 7:return "外观";}
   if(Prefix(i.Id,"AC_")&&!Prefix(i.Id,"Ac_Material_"))return "饰品碎片";
   if(Prefix(i.Id,"FA_")||(Prefix(i.Id,"F_")&&i.Name.Contains("记忆之花")))return "记忆之花";
   if(Prefix(i.Id,"F_")||Prefix(i.Id,"FS_"))return "记忆花瓣";
   if(Prefix(i.Id,"Weapon_Material_")||Prefix(i.Id,"Ac_Material_")||Prefix(i.Id,"Medi_Material_")||Prefix(i.Id,"I_")||Prefix(i.Id,"Item_")||Prefix(i.Id,"Return_")||i.Id=="ShaqiHexin")return "养成材料";
   if(Prefix(i.Id,"K_"))return "剧情道具";
   if(Prefix(i.Id,"R_")||Prefix(i.Id,"Page_")||Prefix(i.Id,"Book_")||Prefix(i.Id,"B_"))return "书籍";
   if(Prefix(i.Id,"TU_")||Prefix(i.Id,"T_"))return "宝藏";
   return "其他物品";
  }
  public static bool Matches(CatalogItem i,string category,string query){
   if(category!="全部"&&category!=i.Category)return false;
   return (query??"").Split((char[])null,StringSplitOptions.RemoveEmptyEntries).All(q=>i.Name.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0||i.Id.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0||(i.SearchAliases??"").IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0);
  }
  public static bool ValidQuantity(CatalogItem i,int quantity){return i!=null&&quantity>=1&&quantity<=(i.Kind==1?99:1);}
  static string Text(IntPtr s,string key){L.lua_getfield(s,-1,key);string v=L.Text(s,-1);L.lua_settop(s,-2);return v;}
  static long Number(IntPtr s,string key){L.lua_getfield(s,-1,key);long v=L.lua_tointegerx(s,-1,IntPtr.Zero);L.lua_settop(s,-2);return v;}
  static bool Flag(IntPtr s,string key){L.lua_getfield(s,-1,key);bool v=L.lua_toboolean(s,-1)!=0;L.lua_settop(s,-2);return v;}
  public static List<CatalogItem> Read(ScriptRuntime runtime){
   IntPtr s=runtime.State;int top=L.lua_gettop(s);var items=new List<CatalogItem>();
   try{
    if(L.lua_getglobal(s,"PBZ_ItemBrowser")!=L.Table||L.lua_getfield(s,-1,"catalog")!=L.Table)throw new Exception("物品目录尚未就绪");
    int groups=checked((int)L.lua_rawlen(s,-1).ToUInt64());if(groups>100)throw new Exception("物品分类数量异常");
    for(int g=1;g<=groups;g++){
     L.lua_rawgeti(s,-1,g);if(L.lua_getfield(s,-1,"items")!=L.Table)throw new Exception("物品分类不可读");
     int count=checked((int)L.lua_rawlen(s,-1).ToUInt64());if(count>10000)throw new Exception("物品数量异常");
     for(int k=1;k<=count;k++){
      L.lua_rawgeti(s,-1,k);var item=new CatalogItem{Ordinal=items.Count+1,Id=Text(s,"id"),Name=Text(s,"name"),Kind=checked((int)Number(s,"kind")),Source=Text(s,"source"),Description=Text(s,"description"),SearchAliases=Text(s,"aliases"),Legacy=Flag(s,"legacy")};
      if(String.IsNullOrEmpty(item.Id))throw new Exception("物品 ID 缺失");if(String.IsNullOrEmpty(item.Name))item.Name=item.Id;item.Category=Category(item);items.Add(item);L.lua_settop(s,-2);
     }
     L.lua_settop(s,-3);
    }
   }finally{L.lua_settop(s,top);}
   return items;
  }
 }
}
