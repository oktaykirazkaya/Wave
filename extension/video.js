const dismissed=new WeakMap();
const playlists=new Map();
function remember(raw,verified=false){
  try{
    const url=new URL(raw);
    if(!/^https?:$/.test(url.protocol)||url.username||url.password||!verified&&!/[.](m3u8|mpd)$/i.test(url.pathname))return;
    playlists.delete(url.href);
    playlists.set(url.href,Date.now());
    if(playlists.size>24)playlists.delete(playlists.keys().next().value);
  }catch{}
}
if(globalThis.PerformanceObserver){
  new PerformanceObserver(list=>list.getEntries().forEach(entry=>remember(entry.name)))
    .observe({type:"resource",buffered:true});
}
const assigned=new WeakMap();
let shadowVideos=[],nextSearch=0;
function videos(){
  if(Date.now()>=nextSearch && document.querySelectorAll){
    nextSearch=Date.now()+2500;
    shadowVideos=[];
    const visit=root=>{
      for(const element of root.querySelectorAll("*")){
        if(!element.shadowRoot)continue;
        shadowVideos.push(...element.shadowRoot.querySelectorAll("video"));
        visit(element.shadowRoot);
      }
    };
    visit(document);
  }
  return [...document.querySelectorAll?.("video")||[],...shadowVideos.filter(v=>v.isConnected)];
}
function direct(video) {
  if (video.mediaKeys || video.srcObject) return null;
  const watch = youtubeVideo(globalThis.location?.href);
  if (watch) {
    if (video.closest?.("ytd-thumbnail, ytd-video-preview, #inline-preview-player, ytd-reel-video-renderer:not([is-active])")) return null;
    if (document.querySelector?.("#movie_player video") && !video.closest?.("#movie_player")) return null;
    return watch;
  }
  const src = video.currentSrc || video.src || video.querySelector("source[src]")?.src;
  if(src?.startsWith("blob:")){
    const prior=assigned.get(video);
    if(prior?.src===src){
      const old=new URL(prior.url);
      const updated=[...playlists.keys()].reverse().find(raw=>{
        const next=new URL(raw);
        return next.origin===old.origin && next.pathname===old.pathname;
      });
      if(updated)prior.url=updated;
      return prior.url;
    }
    const all=videos();
    const active=all.filter(v=>
      (v.currentSrc||v.src)?.startsWith("blob:") && !v.mediaKeys && !v.paused);
    if(active.length && (active.length!==1||active[0]!==video))return null;
    if(!active.length && all.length!==1)return null;
    const recent=[...playlists].reverse().filter(([,time])=>Date.now()-time<60000);
    if(!recent.length)return null;
    const url=recent.find(([u])=>/\/(master|manifest|playlist)\.(m3u8|mpd|txt)/i.test(u))?.[0]||recent[0][0];
    assigned.set(video,{src,url});
    return url;
  }
  if (!src || !/^https?:\/\//i.test(src)) return null;
  const url = new URL(src);
  if (url.username || url.password || /\.(m4s|ism)$/i.test(url.pathname)) return null;
  return url.href;
}

const buttons = new Map();
function playerSource(video){
  const address=direct(video);
  if(address)return address;
  if(video.mediaKeys || video.srcObject || video.readyState<2 || youtubeVideo(globalThis.location?.href))return null;
  return video.currentSrc?.startsWith("blob:") ? video.currentSrc : null;
}
const tr = (globalThis.browser ?? chrome).i18n?.getUILanguage().startsWith("tr") ?? true;
function scan() {
  for (const [video, {host}] of buttons) {
    const current=video.isConnected && playerSource(video);
    if (!current || dismissed.get(video)===current) {
      host.remove();
      buttons.delete(video);
    }
  }
  for (const video of videos()) {
    const src = playerSource(video);
    if (!src || dismissed.get(video)===src) continue;
    dismissed.delete(video);
    let host = buttons.get(video)?.host;
    if (!host) {
      host = document.createElement("div");
      host.style.cssText = "all:initial;position:fixed;z-index:2147483646";
      const root = host.attachShadow({mode:"closed"});
      const link = document.createElement("a");
      link.textContent = tr?"↓  Videoyu Wave ile indir":"↓  Download video with Wave";
      host.setAttribute("aria-label",link.textContent);
      link.style.cssText = "border:1px solid #ffffff42;background:#162337ed;color:white;cursor:pointer;padding:9px 14px;border-radius:9px;font:600 14px Segoe UI,sans-serif;box-shadow:0 3px 12px #14185340";
      let busy=false, fallback=null;
      link.onclick = async event => {
        const address = direct(video);
        if (!event.isTrusted || !address) { event.preventDefault(); return; }
        event.stopPropagation();
        if(fallback===address)return;
        event.preventDefault();
        if(busy)return;
        busy=true;
        try{
          const api=globalThis.browser??chrome;
          const opened=await api.runtime.sendMessage({waveManual:address});
          if(!opened)throw Error();
          link.title=tr?"Wave’e gönderildi":"Sent to Wave";
        }catch{
          fallback=address;
          link.title=tr?"Wave bağlantısı kurulamadı. Tekrar tıkla.":"Wave unavailable. Click again to open via link.";
          link.textContent=tr?"Tekrar dene":"Retry";
        }finally{busy=false;}
      
      };
      link.style.textDecoration="none";
      link.style.cssText+=";display:block;padding:10px 34px 10px 12px;white-space:nowrap";
      const close=document.createElement("button");
      close.type="button";
      close.textContent="×";
      close.title=tr?"Bu video için gizle":"Hide for this video";
      close.setAttribute("aria-label",close.title);
      close.style.cssText="position:absolute;right:3px;top:2px;border:none;background:transparent;color:white;font:20px/26px Segoe UI,sans-serif;width:28px;height:28px;padding:0;cursor:pointer";
      close.onclick=event=>{
        event.preventDefault();event.stopPropagation();
        dismissed.set(video,playerSource(video));host.remove();buttons.delete(video);
      };
      root.append(link,close);
      document.documentElement.append(host);
      buttons.set(video,{host,link,retry:address=>fallback===address});
    }
    const target=document.fullscreenElement || document.documentElement;
    if (host.parentNode!==target && target!==video) target.append(host);
    const {link}=buttons.get(video);
    const unresolved=src.startsWith("blob:");
    const href="akis://add/"+encodeURIComponent(src);
    if(unresolved)link.removeAttribute("href");
    else if(link.getAttribute("href")!==href)link.href=href;
    const player=video.closest("#movie_player");
    const r=(player||video).getBoundingClientRect();
    const x=Math.max(4,Math.round(r.left+8)), y=Math.max(8,Math.round(r.top+10));
    const compact=r.width<258 || innerWidth<258;
    if(!buttons.get(video).retry(src))buttons.get(video).link.textContent=compact?(tr?"↓ Wave ile indir":"↓ Download"):(tr?"↓  Videoyu Wave ile indir":"↓  Download video with Wave");
    if(unresolved){
      link.textContent=tr?"Wave · Kaynak yok":"Wave · No source";
      link.title=tr?"Video algılandı, indirme adresi bulunamadı.":"Video detected, no download URL found.";
      link.style.cursor="default";
    }else if(link.style.cursor==="default"){
      link.title="";
      link.style.cursor="pointer";
    }
    host.setAttribute("aria-label",link.textContent);
    const visible=video.getClientRects().length>0 && getComputedStyle(video).visibility==="visible" && r.width>=170 && r.height>=90 && x+(compact?155:222)<Math.min(innerWidth,r.right) && r.bottom>y+42 && y+42<innerHeight;
    host.style.display=visible?"block":"none";
    host.style.left=x+"px";host.style.top=y+"px";
  }
}
function pageLinks(){
  const links=new Set();
  for(const a of document.querySelectorAll("a[href],area[href]")){
    try{
      const u=new URL(a.href);
      u.hash="";
      if(/^https?:$/.test(u.protocol)&&!u.username&&!u.password&&u.href.length<=16384&&u.href!==location.href.split("#")[0])
        links.add(u.href);
    }catch{}
  }
  return [...links];
}
(globalThis.browser ?? chrome).runtime.onMessage.addListener((msg, _, reply) => {
  if(msg==="pageLinks" && window===top){reply(pageLinks());return;}
  if(msg?.wavePlaylist){remember(msg.wavePlaylist,true);schedule();}
  if (msg === "list" && window === top)
    reply([...new Set(videos().map(direct).filter(Boolean))]);
});
let queued=false;
function schedule(){if(!queued){queued=true;requestAnimationFrame(()=>{queued=false;scan();});}}
for(const event of ["scroll","resize","fullscreenchange","yt-navigate-finish","popstate"])globalThis.addEventListener?.(event,schedule,true);
setInterval(()=>{ if(!document.hidden) scan(); },350);
document.addEventListener("loadedmetadata",scan,true);
document.addEventListener("playing",schedule,true);
if(document.documentElement)scan();
// A player may start fetching before the content script is ready.
(globalThis.browser??chrome).runtime.sendMessage?.({waveFrame:true}).then(items=>{
  for(const url of items||[])remember(url,true);
  if(items?.length)schedule();
}).catch(()=>{});

