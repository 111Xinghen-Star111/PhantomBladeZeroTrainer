using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
namespace PBZ {
 public sealed class ScriptRuntime:IDisposable {
  public readonly GameMemory Memory;public readonly List<Feature> Features;public UIBridge UI;public IntPtr State;public long Owner;public event Action Changed;
  UnrealWidgetLookup espObjects;readonly Assembler assembler;readonly L.Callback hostCallback;readonly Dictionary<int,TimerInfo> timers=new Dictionary<int,TimerInfo>();readonly Dictionary<int,KeyInfo> keys=new Dictionary<int,KeyInfo>();readonly Dictionary<long,int> localBuffers=new Dictionary<long,int>();int serial;bool disposed;
  readonly Dispatcher dispatcher=Dispatcher.CurrentDispatcher;readonly Stopwatch uiClock=Stopwatch.StartNew();bool operationBusy,pumping;
  public bool IsBusy{get{return operationBusy;}}
  void Checkpoint(){
   if(!operationBusy||pumping||uiClock.ElapsedMilliseconds<20||dispatcher.HasShutdownStarted)return;
   pumping=true;try{dispatcher.Invoke(DispatcherPriority.Background,new Action(delegate{}));}finally{uiClock.Restart();pumping=false;}
  }
  sealed class WriteBackup{public long Address;public byte[] Bytes,After;}
  sealed class FeatureTransaction {
   public bool Enabling,BeforeActive;public readonly List<WriteBackup> Writes=new List<WriteBackup>();public readonly HashSet<long> Captured=new HashSet<long>();public HashSet<long> PreviousAllocations;
   public readonly Dictionary<int,Tuple<bool,TimeSpan>> TimerStates=new Dictionary<int,Tuple<bool,TimeSpan>>();
   public readonly List<Action> CommitActions=new List<Action>(),CancelActions=new List<Action>();
  }
  readonly Dictionary<long,int> ownedAllocations=new Dictionary<long,int>();readonly Dictionary<long,FeatureTransaction> recoveryJournals=new Dictionary<long,FeatureTransaction>();FeatureTransaction transaction;
  public bool DeferCleanup{get{return transaction!=null&&!transaction.Enabling;}}
  public int PendingRecoveryCount{get{return recoveryJournals.Count;}}
  public void Defer(Action action,Action cancel){if(!DeferCleanup){action();return;}transaction.CommitActions.Add(action);if(cancel!=null)transaction.CancelActions.Add(cancel);}
  sealed class TimerInfo{public DispatcherTimer Timer;public int Callback;public long Owner;}
  sealed class KeyInfo{public int Callback;public int[] Keys;public bool Down;public long Owner;}
  public ScriptRuntime(GameMemory memory,List<Feature> features){
   Memory=memory;Features=features;assembler=new Assembler(AppPaths.Root);State=L.luaL_newstate();if(State==IntPtr.Zero)throw new Exception("Lua 初始化失败");L.luaL_openlibs(State);hostCallback=Host;L.lua_pushcclosure(State,hostCallback,0);L.lua_setglobal(State,"host");
   Execute(File.ReadAllText(Path.Combine(AppPaths.Root,"resources","Runtime.lua"),Encoding.UTF8),"runtime");Execute(File.ReadAllText(Path.Combine(AppPaths.Root,"resources","Assembler.lua"),Encoding.UTF8),"assembler");Execute(File.ReadAllText(Path.Combine(AppPaths.Root,"resources","UI.lua"),Encoding.UTF8),"ui");
   Execute(File.ReadAllText(Path.Combine(AppPaths.Root,"resources","ItemNames.zh-CN.lua"),Encoding.UTF8),"item-names-zh-CN");
   Execute(File.ReadAllText(Path.Combine(AppPaths.Root,"resources","ItemBrowser.lua"),Encoding.UTF8),"item-browser");
   string reflection=AdaptUtilityScript(File.ReadAllText(ScriptPath(1337142256),Encoding.UTF8)).Replace("fields[fname(f+0x20)]={offset=off,size=size", "fields[fname(f+0x20)]={address=f,offset=off,size=size");int reflectionStart=reflection.IndexOf("local signatures=",StringComparison.Ordinal),reflectionEnd=reflection.IndexOf("local wr=uniqueScan",StringComparison.Ordinal);
   if(reflectionStart<0||reflectionEnd<=reflectionStart)throw new Exception("玩家速度反射助手结构不匹配");
   Execute("do\n"+reflection.Substring(reflectionStart,reflectionEnd-reflectionStart)+File.ReadAllText(Path.Combine(AppPaths.Root,"resources","PlayerSpeed.lua"),Encoding.UTF8)+File.ReadAllText(Path.Combine(AppPaths.Root,"resources","CombatParameters.lua"),Encoding.UTF8)+File.ReadAllText(Path.Combine(AppPaths.Root,"resources","AutoDodge.lua"),Encoding.UTF8)+"\nend","player-speed-and-combat");
   Execute(File.ReadAllText(Path.Combine(AppPaths.Root,"resources","DamageNumbers.lua"),Encoding.UTF8),"damage-numbers");
   foreach(string resource in new[]{"AccessorySelection.lua","AccessoryReadOnly.lua","AccessoryNative.lua"})Execute(File.ReadAllText(Path.Combine(AppPaths.Root,"resources",resource),Encoding.UTF8),resource);
   int utilityEnd=reflection.IndexOf("local old=rawget(_G,'PBZ_SaveMenuAnywhere')",StringComparison.Ordinal);
   if(utilityEnd<=reflectionEnd)throw new Exception("游戏线程调度助手结构不匹配");
   Execute("function NativeDamageNumberDependencies()\n"+reflection.Substring(reflectionStart,utilityEnd-reflectionStart)+"\nreturn {namePool=state.namePool,objectSlots=function()return state.objectChunksSlot,state.objectCountSlot end,context=context,objectInventory=objectInventory,staticTarget=staticTarget,acquireDispatch=acquireDispatch,q=q,ptr=ptr,uniqueScan=uniqueScan,exactString=exactString,identity=identity,valid=valid,weakReference=function(id) if not valid(id)then return end;local count=assert(readInteger(state.objectCountSlot),'对象数量不可读');if id.index<0 or id.index>=count then return end;local chunks=assert(q(state.objectChunksSlot),'对象表不可读');local chunk=assert(q(chunks+(id.index>>16)*8),'对象块不可读');local item=chunk+(id.index&0xFFFF)*24;local flags=assert(readInteger(item+4),'对象状态不可读');local object=assert(q(item+8),'对象引用不可读');if flags&0x10200000~=0 or object~=id.address then return end;local serial=assert(readInteger(item+16),'对象序列号不可读');if serial==0 then return end;return (serial<<32)|id.index end,field=field,properties=properties,fname=fname,offset=offset,classOf=classOf,array=array,functions=functions,nativeFunction=nativeFunction,prepareObjects=function() local ref=uniqueScan(signatures.objects);state.objectChunksSlot=ref+0x2B+readInteger(ref+0x27,true);state.objectCountSlot=ref+0x15+readInteger(ref+0x11,true)end,worldSlot=state.worldSlot}\nend\nfunction EnableNativeDamageNumbers()return StartInitializedNativeDamageNumbers(NativeDamageNumberDependencies())end\nfunction DamageNumbersPreflight()return PreflightNativeDamageNumbers(NativeDamageNumberDependencies())end","native-damage-number-helpers");
   foreach(string resource in new[]{"EspSupport.lua","EspNativeProjection.lua","HyperArmor.lua","FlashStep.lua"})Execute(File.ReadAllText(Path.Combine(AppPaths.Root,"resources",resource),Encoding.UTF8),resource);
   foreach(var f in features)Define(f.Id,f.English,File.ReadAllText(ScriptPath(f.Id),Encoding.UTF8));Define(1337142241,"复制诊断报告",File.ReadAllText(ScriptPath(1337142241),Encoding.UTF8));
   Memory.ScanCheckpoint=Checkpoint;
  }
  string ScriptPath(long id){return Path.Combine(AppPaths.Root,"resources","scripts",id+".aa");}
  public void Execute(string source,string name){int top=L.lua_gettop(State);try{byte[] data=Encoding.UTF8.GetBytes(source);if(L.luaL_loadbufferx(State,data,(UIntPtr)(uint)data.Length,name,"t")!=0||L.lua_pcallk(State,0,0,0,0,IntPtr.Zero)!=0)throw new Exception(L.Text(State,-1));}finally{L.lua_settop(State,top);}}
  public object Call(string name,params object[] values){int top=L.lua_gettop(State);try{L.lua_getglobal(State,name);foreach(var v in values)L.Push(State,v);if(L.lua_pcallk(State,values.Length,1,0,0,IntPtr.Zero)!=0)throw new Exception(L.Text(State,-1));int type=L.lua_type(State,-1);if(type==1)return L.lua_toboolean(State,-1)!=0;if(type==3)return L.lua_tointegerx(State,-1,IntPtr.Zero);if(type==4)return L.Text(State,-1);return null;}finally{L.lua_settop(State,top);}}
  string AdaptUtilityScript(string script){
   script=script.Replace("\r\n","\n");
   const string inventoryStart="local function objectInventory(wanted)";const string inventoryEnd="local function setBit";
   int inventoryAt=script.IndexOf(inventoryStart,StringComparison.Ordinal),inventoryTo=script.IndexOf(inventoryEnd,inventoryAt,StringComparison.Ordinal);
   if(inventoryAt<0||inventoryTo<=inventoryAt)throw new Exception("对象查找接口结构不匹配");
   script=script.Substring(0,inventoryAt)+File.ReadAllText(Path.Combine(AppPaths.Root,"resources","ObjectInventory.lua"),Encoding.UTF8)+"\n"+script.Substring(inventoryTo);
   const string check="  cmp dword ptr [rbx+7C],1";
   if(!script.Contains(check))throw new Exception("游戏线程动画保护接口结构不匹配");
   const string eventCall="  mov rcx,[rbx+20]\n  mov rdx,[rbx+40]\n  lea r8,[rbx+80]\n  mov rax,[rcx]\n  call qword ptr [rax+260]";
   if(!script.Contains(eventCall))throw new Exception("伤害数字初始化调度接口结构不匹配");
   string nativeDispatch=File.ReadAllText(Path.Combine(AppPaths.Root,"resources","AccessoryNativeDispatch.aa"),Encoding.UTF8).Replace("__ORIGINAL__",File.ReadAllText(Path.Combine(AppPaths.Root,"resources","DamageInitializeDispatch.aa"),Encoding.UTF8));
   nativeDispatch=File.ReadAllText(Path.Combine(AppPaths.Root,"resources","EspProjectionDispatch.aa"),Encoding.UTF8).Replace("__ORIGINAL__",nativeDispatch);
   nativeDispatch=File.ReadAllText(Path.Combine(AppPaths.Root,"resources","DamageSwitchDispatch.aa"),Encoding.UTF8).Replace("__ORIGINAL__",nativeDispatch);
   return script.Replace(eventCall,nativeDispatch).Replace("for n,v in pairs(values) do","values.PBZ_DN_SwitchRoot=getAddress('PBZ.exe')+0xe0cdea0\nvalues.PBZ_DN_SwitchVtable=getAddress('PBZ.exe')+0xa6c61a8\nvalues.PBZ_DN_SwitchSetter=getAddress('PBZ.exe')+0x12c0bf0\nvalues.PBZ_DN_InitializeNative=getAddress('PBZ.exe')+0x7e461c0\nvalues.PBZ_AC_Apply=getAddress('PBZ.exe')+0x697fe40\nvalues.PBZ_AC_RemoveNative=getAddress('PBZ.exe')+0x69a84b0\nvalues.PBZ_AC_FindEffects=getAddress('PBZ.exe')+0x1319690\nvalues.PBZ_AC_FindOwned=getAddress('PBZ.exe')+0x12ae020\n for n,v in pairs(values) do").Replace("d={pid=state.pid,users=","d={nativeDamageSwitchVersion=1,nativeEspProjectionVersion=1,nativeAccessoryVersion=1,nativeDamageInitializationVersion=1,pid=state.pid,users=");
  }
  void Define(long id,string description,string script){
   if(id==1337142254||id==1337142256){
    script=AdaptUtilityScript(script);
    const string stop="s.stop=function()",release=" local restore=dispatcher.release(";
    int start=script.IndexOf(stop,StringComparison.Ordinal),end=script.IndexOf(release,start,StringComparison.Ordinal);
    if(start<0||end<0)throw new Exception("共享功能恢复准备接口结构不匹配");
    script=script.Insert(end,"end\ns.stop=function()\n s.prepareStop()\n");
    script=script.Remove(start,stop.Length).Insert(start,"s.prepareStop=function()");
   }
   if(id==1337142245){
    const string marker="local signatures = {";int position=script.IndexOf(marker,StringComparison.Ordinal);
    if(position<0)throw new Exception("物品目录结构不匹配，无法加载中文名称。");
    script=script.Insert(position,"LocalizeItemCatalog(catalog)\n");
    script=script.Replace("'Item ID: '","'物品 ID：'").Replace("'Legacy collection definition. The current inventory registry may reject this ID.'","'旧版收集物定义：当前游戏的背包注册表可能拒绝此 ID。'");
    script=script.Replace("\r\n","\n");
    const string resultMarker="local result=readInteger(state.mailbox)",attachMarker="_G.PBZ_ItemBrowser=state\nstate.timer.Enabled=true";
    if(!script.Contains(resultMarker)||!script.Contains(attachMarker))throw new Exception("物品生成状态接口结构不匹配");
    script=script.Replace(resultMarker,resultMarker+";state.lastResult=result").Replace(attachMarker,"_G.PBZ_ItemBrowser=state\nAttachStandaloneItemBrowser(state)\nstate.timer.Enabled=true");
   }
   Call("DefineFeature",id,description,script);
  }
  public void Toggle(long id,bool enabled){
   if(operationBusy)throw new Exception("另一个功能正在处理，请稍后重试。");
   operationBusy=true;uiClock.Restart();var elapsed=Stopwatch.StartNew();
   try{if(UI!=null)UI.SetBusy(true);if(enabled&&(id==1337142267||id==1337142246||id==1337142254||id==1337142256||id==1337142263||id==1337142264))Call("PrepareSharedUtilityEnable");if(id==1337142267&&!enabled)Call("PrepareHyperArmorDisable");if(id==1337142246&&!enabled)Call("PrepareEspProjectionDisable");if(id==1337142263&&!enabled)Call("PrepareNativeDamageNumberDisable");if(id==1337142264&&!enabled)Call("PrepareNativeAccessoryDisable");if((id==1337142254||id==1337142256)&&!enabled)Call("PrepareSharedUtilityDisable",id);ToggleCore(id,enabled);}
   finally{operationBusy=false;if(UI!=null)UI.SetBusy(false);AppPaths.Log("[TIMING] "+id+" "+(enabled?"enable":"disable")+" "+elapsed.ElapsedMilliseconds+" ms");if(Changed!=null)Changed();}
  }
  void ToggleCore(long id,bool enabled){
   if(!Memory.Alive)throw new Exception("游戏已退出，无法操作功能");
   FeatureTransaction pending;if(recoveryJournals.TryGetValue(id,out pending)){if(enabled)throw new Exception("该功能有待恢复事务，请先关闭并恢复。");RetryRecovery(id,pending);if(!pending.BeforeActive){if(Changed!=null)Changed();return;}}
   long previous=Owner;Owner=id;
   if(transaction!=null)throw new Exception("另一个功能事务尚未结束，请稍后重试");
   var currentFeature=Features.FirstOrDefault(x=>x.Id==id);var tx=new FeatureTransaction{Enabling=enabled,BeforeActive=currentFeature!=null&&currentFeature.Active,PreviousAllocations=new HashSet<long>(ownedAllocations.Keys)};foreach(var pair in timers)tx.TimerStates[pair.Key]=Tuple.Create(pair.Value.Timer.IsEnabled,pair.Value.Timer.Interval);transaction=tx;
   try{Call("BeginFeatureTransaction",id);Call("ToggleFeature",id,enabled);Call("CommitFeatureTransaction",id);transaction=null;
    foreach(var action in tx.CommitActions){try{action();}catch(Exception cleanupError){AppPaths.Log("[CLEANUP WARNING] "+cleanupError.Message);}}
    recoveryJournals.Remove(id);Feature f=Features.FirstOrDefault(x=>x.Id==id);if(f!=null){f.Active=enabled;f.RecoveryRequired=false;}AppPaths.Log("[INFO] "+id+" "+(enabled?"ON":"OFF"));if(Changed!=null)Changed();}
   catch(Exception e){
    bool recovered=true;transaction=null;
    for(int i=tx.Writes.Count-1;i>=0;i--){try{if(!Memory.Write(tx.Writes[i].Address,tx.Writes[i].Bytes,true))recovered=false;}catch{recovered=false;}}
    if(recovered)RestoreTransactionState(id,tx);
    else{recoveryJournals[id]=tx;Feature f=Features.FirstOrDefault(x=>x.Id==id);if(f!=null){f.Active=true;f.RecoveryRequired=true;}Call("MarkRecovery",id);foreach(var t in timers.Values.Where(t=>t.Owner==id))t.Timer.Stop();AppPaths.Log("[RECOVERY REQUIRED] "+id+" before-byte journal retained: "+tx.Writes.Count);throw new Exception("功能事务失败，且有内存写入未能恢复。原字节记录已保留。请保持程序打开，尝试关闭该功能；若仍失败，请正常退出游戏后再关闭修改器。\n"+e.Message,e);}
    AppPaths.Log("[ERROR] "+id+" "+e.Message);throw;
   }
   finally{Owner=previous;transaction=null;}
  }
  void RestoreTransactionState(long id,FeatureTransaction tx){Call("RollbackFeatureTransaction",id);if(tx.Enabling)CleanupOwner(id);foreach(long a in ownedAllocations.Keys.Where(a=>!tx.PreviousAllocations.Contains(a)).ToArray()){if(Memory.Free(a))ownedAllocations.Remove(a);}foreach(var pair in tx.TimerStates){TimerInfo t;if(timers.TryGetValue(pair.Key,out t)){t.Timer.Interval=pair.Value.Item2;if(pair.Value.Item1)t.Timer.Start();else t.Timer.Stop();}}foreach(var cancel in tx.CancelActions)cancel();}
  void RetryRecovery(long id,FeatureTransaction tx){
   foreach(var w in tx.Writes){bool stable=w.Address>=Memory.BaseAddress&&w.Address+w.Bytes.Length<=Memory.BaseAddress+Memory.ModuleSize||ownedAllocations.Any(a=>w.Address>=a.Key&&w.Address+w.Bytes.Length<=a.Key+a.Value);if(!stable)throw new Exception("待恢复记录涉及动态游戏对象，无法确认对象是否仍属于原玩家，已拒绝盲目覆盖。请正常退出游戏，原字节记录会保留到进程结束。");byte[] current=Memory.Read(w.Address,w.Bytes.Length);if(current==null)throw new Exception("待恢复目标不可读，请保持修改器打开并正常退出游戏。");for(int i=0;i<current.Length;i++)if(current[i]!=w.Bytes[i]&&current[i]!=w.After[i])throw new Exception("待恢复目标已被其他代码改变，已拒绝覆盖。请正常退出游戏。");}
   for(int i=tx.Writes.Count-1;i>=0;i--)if(!Memory.Write(tx.Writes[i].Address,tx.Writes[i].Bytes,true))throw new Exception("恢复重试仍未成功；原始数据继续保留，请正常退出游戏。");
   RestoreTransactionState(id,tx);recoveryJournals.Remove(id);Feature feature=Features.FirstOrDefault(f=>f.Id==id);if(feature!=null){feature.Active=tx.BeforeActive;feature.RecoveryRequired=false;}AppPaths.Log("[INFO] Recovery journal restored "+id);
  }
  public void PollFeatureHealth(){foreach(var f in Features){string next=f.Active&&!f.RecoveryRequired?Call("FeatureProblem",f.Id) as string:null;if(next!=f.HealthError){f.HealthError=next;if(!String.IsNullOrEmpty(next))AppPaths.Log("[FEATURE WARNING] "+f.Id+" "+next);}}}
  public List<string> RestoreAll(){var errors=new List<string>();for(int i=Features.Count-1;i>=0;i--){var f=Features[i];if(!f.Active)continue;try{Toggle(f.Id,false);}catch(Exception e){errors.Add(f.Name+"："+e.Message);}}return errors;}
  public void Invoke(int reference,long owner){if(disposed||operationBusy||reference==0)return;int top=L.lua_gettop(State);long previous=Owner;Owner=owner;try{L.lua_rawgeti(State,L.Registry,reference);if(L.lua_pcallk(State,0,0,0,0,IntPtr.Zero)!=0)throw new Exception(L.Text(State,-1));}catch(Exception e){AppPaths.Log("[CALLBACK ERROR] "+e.Message);}finally{L.lua_settop(State,top);Owner=previous;}}
  public int Ref(int index){L.lua_pushvalue(State,index);return L.luaL_ref(State,L.Registry);}
  public void Unref(int reference){if(!disposed&&reference>0)L.luaL_unref(State,L.Registry,reference);}
  long N(int i){return L.lua_tointegerx(State,i,IntPtr.Zero);}string S(int i){return L.Text(State,i);}bool B(int i){return L.lua_toboolean(State,i)!=0;}
  public object Value(int i){switch(L.lua_type(State,i)){case 0:return null;case 1:return B(i);case 3:return L.lua_tonumberx(State,i,IntPtr.Zero);case 4:return S(i);case 6:return Ref(i);default:return null;}}
  int Host(IntPtr s){try{Checkpoint();object result=Dispatch(S(1));L.lua_pushboolean(s,1);L.Push(s,result);return 2;}catch(Exception e){L.lua_pushboolean(s,0);L.Push(s,e.Message);return 2;}}
  object Dispatch(string op){switch(op){
   case "pid":return Memory.Process==null?0:Memory.Process.Id;case "base":return Memory.BaseAddress;case "size":return Memory.ModuleSize;case "path":return Memory.PathName;
   case "read":return Memory.Read(N(2),checked((int)N(3)));case "write":{long address=N(2);byte[] bytes=L.Bytes(State,3);if(transaction!=null&&!ownedAllocations.Any(a=>!transaction.PreviousAllocations.Contains(a.Key)&&address>=a.Key&&address+bytes.Length<=a.Key+a.Value)){byte[] before=Memory.Read(address,bytes.Length);if(before==null)throw new Exception("无法备份事务写入的原始数据");for(int i=0;i<bytes.Length;){if(transaction.Captured.Contains(address+i)){i++;continue;}int start=i;while(i<bytes.Length&&!transaction.Captured.Contains(address+i)){transaction.Captured.Add(address+i);i++;}byte[] initial=new byte[i-start],after=new byte[i-start];Array.Copy(before,start,initial,0,initial.Length);Array.Copy(bytes,start,after,0,after.Length);transaction.Writes.Add(new WriteBackup{Address=address+start,Bytes=initial,After=after});}}return Memory.Write(address,bytes,B(4));}
   case "alloc":{int size=checked((int)N(2));long address=Memory.Allocate(size,N(3));ownedAllocations[address]=size;return address;}case "free":{long address=N(2);if(!ownedAllocations.ContainsKey(address))throw new Exception("拒绝释放不属于本运行时的内存");if(DeferCleanup){Defer(delegate{if(Memory.Free(address))ownedAllocations.Remove(address);else AppPaths.Log("[CLEANUP WARNING] retaining allocation "+address.ToString("X"));},null);return true;}bool ok=Memory.Free(address);if(ok)ownedAllocations.Remove(address);return ok;}
   case "espObjects":if(espObjects==null)espObjects=new UnrealWidgetLookup(Memory);return espObjects.Find(N(2),N(3),N(4),N(5));
   case "ueNamedObjects":return Memory.FindNamedObjects(N(2),N(3),N(4),S(5));
   case "scan":return Memory.Scan(S(2),N(3),N(4),B(5));case "matches":return BytePattern.Find(L.Bytes(State,2),S(3)).Length==1;
   case "assemble":return assembler.Compile(S(2));case "ticks":return (long)(uint)Environment.TickCount;
   case "sleep":Thread.Sleep((int)Math.Min(N(2),1000));return true;
   case "log":AppPaths.Log(S(2));return true;case "message":MessageBox.Show(S(2),"影之刃零修改器",MessageBoxButton.OK,MessageBoxImage.Information);return true;
   case "clipboard":Clipboard.SetText(S(2));return true;case "toggle":Toggle(N(2),B(3));return true;
   case "foregroundWindow":return Native.GetForegroundWindow().ToInt64();case "window":return Native.GetWindow(new IntPtr(N(2)),(uint)N(3)).ToInt64();
   case "foregroundPid":{uint p;Native.GetWindowThreadProcessId(Native.GetForegroundWindow(),out p);return p;}
   case "windowPid":{uint p;Native.GetWindowThreadProcessId(new IntPtr(N(2)),out p);return p;}
   case "windowClass":{var b=new StringBuilder(256);Native.GetClassName(new IntPtr(N(2)),b,256);return b.ToString();}
   case "key":return (Native.GetAsyncKeyState((int)N(2))&0x8000)!=0;
   case "controller":{Native.XState x;try{if(Native.XInputGetState((uint)N(2),out x)!=0)return null;}catch(DllNotFoundException){return null;}return new Dictionary<string,object>{{"ThumbLeftX",x.LX},{"ThumbLeftY",x.LY},{"ThumbRightX",x.RX},{"ThumbRightY",x.RY},{"GAMEPAD_LEFT_SHOULDER",(x.Buttons&0x100)!=0},{"GAMEPAD_RIGHT_SHOULDER",(x.Buttons&0x200)!=0},{"wButtons",x.Buttons},{"bLeftTrigger",x.LeftTrigger},{"bRightTrigger",x.RightTrigger}};}
   case "timerCreate":{int id=++serial;var t=new TimerInfo{Timer=new DispatcherTimer(DispatcherPriority.Background),Owner=Owner};t.Timer.Interval=TimeSpan.FromMilliseconds(100);t.Timer.Tick+=delegate{if(t.Callback>0)Invoke(t.Callback,t.Owner);};timers[id]=t;return id;}
   case "timerGet":{TimerInfo t;if(!timers.TryGetValue((int)N(2),out t))return null;return S(3)=="Enabled"?(object)t.Timer.IsEnabled:t.Timer.Interval.TotalMilliseconds;}
   case "timerSet":{TimerInfo t;if(!timers.TryGetValue((int)N(2),out t))return null;string k=S(3);if(k=="Interval")t.Timer.Interval=TimeSpan.FromMilliseconds(Math.Max(10,N(4)));else if(k=="OnTimer"){int reference=L.lua_type(State,4)==L.Function?Ref(4):0;Defer(delegate{Unref(t.Callback);t.Callback=reference;},delegate{Unref(reference);});}else if(k=="Enabled"){if(B(4))t.Timer.Start();else t.Timer.Stop();}else throw new Exception("Unknown timer property "+k);return true;}
   case "timerDestroy":{int id=(int)N(2);Defer(delegate{TimerInfo t;if(timers.TryGetValue(id,out t)){t.Timer.Stop();Unref(t.Callback);timers.Remove(id);}},null);return true;}
   case "hotkeyCreate":{var list=new List<int>();int count=(int)L.lua_rawlen(State,3).ToUInt64();for(int i=1;i<=count;i++){L.lua_rawgeti(State,3,i);list.Add((int)N(-1));L.lua_settop(State,-2);}int id=++serial;keys[id]=new KeyInfo{Callback=Ref(2),Keys=list.ToArray(),Owner=Owner};return id;}
   case "hotkeyDestroy":{int id=(int)N(2);Defer(delegate{KeyInfo k;if(keys.TryGetValue(id,out k)){Unref(k.Callback);keys.Remove(id);}},null);return true;}
   case "localAlloc":{int size=(int)N(2);if(size<1||size>65536)throw new Exception("Invalid scratch allocation");IntPtr p=Marshal.AllocHGlobal(size);localBuffers[p.ToInt64()]=size;Marshal.Copy(new byte[size],0,p,size);return p.ToInt64();}
   case "localFree":{long p=N(2);if(localBuffers.Remove(p))Marshal.FreeHGlobal(new IntPtr(p));return true;}
   case "localRead":{long p=N(2);int size=(int)N(3);CheckLocal(p,size);byte[] b=new byte[size];Marshal.Copy(new IntPtr(p),b,0,size);return b;}
   case "localWrite":{long p=N(2);byte[] b=L.Bytes(State,3);CheckLocal(p,b.Length);Marshal.Copy(b,0,new IntPtr(p),b.Length);return true;}
   case "localCall":return LocalCall();
   default:if(UI!=null&&op.StartsWith("ui",StringComparison.Ordinal))return UI.Dispatch(op);if(UI!=null&&op.StartsWith("canvas",StringComparison.Ordinal))return UI.Dispatch(op);throw new Exception("独立运行时尚未支持的操作："+op);
  }}
  void CheckLocal(long p,int n){foreach(var b in localBuffers)if(p>=b.Key&&n>=0&&p+n<=b.Key+b.Value)return;throw new Exception("Scratch address is outside owned memory");}
  object LocalCall(){string name=S(2);IntPtr h=new IntPtr(N(3));switch(name){
   case "gdi32.CreateRoundRectRgn":return 1L;case "gdi32.DeleteObject":return 1L;case "user32.SetWindowRgn":return 1L;
   case "user32.ShowWindow":return Native.ShowWindow(h,(int)N(4))?1:0;
   case "user32.IsWindowVisible":return Native.IsWindowVisible(h)?1:0;case "user32.IsIconic":return Native.IsIconic(h)?1:0;
   case "user32.GetClientRect":CheckLocal(N(4),16);return Native.GetClientRect(h,new IntPtr(N(4)))?1:0;
   case "user32.ClientToScreen":CheckLocal(N(4),8);return Native.ClientToScreen(h,new IntPtr(N(4)))?1:0;
   case "user32.GetWindowLongPtrW":return Native.GetWindowLongPtr(h,(int)N(4)).ToInt64();
   case "user32.SetWindowLongPtrW":return Native.SetWindowLongPtr(h,(int)N(4),new IntPtr(N(5))).ToInt64();
   case "user32.SetWindowPos":return Native.SetWindowPos(h,new IntPtr(N(4)),(int)N(5),(int)N(6),(int)N(7),(int)N(8),(uint)N(9))?1:0;
   default:throw new Exception("拒绝执行未列入白名单的本地函数："+name);
  }}
  public void PollKeys(){foreach(var k in keys.Values.ToArray()){bool down=k.Keys.Length>0&&k.Keys.All(v=>(Native.GetAsyncKeyState(v)&0x8000)!=0);if(down&&!k.Down)Invoke(k.Callback,k.Owner);k.Down=down;}}
  void CleanupOwner(long owner){foreach(var pair in timers.Where(p=>p.Value.Owner==owner).ToArray()){pair.Value.Timer.Stop();Unref(pair.Value.Callback);timers.Remove(pair.Key);}foreach(var pair in keys.Where(p=>p.Value.Owner==owner).ToArray()){Unref(pair.Value.Callback);keys.Remove(pair.Key);}if(UI!=null)UI.Cleanup(owner);}
  public void Dispose(){if(disposed)return;Memory.ScanCheckpoint=null;foreach(var t in timers.Values)t.Timer.Stop();timers.Clear();keys.Clear();if(UI!=null)UI.Dispose();foreach(long p in localBuffers.Keys)Marshal.FreeHGlobal(new IntPtr(p));localBuffers.Clear();L.lua_close(State);State=IntPtr.Zero;disposed=true;}
 }
}
