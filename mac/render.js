'use strict'
;(()=>{
const cameras={
  8:[.493,1.45,32.15,8.4,'indoor'],9:[.5,1.58,36,8,'outdoor'],10:[.547,1.57,32.15,4.6,'urban'],
  17:[.589,1.64,32.15,5.8,'atrium'],18:[.6,1.58,32.15,5,'rainforest'],19:[.49,1.58,32.15,5.1,'waterfront'],
  20:[.55,1.58,32.15,4.2,'heritage'],21:[.54,1.58,32.15,5,'garden'],22:[.59,1.58,32.15,5,'courtyard'],
  23:[.57,1.58,32.15,6.8,'civic'],24:[.51,1.58,32.15,5,'coastal']
}
const photos={7:'singapore',14:'toa_payoh',15:'bukit_timah',16:'bishan'}
const crops=[[190,19,250,590],[721,54,432,524],[95,682,431,522],[705,675,446,534]]
function requireValue(ok,message){if(!ok)throw Error(message)}
function validate(a){
  requireValue(a[0]==='SV9'&&[33,34].includes(a.length),'Invalid setup')
  const mode=a[1]==='grid'||a[1]==='line'?0:+a[1],camera=cameras[mode]
  requireValue(camera||photos[mode]||[0,1,2,3,11].includes(mode),'Choose a valid scene.')
  for(const [i,max] of Object.entries({2:10,3:1,14:100,15:2,18:2,21:1,22:2,23:3,25:100,27:2,28:3,29:100,30:100,31:1,32:1}))
    requireValue(/^\d+$/.test(a[i])&&+a[i]<=max,'Invalid setting at field '+i)
  for(let i=4;i<=13;i++)requireValue(/^[-+]?(?:\d+\.?\d*|\.\d+)$/.test(a[i].trim())&&Math.abs(+a[i])<=100000,'Enter a number for each measurement.')
  const [W,H,E,R,X,Y,Wmm,Hmm,P,pan,n,spacing]=a.slice(4,16).map(Number),anchor=+a[18],fix=+a[2]
  requireValue([W,H,E].every(v=>v>=.1&&v<=500)&&R>=.1,'Check screen dimensions and distance.')
  requireValue(Math.abs(X)<=W/2&&Math.abs(Y)<=H/2&&Math.abs(P)<=50&&Math.abs(pan)<=360,'Check eye position and offset.')
  requireValue([Wmm,Hmm].every(v=>v>=1&&v<=10000)&&n>=1,'Use 1–100 figures, each 1–10000 mm.')
  const width=(fix?Wmm/1000:1)*E/R,height=(fix?Hmm/1000:1)*E/R
  const lanes=camera&&fix!==0&&fix!==3
  const ideal=lanes?2*camera[3]*E/(n*R):W/n
  const gap=lanes?Math.max(width,Math.min(ideal,(W-width-2*Math.abs(X+W*P/100))/(n-1||1))):ideal
  function series(i,k,positive=false){
    const values=a[i].trim().split(/[;\s]+/).map(v=>v?Number(v.replace(',','.')):NaN)
    requireValue((values.length===1||values.length===k)&&values.every(v=>v>=0&&v<=1000&&(!positive||v>0)),'Enter one valid measurement or '+k+' separated by spaces.')
    return values.length===1?Array(k).fill(values[0]):values
  }
  const gaps=n>1&&spacing?series(16,n-1,spacing===1):Array(n).fill(gap)
  const shoulders=n>1&&spacing===2?series(17,n,true):Array(n).fill(0)
  const heights=anchor?series(19,n):[],floor=anchor===1?series(20,1)[0]:0
  const centres=[0]
  for(let i=1;i<n;i++){
    const step=gaps[i-1]+(shoulders[i-1]+shoulders[i])/2
    requireValue(step+1e-9>=width,'Figures overlap. Increase spacing or reduce count.')
    centres.push(centres[i-1]+step)
  }
  const shift=(W-centres.at(-1))/2+W*P/100+(lanes&&!spacing?X:0)
  const boxes=centres.map((c,i)=>{
    const x=c+shift-width/2
    const y=anchor===1?H-heights[i]+floor-height:anchor===2?heights[i]:lanes?Math.max(0,Math.min(.995*H,H/2-Y+camera[1]*E/R)-height):(H-height)/2
    requireValue(x>=-1e-9&&y>=-1e-9&&x+width<=W+1e-9&&y+height<=H+1e-9,'Figures outside the lit area. Check dimensions, spacing and offsets.')
    return [x/W,y/H,width/W,height/H]
  })
  return {W,H,E,R,X,Y,mode,fix,camera,boxes,summary:photos[mode]?'Scenery only':width.toFixed(4)+' × '+height.toFixed(4)+' m per figure'+(n>1&&!spacing&&gap<ideal?' · Spacing fitted':'')}
}
let frame,audio,generation=0,cached
function stop(){
  generation++;cancelAnimationFrame(frame)
  if(audio){audio.close();audio=null}
}
async function image(url){
  requireValue(url,'The selected picture is missing.')
  const im=new Image();im.src=url;await im.decode();return im
}
function background(g,im,r,a,w,h){
  const {W,H,E,X,Y,camera}=r
  if(!camera){
    const s=Math.max(w/im.width,h/im.height)
    g.drawImage(im,(w-im.width*s)/2,(h-im.height*s)/2,im.width*s,im.height*s);return
  }
  const [hz,,lens]=camera,x=w*(.5+X/W),y=h*(.5-Y/H),style=+a[28]
  const f=Math.min(36*E/lens,8*Math.max(W,H*16/9))
  let sw=w*f/W,sh=h*f*9/(16*H)
  if(style===1||style===2){sw=Math.max(w,h*16/9)*(style===1?1:1.38);sh=sw*9/16}
  const k=style===3?1:Math.max(1,2*Math.max(x,w-x)/sw,y/hz/sh,(h-y)/(1-hz)/sh)
  g.drawImage(im,x-sw*k/2,y-sh*hz*k,sw*k,sh*k)
}
function pattern(g,r,a,w,h){
  const {W,H,X,Y,mode}=r,tiles=+a[33]||1,tw=w/tiles
  const line=(x,y,u,v)=>{g.beginPath();g.moveTo(x,y);g.lineTo(u,v);g.stroke()}
  g.font='bold '+Math.max(14,h/35)+'px sans-serif';g.textAlign='center';g.fillStyle='white'
  if(a[1]==='line'){
    g.strokeStyle='white';g.lineWidth=2
    line(tw/4,h/2,tw*.75,h/2)
    for(const x of [tw/4,tw*.75])line(x,h/2-32,x,h/2+32)
  }else if(mode===0){
    let step=.1
    while(step*Math.min(w/W,h/H)<8)step*=2
    for(const [size,pixels,axis] of [[W,w,0],[H,h,1]]){
      for(let j=-Math.floor(size/(2*step));j<=size/(2*step);j++){
        const p=pixels*(.5+j*step/size)
        g.strokeStyle=j%10?'#405867':'#89aabb'
        if(axis)line(0,p,w,p);else line(p,0,p,h)
      }
    }
    const side=W>=1.2&&H>=1.2?1:.1
    g.strokeStyle='#91edcc';g.lineWidth=2
    g.strokeRect(w*(1-side/W)/2,h*(1-side/H)/2,w*side/W,h*side/H)
    g.fillText(side*100+' cm',w/2,h/2)
    for(let i=0;i<tiles;i++){
      g.strokeRect(i*tw+1,1,tw-2,h-2)
      g.fillText((i+1)+'   '+Math.round(tw)+' × '+h,i*tw+tw/2,h-30)
      for(let x=0;x<128;x+=2)g.fillRect(i*tw+tw/2-64+x,20,1,48)
    }
  }else if(mode===3){
    g.font='bold '+h/4+'px sans-serif'
    for(let i=0;i<tiles;i++)g.fillText(String(i+1),(i+.5)*tw,h*.6)
  }else if(mode===2){
    const x=w*(.5+X/W),y=h*(.5-Y/H)
    g.fillStyle='#426a81';g.fillRect(0,0,w,y);g.strokeStyle='#b2c3ba'
    for(let i=-24;i<=24;i++)line(x,y,x+i*w/8,h)
    for(let i=1;i<=16;i++)line(0,y+(h-y)/i,w,y+(h-y)/i)
  }
}
function sound(level,rain){
  audio=new AudioContext()
  const s=audio.createBufferSource(),gain=audio.createGain(),filter=audio.createBiquadFilter()
  const buffer=audio.createBuffer(1,audio.sampleRate*3,audio.sampleRate),samples=buffer.getChannelData(0)
  for(let i=0;i<samples.length;i++)samples[i]=Math.random()*2-1
  s.buffer=buffer;s.loop=true;filter.frequency.value=450+rain*3900;gain.gain.value=level*.12
  s.connect(filter).connect(gain).connect(audio.destination);s.start();audio.resume()
}
async function show(canvas,a,images={},live=false){
  stop()
  const id=generation,r=validate(a),{mode,fix,camera,boxes}=r,w=canvas.width,h=canvas.height
  const g=canvas.getContext('2d'),scene=mode>=7,figures=(mode===1||a[3]==='1')&&![0,3].includes(mode)&&!photos[mode]
  let im,art
  if(scene){
    const url=camera?images.override||'assets/'+camera[4]+['-uhd','-morning','-night'][+a[22]]+'.jpg':mode===11?images.local:'assets/'+photos[mode]+'.jpg'
    im=cached?.url===url?cached.im:await image(url)
    if(id!==generation)return
    cached={url,im}
  }
  if(figures&&fix!==0&&fix!==3)art=await image(fix===5?images.custom:fix===4?images.reference:fix<3?'assets/uk1'+fix+'.png':'assets/redraw.png')
  if(id!==generation)return
  g.fillStyle='#10181e';g.fillRect(0,0,w,h)
  if(im)background(g,im,r,a,w,h);else pattern(g,r,a,w,h)
  if(figures)boxes.forEach(([u,v,b,c],i)=>{
    const x=u*w,y=v*h,bw=b*w,bh=c*h
    if(!art){g.fillStyle='#91edcc';g.fillRect(x,y,bw,bh)}
    else if(fix<3){g.save();g.translate(x+bw,y);g.rotate(Math.PI/2);g.drawImage(art,0,0,bh,bw);g.restore()}
    else if(fix===5)g.drawImage(art,x,y,bw,bh)
    else{
      const crop=fix===4?[396,720,89,230]:crops[fix===10?0:fix-6],count=fix===10?3:1
      for(let j=0;j<count;j++)g.drawImage(art,...crop,x+j*bw/count,y,bw/count,bh)
    }
    if(mode===9&&[100,200,300].includes(r.R)&&w/boxes.length>44&&y>36&&![0,3].includes(fix)){
      g.fillStyle='white';g.font='bold '+Math.max(12,h/70)+'px sans-serif';g.textAlign='center';g.fillText(i+1,x+bw/2,y-8)
    }
  })
  if(!scene)return ''
  const rain=(+a[23]&1)?+a[25]/100:0,fog=(+a[23]&2)?+a[29]/100:0,cloud=a[31]==='1',quality=+a[27]
  if(live&&+a[30])sound(+a[30]/100,rain)
  if(rain||fog||cloud){
    const base=new OffscreenCanvas(w,h);base.getContext('2d').drawImage(canvas,0,0)
    let last=-100
    const animate=live&&quality!==2&&(rain||cloud||quality===1)
    function paint(t){
      if(id!==generation)return
      if(animate)frame=requestAnimationFrame(paint)
      if(t-last<(quality===0?50:16))return
      last=t;g.drawImage(base,0,0)
      if(cloud){g.fillStyle='rgba(8,18,30,'+(.09+.07*Math.sin(t/5600))+')';g.fillRect(0,0,w,h)}
      if(fog){
        const x=w*(.5+.4*Math.sin(quality===1?t/7600:0)),grad=g.createRadialGradient(x,h/2,0,x,h/2,w)
        grad.addColorStop(0,'rgba(223,235,244,'+fog*.83+')');grad.addColorStop(1,'rgba(221,225,230,'+fog*.37+')')
        g.fillStyle=grad;g.fillRect(0,0,w,h)
      }
      if(rain){
        g.strokeStyle='rgba(209,231,247,.43)';g.beginPath()
        for(let i=1;i<=rain*(quality===0?380:1350);i++){
          const x=((i*.618033+t*.00006)%1)*w,y=((i*.34567+t*(.0008+i%4*.00018))%1)*h
          g.moveTo(x,y);g.lineTo(x-w*.002,y+h*.016)
        }
        g.stroke()
      }
    }
    paint(0)
  }
  return r.summary
}
window.stage={show,validate,stop}
})()
