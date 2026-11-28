-- Keep the original CT inventory calls and mailbox. Only add a serial batch
-- controller and expose status to the native searchable catalogue window.
local function current()
 return assert(PBZ_ItemBrowser,'物品生成接口尚未开启')
end
local function finish(s,b,message)
 s.standaloneLastBatch=b;s.standaloneBatch=nil
 s.status.Caption=('已处理 %d / %d 个请求。%s'):format(b.completed,b.quantity,message or '请核对游戏背包；是否入包由游戏规则决定。')
end
local function submitOne(s,b)
 if b.cancel or s.cleanupRequested or s.disabling or s.pid~=getOpenedProcessID()then finish(s,b,'已停止后续生成。');return end
 if readQword(s.worldSlot)~=b.world then finish(s,b,'场景已变化，已停止后续生成。');return end
 local ok,e=pcall(s.addItem,b.item)
 if not ok or not s.pending then
  finish(s,b,'提交未完成：'..tostring(e or s.status.Caption));return false
 end
 s.status.Caption=('正在处理 %d / %d；请保持游戏继续运行。'):format(b.completed+1,b.quantity)
 return true
end
function AttachStandaloneItemBrowser(s)
 assert(not s.standaloneAttached,'物品批次控制器已存在')
 s.standaloneAttached=true;s.standaloneItems={}
 for _,group in ipairs(s.catalog)do for _,item in ipairs(group.items)do s.standaloneItems[#s.standaloneItems+1]=item end end
 local original=assert(s.timer.OnTimer,'物品状态定时器不可用')
 s.timer.OnTimer=function()
  local previous=s.pending;original()
  if PBZ_ItemBrowser~=s then s.standaloneBatch=nil;return end
  local b=s.standaloneBatch;if not b then return end
  if s.lastError then b.cancel=true;return end
  if previous and not s.pending then
   if s.lastResult==3 then b.completed=b.completed+1
   else finish(s,b,'当前请求被游戏拒绝或失效，已停止后续生成。');return end
  end
  if s.pending then
   if getTickCount()-(s.queuedAt or 0)>10000 then s.status.Caption=('等待游戏处理；已处理 %d / %d。暂停菜单中不会继续生成。'):format(b.completed,b.quantity)end
   return
  end
  if b.completed>=b.quantity then finish(s,b);return end
  submitOne(s,b)
 end
end
function RequestStandaloneItems(ordinal,quantity)
 local s=current()
 assert(s.standaloneAttached and s.ready and not s.lastError and not s.cleanupRequested and not s.disabling,'物品生成接口尚未就绪')
 assert(s.pid==getOpenedProcessID(),'游戏进程已变化，请重新开启物品生成')
 assert(not s.pending and not s.standaloneBatch,'已有物品请求正在处理')
 assert(type(ordinal)=='number'and ordinal%1==0,'无效的物品选择')
 local item=assert(s.standaloneItems[ordinal],'物品选择已失效')
 local maximum=item.kind==1 and 99 or 1
 assert(type(quantity)=='number'and quantity%1==0 and quantity>=1 and quantity<=maximum,'该类物品的请求数量超出范围')
 local world=readQword(s.worldSlot);assert(world and world~=0,'请先进入可操作的游戏场景')
 local b={item=item,quantity=quantity,completed=0,world=world};s.standaloneBatch=b
 assert(submitOne(s,b),'物品请求未能提交')
 return s.status.Caption
end
function CancelStandaloneItemBatch()
 local s=PBZ_ItemBrowser;local b=s and s.standaloneBatch
 if b then b.cancel=true;if not s.pending then finish(s,b,'已停止后续生成。')end end
end
function StandaloneItemReady()
 local s=PBZ_ItemBrowser
 return s and s.ready and s.pid==getOpenedProcessID()and not s.lastError and not s.cleanupRequested and not s.disabling or false
end
function StandaloneItemPending()
 local s=PBZ_ItemBrowser;return s and (s.pending~=nil or s.standaloneBatch~=nil)or false
end
function StandaloneItemMessage()
 local s=PBZ_ItemBrowser;return s and s.status and s.status.Caption or '物品生成已关闭'
end
