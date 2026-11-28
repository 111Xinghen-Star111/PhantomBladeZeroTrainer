using System;
using System.Runtime.InteropServices;
using System.Text;
namespace PBZ {
 internal static class L {
  internal const int Registry=-1001000,Function=6,Table=5;
  [UnmanagedFunctionPointer(CallingConvention.Cdecl)]internal delegate int Callback(IntPtr state);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern IntPtr luaL_newstate();
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern void luaL_openlibs(IntPtr s);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern void lua_close(IntPtr s);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern int lua_gettop(IntPtr s);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern void lua_settop(IntPtr s,int top);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern int lua_type(IntPtr s,int index);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern long lua_tointegerx(IntPtr s,int index,IntPtr valid);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern double lua_tonumberx(IntPtr s,int index,IntPtr valid);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern int lua_toboolean(IntPtr s,int index);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern IntPtr lua_tolstring(IntPtr s,int index,out UIntPtr size);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern void lua_pushinteger(IntPtr s,long value);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern void lua_pushnumber(IntPtr s,double value);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern void lua_pushboolean(IntPtr s,int value);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern void lua_pushnil(IntPtr s);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern IntPtr lua_pushlstring(IntPtr s,byte[] value,UIntPtr size);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern void lua_pushcclosure(IntPtr s,Callback callback,int n);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Ansi)]internal static extern void lua_setglobal(IntPtr s,string name);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Ansi)]internal static extern int lua_getglobal(IntPtr s,string name);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern void lua_createtable(IntPtr s,int array,int records);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Ansi)]internal static extern void lua_setfield(IntPtr s,int index,string key);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Ansi)]internal static extern int lua_getfield(IntPtr s,int index,string key);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern void lua_rawseti(IntPtr s,int index,long key);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern int lua_rawgeti(IntPtr s,int index,long key);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern UIntPtr lua_rawlen(IntPtr s,int index);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern void lua_pushvalue(IntPtr s,int index);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern int luaL_ref(IntPtr s,int index);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern void luaL_unref(IntPtr s,int index,int reference);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern int luaL_loadbufferx(IntPtr s,byte[] data,UIntPtr size,string name,string mode);
  [DllImport("lua54.dll",CallingConvention=CallingConvention.Cdecl)]internal static extern int lua_pcallk(IntPtr s,int nargs,int results,int err,long context,IntPtr continuation);
  internal static string Text(IntPtr s,int i){return Encoding.UTF8.GetString(Bytes(s,i)??new byte[0]);}
  internal static byte[] Bytes(IntPtr s,int i){UIntPtr size;IntPtr p=lua_tolstring(s,i,out size);if(p==IntPtr.Zero)return null;int n=checked((int)size.ToUInt64());byte[] data=new byte[n];Marshal.Copy(p,data,0,n);return data;}
  internal static void Push(IntPtr s,object value){
   if(value==null){lua_pushnil(s);return;}if(value is bool){lua_pushboolean(s,(bool)value?1:0);return;}
   if(value is byte[]){var bytes=(byte[])value;lua_pushlstring(s,bytes,(UIntPtr)(uint)bytes.Length);return;}
   if(value is string){Push(s,Encoding.UTF8.GetBytes((string)value));return;}
   if(value is float||value is double){lua_pushnumber(s,Convert.ToDouble(value));return;}
   if(value is System.Collections.IDictionary){var d=(System.Collections.IDictionary)value;lua_createtable(s,0,d.Count);foreach(System.Collections.DictionaryEntry e in d){Push(s,e.Value);lua_setfield(s,-2,e.Key.ToString());}return;}
   if(value is System.Collections.IEnumerable){lua_createtable(s,0,0);int j=0;foreach(object v in (System.Collections.IEnumerable)value){Push(s,v);lua_rawseti(s,-2,++j);}return;}
   lua_pushinteger(s,Convert.ToInt64(value));
  }
 }
}
