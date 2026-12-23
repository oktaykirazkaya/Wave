importScripts("handoff.js","streams.js");
// Remember only the PDF flag, never the URL. Reapply after navigation commits.
const pdfFrames=new Set();
chrome.webRequest.onHeadersReceived.addListener(d=>{
  if(d.tabId<0||d.incognito||d.statusCode<200||d.statusCode>=300)return;
  const header=name=>d.responseHeaders?.find(h=>h.name.toLowerCase()===name)?.value||"";
  if(/^application\/pdf(?:;|$)/i.test(header("content-type").trim()) &&
      !/^attachment/i.test(header("content-disposition").trim()))pdfFrames.add(d.tabId);
  else pdfFrames.delete(d.tabId);
},{urls:["https://*/*","http://*/*"],types:["main_frame"]},["responseHeaders"]);
chrome.tabs.onUpdated.addListener((tabId,change,tab)=>{
  if(tab.incognito||change.status!=="complete")return;
  const pdf=pdfFrames.has(tabId)||/^https?:.*\.pdf(?:[?#]|$)/i.test(tab.url||"");
  pdfAction(tabId,pdf);
});
chrome.tabs.onRemoved.addListener(id=>pdfFrames.delete(id));
