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
  if(!tab.incognito && /^https?:/.test(tab.url))linkPicker(api,tab.id,t);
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

function linkPicker(api,tabId,t){
  const section=document.createElement("section");
  const add=(tag,text="")=>{
    const node=document.createElement(tag);
    node.textContent=text;section.append(node);return node;
  };
  const toggle=add("button",t("Sayfadaki bağlantılar","Page links"));
  toggle.className="secondary";
  document.querySelector("small").before(section);
  toggle.onclick=async()=>{
    if(section.children.length>1){
      section.replaceChildren(toggle);return;
    }
    toggle.disabled=true;
    const links=await api.tabs.sendMessage(tabId,"pageLinks",{frameId:0}).catch(()=>null);
    toggle.disabled=false;
    if(!links?.length){
      add("p",links?t("Bağlantı bulunamadı.","No links found."):t("Sayfayı yenileyip tekrar dene.","Reload this page and try again."));
      return;
    }
    const search=add("input");search.type="search";
    search.placeholder=t("Adreste ara · .pdf, .zip…","Filter URLs · .pdf, .zip…");
    const select=add("button");select.className="secondary";
    const box=add("div");box.className="links";
    const send=add("button"),status=add("p"),chosen=new Set();
    const copy=add("button",t("Seçilenleri kopyala","Copy selected links"));
    copy.className="secondary";
    copy.onclick=async()=>{
      try{
        await navigator.clipboard.writeText([...chosen].join("\n"));
        status.textContent=t("Kopyalandı. Wave’de Ctrl+V ile ekle.","Copied. Press Ctrl+V in Wave.");
      }catch{
        status.textContent=t("Kopyalanamadı. Aşağıdaki listeyi elle kopyala.","Copy the list below manually.");
        const field=add("textarea");field.readOnly=true;field.value=[...chosen].join("\n");field.select();
        field.onblur=()=>field.remove();
      }
    };
    function update(){
      const count=chosen.size;
      send.textContent=t("Wave’e gönder","Send to Wave")+" ("+count+")";
      copy.disabled=!count||count>200;
      send.disabled=!count||count>200||new TextEncoder().encode(JSON.stringify({links:[...chosen]})).length>65536;
      status.textContent=count&&send.disabled?t("Daha az bağlantı seç (en fazla 200).","Select fewer links (up to 200)."):"";
    }
    function draw(){
      const matches=links.filter(u=>u.toLowerCase().includes(search.value.toLowerCase()));
      function updateSelection(){
        const all=matches.every(u=>chosen.has(u));
        select.textContent=(all?t("Seçimi kaldır","Deselect"):t("Tümünü seç","Select all"))+" ("+matches.length+")";
        select.onclick=()=>{for(const u of matches)all?chosen.delete(u):chosen.add(u);draw()};
        update();
      }
      box.replaceChildren();
      for(const u of matches){
        const label=document.createElement("label"),input=document.createElement("input");
        input.type="checkbox";input.checked=chosen.has(u);
        input.onchange=()=>{
          input.checked?chosen.add(u):chosen.delete(u);
          updateSelection();
        };
        label.title=u;label.append(input," "+u);box.append(label);
      }
      updateSelection();
    }
    send.onclick=async()=>{
      send.disabled=true;
      try{if(await api.runtime.sendNativeMessage("wave.manager",{links:[...chosen]})){window.close();return}}catch{}
      status.textContent=t("Toplu gönderim için Wave 0.6.8 gerekir. Bağlantıları da kopyalayabilirsin.","Batch transfer requires Wave 0.6.8. You can also copy the links.");
      send.disabled=false;
    };
    search.oninput=draw;draw();
  };
}
