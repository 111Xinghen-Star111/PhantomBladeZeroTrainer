local function objectInventory(wanted)
 local ref=uniqueScan(signatures.objects)
 state.objectChunksSlot=ref+0x2B+readInteger(ref+0x27,true)
 state.objectCountSlot=ref+0x15+readInteger(ref+0x11,true)
 local spec={};for name,kind in pairs(wanted)do spec[#spec+1]=name..'\t'..kind end;table.sort(spec)
 local objects=H('ueNamedObjects',state.objectChunksSlot,state.objectCountSlot,state.namePool,table.concat(spec,'\n'))
 local out={}
 for _,a in ipairs(objects)do
  local name=fname(a+0x18);local kind=wanted[name]
  if kind and fname(classOf(a)+0x18)==kind then assert(not out[name],'Ambiguous loaded object: '..name);out[name]=a end
 end
 for name in pairs(wanted)do assert(out[name],'Required game object is not loaded: '..name)end
 return out
end
