const fs=require("node:fs"),vm=require("node:vm"),assert=require("node:assert/strict"),crypto=require("node:crypto");
const source=name=>fs.readFileSync("extension/"+name+".js","utf8");
const manifest=require("../extension/manifest.json");
const id=crypto.createHash("sha256").update(Buffer.from(manifest.key,"base64")).digest("hex").slice(0,32).replace(/./g,n=>String.fromCharCode(97+parseInt(n,16)));
const bridge=fs.readFileSync("src/Bridge.cs","utf8");
const edgeStoreId="knoffpfahhphklkganefnjnebcenelbh";
for(const extensionId of [id,edgeStoreId])
  assert.ok(bridge.includes("chrome-extension://"+extensionId+"/"),"Missing native messaging origin for "+extensionId);
const event={addListener(){}},log=[];
let enabled=true,offline=false,headers,click,menu,command;
const base="https://example.org/",tab={id:5,url:base+"a.pdf#page=8"};
const api={
 runtime:{onMessage:event,onInstalled:event,sendNativeMessage:async(name,obj)=>{assert.equal(name,"wave.manager");log.push(obj.open);if(offline)throw Error("offline");return true}},
 tabs:{onRemoved:event,query:async()=>[tab]},commands:{onCommand:{addListener(fn){command=fn}}},
 contextMenus:{onClicked:{addListener(fn){menu=fn}}},
 webRequest:{onBeforeRequest:event,onHeadersReceived:{addListener(fn,filter,flags){headers=fn;assert.ok(flags.includes("blocking"));}}},
 storage:{onChanged:event,local:{get:async()=>({capture:enabled})}}
};
const ctx=vm.createContext({URL,console,browser:api});
vm.runInContext(source("handoff"),ctx);vm.runInContext(source("background"),ctx);
(async()=>{
 const item={tabId:1,url:base+"get?id=77",type:"main_frame",method:"GET",statusCode:200};
 const request=(mime,extra={},attach=false)=>headers({...item,...extra,responseHeaders:[{name:"Content-Type",value:mime},{name:"Content-Disposition",value:attach?'attachment; filename="doc.pdf"':"inline"}]});
 for(const mime of ["application/pdf","text/html","video/mp4"])assert.equal(await request(mime),undefined);
 for(const opts of [{incognito:true},{method:"POST"},{tabId:-1},{statusCode:403},{url:"https://user:pw@x.org/archive.zip"}])assert.equal(await request("application/zip",opts),undefined);
 assert.equal(log.length,0);
 assert.ok((await request("application/pdf",{},true)).cancel);
 assert.ok((await request("application/octet-stream")).cancel);
 assert.ok((await request("application/x-msdownload")).cancel);
 assert.deepEqual(log.splice(0),[item.url,item.url,item.url]);
 enabled=false;assert.equal(await request("application/zip"),undefined);
 assert.equal(log.length,0);
 await command("wave-save");await menu({menuItemId:"wave-open",linkUrl:base+"archive.zip"},tab);
 assert.deepEqual(log.splice(0),[base+"a.pdf",base+"archive.zip"]);
 enabled=true;offline=true;assert.equal(await request("application/zip"),undefined);
 console.log("PASS inline PDF, attachments, binaries, opt-out, private, errors, POST, shortcut, menu, Chrome ID and fallback");
 for(const platform of ["browser","chrome"]){
   class Anchor{constructor(path,save){this.href=base+path;this.save=save;}getAttribute(){return this.href;}hasAttribute(n){return n==="href"||this.save;}}
   const calls=[];
   const test={URL,HTMLAnchorElement:Anchor,window:{addEventListener(type,fn){click=fn;}},[platform]:{storage:api.storage,runtime:{sendMessage:async msg=>{calls.push(msg.waveClick);return true}}}};
   vm.runInNewContext(source("download"),test);
   for(const [path,save,expect,opts] of [["setup.exe?x=1",false,true],["a.zip",false,true],["view.pdf",false,false],["view.pdf",true,true],["noext",true,true],["site",false,false],["file.exe",false,false,{ctrlKey:true}],["a.exe",false,false,{isTrusted:false}]]){
     let stopped=false;
     await click({isTrusted:true,button:0,composedPath:()=>[new Anchor(path,save)],preventDefault(){stopped=true},stopImmediatePropagation(){},...opts});
     assert.equal(stopped,expect);assert.deepEqual(calls.splice(0),expect?[base+path]:[]);
   }
   console.log("PASS "+platform+" direct link interception");
 }
})();

