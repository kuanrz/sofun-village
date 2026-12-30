const fs = require('node:fs/promises');
const path = require('node:path');
const crypto = require('node:crypto');
const zlib = require('node:zlib');
const { dialog, app } = require('electron');

// Native, dependency-free ZIP support for the Windows-compatible .spectre format.
const crcTable = (()=>{const t=new Uint32Array(256);for(let n=0;n<256;n++){let c=n;for(let k=0;k<8;k++)c=(c&1)?0xedb88320^(c>>>1):c>>>1;t[n]=c>>>0;}return t;})();
function crc(b){let c=0xffffffff;for(const x of b)c=crcTable[(c^x)&255]^(c>>>8);return (c^0xffffffff)>>>0;}
function zip(files){const locals=[],centrals=[];let offset=0;for(const [name,data] of Object.entries(files)){const n=Buffer.from(name),raw=Buffer.from(data),packed=zlib.deflateRawSync(raw),sum=crc(raw),h=Buffer.alloc(30);h.writeUInt32LE(0x04034b50);h.writeUInt16LE(20,4);h.writeUInt16LE(0x800,6);h.writeUInt16LE(8,8);h.writeUInt32LE(sum,14);h.writeUInt32LE(packed.length,18);h.writeUInt32LE(raw.length,22);h.writeUInt16LE(n.length,26);locals.push(h,n,packed);const c=Buffer.alloc(46);c.writeUInt32LE(0x02014b50);c.writeUInt16LE(20,4);c.writeUInt16LE(20,6);c.writeUInt16LE(0x800,8);c.writeUInt16LE(8,10);c.writeUInt32LE(sum,16);c.writeUInt32LE(packed.length,20);c.writeUInt32LE(raw.length,24);c.writeUInt16LE(n.length,28);c.writeUInt32LE(offset,42);centrals.push(c,n);offset+=h.length+n.length+packed.length;}const central=Buffer.concat(centrals),end=Buffer.alloc(22);end.writeUInt32LE(0x06054b50);end.writeUInt16LE(Object.keys(files).length,8);end.writeUInt16LE(Object.keys(files).length,10);end.writeUInt32LE(central.length,12);end.writeUInt32LE(offset,16);return Buffer.concat([...locals,central,end]);}
function unzip(buf){const out=Object.create(null);let p=0;while(p+4<=buf.length&&buf.readUInt32LE(p)===0x04034b50){const method=buf.readUInt16LE(p+8),size=buf.readUInt32LE(p+18),nl=buf.readUInt16LE(p+26),el=buf.readUInt16LE(p+28),name=buf.subarray(p+30,p+30+nl).toString('utf8'),start=p+30+nl+el,packed=buf.subarray(start,start+size);if(!['setup.txt','picture.img'].includes(name)||out[name]||start+size>buf.length||method!==8||size>35*1024*1024||name.includes('/')||name.includes('\\'))throw Error('Invalid preset archive');out[name]=zlib.inflateRawSync(packed,{maxOutputLength:name==='setup.txt'?65536:32*1024*1024});if(crc(out[name])!==buf.readUInt32LE(p+14))throw Error('Damaged archive');p=start+size;}return out;}
function checkImage(b){
 if(!b||b.length>32*1024*1024||!(b.readUInt16BE(0)===0xffd8||b.readUInt32BE(0)===0x89504e47))throw Error('Choose a PNG or JPEG up to 32 MB.')
 const {width,height}=require('electron').nativeImage.createFromBuffer(b).getSize()
 if(!width||!height||width*height>16000000)throw Error('Choose a valid image up to 16 megapixels.')
}
const validLines = a => {if(!Array.isArray(a)||a.length!==33||a[0]!=='SV9'||a.some(x=>typeof x!=='string'||x.length>1200||x.includes('\0')||x.includes('\r')||x.includes('\n'))||(a[2]==='5'&&!/^[A-F0-9]{64}$/.test(a[24])))throw Error('Invalid SPECTRE setup');return a;};
module.exports = win => async (action,data={}) => {
 const root=path.join(app.getPath('userData'),'library'),presets=path.join(root,'presets'),pictures=path.join(root,'pictures'),resume=path.join(root,'resume.txt'),backup=path.join(root,'resume.bak');
 const ensure=()=>Promise.all([fs.mkdir(presets,{recursive:true}),fs.mkdir(pictures,{recursive:true})]);
 const safe=s=>{s=String(s||'').trim();if(!s||s.length>40||/[<>:"/\\|?*\x00-\x1f]/.test(s)||s.endsWith('.'))throw Error('Use a name of 1 to 40 valid characters.');return s;};
 const file=n=>path.join(presets,'p-'+safe(n)+'.txt');
 const digest=b=>crypto.createHash('sha256').update(b).digest('hex').toUpperCase();
 const history=path.join(root,'history')
 async function preserve(f){
   if(path.dirname(f)!==presets&&f!==resume)return
   const dir=path.join(history,path.basename(f))
   try{
     await fs.access(f)
     await fs.mkdir(dir,{recursive:true})
     await fs.copyFile(f,path.join(dir,Date.now()+'-'+crypto.randomUUID()+'.txt'))
     const versions=(await fs.readdir(dir)).filter(n=>/^\d+-[a-f0-9-]+\.txt$/.test(n)).sort().reverse()
     for(const name of versions.slice(12))await fs.rm(path.join(dir,name),{force:true})
   }catch(e){if(e.code!=='ENOENT')throw e}
 }
 const atomic=async(f,b)=>{await preserve(f);const t=f+'.'+crypto.randomBytes(6).toString('hex')+'.tmp';try{await fs.writeFile(t,b);await fs.rename(t,f);}finally{await fs.rm(t,{force:true});}};
 await ensure();
 if(action==='history'){
   await fs.mkdir(history,{recursive:true})
   const result=[]
   for(const dir of await fs.readdir(history)){
     for(const name of await fs.readdir(path.join(history,dir))){
       try{
         const lines=validLines((await fs.readFile(path.join(history,dir,name),'utf8')).split(/\r?\n/))
         result.push({date:Number(name.split('-')[0]),label:dir==='resume.txt'?'Last setup':dir.slice(2,-4),lines})
       }catch{}
     }
   }
   return result.sort((a,b)=>b.date-a.date)
 }
 if(action==='list'){const names=(await fs.readdir(presets)).filter(n=>/^p-.+\.txt$/.test(n));const items=[];for(const n of names){try{const lines=validLines((await fs.readFile(path.join(presets,n),'utf8')).split(/\r?\n/));items.push({name:n.slice(2,-4),lines,favourite:lines[32]==='1'});}catch{}}return items.sort((a,b)=>Number(b.favourite)-Number(a.favourite)||a.name.localeCompare(b.name));}
 if(action==='save'){const lines=validLines(data.lines),name=safe(data.name||lines[26]);lines[26]=name;await atomic(file(name),lines.join('\n'));return {name,lines};}
 if(action==='delete'){await preserve(file(data.name));await fs.rm(file(data.name));return true;}
 if(action==='favorite'){const f=file(data.name),a=validLines((await fs.readFile(f,'utf8')).split(/\r?\n/));a[32]=a[32]==='1'?'0':'1';await atomic(f,a.join('\n'));return a[32]==='1';}
 if(action==='rename'){const old=file(data.name),name=safe(data.next),dest=file(name);try{await fs.access(dest);throw Error('That name is already in use.');}catch(e){if(e.code!=='ENOENT')throw e;}const a=validLines((await fs.readFile(old,'utf8')).split(/\r?\n/));a[26]=name;await atomic(dest,a.join('\n'));await preserve(old);await fs.rm(old);return name;}
 if(action==='export'){const a=validLines(data.lines),name=safe(data.name||a[26]);
 let crop
 if(a[2]==='4'){
   const source=await fs.readFile(path.join(app.getPath('userData'),'local-packs','figure11-reference.jpg'))
   if(digest(source)!=='44EDB2D88C19087A8CAF10A8E156C3FBCBF4661AE848ACDDAFC112B337BC2D08')throw Error('Private reference unavailable.')
   crop=require('electron').nativeImage.createFromBuffer(source).crop({x:396,y:720,width:89,height:230}).toPNG()
   a[2]='5';a[24]=digest(crop)
 }
 let files={'setup.txt':Buffer.from(a.join('\n'),'utf8')};if(a[2]==='5'){const img=crop||await fs.readFile(path.join(pictures,a[24]+'.img'));if(digest(img)!==a[24])throw Error('Custom picture is missing or changed.');files['picture.img']=img;}const d=await dialog.showSaveDialog(win,{title:'Export SPECTRE setup',defaultPath:name+'.spectre',filters:[{name:'SPECTRE preset',extensions:['spectre']}]});if(d.canceled)return null;await atomic(d.filePath,zip(files));return d.filePath;}
 if(action==='import'){const d=await dialog.showOpenDialog(win,{title:'Import SPECTRE setup',properties:['openFile'],filters:[{name:'SPECTRE preset',extensions:['spectre']}]});if(d.canceled)return null;if((await fs.stat(d.filePaths[0])).size>35*1024*1024)throw Error('Archive too large');const entries=unzip(await fs.readFile(d.filePaths[0]));if(!entries['setup.txt']||Object.keys(entries).length>(entries['picture.img']?2:1))throw Error('Invalid preset archive');const a=entries['setup.txt'].toString('utf8').split('\n')
 if(a[0]==='SV5'&&a.length===27){a.push('0');a[0]='SV6'}
 if(a[0]==='SV6'&&a.length===28){a.push('0');a[0]='SV7'}
 if(a[0]==='SV7'&&a.length===29){a.push(a[25]);a[0]='SV8'}
 if(a[0]==='SV8'&&a.length===30){a.push('0','0','0');a[0]='SV9'}
 validLines(a);if(a[2]==='5'){const img=entries['picture.img'];checkImage(img);if(!img||img.length>32*1024*1024||digest(img)!==a[24])throw Error('Custom picture is missing or invalid.');await atomic(path.join(pictures,a[24]+'.img'),img);}let name=safe(a[26]),base=name,i=2;while(true){try{await fs.access(file(name));name=base.slice(0,40-String(i).length-3)+' ('+i+++')';}catch(e){if(e.code==='ENOENT')break;throw e;}}a[26]=name;await atomic(file(name),a.join('\n'));return {name,lines:a};}
 if(action==='backup'){try{return validLines((await fs.readFile(backup,'utf8')).split(/\r?\n/))}catch{return null}}
 if(action==='resume'){for(const f of [resume,backup])try{return validLines((await fs.readFile(f,'utf8')).split(/\r?\n/));}catch{}return null;}
 if(action==='autosave'){const a=validLines(data.lines);try{await fs.copyFile(resume,backup);}catch{}await atomic(resume,a.join('\n'));return true;}
 if(action==='images'){const a=data.lines;if(!Array.isArray(a)||a[2]!=='5'||! /^[A-F0-9]{64}$/.test(a[24]))return {};try{const b=await fs.readFile(path.join(pictures,a[24]+'.img'));if(digest(b)!==a[24])return {};const mime=b[0]===0x89?'image/png':'image/jpeg';return {custom:`data:${mime};base64,${b.toString('base64')}`};}catch{return {};}}
 if(action==='importImage'){const d=await dialog.showOpenDialog(win,{title:'Choose custom image',properties:['openFile'],filters:[{name:'PNG or JPEG',extensions:['png','jpg','jpeg']}]});if(d.canceled)return null;if((await fs.stat(d.filePaths[0])).size>32*1024*1024)throw Error('Picture too large');const b=await fs.readFile(d.filePaths[0]);if(b.length>32*1024*1024)throw Error('Choose an image up to 32 MB.');checkImage(b);const id=digest(b);await atomic(path.join(pictures,id+'.img'),b);return {id,dataUrl:`data:${b[0]===0x89?'image/png':'image/jpeg'};base64,${b.toString('base64')}`};}
 if(action==='exportRoom'){const a=validLines(data.lines);const d=await dialog.showSaveDialog(win,{title:'Export room measurements',defaultPath:'Shed.spectre',filters:[{name:'SPECTRE room',extensions:['spectre']}]});if(d.canceled)return null;await atomic(d.filePath,['SPECTRE-ROOM-1',...a.slice(4,7)].join('\n'));return d.filePath;}
 if(action==='importRoom'){const d=await dialog.showOpenDialog(win,{title:'Import room measurements',properties:['openFile'],filters:[{name:'SPECTRE room',extensions:['spectre']}]});if(d.canceled)return null;const raw=await fs.readFile(d.filePaths[0],'utf8');if(Buffer.byteLength(raw)>1024)throw Error('Select a valid SPECTRE room file.');const parts=raw.replace(/^\uFEFF/,'').replace(/\r\n/g,'\n').split('\n');if(parts.at(-1)==='')parts.pop();if(parts.length!==4||parts[0]!=='SPECTRE-ROOM-1'||parts.slice(1).some(x=>!/^\d{1,3}(?:\.\d{1,16})?$/.test(x)||+x<.1||+x>500))throw Error('Select a valid SPECTRE room file.');return parts.slice(1);}
 throw Error('Unknown library action');
};
