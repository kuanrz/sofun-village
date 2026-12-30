const {app,BrowserWindow,screen,ipcMain,shell,Menu,nativeImage}=require('electron')
const path=require('node:path'),fs=require('node:fs'),{pathToFileURL}=require('node:url')
const crypto=require('node:crypto')
const release='https://github.com/kuanrz/sofun-village/releases'
let desk,outputs=[],blank=false,mode='',receipt='',check='',timer,library
const test=process.platform==='win32'&&process.argv.includes('--smoke')&&!app.isPackaged
if(test)app.setPath('userData',fs.mkdtempSync(path.join(app.getPath('temp'),'spectre-')))
if(!app.requestSingleInstanceLock())app.quit()
function displays(){
  const primary=screen.getPrimaryDisplay().id
  return screen.getAllDisplays().sort((a,b)=>a.bounds.x-b.bounds.x).map(d=>({
    id:String(d.id),primary:d.id===primary,label:d.label,b:d.bounds,s:d.scaleFactor,rotation:d.rotation
  }))
}
function targets(route){
  const all=displays()
  if(route==='auto')return [all.find(d=>!d.primary)||all[0]]
  const list=all.filter(d=>route.split(',').includes(d.id))
  if(!list.length||list.map(d=>d.id).join(',')!==route||list.some(d=>d.s!==list[0].s||d.b.width!==list[0].b.width||d.b.height!==list[0].b.height))throw Error('Refresh displays and select matching screens.')
  return list
}
function send(type,data){if(desk&&!desk.isDestroyed())desk.webContents.send('message',type,data)}
function status(){send('status',{mode,blank,checked:receipt})}
function stop(){
  const old=outputs
  outputs=[];blank=false;mode='';check='';clearTimeout(timer)
  old.forEach(w=>{if(!w.isDestroyed())w.destroy()})
  status()
}
function toggle(){
  if(!outputs.length)return
  blank=!blank
  outputs.forEach(w=>w.webContents.send('message','blank',blank))
  status()
}
function windowFor(options,page){
  const win=new BrowserWindow({...options,backgroundColor:'#000000',show:false,
    webPreferences:{preload:path.join(__dirname,'preload.cjs'),sandbox:true,contextIsolation:true,nodeIntegration:false,backgroundThrottling:false}})
  const wc=win.webContents
  wc.setWindowOpenHandler(()=>({action:'deny'}))
  wc.on('will-navigate',e=>e.preventDefault())
  wc.on('before-input-event',(e,i)=>{
    if(i.type!=='keyDown'||!['F1','F5','F8','F11','Escape'].includes(i.key))return
    if(i.key==='Escape'&&!outputs.length)return
    e.preventDefault()
    if(i.isAutoRepeat)return
    if(i.key==='Escape'){
      if(check&&outputs.length>1&&outputs.some(w=>w.primary)){
        outputs.forEach(w=>w.hide());desk.show();desk.focus()
      }else stop()
    }
    else if(i.key==='F8')toggle()
    else send('key',i.key)
  })
  win.ready=win.loadFile(path.join(__dirname,page+'.html'))
  return win
}
function key(data){return JSON.stringify([displays(),data.route,...[4,5,6,8,9].map(i=>data.lines[i])])}
function present(data){
  const list=targets(data.route),full=data.full,kind=data.kind
  const id=key(data)
  if(full&&list.some(d=>!d.primary)&&kind==='scene'&&receipt!==id&&!['0','3'].includes(data.lines[1]))throw Error('Check the grid on the selected display first.')
  if(!check&&kind==='scene'&&mode===(full?'Fullscreen':'Preview')&&outputs.length===(full?list.length:1)&&outputs.every(w=>w.readyForChanges)){
    const lines=data.lines.slice()
    lines[33]=String(list.length)
    check='';clearTimeout(timer)
    outputs.forEach((win,index)=>win.webContents.send('message','show',{lines,images:data.images,index,tiles:full?list.length:1,blank,expected:full?list[index]:null}))
    status();return
  }
  const held=blank
  stop()
  blank=held&&kind==='scene'
  mode=full?'Fullscreen':'Preview'
  if(kind==='grid')receipt=''
  if(kind==='grid'&&full&&list.some(d=>!d.primary)){
    check=id;timer=setTimeout(stop,180000)
  }
  if(full&&list.every(d=>!d.primary)){
    const b=screen.getPrimaryDisplay().workArea
    desk.setBounds({x:b.x,y:b.y,width:Math.min(b.width,desk.getBounds().width),height:Math.min(b.height,desk.getBounds().height)})
  }
  const lines=data.lines.slice()
  if(kind!=='scene')lines[1]=kind
  lines[33]=String(list.length)
  const group=outputs
  for(const [index,d] of (full?list:[list[0]]).entries()){
    const win=windowFor(full?{...d.b,frame:false,alwaysOnTop:true,resizable:false,fullscreenable:false,hasShadow:false,enableLargerThanScreen:true}:{width:960,height:540,title:'SPECTRE · Output'},'output')
    win.primary=d.primary
    group.push(win)
    if(full){win.setAlwaysOnTop(true,'screen-saver');win.setBounds(d.b)}
    win.on('closed',()=>{if(group===outputs)stop()})
    win.webContents.on('render-process-gone',()=>{if(group===outputs)stop()})
    win.ready.then(()=>{
      if(group!==outputs)return
      win.webContents.send('message','show',{lines,images:data.images,index,tiles:full?list.length:1,blank,expected:full?d:null})
      win.readyForChanges=true
      if(!test)win.show()
    }).catch(()=>{if(group===outputs)stop()})
  }
  status()
}
function packs(){
  const dir=path.join(app.getPath('userData'),'local-packs')
  fs.mkdirSync(dir,{recursive:true})
  const result={}
  for(const name of ['scene','outdoor','urban','indoor','atrium','rainforest','waterfront','heritage','garden','courtyard','civic','coastal','figure11-reference']){
    for(const ext of ['png','jpg']){
      const file=path.join(dir,name+'.'+ext)
      if(!fs.existsSync(file))continue
      if(name==='figure11-reference'&&crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex')!=='44edb2d88c19087a8caf10a8e156c3fbcbf4661ae848acddafc112b337bc2d08')continue
      const {width:w,height:h}=nativeImage.createFromPath(file).getSize()
      if(w&&h&&w*h<=67000000&&Math.max(w,h)<=16384&&(name==='scene'||name==='figure11-reference'||w>=1920&&Math.abs(w/h-16/9)<.01))result[name]=pathToFileURL(file).href
      break
    }
  }
  return {dir,result}
}
ipcMain.handle('desk',async({sender},action,data)=>{
  if(sender!==desk.webContents){
    if(outputs.some(w=>w.webContents===sender)){
      if(action==='failed'){stop();send('error',data)}
      if(action==='painted')send('painted',data)
    }
    return
  }
  switch(action){
    case 'library':return library(data.action,data.data)
    case 'screens':return displays()
    case 'packs':return packs().result
    case 'folder':return shell.openPath(packs().dir)
    case 'credits':return fs.readFileSync(path.join(__dirname,'SOURCES.txt'),'utf8')
    case 'present':return present(data)
    case 'confirm':{
      const side=+data.lines[4]>=1.2&&+data.lines[5]>=1.2?100:10
      if(!check||check!==key(data)||blank||!data.edges||![data.x,data.y].every(v=>Math.abs(v-side)<=side*.02+1e-8))throw Error('Check the active grid, edges, stripes and seams. Both sides must be within 2%.')
      receipt=check;stop();return true
    }
    case 'blank':return toggle()
    case 'invalidate':receipt='';return stop()
    case 'stop':return stop()
    case 'releases':return shell.openExternal(release)
    case 'update':{
      const r=await fetch('https://api.github.com/repos/kuanrz/sofun-village/releases',{signal:AbortSignal.timeout(8000)})
      if(!r.ok)throw Error('GitHub unavailable')
      return (await r.json()).find(v=>v.assets.some(a=>a.name.includes('macOS-'+process.arch)))?.tag_name||'No matching Mac release'
    }

  }
})
app.on('second-instance',()=>desk?.focus())
app.whenReady().then(async()=>{
  Menu.setApplicationMenu(Menu.buildFromTemplate([{role:'appMenu'},{role:'editMenu'},{role:'windowMenu'}]))
  desk=windowFor({title:'SPECTRE',width:1260,height:810,minWidth:820,minHeight:590},'index')
  library=require('./library.cjs')(desk)
  desk.on('close',()=>{stop();app.quit()})
  desk.webContents.on('render-process-gone',()=>{stop();app.quit()})
  for(const event of ['display-added','display-removed','display-metrics-changed'])screen.on(event,()=>{
    receipt='';stop();send('screens',displays())
  })
  await desk.ready
  if(!test)desk.show()
  else require('./smoke.cjs')(desk,()=>outputs).then(()=>app.exit(0)).catch(e=>{console.error(e);app.exit(1)})
})
