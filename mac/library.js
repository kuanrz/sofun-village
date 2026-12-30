// Classic renderer library UI. Uses only the trusted window.api bridge.
(()=>{
 const api=(action,data)=>window.api.library(action,data), esc=s=>String(s).replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
 let shade=null, rows=[], selected=null;
 function close(){shade?.remove();shade=null;}
 function say(msg){window.desk?.error?.(msg);}
 function frame(){
  if(shade)return shade.querySelector('input')?.focus();
  shade=document.createElement('div');shade.className='sv-library-shade';shade.innerHTML=`<section class="sv-library" role="dialog" aria-modal="true" aria-labelledby="sv-lib-title"><header><div><h2 id="sv-lib-title">Saved setups</h2><p>Choose a room to preview or manage your setups.</p></div><button type="button" aria-label="Close library">×</button></header><div class="sv-lib-body"><div class="sv-lib-list" role="listbox" aria-label="Saved setups"></div><div class="sv-lib-detail"><h2 class="sv-lib-name">No saved setups</h2><p class="sv-lib-info">Save a setup to see it here.</p><div class="sv-lib-actions"><button data-action="save">Save current</button><button data-action="duplicate">Duplicate</button><button data-action="rename">Rename</button><button data-action="favorite">Favourite</button><button data-action="delete">Delete</button><button data-action="import">Import setup</button><button data-action="export">Export setup</button><button data-action="importRoom">Open room file</button><button data-action="exportRoom">Save room file</button><button data-action="picture">Import picture</button></div></div></div><footer><button class="primary" data-action="load">Load in preview</button><button data-action="close">Close</button></footer><p class="sv-lib-status" aria-live="polite"></p></section>`;
  document.body.append(shade);shade.querySelector('header button').onclick=close;shade.querySelector('[data-action=close]').onclick=close;shade.addEventListener('keydown',e=>{if(e.key==='Escape')close();});return shade;
 }
 function current(){return window.desk.read();}
 async function refresh(){rows=await api('list');const root=shade.querySelector('.sv-lib-list');root.replaceChildren();for(const item of rows){const b=document.createElement('button');b.type='button';b.className='sv-lib-row'+(item.name===selected?' selected':'');b.setAttribute('role','option');b.setAttribute('aria-selected',item.name===selected?'true':'false');b.textContent=(item.favourite?'★  ':'')+item.name;b.onclick=()=>choose(item.name);root.append(b);}if(!selected||!rows.some(x=>x.name===selected))selected=rows[0]?.name||null;choose(selected,true);}
 function choose(name,rerender=true){selected=name;const item=rows.find(x=>x.name===name);if(rerender){const root=shade.querySelector('.sv-lib-list');[...root.children].forEach(b=>{const n=b.textContent.replace(/^★  /,'');b.classList.toggle('selected',n===name);b.setAttribute('aria-selected',n===name?'true':'false');});}shade.querySelector('.sv-lib-name').textContent=item?.name||'No saved setups';shade.querySelector('.sv-lib-info').textContent=item?`${item.lines[4]} × ${item.lines[5]} m · ${item.lines[7]} m range · ${item.lines[14]} figures`:'Save a setup to see it here.';shade.querySelector('[data-action=load]').disabled=!item;for(const a of ['rename','favorite','delete','export'])shade.querySelector(`[data-action=${a}]`).disabled=!item;shade.querySelector('[data-action=favorite]').textContent=item?.favourite?'Unfavourite':'Favourite';}
 async function run(action,data){try{return await api(action,data);}catch(e){shade.querySelector('.sv-lib-status').textContent=e.message||'Library action failed.';return undefined;}}
 async function ask(label,value=''){return new Promise(resolve=>{
   const d=document.createElement('dialog')
   d.innerHTML='<form method="dialog"><label><span></span><input maxlength="40" required></label><button class="primary" value="ok">Save</button><button value="cancel" formnovalidate>Cancel</button></form>'
   d.querySelector('span').textContent=label
   const input=d.querySelector('input');input.value=value
   d.onclose=()=>{resolve(d.returnValue==='ok'?input.value.trim():null);d.remove()}
   document.body.append(d);d.showModal();input.select()
 })}
 async function click(e){const action=e.target.closest('[data-action]')?.dataset.action;if(!action)return;const item=rows.find(x=>x.name===selected);try{
   if(action==='load'&&item){window.stage.validate(item.lines);window.desk.load(item.lines);close();return;}
   if(action==='save'){const lines=current(),name=await ask('Setup name (1–40 characters):',lines[26]||'My setup');if(name===null)return;if(rows.some(x=>x.name.toLowerCase()===name.toLowerCase())&&!confirm('Replace this saved setup?'))return;await run('save',{name,lines});selected=name;}
   if(action==='duplicate'&&item){const name=await ask('Copy name',item.name.slice(0,35)+' copy');if(!name)return;if(rows.some(x=>x.name.toLowerCase()===name.toLowerCase()))throw Error('Choose a different name.');await run('save',{name,lines:item.lines});selected=name;}
   if(action==='rename'&&item){const name=await ask('New setup name:',item.name);if(name===null)return;selected=await run('rename',{name:item.name,next:name});}
   if(action==='favorite'&&item)await run('favorite',{name:item.name});
   if(action==='delete'&&item){if(!confirm(`Delete “${item.name}”?`))return;await run('delete',{name:item.name});selected=null;}
   if(action==='export'&&item&&(!['4','5'].includes(item.lines[2])||confirm('This export includes the picture or private reference crop. Share only with approved recipients.')))await run('export',{name:item.name,lines:item.lines});
   if(action==='exportRoom'){const result=await run('exportRoom',{lines:current()});if(result)shade.querySelector('.sv-lib-status').textContent='Room measurements exported.';}
   if(action==='import'||action==='importRoom'){const result=await run(action==='importRoom'?'importRoom':'import');if(result){if(action==='importRoom'){const lines=current();lines.splice(4,3,...result);window.stage.validate(lines);await window.api.call('invalidate');window.desk.load(lines);close();return;}selected=result.name;}}
   if(action==='picture'){const result=await run('importImage');if(result){window.desk.setImage?.(result);shade.querySelector('.sv-lib-status').textContent='Custom picture imported. Save the setup to keep it.';}}
   if(action!=='picture')await refresh();
  }catch(err){if(shade)shade.querySelector('.sv-lib-status').textContent=err.message;else say(err.message);}}
 async function save(lines){return api('autosave',{lines});}
 async function resume(){const lines=await api('resume');if(lines)window.desk.load(lines);return lines;}
 async function images(lines){return api('images',{lines});}
 async function open(){frame();shade.querySelector('.sv-lib-body').onclick=click;await refresh();}
 window.lib={open,resume,save,images};
})();
