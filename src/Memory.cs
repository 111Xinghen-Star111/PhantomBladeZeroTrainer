using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
namespace PBZ {
 public sealed class GameMemory:IDisposable {
  public const string SupportedHash="4415933CE33476F14C837ABB61A1B60AF8B78CD81783896501913A7AAC69E423";
  public IntPtr Handle;public Process Process;public long BaseAddress,ModuleSize;public string PathName,Version;public bool TestMode;
  readonly Dictionary<string,long[]> scanCache=new Dictionary<string,long[]>();
  public Action ScanCheckpoint;
  UnrealObjectLookup objectLookup;ModuleSignatureIndex moduleIndex;bool supportedImageVerified;
  internal long IndexedScanCount,FullScanCount;
  public long[] FindNamedObjects(long chunksSlot,long countSlot,long namePool,string specification){if(objectLookup==null)objectLookup=new UnrealObjectLookup(this);return objectLookup.Find(chunksSlot,countSlot,namePool,specification);}
  public bool Alive{get{try{return Process!=null&&!Process.HasExited;}catch{return false;}}}
  public static Process FindGame(){return FindGame(null);}
  internal static Process FindGame(Predicate<int> eligible){
   Process selected=null;
   foreach(var p in Process.GetProcessesByName("PBZ")){
    try{
     if(selected==null&&(eligible==null||eligible(p.Id)))selected=p;
    }catch(Win32Exception){}catch(InvalidOperationException){}
    finally{if(p!=selected)p.Dispose();}
   }
   if(selected!=null)return selected;

   var title=new StringBuilder(64);
   Native.EnumWindows(delegate(IntPtr hwnd,IntPtr unused){
    if(Native.GetWindowText(hwnd,title,title.Capacity)==0||!String.Equals(title.ToString().TrimEnd(),"Phantom Blade Zero",StringComparison.OrdinalIgnoreCase))return true;
    uint pid;
    if(Native.GetWindowThreadProcessId(hwnd,out pid)==0||pid==0||(eligible!=null&&!eligible((int)pid)))return true;
    try{selected=Process.GetProcessById((int)pid);}
    catch(ArgumentException){}catch(Win32Exception){}catch(InvalidOperationException){}
    return selected==null;
   },IntPtr.Zero);
   return selected;
  }
  public void Attach(Process p,bool test){
   if(Handle!=IntPtr.Zero)throw new InvalidOperationException("请先恢复并断开已有进程");
   IntPtr handle=Native.OpenProcess(0x438,false,p.Id);
   if(handle==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error(),"无法访问游戏；请确认权限与游戏保护状态，必要时以管理员身份启动本程序。");
   try{
    bool wow;
    if(!Native.IsWow64Process(handle,out wow))throw new Win32Exception(Marshal.GetLastWin32Error(),"暂时无法读取游戏进程架构。");
    if(wow)throw new NotSupportedException("目标不是有效的 64 位进程。");
    var main=p.MainModule;
    if(main==null)throw new InvalidOperationException("游戏主模块尚未就绪，正在等待初始化。");
    string path=main.FileName;
    ModuleSignatureIndex index=null;
    if(!test){
     using(var sha=SHA256.Create())using(var file=File.OpenRead(path)){
      string hash=BitConverter.ToString(sha.ComputeHash(file)).Replace("-","");
      if(hash!=SupportedHash)throw new NotSupportedException("不支持此游戏版本：文件指纹发生变化，请先更新并验证特征码。");
     }
     string indexPath=System.IO.Path.Combine(AppPaths.Root,"resources","ModuleSignatures.tsv");
     try{if(File.Exists(indexPath))index=ModuleSignatureIndex.Parse(File.ReadAllText(indexPath),SupportedHash);}
     catch(IOException){}catch(UnauthorizedAccessException){}
    }
    string version=FileVersionInfo.GetVersionInfo(path).FileVersion;
    if(p.HasExited)throw new InvalidOperationException("游戏进程已退出，正在等待重新启动。");
    Process=p;PathName=path;BaseAddress=main.BaseAddress.ToInt64();ModuleSize=main.ModuleMemorySize;
    Version=version;TestMode=test;supportedImageVerified=!test;moduleIndex=index;
    Handle=handle;handle=IntPtr.Zero;
   }finally{if(handle!=IntPtr.Zero)Native.CloseHandle(handle);}
  }
  public byte[] Read(long address,int count){
   if(!Alive)return null;return ReadAttached(address,count);
  }
  // The bounded object-table walk checks liveness between batches. The OS
  // rejects reads if this already-open process handle exits in between.
  internal byte[] ReadAttached(long address,int count){
   if(Handle==IntPtr.Zero||address<0x10000||count<0||count>64*1024*1024)return null;
   byte[] data=new byte[count];UIntPtr got;if(!Native.ReadProcessMemory(Handle,new IntPtr(address),data,(UIntPtr)(uint)count,out got)||got.ToUInt64()!=(ulong)count)return null;return data;
  }
  public bool Write(long address,byte[] data,bool patch){
   if(!Alive||address<0x10000||data==null||data.Length==0)return false;
   Native.MBI info;UIntPtr size=(UIntPtr)(uint)Marshal.SizeOf(typeof(Native.MBI));
   if(Native.VirtualQueryEx(Handle,new IntPtr(address),out info,size)==UIntPtr.Zero||info.State!=0x1000||(info.Protect&0x101)!=0)return false;
   ulong end=(ulong)address+(ulong)data.Length;if(end>(ulong)info.BaseAddress.ToInt64()+info.RegionSize.ToUInt64())return false;
   uint old=0;bool change=patch&&(info.Protect&0xCC)==0;
   if(!patch&&(info.Protect&0xCC)==0)return false;
   if(change&&!Native.VirtualProtectEx(Handle,new IntPtr(address),(UIntPtr)(uint)data.Length,0x40,out old))return false;
   try{UIntPtr written;bool ok=Native.WriteProcessMemory(Handle,new IntPtr(address),data,(UIntPtr)(uint)data.Length,out written)&&written.ToUInt64()==(ulong)data.Length;if(patch)Native.FlushInstructionCache(Handle,new IntPtr(address),(UIntPtr)(uint)data.Length);return ok;}
   finally{if(change){uint unused; if(!Native.VirtualProtectEx(Handle,new IntPtr(address),(UIntPtr)(uint)data.Length,old,out unused))throw new Win32Exception(Marshal.GetLastWin32Error(),"恢复内存页权限失败");}}
  }
  public long Allocate(int bytes,long near){
   if(!Alive||bytes<1||bytes>16*1024*1024)throw new InvalidOperationException("无效的分配请求");
   if(near==0)near=BaseAddress;
   long origin=near&~0xffffL;
   for(long delta=0x10000;delta<0x70000000;delta+=0x10000){
    long at=origin+delta;Native.MBI mbi;
    if(Native.VirtualQueryEx(Handle,new IntPtr(at),out mbi,(UIntPtr)(uint)Marshal.SizeOf(typeof(Native.MBI)))==UIntPtr.Zero)break;
    if(mbi.State==0x10000&&mbi.RegionSize.ToUInt64()>=(ulong)bytes){IntPtr found=Native.VirtualAllocEx(Handle,new IntPtr(at),(UIntPtr)(uint)bytes,0x3000,0x40);if(found!=IntPtr.Zero)return found.ToInt64();}
    if(mbi.RegionSize.ToUInt64()>0x10000){long next=(mbi.BaseAddress.ToInt64()+(long)mbi.RegionSize.ToUInt64()+0xffff)&~0xffffL;delta=Math.Max(delta,next-origin-0x10000);}
   }
   IntPtr fallback=Native.VirtualAllocEx(Handle,IntPtr.Zero,(UIntPtr)(uint)bytes,0x3000,0x40);if(fallback==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error(),"无法分配功能内存");return fallback.ToInt64();
  }
  public bool Free(long address){return Alive&&Native.VirtualFreeEx(Handle,new IntPtr(address),UIntPtr.Zero,0x8000);}
  public long[] Scan(string pattern,long start,long end,bool executable){
   if(!Alive)throw new InvalidOperationException("游戏未运行");
   pattern=BytePattern.Normalize(pattern);
   string key=pattern+":"+start+":"+end+":"+executable;
   long[] cached;if(scanCache.TryGetValue(key,out cached)){bool valid=true;foreach(long a in cached){byte[] b=Read(a,pattern.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).Length);if(b==null||BytePattern.Find(b,pattern).Length!=1){valid=false;break;}}if(valid)return cached;scanCache.Remove(key);}
   long[] indexed;
   if(supportedImageVerified&&moduleIndex!=null&&moduleIndex.TryFind(pattern,BaseAddress,ModuleSize,start,end,executable,Read,ImageCodePage,out indexed)){
    IndexedScanCount++;scanCache[key]=indexed;AppPaths.Log("[SCAN] verified module RVA index "+indexed.Length+" hits");return indexed;
   }
   FullScanCount++;
   var found=new List<long>();int overlap=Math.Max(0,pattern.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).Length-1);long p=start;Native.MBI info;UIntPtr sz=(UIntPtr)(uint)Marshal.SizeOf(typeof(Native.MBI));
   while(p<=end){if(Native.VirtualQueryEx(Handle,new IntPtr(p),out info,sz)==UIntPtr.Zero)break;long regionEnd=Math.Min(end+1,info.BaseAddress.ToInt64()+(long)info.RegionSize.ToUInt64());
    if(info.State==0x1000&&(info.Protect&0x101)==0&&(!executable||(info.Protect&0xF0)!=0)){
     for(long chunk=p;chunk<regionEnd;chunk+=4*1024*1024){if(ScanCheckpoint!=null)ScanCheckpoint();int length=(int)Math.Min(4*1024*1024+overlap,regionEnd-chunk);byte[] bytes=Read(chunk,length);if(bytes==null)continue;foreach(int hit in BytePattern.Find(bytes,pattern,ScanCheckpoint)){long address=chunk+hit;if(found.Count==0||found[found.Count-1]!=address)found.Add(address);if(found.Count>10000)throw new InvalidOperationException("特征码过于宽泛，已拒绝继续扫描");}}
    }
    if(regionEnd<=p)break;p=regionEnd;
   }
   long[] result=found.ToArray();if(result.Length>0)scanCache[key]=result;return result;
  }
  bool ImageCodePage(long address){
   Native.MBI page;return Native.VirtualQueryEx(Handle,new IntPtr(address),out page,(UIntPtr)(uint)Marshal.SizeOf(typeof(Native.MBI)))!=UIntPtr.Zero&&page.State==0x1000&&page.Type==0x1000000&&page.AllocationBase.ToInt64()==BaseAddress&&(page.Protect&0x101)==0&&(page.Protect&0xF0)!=0;
  }
  public void Dispose(){if(Handle!=IntPtr.Zero)Native.CloseHandle(Handle);Handle=IntPtr.Zero;Process=null;scanCache.Clear();objectLookup=null;moduleIndex=null;supportedImageVerified=false;IndexedScanCount=0;FullScanCount=0;}
 }
}
