using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
namespace PBZ {
 // Read-only incremental discovery. Only requested class hierarchies are returned; Lua rechecks identities.
 internal sealed class UnrealWidgetLookup {
  readonly GameMemory memory;
  sealed class Block {public long Address;public byte[] Bytes;}
  sealed class Entry {public int Index,Serial;public long Address,Class,Chunk;}
  Dictionary<int,Block> blocks=new Dictionary<int,Block>();
  Dictionary<int,Entry> matches=new Dictionary<int,Entry>();
  HashSet<int> unresolved=new HashSet<int>();long oldChunks,oldFirst,oldSecond;int oldCount;
  public UnrealWidgetLookup(GameMemory memory){this.memory=memory;}
  static bool Ptr(long p){return p>=0x10000&&p<0x7FFFFFFFFFFF;}
  long Q(long p){var b=memory.ReadAttached(p,8);return b==null?0:BitConverter.ToInt64(b,0);}
  int I(long p){var b=memory.ReadAttached(p,4);if(b==null)throw new Exception("ESP对象表不可读");return BitConverter.ToInt32(b,0);}
  public long[] Find(long chunksSlot,long countSlot,long first,long second){
   if(!memory.Alive||!Ptr(first)||!Ptr(second))throw new Exception("ESP控件查找上下文无效");
   long chunks=Q(chunksSlot);int count=I(countSlot);
   if(!Ptr(chunks)||count<1||count>=2000000)throw new Exception("ESP对象表布局变化");
   if(oldChunks!=chunks||oldFirst!=first||oldSecond!=second||count<oldCount){blocks.Clear();matches.Clear();unresolved.Clear();}
   var classCache=new Dictionary<long,bool>();
   Func<long,bool> isWidget=delegate(long cl){
    bool found;if(classCache.TryGetValue(cl,out found))return found;
    long original=cl;var seen=new HashSet<long>();found=false;
    for(int depth=0;depth<32&&Ptr(cl)&&seen.Add(cl);depth++){if(cl==first||cl==second){found=true;break;}cl=Q(cl+0x40);}
    classCache[original]=found;return found;
   };
   foreach(var e in matches.Values.ToArray()){
    byte[] slot=memory.ReadAttached(e.Chunk+(e.Index&65535)*24,24),h=memory.ReadAttached(e.Address,40);
    if(Q(chunks+(e.Index>>16)*8)!=e.Chunk||slot==null||h==null||(BitConverter.ToUInt32(slot,4)&0x10200000)!=0||BitConverter.ToInt64(slot,8)!=e.Address||BitConverter.ToInt32(slot,16)!=e.Serial||BitConverter.ToInt32(h,12)!=e.Index||BitConverter.ToInt64(h,16)!=e.Class||(BitConverter.ToUInt32(h,8)&0x30)!=0||!isWidget(e.Class)){
     matches.Remove(e.Index);unresolved.Add(e.Index);
    }
   }
   var pages=new Dictionary<long,byte[]>();
   Func<long,byte[]> header=delegate(long a){
    long page=a&~16383L;int offset=(int)(a-page);byte[] bytes;
    if(offset<=16384-40){
     if(!pages.TryGetValue(page,out bytes)){bytes=memory.ReadAttached(page,16384);if(pages.Count>=256)pages.Clear();pages[page]=bytes;}
     if(bytes!=null){var h=new byte[40];Array.Copy(bytes,offset,h,0,40);return h;}
    }
    return memory.ReadAttached(a,40);
   };
   var nextBlocks=new Dictionary<int,Block>();var nextUnresolved=new HashSet<int>();var clock=Stopwatch.StartNew();
   try{
    for(int start=0;start<count;start+=65536){
     if(!memory.Alive||clock.ElapsedMilliseconds>2500)throw new Exception("ESP控件查找超时或游戏已退出；请关闭后重试");
     if(memory.ScanCheckpoint!=null)memory.ScanCheckpoint();
     long chunk=Q(chunks+(start>>16)*8);int n=Math.Min(65536,count-start);
     if(!Ptr(chunk))throw new Exception("ESP对象块不可读");
     byte[] slots=memory.ReadAttached(chunk,n*24);if(slots==null)throw new Exception("ESP对象块不可读");
     Block previous;blocks.TryGetValue(start>>16,out previous);nextBlocks[start>>16]=new Block{Address=chunk,Bytes=slots};
     for(int k=0;k<n;k++){
      if((k&1023)==0){if(!memory.Alive||clock.ElapsedMilliseconds>2500)throw new Exception("ESP控件查找超时或游戏已退出");if(memory.ScanCheckpoint!=null)memory.ScanCheckpoint();}
      int at=k*24,index=start+k;
      if(previous!=null&&!unresolved.Contains(index)&&previous.Address==chunk&&at+24<=previous.Bytes.Length&&BitConverter.ToUInt32(slots,at+4)==BitConverter.ToUInt32(previous.Bytes,at+4)&&BitConverter.ToInt64(slots,at+8)==BitConverter.ToInt64(previous.Bytes,at+8)&&BitConverter.ToInt32(slots,at+16)==BitConverter.ToInt32(previous.Bytes,at+16))continue;
      matches.Remove(index);
      if((BitConverter.ToUInt32(slots,at+4)&0x10200000)!=0)continue;
      long a=BitConverter.ToInt64(slots,at+8);int serial=BitConverter.ToInt32(slots,at+16);if(!Ptr(a)||serial<=0)continue;
      byte[] h=header(a);if(h==null){nextUnresolved.Add(index);continue;}
      long cl=BitConverter.ToInt64(h,16);
      if(BitConverter.ToInt32(h,12)!=index||(BitConverter.ToUInt32(h,8)&0x30)!=0||!Ptr(cl)||!isWidget(cl))continue;
      matches[index]=new Entry{Index=index,Serial=serial,Address=a,Class=cl,Chunk=chunk};
      if(matches.Count>64)throw new Exception("已加载ESP控件过多，拒绝绘制");
     }
    }
    if(Q(chunksSlot)!=chunks||I(countSlot)<count)throw new Exception("ESP查找期间场景变化，请重试");
    blocks=nextBlocks;unresolved=nextUnresolved;oldChunks=chunks;oldCount=count;oldFirst=first;oldSecond=second;
    return matches.Values.OrderBy(e=>e.Index).Select(e=>e.Address).ToArray();
   }catch{blocks.Clear();matches.Clear();unresolved.Clear();throw;}
  }
 }
}
