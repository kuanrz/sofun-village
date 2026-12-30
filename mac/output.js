const canvas=document.querySelector('canvas')
let scene,held=false
async function draw(){
  if(!scene||held)return
  const {expected,lines,images,index,tiles}=scene
  const width=Math.round(innerWidth*devicePixelRatio),height=Math.round(innerHeight*devicePixelRatio)
  try{
    if(expected&&(width!==Math.round(expected.b.width*expected.s)||height!==Math.round(expected.b.height*expected.s)))throw Error('Output size changed. Recheck display settings.')
    canvas.width=width*tiles;canvas.height=height
    canvas.style.width=tiles*100+'vw';canvas.style.left=-index*100+'vw'
    if(index)lines[30]='0'
    await stage.show(canvas,lines,images,true)
    if(!held){canvas.hidden=false;api.call('painted',[width,height])}
  }catch(e){api.call('failed',e.message)}
}
api.on((event,data)=>{
  if(event==='show'){scene=data;held=data.blank}
  if(event==='blank')held=data
  if(held){canvas.hidden=true;stage.stop()}else draw()
})
window.onresize=draw
