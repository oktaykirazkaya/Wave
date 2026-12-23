// Keep recent media in memory, scoped to the tab and requesting frame.
const mediaByTab=new Map();
const mediaFilter={urls:["https://*/*","http://*/*"]};
// Only retain origins actually sent by the player. Never copy cookies or page paths.
const requestSites=new Map();
function siteOnly(value){
  const safe=httpAddress(value);
  return safe ? new URL(safe).origin : undefined;
}
waveApi.webRequest.onBeforeSendHeaders.addListener(d=>{
  if(d.incognito||d.tabId<0||d.method!=="GET")return;
  const header=name=>d.requestHeaders?.find(h=>h.name.toLowerCase()===name)?.value;
  const origin=siteOnly(header("origin")),referer=siteOnly(header("referer"));
  requestSites.delete(d.requestId);
  if(!origin&&!referer)return;
  requestSites.set(d.requestId,{origin,referer});
  if(requestSites.size>512)requestSites.delete(requestSites.keys().next().value);
},mediaFilter,waveApi.webRequest.OnBeforeSendHeadersOptions?.EXTRA_HEADERS?["requestHeaders","extraHeaders"]:["requestHeaders"]);
waveApi.webRequest.onErrorOccurred.addListener(d=>requestSites.delete(d.requestId),mediaFilter);
waveApi.webRequest.onCompleted.addListener(d=>requestSites.delete(d.requestId),mediaFilter);
function playlistSite(tabId,frameId,url){
  const frames=mediaByTab.get(tabId);
  if(!frames)return;
  const items=frameId==null?[...frames.values()].flat():frames.get(frameId)||[];
  const item=items.find(x=>x.url===url);
  if(item)return {...item.site,playlist:item.playlist};
}
waveApi.webRequest.onBeforeRequest.addListener(({tabId,frameId,type})=>{
  if(type==="main_frame")mediaByTab.delete(tabId);
  else mediaByTab.get(tabId)?.delete(frameId);
},{...mediaFilter,types:["main_frame","sub_frame"]});
waveApi.tabs.onRemoved.addListener(id=>mediaByTab.delete(id));

waveApi.webRequest.onHeadersReceived.addListener(d=>{
  const site=requestSites.get(d.requestId);
  requestSites.delete(d.requestId);
  if(d.tabId<0||d.frameId<0||d.incognito||d.method!=="GET"||![200,206,304].includes(d.statusCode))return;
  const mime=d.responseHeaders?.find(h=>h.name.toLowerCase()==="content-type")?.value?.split(";")[0].trim().toLowerCase();
  const url=httpAddress(d.url);
  if(!url)return;
  const path=new URL(url).pathname;
  const playlist=/\.(m3u8|mpd)$/i.test(path) || /\/hls\/(?:.*\/)?(master|playlist|index)\.txt$/i.test(path) ||
    /^(application\/(vnd\.apple\.mpegurl|x-mpegurl|mpegurl|dash\+xml)|audio\/(x-)?mpegurl)$/.test(mime);
  if(!playlist && !(d.type==="media" && /^video\/(mp4|webm|ogg|quicktime)$/.test(mime) && !/\.(m4s|ts|cmfv)$/i.test(path)))return;
  let frames=mediaByTab.get(d.tabId);
  if(!frames)mediaByTab.set(d.tabId,frames=new Map());
  const old=frames.get(d.frameId)||[];
  frames.set(d.frameId,[{url,playlist,site,time:Date.now()},...old.filter(x=>x.url!==url)].slice(0,12));
  if(playlist)waveApi.tabs.sendMessage(d.tabId,{wavePlaylist:url},{frameId:d.frameId}).catch(()=>{});
},mediaFilter,["responseHeaders"]);

waveApi.runtime.onMessage.addListener((msg,sender,reply)=>{
  if(msg?.streams!==undefined && !sender.tab){
    const entries=[...(mediaByTab.get(msg.streams)?.values()||[])].flat();
    reply(entries.sort((a,b)=>b.time-a.time).slice(0,12).map(x=>x.url));
  }
  if(msg?.waveFrame && sender.tab && !sender.tab.incognito){
    const items=mediaByTab.get(sender.tab.id)?.get(sender.frameId)||[];
    reply(items.filter(x=>x.playlist && Date.now()-x.time<60000).reverse().map(x=>x.url));
  }
});
