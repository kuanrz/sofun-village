const {ipcRenderer:ipc,contextBridge}=require('electron')
contextBridge.exposeInMainWorld('api',{
  call:(action,data)=>ipc.invoke('desk',action,data),
  library:(action,data)=>ipc.invoke('desk','library',{action,data}),
  on:fn=>ipc.on('message',(_,type,data)=>fn(type,data))
})
