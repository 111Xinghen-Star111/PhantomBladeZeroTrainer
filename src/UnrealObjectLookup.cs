using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Globalization;
namespace PBZ {
 // Read-only lookup over the supported UE object/name layouts. No UObject
 // addresses survive GameMemory.Dispose or a different object-array root.
 internal sealed class UnrealObjectLookup {
  readonly GameMemory memory;
  internal int LastParsedObjects {get;private set;}
  internal int LastHeaderReadCalls {get;private set;}
  internal int LastDecodedNames {get;private set;}
  sealed class Entry {public long Address,Slot,Chunk,Class;public byte[] Header;public string Name;public int Serial;public ulong ClassName;public int Index;}
  sealed class NameNeedle {public byte[] Bytes;public uint Number;public string Name;}
  sealed class SlotBlock {public long Address;public byte[] Bytes;}
  sealed class Cached {public long Chunks;public int Count;public List<Entry> Entries;public Dictionary<int,SlotBlock> Slots;public HashSet<int> Unresolved;}
  readonly Dictionary<string,Cached> cache=new Dictionary<string,Cached>();
  public UnrealObjectLookup(GameMemory memory){this.memory=memory;}
  static bool Ptr(long v){return v>=0x10000&&v<0x7FFFFFFFFFFF;}
  long Q(long at){byte[] b=memory.ReadAttached(at,8);return b==null?0:BitConverter.ToInt64(b,0);}
  int I(long at){byte[] b=memory.ReadAttached(at,4);if(b==null)throw new Exception("对象表状态不可读，请等待场景加载完成");return BitConverter.ToInt32(b,0);}
  void Checkpoint(){if(!memory.Alive)throw new Exception("游戏已退出，对象查找已停止");if(memory.ScanCheckpoint!=null)memory.ScanCheckpoint();}
  bool Valid(Entry e,long chunks){
   if(Q(chunks+(e.Index>>16)*8)!=e.Chunk)return false;
   byte[] slot=memory.ReadAttached(e.Slot,24),h=memory.ReadAttached(e.Address,40);
   if(slot==null||h==null||(BitConverter.ToUInt32(slot,4)&0x10200000)!=0||BitConverter.ToInt64(slot,8)!=e.Address||BitConverter.ToInt32(slot,16)!=e.Serial)return false;
   if(BitConverter.ToInt32(h,12)!=e.Index||BitConverter.ToInt64(h,16)!=e.Class||BitConverter.ToUInt64(h,24)!=BitConverter.ToUInt64(e.Header,24)||BitConverter.ToUInt64(h,32)!=BitConverter.ToUInt64(e.Header,32))return false;
   byte[] cl=memory.ReadAttached(e.Class+24,8);return cl!=null&&BitConverter.ToUInt64(cl,0)==e.ClassName;
  }
  public long[] Find(long chunksSlot,long countSlot,long pool,string specification){
   LastParsedObjects=0;LastHeaderReadCalls=0;LastDecodedNames=0;
   if(!memory.Alive)throw new Exception("游戏未运行");
   var wanted=new Dictionary<string,string>(StringComparer.Ordinal);
   foreach(string line in specification.Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries)){
    string[] parts=line.Split('\t');if(parts.Length!=2||parts[0].Length<1||parts[0].Length>1023||parts[1].Length<1||parts[1].Length>1023||wanted.ContainsKey(parts[0]))throw new Exception("对象查找参数无效");wanted.Add(parts[0],parts[1]);
   }
   if(wanted.Count<1||wanted.Count>64)throw new Exception("对象查找数量无效");
   long chunks=Q(chunksSlot);int count=I(countSlot);
   if(!Ptr(chunks)||!Ptr(pool)||count<1||count>=2000000)throw new Exception("对象表布局不可用，请等待场景加载完成");
   string key=chunksSlot+":"+countSlot+":"+pool+":"+String.Join("\n",wanted.OrderBy(v=>v.Key,StringComparer.Ordinal).Select(v=>v.Key+"\t"+v.Value));
   var clock=Stopwatch.StartNew();Cached old;
   // A growing object count is normal. Keep the previous slot snapshot and
   // parse only changed/new slots; still validate every returned object's identity.
   if(!cache.TryGetValue(key,out old)||old.Chunks!=chunks||old.Count>count||!old.Entries.All(e=>Valid(e,chunks)))old=null;
   cache.Remove(key);
   // FName entries share 128 KiB blocks: read each needed block once rather
   // than making several cross-language reads for every individual object.
   byte[] allocator=memory.ReadAttached(pool,16);if(allocator==null)throw new Exception("名称池不可读");
   int current=BitConverter.ToInt32(allocator,8),cursor=BitConverter.ToInt32(allocator,12);
   if(current<0||current>=8192||cursor<0||cursor>0x20000)throw new Exception("名称池布局不符");
   byte[] blockPointers=memory.ReadAttached(pool+0x10,(current+1)*8);if(blockPointers==null)throw new Exception("名称块列表不可读");
   var blocks=new Dictionary<int,byte[]>();var names=new Dictionary<uint,string>();
   Func<int,byte[]> nameBlock=delegate(int block){
    if(block<0||block>current)return null;byte[] bytes;
    if(!blocks.TryGetValue(block,out bytes)){long pointer=BitConverter.ToInt64(blockPointers,block*8);bytes=Ptr(pointer)?memory.ReadAttached(pointer,block==current?cursor:0x20000):null;blocks[block]=bytes;}
    return bytes;
   };
   // Resolve just the requested FNames from the compact pool. Do not allocate
   // and decode a string for every unrelated live UObject.
   var needles=new Dictionary<ulong,List<NameNeedle>>();var wantedNumbers=new HashSet<uint>();
   Action<string,uint,string> addNeedle=delegate(string name,uint number,string wantedName){
    foreach(bool wide in new[]{false,true}){
     byte[] encoded=(wide?Encoding.Unicode:Encoding.UTF8).GetBytes(name);int characters=wide?encoded.Length/2:encoded.Length;
     if(characters<1||characters>1023)continue;ulong needleKey=((ulong)number<<32)|(uint)((characters<<1)|(wide?1:0));wantedNumbers.Add(number);List<NameNeedle> list;
     if(!needles.TryGetValue(needleKey,out list)){list=new List<NameNeedle>();needles.Add(needleKey,list);}list.Add(new NameNeedle{Bytes=encoded,Number=number,Name=wantedName});
    }
   };
   foreach(string name in wanted.Keys){
    addNeedle(name,0,name);int underscore=name.LastIndexOf('_');uint number;
    if(underscore>0&&UInt32.TryParse(name.Substring(underscore+1),NumberStyles.None,CultureInfo.InvariantCulture,out number)&&number<UInt32.MaxValue&&number.ToString(CultureInfo.InvariantCulture)==name.Substring(underscore+1))addNeedle(name.Substring(0,underscore),number+1,name);
   }
   Func<ulong,string> nameOf=delegate(ulong raw){
    uint id=(uint)raw,number=(uint)(raw>>32);string text;
    if(!names.TryGetValue(id,out text)){
     int block=(int)(id>>16),offset=(int)(id&0xFFFF)*2;
     if(block>current)return null;
     byte[] bytes=nameBlock(block);
     if(bytes==null||offset+2>bytes.Length)return null;
     int header=BitConverter.ToUInt16(bytes,offset),length=header>>6;bool wide=(header&1)!=0;int size=length*(wide?2:1);
     if(length<1||length>1023||offset+2+size>bytes.Length)return null;
     LastDecodedNames++;text=(wide?Encoding.Unicode:Encoding.UTF8).GetString(bytes,offset+2,size);names[id]=text;
    }
    return number==0?text:text+"_"+(number-1);
   };
   // Read nearby UObject headers from a bounded page cache during this one
   // lookup only. Returned targets are still revalidated through fresh reads.
   var headerPages=new Dictionary<long,byte[]>();var headerOrder=new Queue<long>();
   Func<long,ArraySegment<byte>> readHeader=delegate(long address){
    const int pageSize=8192;long page=address&~8191L;int offset=(int)(address-page);
    if(offset<=pageSize-40){
     byte[] data;
     if(!headerPages.TryGetValue(page,out data)){
      LastHeaderReadCalls++;data=memory.ReadAttached(page,pageSize);
      if(headerPages.Count>=256)headerPages.Remove(headerOrder.Dequeue());
      headerPages.Add(page,data);headerOrder.Enqueue(page);
     }
     if(data!=null)return new ArraySegment<byte>(data,offset,40);
    }
    LastHeaderReadCalls++;byte[] direct=memory.ReadAttached(address,40);return direct==null?default(ArraySegment<byte>):new ArraySegment<byte>(direct);
   };
   var found=old==null?new List<Entry>():new List<Entry>(old.Entries);
   var snapshots=new Dictionary<int,SlotBlock>();var unresolved=new HashSet<int>();
   for(int first=0;first<count;first+=65536){
    Checkpoint();long chunk=Q(chunks+(first>>16)*8);int n=Math.Min(65536,count-first);
    if(!Ptr(chunk))continue;byte[] slots=memory.ReadAttached(chunk,n*24);if(slots==null)throw new Exception("对象块不可读，请等待场景加载完成");
    SlotBlock previous=null;if(old!=null)old.Slots.TryGetValue(first>>16,out previous);
    snapshots[first>>16]=new SlotBlock{Address=chunk,Bytes=slots};
    for(int i=0;i<n;i++){
     if((i&255)==0)Checkpoint();int at=i*24,index=first+i;
     if(previous!=null&&!old.Unresolved.Contains(index)&&previous.Address==chunk&&at+24<=previous.Bytes.Length&&
      BitConverter.ToUInt32(slots,at+4)==BitConverter.ToUInt32(previous.Bytes,at+4)&&
      BitConverter.ToInt64(slots,at+8)==BitConverter.ToInt64(previous.Bytes,at+8)&&
      BitConverter.ToInt32(slots,at+16)==BitConverter.ToInt32(previous.Bytes,at+16))continue;
     if(old!=null)for(int existing=found.Count-1;existing>=0;existing--)if(found[existing].Index==index)found.RemoveAt(existing);
     if((BitConverter.ToUInt32(slots,at+4)&0x10200000)!=0)continue;
     long a=BitConverter.ToInt64(slots,at+8);if(!Ptr(a))continue;
     LastParsedObjects++;var view=readHeader(a);byte[] page=view.Array;int headerAt=view.Offset;
     if(page==null||BitConverter.ToInt32(page,headerAt+12)!=index||!Ptr(BitConverter.ToInt64(page,headerAt+16))){unresolved.Add(index);continue;}
     ulong rawName=BitConverter.ToUInt64(page,headerAt+24);uint rawNumber=(uint)(rawName>>32);if(!wantedNumbers.Contains(rawNumber))continue;
     uint nameId=(uint)rawName;int nameOffset=(int)(nameId&0xFFFF)*2;byte[] entry=nameBlock((int)(nameId>>16));
     if(entry==null||nameOffset+2>entry.Length){unresolved.Add(index);continue;}
     int nameHeader=entry[nameOffset]|(entry[nameOffset+1]<<8),characters=nameHeader>>6;bool wide=(nameHeader&1)!=0;int nameBytes=characters*(wide?2:1);
     if(characters<1||characters>1023||nameOffset+2+nameBytes>entry.Length){unresolved.Add(index);continue;}
     ulong needleKey=((ulong)rawNumber<<32)|(uint)((characters<<1)|(wide?1:0));List<NameNeedle> candidates;if(!needles.TryGetValue(needleKey,out candidates))continue;
     string name=null;foreach(var candidate in candidates){bool same=true;for(int j=0;j<candidate.Bytes.Length;j++)if(entry[nameOffset+2+j]!=candidate.Bytes[j]){same=false;break;}if(same){name=candidate.Name;break;}}
     if(name==null)continue;string kind=wanted[name];
     var h=new byte[40];Array.Copy(page,headerAt,h,0,40);
     long cl=BitConverter.ToInt64(h,16);byte[] className=Ptr(cl)?memory.ReadAttached(cl+24,8):null;
     if(className==null){unresolved.Add(index);continue;}string classText=nameOf(BitConverter.ToUInt64(className,0));if(classText==null){unresolved.Add(index);continue;}if(classText!=kind)continue;
     found.Add(new Entry{Address=a,Slot=chunk+at,Chunk=chunk,Header=h,Name=name,Class=cl,ClassName=BitConverter.ToUInt64(className,0),Index=index,Serial=BitConverter.ToInt32(slots,at+16)});
    }
   }
   // Missing objects may load later; never cache a negative result.
   if(Q(chunksSlot)!=chunks||I(countSlot)<count||!found.All(e=>Valid(e,chunks)))throw new Exception("查找期间游戏对象发生变化，请重试");
   if(found.Select(e=>e.Name).Distinct(StringComparer.Ordinal).Count()==wanted.Count){
    // Keep snapshot storage bounded (at most eight lookup specifications).
    if(cache.Count>=8)cache.Remove(cache.Keys.First());
    cache[key]=new Cached{Chunks=chunks,Count=count,Entries=found,Slots=snapshots,Unresolved=unresolved};
   }
   AppPaths.Log("[LOOKUP] "+(old==null?"scanned":"incremental")+" "+count+" slots; parsed "+LastParsedObjects+" object headers / "+LastHeaderReadCalls+" header reads for "+wanted.Count+" names "+clock.ElapsedMilliseconds+" ms");return found.Select(e=>e.Address).ToArray();
  }
 }
}
