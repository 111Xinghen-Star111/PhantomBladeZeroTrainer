-- Independent WPF controls exposed as small Lua property objects.
local function proxy(kind,parent)
 local id=H('uiCreate',kind,parent and parent._id or 0)
 local props={_id=id,_kind=kind}
 local function nested(prefix)
  local store={};return setmetatable({}, {__index=function(_,k)return store[k]end,__newindex=function(_,k,v)store[k]=v;H('uiSet',id,prefix..'.'..k,v)end})
 end
 props.Font=nested('Font');props.Brush=nested('Brush')
 props.Lines=setmetatable({}, {__index=function(_,k)if k=='Text'then return H('uiGet',id,'Text')end end,__newindex=function(_,k,v)if k=='Text'then H('uiSet',id,'Text',v)else error('Unknown memo property '..k)end end})
 props.Items={add=function(s)H('uiItem',id,s)end,clear=function()H('uiItemsClear',id)end}
 props.destroy=function()H('uiDestroy',id)end
 props.show=function()H('uiShow',id)end
 props.centerScreen=function()H('uiCenter',id)end
 props.dragNow=function()H('uiDrag',id)end
 props.setBorderStyle=function(s)H('uiSet',id,'BorderStyle',s)end
 props.setLayeredAttributes=function()H('uiSet',id,'Overlay',true)end
 props.repaint=function()H('uiPaint',id)end
 local canvas={Font=nested('Canvas.Font'),Brush=nested('Canvas.Brush')}
 canvas.fillRect=function(...)H('canvasClear',id)end
 canvas.textOut=function(x,y,s)H('canvasText',id,x,y,s)end
 canvas.getTextWidth=function(s)return H('canvasWidth',id,s)end
 props.Canvas=canvas
 return setmetatable({}, {__index=function(_,k)
  if k=='Handle'or k=='Text'or k=='ItemIndex'or k=='Position'or k=='Width'or k=='Height'then return H('uiGet',id,k)end
  return props[k]
 end,__newindex=function(_,k,v)
  props[k]=v
  if k=='Parent'then H('uiSet',id,k,v and v._id or 0)else H('uiSet',id,k,v)end
 end})
end
function createForm()return proxy('form')end
function createLabel(p)return proxy('label',p)end
function createButton(p)return proxy('button',p)end
function createEdit(p)return proxy('edit',p)end
function createComboBox(p)return proxy('combo',p)end
function createMemo(p)return proxy('memo',p)end
function createPaintBox(p)return proxy('paint',p)end
function createTrackBar(p)return proxy('slider',p)end
