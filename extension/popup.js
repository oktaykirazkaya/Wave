async function show() {
  const api = globalThis.browser ?? chrome;
  function connect(link,url){
    link.addEventListener("click",async event=>{
      event.preventDefault();
      try{
        if(await api.runtime.sendMessage({waveManual:url,tabId:tab.id})){window.close();return;}
      }catch{}
      document.querySelector("small").textContent=t("Wave bağlantısı kurulamadı. Tekrar tıkla.","Wave unavailable. Click again to retry.");
    },{once:true});
  }
  const version=document.createElement("span");
  version.textContent="v"+api.runtime.getManifest().version;
  version.style.cssText="margin-left:auto;font-size:13px;font-weight:500;opacity:.8";
  document.querySelector("h2").append(version);
  const t=(a,b)=>api.i18n.getUILanguage().startsWith("tr")?a:b;
  document.querySelector("#list").textContent=t("Video bulunamadı. Videoyu oynatmayı dene.","No video found. Try playing it first.");
  document.querySelector("small").textContent=t("Wave’de Tarayıcıyı bağla seçeneğini etkinleştir.","Enable Connect browser in Wave.");
  {
    const label=document.createElement("label"),toggle=document.createElement("input");toggle.type="checkbox";toggle.checked=(await api.storage.local.get("capture")).capture!==false;
    toggle.onchange=()=>api.storage.local.set({capture:toggle.checked});label.append(toggle,t(" İndirmeleri Wave ile yakala"," Capture downloads with Wave"));document.querySelector("h2").after(label);
  }
  const [tab] = await api.tabs.query({active:true,currentWindow:true});
  const watch=youtubeVideo(tab.url);
  const pdf=/\.pdf(?:$|[?#])/i.test(tab.url)||/\.pdf(?:$|\s)/i.test(tab.title||"")||(api.runtime.getBrowserInfo && await api.runtime.sendMessage({pdf:tab.id}).catch(()=>false));
  if(!watch && /^https?:\/\//i.test(tab.url) && !tab.incognito){
    const wave=document.createElement("a");
    wave.href="akis://add/"+encodeURIComponent(tab.url);
    wave.target="_blank";connect(wave,tab.url);
    wave.textContent=pdf?t("PDF’yi Wave ile indir","Download PDF with Wave"):t("Açık adresi Wave ile indir","Download current URL with Wave");
    document.querySelector("small").before(wave);
    document.querySelector("small").textContent=t("Açık dosya için Alt+Shift+W. Bağlantılarda sağ tık → Wave ile indir.","Press Alt+Shift+W for the current file or right-click a link and choose Wave ile indir.");
    if(pdf){document.querySelector("#list").textContent=tab.title||"PDF";return;}
  }
  const urls = watch ? [watch] : [...new Set([...(await api.tabs.sendMessage(tab.id,"list",{frameId:0}).catch(()=>[])||[]),...(await api.runtime.sendMessage({streams:tab.id}).catch(()=>[])||[])])];
  if (!urls?.length) return;
  const list = document.querySelector("#list");
  list.textContent=watch ? (tab.title || "YouTube").replace(/ - YouTube$/,"") : t("Videoyu Wave’a gönder","Send video to Wave");
  for (const [i,url] of urls.entries()) {
    const a=document.createElement("a");
    a.href="akis://add/"+encodeURIComponent(url);
    a.target="_blank";connect(a,url);
    a.textContent=watch?t("↓  Videoyu Wave ile indir","↓  Download video with Wave"):"↓  "+(new URL(url).pathname.split("/").pop() || "Video "+(i+1));
    list.append(a);
  }
}
show().catch(()=>{});
