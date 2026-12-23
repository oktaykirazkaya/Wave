(()=>{
  const api=globalThis.browser??chrome;
  if(api.extension?.inIncognitoContext)return;
  const files=/\.(?:exe|msi|msix|msixbundle|apk|deb|rpm|dmg|pkg|iso|zip|zipx|rar|7z|tar|gz|bz2|xz|zst|cab|epub|docx?|xlsx?|pptx?|odt|ods|odp|torrent)$/i;
  let enabled=true;
  api.storage.onChanged.addListener((changes,area)=>{
    if(area==="local" && changes.capture)enabled=changes.capture.newValue!==false;
  });
  api.storage.local.get("capture").then(p=>{enabled=p.capture!==false;});
  window.addEventListener("click",async event=>{
    if(!enabled||!event.isTrusted||event.defaultPrevented||event.button!==0||
       event.ctrlKey||event.metaKey||event.shiftKey||event.altKey)return;
    const anchor=event.composedPath().find(n=>n instanceof HTMLAnchorElement);
    if(!anchor || !anchor.hasAttribute("href") || !anchor.href || anchor.getAttribute("href").trim().startsWith("#"))return;
    const url=new URL(anchor.href);
    if(!["http:","https:"].includes(url.protocol)||url.username||url.password||
       (!anchor.hasAttribute("download")&&!files.test(url.pathname)))return;
    event.preventDefault();
    event.stopImmediatePropagation();
    let opened=false;
    try{opened=await api.runtime.sendMessage({waveClick:url.href});}catch{}
    if(!opened){
      // Replay a plain link only if the desktop bridge could not launch Wave.
      const copy=document.createElement("a");
      copy.href=url.href;
      if(anchor.hasAttribute("download"))copy.download=anchor.download;
      copy.target=anchor.target;copy.rel="noopener";copy.referrerPolicy=anchor.referrerPolicy;
      copy.click();
    }
  },true);
})();
