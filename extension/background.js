const pdfTabs=new Map();
const urls=["https://*/*","http://*/*"];
function showPdfButton(tab){
  if(tab.incognito || !tab.url)return;
  const url=httpAddress(tab.url);
  if(!url || (!/\.pdf$/i.test(new URL(url).pathname) && httpAddress(pdfTabs.get(tab.id))!==url))return;
  pdfTabs.set(tab.id,url);
  pdfAction(tab.id,true);
  browser.pageAction.show(tab.id).catch(()=>{});
}
browser.tabs.onUpdated?.addListener((tabId,change,tab)=>{
  if(change.status==="complete"||change.url)showPdfButton(tab);
});
browser.tabs.onActivated?.addListener(({tabId})=>browser.tabs.get(tabId).then(showPdfButton).catch(()=>{}));
if(browser.pageAction){
  browser.pageAction.onClicked.addListener(async tab=>{
    if(tab.incognito)return;
    const url=httpAddress(tab.url);
    if(url && !await handOff(url,false))await browser.tabs.create({url:"akis://add/"+encodeURIComponent(url)});
  });
  browser.tabs.query({url:urls}).then(tabs=>tabs.forEach(showPdfButton)).catch(()=>{});
}
async function onHeaders({tabId,url,responseHeaders,incognito,method,statusCode,type}){
  if(tabId<0 || incognito || method!=="GET" || ![200,206,304].includes(statusCode) || !responseHeaders)return;
  const header=name=>responseHeaders.find(h=>h.name.toLowerCase()===name)?.value||"";
  const mime=header("content-type").split(";")[0].trim().toLowerCase();
  const attached=/^\s*attachment\b/i.test(header("content-disposition"));
  if(!attached && mime==="application/pdf"){
    if(type==="main_frame"){
      pdfTabs.set(tabId,url);
    }
    return;
  }
  if(statusCode!==200)return;
  const binary=/^application\/(octet-stream|x-msdownload|x-msdos-program|x-msi|vnd.microsoft.portable-executable|zip|x-zip-compressed|x-7z-compressed|x-rar-compressed|vnd.rar|gzip|x-tar|x-bzip2|x-xz|x-iso9660-image|vnd.android.package-archive)$/.test(mime);
  if(!attached && !binary)return;
  if(await handOff(url))return {cancel:true};
}
browser.webRequest.onHeadersReceived.addListener(onHeaders,{urls,types:["main_frame","sub_frame"]},["blocking","responseHeaders"]);
browser.webRequest.onBeforeRequest.addListener(({tabId,frameId,url,incognito,type})=>{
  if(tabId<0||incognito)return;
  if(type==="main_frame"){if(pdfTabs.delete(tabId))pdfAction(tabId,false);}
},{urls});
browser.tabs.onRemoved.addListener(id=>{pdfTabs.delete(id);});
browser.runtime.onMessage.addListener((msg,sender)=>{
  if(msg?.pdf!==undefined && !sender.tab)return Promise.resolve(pdfTabs.has(msg.pdf));
});
