const assert=require('node:assert/strict')
const fs=require('node:fs')
module.exports=async(win,outputs)=>{
  const {dialog,app}=require('electron')
  const path=require('node:path')
  const library=require('./library.cjs')(win)
  const run=code=>win.webContents.executeJavaScript(code)
  const wait=async fn=>{
    for(let i=0;i<100;i++){if(await fn())return;await new Promise(r=>setTimeout(r,50))}
    throw Error('Timed out waiting for output: '+await run("$('error').textContent"))
  }
  await run('started')
  assert.equal(await run("$('error').textContent"),'')
  assert.ok(await run('valid'))
  fs.writeFileSync('build/mac-console.png',(await win.webContents.capturePage()).toPNG())
  await run(`(async()=>{
    for(const id of sceneIds)for(const period of ['0','1','2']){
      const a=defaults.slice();a[1]=String(id);a[22]=period
      await desk.load(a)
      if(!valid)throw Error($('error').textContent)
    }
    for(const id of [0,1,2,3,7,14,15,16]){
      const a=defaults.slice();a[1]=String(id);await desk.load(a)
      if(!valid)throw Error($('error').textContent)
    }
    for(const id of [0,1,2,3,6,7,8,9,10]){
      const a=defaults.slice();a[2]=String(id);await desk.load(a)
      if(!valid)throw Error($('error').textContent)
    }
    await desk.load(defaults)
    const a=read(),r=stage.validate(a)
    if(Math.abs(r.boxes[0][2]*4-.02275)>1e-9)throw Error('Width')
    a[14]='3';a[15]='2';a[16]='0.5';a[17]='0.4 0.5 0.6'
    const b=stage.validate(a).boxes
    if(Math.abs((b[1][0]-b[0][0])*4-.95)>1e-8)throw Error('Gap')
    a[16]='8';let rejected=false;try{stage.validate(a)}catch{rejected=true}
    if(!rejected)throw Error('Clipping')
    await api.library('save',{lines:read(),name:'Test'})
    await lib.open()
    if(!document.querySelector('.sv-lib-row'))throw Error('Library')
    document.querySelector('[data-action=close]').click()
    await show(false)
  })()`)
  const a=await run('read()')
  const dir=app.getPath('userData')
  let file=path.join(dir,'test.spectre')
  dialog.showOpenDialog=async()=>({filePaths:[file]})
  dialog.showSaveDialog=async()=>({filePath:file})
  await library('exportRoom',{lines:a})
  assert.deepEqual(await library('importRoom'),['4','2.25','5'])
  file=path.join(__dirname,'assets','redraw.png')
  const pic=await library('importImage')
  file=path.join(dir,'custom.spectre')
  a[2]='5';a[24]=pic.id;a[26]='Test'
  await library('export',{name:'Test',lines:a})
  const imported=await library('import')
  assert.equal(imported.name,'Test (2)')
  assert.equal(imported.lines[24],pic.id)
  assert.equal((await library('images',imported)).custom,pic.dataUrl)
  await library('delete',{name:imported.name})
  assert.ok((await library('history')).some(row=>row.label===imported.name))
  await assert.rejects(library('save',{lines:a,name:'a/b'}))
  const painted=()=>outputs().length&&outputs()[0].webContents.executeJavaScript("!!document.querySelector('canvas').getContext('2d').getImageData(50,50,1,1).data[3]")
  await wait(painted)
  await run("api.call('blank')")
  await wait(()=>outputs()[0].webContents.executeJavaScript("document.querySelector('canvas').hidden"))
  await run("show(false)")
  assert.equal(await outputs()[0].webContents.executeJavaScript("document.querySelector('canvas').hidden"),true)
  await run("api.call('blank')")
  await wait(painted)
  await run("api.call('stop')")
  assert.equal(outputs().length,0)
  const external=await run("selected().every(d=>!d.primary)")
  if(external)await assert.rejects(run("show(true)"),/grid/)
  for(const kind of ['line','grid','scene']){
    await run("show(true,'"+kind+"')")
    await wait(painted)
    if(kind==='grid'&&external){
      await assert.rejects(run("api.call('confirm',{route:'auto',lines:read(),x:97,y:100,edges:true})"),/2%/)
      await run("api.call('confirm',{route:'auto',lines:read(),x:98,y:102,edges:true})")
    }
    await run("api.call('stop')")
  }
  console.log('PASS 33 renders, 8 other views, 9 fixtures, scale, gap, clipping, preset, output, blank/restore, line, grid, fullscreen')
}
