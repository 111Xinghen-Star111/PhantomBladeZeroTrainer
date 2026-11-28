local nativeDefinitions={
 ['PBZ_AC_Apply']={rva=0x697fe40,bytes='48 85 d2 0f 84 d7 01 00 00 48 89 54 24 10 55 48 83 ec 40 48 8b e9 4c 89'},
 ['PBZ_AC_RemoveNative']={rva=0x69a84b0,bytes='48 85 d2 0f 84 9f 00 00 00 48 89 5c 24 20 57 48 83 ec 20 48 8b da 48 89'},
 ['PBZ_AC_FindEffects']={rva=0x1319690,bytes='48 89 5C 24 08 57 48 83 EC 20 48 8B F9 48 8B DA 8B CA E8 D9 9D 12 00 8B'},
 ['PBZ_AC_FindOwned']={rva=0x12ae020,bytes='48 89 5C 24 08 57 48 83 EC 20 48 8B F9 48 8B DA 8B CA E8 49 54 19 00 8B'},
}
local owner='accessory_multiselect'
local function nativeChecks()
 local definitions={}
 for name,f in pairs(nativeDefinitions)do
  local address=getAddress('PBZ.exe')+f.rva
  assert(H('matches',assert(H('read',address,24)),f.bytes),'饰品原生入口与支持版本不符：'..name)
  definitions[#definitions+1]=('define(%s,%X)\n'):format(name,address)
 end
 return table.concat(definitions)
end
local function makeUtil()
 local u=NativeDamageNumberDependencies();u.prepareObjects();nativeChecks();return u
end
function AccessoryContextKey(pid,world,pawn,asc,sub)
 local parts={tostring(pid)}
 for _,id in ipairs({world,pawn,asc,sub})do
  assert(id and id.address and id.class and id.name and id.index,'饰品上下文身份不完整')
  parts[#parts+1]=('%X:%X:%X:%d'):format(id.address,id.class,id.name,id.index)
 end
 return table.concat(parts,'|')
end
-- Scan the actual game's full DataTable; row IDs are FNames stored in row+8.
function ScanAllAccessoryDefinitions(u)
 local objects=u.objectInventory({DT_Accessory='DataTable'});local address=objects.DT_Accessory
 local object=assert(u.identity(address),'饰品总表身份不可读');local f=u.field(object.class,'RowStruct',true)
 assert(f.size==8 and f.offset==0x28,'饰品总表结构发生变化')
 local rowStruct=assert(u.q(address+f.offset));assert(u.fname(rowStruct+0x18)=='AccessoryData','饰品总表行结构不符')
 local catalogue={};local count=0
 for _,entry in ipairs(ReadAccessorySparseMap(function(a,n)return H('read',a,n)end,address+f.offset+8,24,4096))do
  local row=u.q(entry.address+8);assert(u.ptr(row),'饰品总表行不可读')
  local name=assert(u.q(row+8));local id=u.fname(row+8);assert(name~=0 and id~=''and id~='None','饰品总表ID不可读')
  assert(not catalogue[id],'饰品总表ID重复：'..id);catalogue[id]={id=id,fname=name};count=count+1
 end
 assert(count>0 and u.valid(object)and u.q(address+f.offset)==rowStruct,'饰品总表在扫描中发生变化')
 return catalogue,object
end
function BuildAccessoryRows(catalogue,p,desired)
 local rows={};local ids={};for id in pairs(catalogue)do ids[id]=true end;for id in pairs(p.owned)do ids[id]=true end
 for id in pairs(ids)do rows[#rows+1]={id=id,name=id,source='DT_Accessory',description='',owned=p.owned[id]or false,equipped=p.equipped[id]or false,selected=desired[id]or false}end
 table.sort(rows,function(a,b)return a.id<b.id end);LocalizeItemCatalog({{items=rows}});return rows
end
function StartAccessorySelection()
 assert(not PBZ_AccessorySelection,'饰品多选已经开启')
 local u=makeUtil();local c=assert(u.context(),'请先读档进入游戏场景')
 local ref=u.uniqueScan('C7 44 24 20 C0 0D 00 00 E8 ?? ?? ?? ?? 48 8B 05 ?? ?? ?? ?? 48 83 C4 78 C3')
 local classSlot=ref+0x14+assert(readInteger(ref+0x10,true))
 local catalogue,catalogueID=ScanAllAccessoryDefinitions(u)
 local s={pid=getOpenedProcessID(),names={},info={},catalogue=catalogue}
 for id,entry in pairs(catalogue)do s.names[id]=entry.fname end
 local function bytes(a,n)return H('read',a,n)end
 local function snapshot()
  local c=assert(u.context(),'玩家场景暂不可用，恢复信息保留');local expected=assert(u.q(classSlot),'饰品子系统类不可读');local sub
  for _,row in ipairs(ReadAccessorySparseMap(bytes,c.world+0x9E0,24,2048))do
   local cl,a=string.unpack('<i8i8',row.raw)
   if cl==expected and u.ptr(a)and u.classOf(a)==expected and u.q(a+0x20)==c.world then assert(not sub,'饰品子系统不唯一');sub=assert(u.identity(a))end
  end
  assert(sub and u.fname(sub.class+0x18)=='PBZBackPackSubsystem','饰品子系统不可用')
  local inventory=u.field(sub.class,'Accessories',true);local assembled=u.field(sub.class,'AssemblyAccessory',true)
  assert(inventory.offset==0x570 and inventory.size==80 and assembled.offset==0x560 and assembled.size==16,'饰品反射布局改变')
  local asc=assert(u.identity(u.q(c.pawn+u.offset(u.classOf(c.pawn),'AbilitySystemComponent'))),'玩家能力系统不可用')
  local key=AccessoryContextKey(s.pid,u.identity(c.world),u.identity(c.pawn),asc,sub)
  local p={key=key,available=catalogue,owned={},equipped={},effects={},context=c,sub=sub,asc=asc,info={}}
  for _,row in ipairs(ReadAccessorySparseMap(bytes,sub.address+0x570,24,4096))do
   local name,a=string.unpack('<i8i8',row.raw);local label=u.fname(row.address);local info=assert(u.identity(a),'饰品记录身份不可读')
   assert(u.fname(info.class+0x18)=='PBZAccessoryInfo','饰品记录类型改变');assert(not p.owned[label],'饰品ID重复')
   p.owned[label]=true;p.info[label]=info;s.names[label]=name
  end
  local data,n=u.array(sub.address+0x560,6);assert(n,'饰品装备数组不可读')
  for i=0,n-1 do local name=u.fname(data+i*8);if name~='None'and name~=''then p.equipped[name]=true end end
  for _,row in ipairs(ReadAccessorySparseMap(bytes,sub.address+0x9A8,32,4096))do
   local _,data,n,cap=string.unpack('<i8i8I4I4',row.raw);assert(n<=32 and cap>=n and cap<=1024,'饰品效果数量超出安全范围')
   local handles={};if n>0 then assert(u.ptr(data));local raw=assert(bytes(data,n*8));for i=0,n-1 do handles[#handles+1]=string.unpack('<i8',raw,i*8+1)end end
   p.effects[u.fname(row.address)]=handles
  end
  assert(u.valid(sub)and u.valid(asc)and u.q(sub.address+0x20)==c.world and u.q(u.worldSlot)==c.world and u.q(c.pc+u.offset(u.classOf(c.pc),'Pawn'))==c.pawn,'采集期间玩家身份变化')
  s.latest=p;return p
 end
 snapshot()
 local d,assembly=u.acquireDispatch(owner);s.dispatcher=d;ProtectDamageNumberDispatcher(d,u.worldSlot)
 local model=CreateAccessorySelectionSession({snapshot=snapshot,send=function(command,done)
  local ok,r=pcall(function()
   local p=snapshot();assert(p.key==command.key,'饰品请求上下文变化');local c=p.context;local info=p.info[command.id]
   assert(not command.add or info,'饰品已不在背包');nativeChecks();local name=assert(s.names[command.id],'饰品名称未解析')
   if command.operation=='obtain'then
    assert(catalogue[command.id]and u.valid(catalogueID),'饰品总表身份变化')
    local fn=assert(u.identity(u.functions(p.sub.class,'PushAccessoryToInventory')),'原生饰品获取接口不可用')
    assert(u.nativeFunction(p.sub.class,'PushAccessoryToInventory')==getAddress('PBZ.exe')+0x66216e0,'原生饰品获取接口入口改变')
    local idParam=u.field(fn.address,'AccessoryID',true);local auto=u.field(fn.address,'bAutoEquip',true)
    assert(idParam.offset==0 and idParam.size==8 and auto.offset==8 and auto.size==1 and auto.byte==0 and auto.mask==1,'原生饰品获取参数结构改变')
    local count=0;for _ in pairs(u.properties(fn.address))do count=count+1 end;assert(count==2,'原生饰品获取参数数量改变')
    local request={owner=owner,world=c.world,pcID=u.identity(c.pc),receiver=p.sub,fn=fn,extra=u.identity(c.pawn),currentPawnOnly=true,resultKind='object',resultOffset=0,writes={{0,name},{8,0,'byte'}}}
    request.capture=function()local current=snapshot();assert(current.key==command.key,'饰品获取回执上下文变化');return {obtained=current.owned[command.id]or false}end
    request.callback=function(result)
     if result.success and result.payload.obtained then done('obtained',{})else done('failed',nil,'游戏原生接口未接受饰品：'..command.id..'；未绕过游戏限制')end
    end
    return request
   end
   local fn=assert(u.identity(u.functions(p.sub.class,'GetAccessoryInfos')),'饰品接口不可用')
   assert(u.nativeFunction(p.sub.class,'GetAccessoryInfos')==getAddress('PBZ.exe')+0x661b6d0,'饰品接口入口改变')
   local writes={{0,0},{8,name},{0x10,command.add and 1 or 2},{0x18,command.expected and #command.expected or 0},{0x20,info and info.address or 0},{0x28,info and info.class or 0},{0x30,info and info.name or 0},{0x38,info and info.index or 0}}
   for i,v in ipairs(command.expected or {})do writes[#writes+1]={0x40+(i-1)*8,v}end
   local request={owner=owner,world=c.world,pcID=u.identity(c.pc),receiver=p.sub,fn=fn,extra=u.identity(c.pawn),nativeAccessory=true,resultKind='object',resultOffset=0,writes=writes}
   request.capture=function(mail)
    local code=assert(readQword(mail+0x80));local handles={}
    if code==1 then local n=assert(readInteger(mail+0x98));assert(n>=1 and n<=32,'饰品回执超出范围');for i=0,n-1 do handles[#handles+1]=assert(readQword(mail+0xC0+i*8))end end
    return {code=code,handles=handles}
   end
   request.callback=function(result)
    if not result.success then done('failed',nil,result.error or '游戏线程拒绝饰品请求');return end
    local payload=result.payload;local kind=({[1]='added',[2]='native',[3]='present',[4]='absent',[5]='failed',[6]='failed'})[payload.code]
    done(kind,payload.handles,payload.code==5 and '饰品效果已被外部更改，保留恢复信息'or payload.code==6 and '该饰品未生成可确认效果，已撤销本次添加'or nil)
   end
   return request
  end)
  if not ok then done('failed',nil,tostring(r));return end
  d.enqueue(r)
 end})
 s.model=model;s.snapshot=snapshot
 s.stats=function()
  local p=snapshot();local c=p.context;local attrs=assert(u.identity(u.q(c.pawn+u.offset(u.classOf(c.pawn),'AttributeSetBase'))));local values={};local cl=attrs.class;local seen={}
  for depth=1,32 do if not u.ptr(cl)then break end;for name,f in pairs(u.properties(cl))do
   if not seen[name]and f.size==16 and u.ptr(f.type)and u.fname(f.type+0x18)=='GameplayAttributeData'then local value=assert(readFloat(attrs.address+f.offset+12));values[#values+1]=name..'='..('%.9g'):format(value);seen[name]=true end
  end;cl=u.q(cl+0x40)end
  table.sort(values);assert(u.valid(attrs),'玩家属性发生变化');return table.concat(values,';')
 end

 s.tick=function()if s.stopping or not getAddressSafe('PBZ_UT_Mailbox')then return end;d.validateHooks();model.tick();s.lastError=model.lastError or d.lastError end
 s.prepareStop=function()
  s.stopping=true;model.stop();d.drain(owner);if model.lastError and not model.pending then model.retry()end
  local attempts=0
  while not model.restored()do attempts=attempts+1;assert(attempts<=256,'饰品清理尚未完成');model.tick();d.drain(owner);assert(not model.lastError,model.lastError)end
  s.lastError=nil
 end
 s.stop=function()assert(model.restored(),'饰品额外效果尚未清理');local restore=d.release(owner);if s.timer then s.timer.destroy();s.timer=nil end;PBZ_AccessorySelection=nil;return restore end
 s.timer=createTimer(nil,false);s.timer.Interval=100;s.timer.OnTimer=function()local ok,e=pcall(s.tick);if not ok then s.lastError=tostring(e)end end
 PBZ_AccessorySelection=s;s.timer.Enabled=true;return assembly
end
function SelectAccessoryIDs(text)
 local s=assert(PBZ_AccessorySelection,'请先开启饰品多选');local ids={};for id in tostring(text):gmatch('[^\r\n]+')do ids[#ids+1]=id end;s.model.select(ids);return true
end
function AccessoryStatus()
 local s=PBZ_AccessorySelection;if not s then return 'off'end
 local p=s.snapshot();local ids={};for id,handles in pairs(p.effects)do ids[#ids+1]=id..'='..table.concat(handles,',')end;table.sort(ids)
 return 'OWNED='..s.model.ownedCount()..' PENDING='..tostring(s.model.pending~=nil)..' ERROR='..tostring(s.lastError or s.model.lastError or '')..' EFFECTS '..table.concat(ids,';')
end
function PrepareNativeAccessoryDisable()local s=PBZ_AccessorySelection;if s then s.prepareStop()end end


function AccessoryStats()return assert(PBZ_AccessorySelection).stats()end

function RefreshAccessoryRows()
 local s=assert(PBZ_AccessorySelection,'请先开启饰品多选');local p=s.snapshot()
 PBZ_AccessoryRows=BuildAccessoryRows(s.catalogue,p,s.model.desired);return true
end
function AccessoryPending()local s=PBZ_AccessorySelection;return s and s.model.pending~=nil or false end
function AccessoryUIMessage()
 local s=PBZ_AccessorySelection;if not s then return '饰品多选已关闭'end
 local n=0;for _ in pairs(s.model.desired)do n=n+1 end
 local err=s.lastError or s.model.lastError or s.dispatcher.lastError
 if err then return '已暂停：'..tostring(err)..'；请关闭功能处理恢复'end
 local removed=s.model.inventoryDeleted or 0
 return ('已提交 %d 件 · 已额外启用 %d 件 · %s；原本装备保留'):format(n,s.model.ownedCount(),s.model.pending and '正在应用'or '已处理当前选择')..(removed>0 and ('；检测到游戏内删除 %d 件，已取消选择且不再补回'):format(removed)or '')
end
