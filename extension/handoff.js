// Runs in the extension background, never on a web page.
const waveApi=globalThis.browser??chrome;
const pending=new Map();
function httpAddress(raw){
  try{
    const u=new URL(raw);
    if(!["https:","http:"].includes(u.protocol)||u.username||u.password||u.href.length>16384)return null;
    u.hash="";
    return u.href;
  }catch{return null;}
}
async function handOff(raw,automatic=true,site){
  const url=httpAddress(raw);
  if(!url)return false;
  if(automatic && (await waveApi.storage.local.get("capture")).capture===false)return false;
  if(pending.has(url))return pending.get(url);
  const task=waveApi.runtime.sendNativeMessage("wave.manager",site?{open:url,site}:{open:url})
    .then(response=>response===true).catch(()=>false).finally(()=>pending.delete(url));
  pending.set(url,task);
  return task;
}
waveApi.runtime.onMessage.addListener((message,sender,respond)=>{
  if(message?.waveManual){
    if(sender.tab?.incognito || sender.id!==waveApi.runtime.id)return;
    const site=typeof playlistSite==="function" ? playlistSite(sender.tab?.id??message.tabId,sender.tab?.id!=null?sender.frameId:null,message.waveManual) : undefined;
    handOff(message.waveManual,false,site).then(respond,()=>respond(false));
    return true;
  }
  if(!message?.waveClick || !sender.tab || sender.tab.incognito)return;
  handOff(message.waveClick).then(respond,()=>respond(false));
  return true;
});
waveApi.runtime.onInstalled.addListener(()=>{
  waveApi.contextMenus.create({id:"wave-open",title:"Wave ile indir",contexts:["link","image","audio","video","page"],
    documentUrlPatterns:["https://*/*","http://*/*"]});
});
waveApi.contextMenus.onClicked.addListener(async(info,tab)=>{
  if(info.menuItemId!=="wave-open"||!tab||tab.incognito)return;
  const url=httpAddress(info.linkUrl||info.srcUrl||info.pageUrl);
  if(url && !await handOff(url,false))await waveApi.tabs.create({url:"akis://add/"+encodeURIComponent(url)});
});
waveApi.commands.onCommand.addListener(async command=>{
  if(command!=="wave-save")return;
  const [tab]=await waveApi.tabs.query({active:true,currentWindow:true});
  if(!tab || tab.incognito)return;
  const url=httpAddress(tab.url);
  if(url && !await handOff(url,false))await waveApi.tabs.create({url:"akis://add/"+encodeURIComponent(url)});
});

async function pdfAction(tabId,active){
  if(!waveApi.action)return;
  const tr=waveApi.i18n.getUILanguage().startsWith("tr");
  await Promise.all([
    waveApi.action.setPopup({tabId,popup:active?"":"popup.html"}),
    waveApi.action.setTitle({tabId,title:active?(tr?"PDF’yi Wave ile indir":"Download PDF with Wave"):"Wave ile indir"}),
    waveApi.action.setBadgeText({tabId,text:active?"PDF":""})
  ]).catch(()=>{});
}

waveApi.action?.onClicked.addListener(async tab=>{
  if(tab.incognito)return;
  const url=httpAddress(tab.url);
  if(!url || await waveApi.action.getBadgeText({tabId:tab.id})!=="PDF")return;
  if(!await handOff(url,false))await waveApi.tabs.create({url:"akis://add/"+encodeURIComponent(url)});
});
