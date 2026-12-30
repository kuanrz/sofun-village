'use strict'
const $=id=>document.getElementById(id)
const scenes={9:'Outdoor range',10:'Urban blocks',8:'Indoor hall',17:'Bay Atrium',18:'Rainforest Atrium',19:'Waterfront Promenade',20:'Heritage Arcade',21:'Garden Conservatory',22:'Tropical Courtyard',23:'Civic Plaza',24:'Coastal Pavilion',7:'Bukit Panjang',14:'Toa Payoh',15:'Bukit Timah',16:'Bishan Park',11:'Local photo',0:'Wall grid',1:'Size check',2:'Perspective',3:'Identify'}
const sceneIds=[9,10,8,17,18,19,20,21,22,23,24]
const names='outdoor urban indoor atrium rainforest waterfront heritage garden courtyard civic coastal'.split(' ')
const periods=['Day','Morning','Night'],fixtures=['1 m test square','Fig 11 · UK chart','Fig 12 · UK chart','Custom rectangle','Fig 11 · supplied','Custom picture','Fig 11 · redraw','Fig 12 · redraw','Fig 12c · redraw','Fig 14 · redraw','Fig 11 · triple']
const defaults=['SV9',9,6,1,4,2.25,5,100,0,0,455,1145,0,0,1,0,1,.45,0,0,0,0,0,0,'-',92,'',0,0,12,0,0,0].map(String)
let lines=defaults.slice(),packs={},screens=[],state={},revision=0,saveTimer,applied='',valid=false
const modal=$('modal'),canvas=document.querySelector('canvas')
function error(e){$('error').textContent=e?.message||e||''}
const guard=fn=>async(...args)=>{try{await fn(...args)}catch(e){error(e)}}
const click=(id,fn)=>$(id).onclick=guard(fn)
function option(el,name,value){el.add(new Option(name,String(value)))}
function tab(n){
  document.querySelectorAll('.panel').forEach((p,i)=>p.hidden=i!==n)
  document.querySelectorAll('nav button').forEach((b,i)=>b.setAttribute('aria-pressed',i===n))
}
const factors={4:.0254,5:.0254,6:.0254,7:.0254,8:.0254,9:.0254,10:25.4,11:25.4,16:.0254,17:.0254,19:.0254,20:.0254}
function convert(i,v,from){
  if(!factors[i]||lines[21]!=='1')return v
  return v.trim().split(/[;\s]+/).map(x=>!x||!Number.isFinite(+x)?x:String(+((from?+x*factors[i]:+x/factors[i]).toFixed(from?12:5)))).join(' ')
}
function panel(title,fields,buttons){
  const box=document.createElement('div'),n=document.querySelectorAll('.panel').length
  box.className='panel';$('controls').append(box)
  const b=document.createElement('button');b.textContent=title;b.onclick=()=>tab(n);document.querySelector('nav').append(b)
  for(const [i,label,items,wide] of fields){
    const l=document.createElement('label'),input=document.createElement(items&&items!=='check'?'select':'input')
    if(wide)l.className='wide'
    input.id='f'+i
    const caption=document.createElement('span');caption.textContent=label;caption.dataset.label=label
    if(items==='check'){input.type='checkbox';l.append(input,caption)}
    else{
      if(items)for(const [k,v] of Object.entries(items))option(input,v,k)
      l.append(caption,input)
    }
    box.append(l)
    input.oninput=()=>{
      lines[i]=items==='check'?String(+input.checked):convert(i,input.value.replaceAll(',','.'),true)
      if(i===2)resetSize()
      if(i===21)sync()
      refresh()
    }
  }
  for(const [id,label,fn] of buttons){
    const button=document.createElement('button');button.id=id;button.textContent=label;box.append(button);click(id,fn)
  }
}
function resetSize(){
  const n=+lines[2]
  if(n===5){lines[10]=lines[11]=''}
  else if(n!==3){
    lines[10]=String(({0:1000,8:325,9:255,10:655})[n]||455)
    lines[11]=String(({0:1000,1:1145,4:1145,6:1145,8:405,9:285})[n]||560)
  }
  sync()
}
function sync(){
  for(const input of document.querySelectorAll('.panel input,.panel select')){
    const i=+input.id.slice(1),caption=input.parentElement.querySelector('span')
    caption.textContent=caption.dataset.label+(factors[i]?lines[21]==='1'?' (in)':i===10||i===11?' (mm)':' (m)':'')
    if(input.type==='checkbox')input.checked=lines[i]==='1'
    else input.value=convert(i,lines[i],false)
  }
}
function load(a){lines=a.slice();sync();return refresh()}
function read(){
  const a=lines.slice()
  if(a[2]!=='5')a[24]='-'
  if(a[2]==='5'&&!/^[A-F0-9]{64}$/i.test(a[24]))throw Error('Load a picture and enter its width and height.')
  if(a[2]==='4'&&!window.reference)throw Error('Add the original private reference to local-packs first.')
  if(a[1]==='11'&&!packs.scene)throw Error('Add scene.jpg or scene.png to local-packs and restart.')
  stage.validate(a)
  return a
}
function setImage({id}){lines[24]=id;lines[2]='5';resetSize();tab(1);refresh()}
window.desk={read,load,error,refresh,setImage}
function selected(){
  const route=$('route').value
  return route==='auto'?[screens.find(d=>!d.primary)||screens[0]]:screens.filter(d=>route.split(',').includes(d.id))
}
function destinations(list){
  screens=list
  const route=$('route');route.replaceChildren();option(route,'Auto display','auto')
  for(const d of list)option(route,(d.label||'Display '+d.id)+' · '+Math.round(d.b.width*d.s)+' × '+Math.round(d.b.height*d.s),d.id)
  for(let i=0;i<list.length;i++)for(let j=i+2;j<=list.length;j++){
    const span=list.slice(i,j),a=span[0]
    if(span.every(d=>d.b.width===a.b.width&&d.b.height===a.b.height&&d.s===a.s))option(route,'Span displays '+(i+1)+'–'+j,span.map(d=>d.id).join(','))
  }
}
async function images(a){
  return {...(a[2]==='5'?await lib.images(a):{}),reference:window.reference,local:packs.scene,override:packs[names[sceneIds.indexOf(+a[1])]]}
}
function status(){
  $('status').textContent=state.blank?'Blanked':state.mode||'Stopped'
  $('blank').textContent=(state.blank?'Restore':'Blank')+' · F8'
  $('apply').textContent=(state.mode?'Apply':'Preview')+' · F5'
  $('pending').textContent=state.mode?(applied===JSON.stringify(lines)?'On output':'Private changes'):(state.checked?'Grid checked for saved measurements':'Private preview')
}
async function refresh(){
  const token=++revision
  error('');valid=false;status()
  $('title').textContent=scenes[lines[1]]
  Array.from($('periods').children).forEach((b,i)=>b.setAttribute('aria-pressed',+lines[22]===i))
  try{
    const a=read(),list=selected(),d=list[0],ratio=+a[4]/+a[5]
    const media=await images(a)
    if(token!==revision)return
    stage.stop()
    canvas.width=Math.max(1,Math.min(2400,Math.round(800*ratio)));canvas.height=Math.max(1,Math.min(1200,Math.round(canvas.width/ratio)))
    const message=await stage.show(canvas,[...a,String(list.length)],media,false)
    if(token!==revision)return
    valid=true
    $('summary').textContent=[d.label||'Display',Math.round(d.b.width*d.s)*list.length+' × '+Math.round(d.b.height*d.s),a[4]+' × '+a[5]+' m',message].filter(Boolean).join('   ·   ')
    clearTimeout(saveTimer);saveTimer=setTimeout(()=>lib.save(a).catch(error),350)
  }catch(e){if(token===revision){stage.stop();$('summary').textContent='';error(e)}}
}
function choose(id,time){
  if(+lines[1]!==id||time===undefined)lines[23]='0'
  lines[1]=String(id);lines[22]=String(time??0);load(lines)
}
function dialog(title,html){
  modal.innerHTML='<div class="row"><h2>'+title+'</h2><button id="close">Close</button></div>'+html+'<p id="problem" role="alert"></p>'
  click('close',()=>modal.close())
  if(!modal.open)modal.showModal()
}
function gallery(time=+lines[22]){
  dialog('Scenes','<div id="times"></div><div class="tiles"></div>')
  periods.forEach((p,i)=>{
    const b=document.createElement('button');b.textContent=p;b.setAttribute('aria-pressed',i===time);b.onclick=()=>gallery(i);$('times').append(b)
  })
  sceneIds.forEach((id,i)=>{
    const b=document.createElement('button'),img=new Image()
    img.src='assets/'+names[i]+['','-morning','-night'][time]+'.thumb';img.alt=''
    b.append(img,scenes[id]);b.onclick=()=>{choose(id,time);modal.close()};modal.querySelector('.tiles').append(b)
  })
}
async function show(full,kind='scene'){
  const a=kind==='scene'?read():defaults.slice()
  if(kind!=='scene')for(const i of [4,5,6,8,9])a[i]=lines[i]
  stage.validate(a)
  const route=$('route').value,media=kind==='scene'?await images(a):{}
  if(kind==='scene'&&(!valid||JSON.stringify(a)!==JSON.stringify(read())))throw Error('Wait for the private preview to finish.')
  await api.call('present',{route,lines:a,images:media,kind,full})
  applied=kind==='scene'?JSON.stringify(lines):kind;status()
}
function gridDialog(){
  const ext=selected().some(d=>!d.primary)
  const side=+lines[4]>=1.2&&+lines[5]>=1.2?100:10
  dialog(ext?'Check grid':'Try grid','<p>Measure both sides of the highlighted square. Expected '+side+' cm. '+(ext?'Confirm within three minutes. If spanning the main display, press Esc to enter measurements.':'Practice only. No external display will be confirmed.')+'</p><div class="grid"><label>Width (cm)<input id="gx"></label><label>Height (cm)<input id="gy"></label></div><label><input type="checkbox" id="edges">Edges, stripes and seams checked</label><br><button class="primary" id="confirm">Check measurements</button>')
  modal.onclose=()=>{modal.onclose=null;if(applied==='grid')api.call('stop')}
  click('confirm',async()=>{
    const x=+$('gx').value,y=+$('gy').value,edges=$('edges').checked
    try{
      if(ext)await api.call('confirm',{x,y,edges,lines,route:$('route').value})
      else{
        if(!edges||![x,y].every(v=>Math.abs(v-side)<=side*.02+1e-8))throw Error('Check edges and both measurements within 2%.')
        await api.call('stop')
      }
      modal.close()
    }catch(e){$('problem').textContent=e.message}
  })
}
function setup(){
  tab(3)
  dialog('Set up the room','<p>1. Extend the desktop in Displays. Select the output on the desk. Use its native resolution and avoid mirroring.</p><p>2. Measure the lit area directly under Screen, or project a line and measure between the tick centres. Press Esc to return. For a span, measure the first tile.</p><div class="grid"><button id="line">Project line</button><label>Line length (cm)<input id="cm"></label><button id="calc">Calculate size</button><button id="diag">Use diagonal</button><label>Diagonal (in)<input id="inch"></label><label>Aspect ratio<input id="aspect" value="16:9"></label></div><p>3. Enter your viewing distance under Screen. Check the grid before external fullscreen. Repeat after moving the projector.</p>')
  click('line',()=>show(true,'line'))
  function set(w,h){
    if(![w,h].every(v=>v>=.1&&v<=500)){$('problem').textContent='Check the measurement and units.';return}
    lines[4]=String(+w.toFixed(10));lines[5]=String(+h.toFixed(10));modal.close();api.call('stop');load(lines)
  }
  click('calc',()=>{const list=selected(),b=list[0].b,w=+$('cm').value/50;set(w*list.length,w*b.height/b.width)})
  click('diag',()=>{const [w,h]=$('aspect').value.split(':').map(Number),s=+$('inch').value*.0254/Math.hypot(w,h);set(w*s,h*s)})
}
async function benchmark(){
  const test=document.createElement('canvas'),d=selected()[0]
  test.width=Math.round(d.b.width*d.s);test.height=Math.round(d.b.height*d.s)
  const a=defaults.slice();a[23]='3';a[27]='1'
  dialog('Weather test','<p id="fps">Testing rain and fog at output resolution…</p><label><input id="adapt" type="checkbox">Apply recommended quality</label>')
  $('adapt').checked=localStorage.adapt!=='off'
  $('adapt').onchange=()=>localStorage.adapt=$('adapt').checked?'on':'off'
  const label=$('fps')
  await stage.show(test,a,{},true)
  let frames=0,start=performance.now()
  await new Promise(resolve=>{function tick(now){
    frames++
    if(now-start>1600||!label.isConnected||!modal.open)resolve()
    else requestAnimationFrame(tick)
  }requestAnimationFrame(tick)})
  const fps=Math.round(frames*1000/(performance.now()-start)),q=fps>=45?1:fps>=20?0:2
  if(modal.open&&label.isConnected){
    label.textContent=fps+' fps · Recommended '+['Eco','Full motion','Still'][q]
    if($('adapt').checked)lines[27]=String(q)
  }
  load(lines)
}
async function update(){
  const tag=await api.call('update')
  if($('updateInfo'))$('updateInfo').textContent='Installed macOS preview 1 · GitHub '+tag
  else $('pending').textContent='GitHub · '+tag
}
function tools(){
  dialog('Tools','<p>Use Set up to measure the room. Choose a scene and adjust the private preview. F5 applies changes, F11 starts fullscreen, F8 blanks or restores and Esc stops. On Mac keyboards you may need Fn.</p><p>Illustrative artwork only. Verify scale with a ruler. Imported pictures travel with exported presets. Share only with approved recipients.</p><div class="grid"><button id="test">Weather test</button><button id="recover">Recover previous setup</button><button id="folder">Open local-packs</button><button id="credits">Artwork credits</button><button id="updates">Check for updates</button><button id="github">GitHub releases</button></div><label><input type="checkbox" id="auto">Check GitHub at launch</label><p id="updateInfo"></p><pre id="info"></pre>')
  $('auto').checked=localStorage.auto==='yes'
  $('auto').onchange=()=>localStorage.auto=$('auto').checked?'yes':'no'
  $('info').textContent='SPECTRE 0.12.0-mac.1\n'+screens.map(d=>d.label+' '+d.b.width+' × '+d.b.height+' @ '+d.s+'×').join('\n')+'\nLocal artwork · '+(Object.keys(packs).join(', ')||'None')
  click('folder',()=>api.call('folder'));click('github',()=>api.call('releases'))
  click('credits',async()=>{$('info').textContent=await api.call('credits')})
  click('recover',async()=>{const list=await api.library('history')
    dialog('Recover a setup','<p>Up to 12 previous versions per setup. Restore to private preview and save a copy from Presets.</p><select id="history" aria-label="Previous versions"></select><button id="restore">Restore selected</button>')
    list.forEach((v,i)=>option($('history'),v.label+' · '+new Date(v.date).toLocaleString(),i))
    if(!list.length){$('problem').textContent='No backups available.';$('restore').disabled=true}
    click('restore',()=>{const a=list[+$('history').value].lines;modal.close();load(a)})})
  click('updates',()=>update().catch(e=>$('problem').textContent=e.message));click('test',benchmark)
}
async function init(){
  panel('Scene',[[1,'View',scenes,true],[7,'Distance'],[22,'Lighting',periods],[23,'Weather',['Clear','Rain','Fog','Rain + fog']],[27,'Quality',['Eco','Full motion','Still']],[25,'Rain %'],[29,'Fog %'],[28,'Framing',['Auto fill','Wide','Close','Eye aligned']],[30,'Sound %'],[31,'Drifting clouds','check',true]],[
    ['reset','Reset scene',()=>{for(const i of [1,2,3,7,10,11,22,23,24,25,26,27,28,29,30,31])lines[i]=defaults[i];load(lines)}],['perf','Weather test',benchmark]])
  panel('Figures',[[2,'Artwork',fixtures,true],[3,'Show figures','check',true],[10,'Width'],[11,'Height']],[
    ['size','Reset size',()=>{resetSize();refresh()}],['picture','Load picture',async()=>{const result=await api.library('importImage');if(result)setImage(result)}]])
  panel('Layout',[[14,'Count'],[12,'Offset %'],[15,'Spacing',['Automatic','Centre spacing','Clear gap'],true],[16,'Spacing values',null,true],[17,'Shoulder widths',null,true],[18,'Height reference',['Automatic','Bottom above floor','Top below screen edge'],true],[19,'Heights'],[20,'Screen bottom']],[])
  panel('Screen',[[21,'Room units',['Metres','Inches'],true],[4,'Width'],[5,'Height'],[6,'Viewing distance',null,true],[8,'Eye offset X'],[9,'Eye offset Y']],[
    ['centre','Centre eye',()=>{lines[8]=lines[9]='0';load(lines)}],['identify','Identify',()=>choose(3)],['calibrate','Calibrate',setup],['grid','Check grid',async()=>{const ext=selected().some(d=>!d.primary);await show(ext,'grid');gridDialog()}]])
  tab(0)
  periods.forEach((p,i)=>{
    const b=document.createElement('button');b.textContent=p;b.onclick=()=>choose(+lines[1],i);$('periods').append(b)
  })
  for(const [id,delta] of [['prev',-1],['next',1]])click(id,()=>choose(sceneIds[(sceneIds.indexOf(+lines[1])+delta+11)%11]))
  click('setup',setup);click('gallery',()=>gallery());click('tools',tools);click('presets',lib.open)
  click('stop',()=>api.call('stop'));click('blank',()=>api.call('blank'))
  click('apply',()=>show(state.mode==='Fullscreen'));click('full',()=>state.mode==='Fullscreen'?api.call('stop'):show(true))
  $('route').onchange=async()=>{await api.call('invalidate');refresh()}
  api.on((event,data)=>{
    if(event==='key')$(({F1:'tools',F5:'apply',F11:'full'})[data]).click()
    if(event==='status'){state=data;status()}
    if(event==='screens'){destinations(data);refresh()}
    if(event==='error')error(data)
  })
  destinations(await api.call('screens'));packs=await api.call('packs')
  window.reference=packs['figure11-reference']||null
  if(!window.reference)$('f2').options[4].disabled=true
  if(!await lib.resume())await load(defaults)
  if(localStorage.auto==='yes')update().catch(error)
}
window.started=init().catch(error)
