using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
namespace PBZ {
 public sealed class Assembler {
  [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int AssembleDelegate(IntPtr source,IntPtr buffer,IntPtr size,int passes,IntPtr pipe);
  readonly AssembleDelegate assemble;readonly object gate=new object();
  public Assembler(string directory){IntPtr dll=Native.LoadLibrary(Path.Combine(directory,"FASMX64.DLL"));if(dll==IntPtr.Zero)throw new Exception("无法加载独立汇编器："+Marshal.GetLastWin32Error());IntPtr fn=Native.GetProcAddress(dll,"fasm_Assemble");if(fn==IntPtr.Zero)throw new Exception("汇编器入口不存在");assemble=(AssembleDelegate)Marshal.GetDelegateForFunctionPointer(fn,typeof(AssembleDelegate));}
  public byte[] Compile(string source){lock(gate){
   byte[] text=Encoding.ASCII.GetBytes(source+"\0");IntPtr src=AllocateLow(text.Length);IntPtr buffer=AllocateLow(16*1024*1024);
   try{Marshal.Copy(text,0,src,text.Length);int status=assemble(src,buffer,new IntPtr(16*1024*1024),100,IntPtr.Zero);if(status!=0){int code=Marshal.ReadInt32(buffer,4);long linePtr=(uint)Marshal.ReadInt32(buffer,8);int line=0;if(linePtr>=buffer.ToInt64()&&linePtr+12<buffer.ToInt64()+16*1024*1024)line=Marshal.ReadInt32(new IntPtr(linePtr),4)&0x7fffffff;string file=Path.Combine(AppPaths.Logs,"last-assembly.asm");Directory.CreateDirectory(AppPaths.Logs);File.WriteAllText(file,source);throw new Exception("汇编失败（状态 "+status+"，错误 "+code+"，行 "+line+"），详细代码："+file);}
    int count=Marshal.ReadInt32(buffer,4);long p=(uint)Marshal.ReadInt32(buffer,8);if(p<buffer.ToInt64()||p+count>buffer.ToInt64()+16*1024*1024||count<0)throw new Exception("汇编器返回了无效缓冲区");byte[] data=new byte[count];Marshal.Copy(new IntPtr(p),data,0,count);return data;
   }finally{Native.VirtualFreeEx(new IntPtr(-1),buffer,UIntPtr.Zero,0x8000);Native.VirtualFreeEx(new IntPtr(-1),src,UIntPtr.Zero,0x8000);}
  }}
  static IntPtr AllocateLow(int size){for(long at=0x10000000;at+size<0x7fff0000;at+=0x10000){Native.MBI info;if(Native.VirtualQueryEx(new IntPtr(-1),new IntPtr(at),out info,(UIntPtr)(uint)Marshal.SizeOf(typeof(Native.MBI)))==UIntPtr.Zero)break;if(info.State==0x10000&&info.RegionSize.ToUInt64()>=(ulong)size){IntPtr p=Native.VirtualAllocEx(new IntPtr(-1),new IntPtr(at),(UIntPtr)(uint)size,0x3000,4);if(p!=IntPtr.Zero)return p;}if(info.RegionSize.ToUInt64()>0x10000)at=Math.Max(at,((info.BaseAddress.ToInt64()+(long)info.RegionSize.ToUInt64()+0xffff)&~0xffffL)-0x10000);}throw new Exception("无法为汇编器分配低地址工作缓冲区");}
 }
 public static class AppPaths {
  public static string Root=AppDomain.CurrentDomain.BaseDirectory;
  public static string Logs{get{return Path.Combine(Root,"logs");}}
  public static void Log(string text){try{Directory.CreateDirectory(Logs);File.AppendAllText(Path.Combine(Logs,"trainer.log"),DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+" "+text+Environment.NewLine);}catch{}}
 }
}
