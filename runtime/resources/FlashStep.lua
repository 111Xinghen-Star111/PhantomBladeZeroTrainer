local gate
local original=string.char(0x4C,0xBB)
-- Unreal Blueprint EX_Return followed by EX_False.
local disabled=string.char(0x04,0x28)

local function validate(target)
 local u=target.reflection
 assert(u.valid(target.class) and u.valid(target.method),'瞬身能力已重新加载，无法确认原判定的位置')
 local code,size=u.array(target.method.address+0xB0,131072)
 assert(code==target.code and size==966,'瞬身判定的脚本地址或长度已变化')
end

function EnableDisableFlashStep()
 assert(not gate,'瞬身禁用已经开启')
 local u=NativeDamageNumberDependencies()
 local class=u.objectInventory({BP_SpecialDash_Base_C='LegoAbilityBlueprintGeneratedClass'}).BP_SpecialDash_Base_C
 local outer=assert(u.q(class+0x20),'找不到瞬身能力资源')
 assert(u.fname(outer+0x18)=='/PBZCombatAsset/Prototypes/Abilities/Base/BP_SpecialDash_Base','瞬身能力资源不匹配')
 local method=assert(u.functions(class,'K2_CanActivateAbility'),'找不到瞬身发动判定')
 assert(u.q(method+0x20)==class,'瞬身发动判定不是该能力专用函数')
 local code,size=u.array(method+0xB0,131072)
 assert(code and size==966 and H('read',code,6)==original..string.char(0x03,0,0,0x5F)
     and u.fname(code+85)=='CharacterState.Talent.EnableGhostStep'
     and H('read',code+0x63,5)==string.char(0x07,0xFD,0x01,0,0)
     and H('read',code+0x3BB,2)==string.char(0x04,0x48),'瞬身判定结构不匹配，已拒绝修改')
 local target={reflection=u,class=u.identity(class),method=u.identity(method),code=code}
 validate(target)
 assert(writeBytes(code,disabled:byte(1,2)) and H('read',code,2)==disabled,'瞬身禁用未能确认写入')
 gate=target
end

function RestoreFlashStep()
 local target=assert(gate,'没有待恢复的瞬身判定')
 validate(target)
 assert(H('read',target.code,2)==disabled,'瞬身判定已被其他工具修改，已拒绝覆盖')
 assert(writeBytes(target.code,original:byte(1,2)) and H('read',target.code,2)==original,'瞬身原判定恢复失败')
 gate=nil
end
