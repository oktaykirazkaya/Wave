// Return a stable single-video URL, without playlist or tracking parameters.
function youtubeVideo(address) {
  let u;
  try { u = new URL(address); } catch { return null; }
  if (!/^https?:$/.test(u.protocol) || u.username || u.password) return null;
  let id;
  if (/^(www\.)?youtu\.be$/.test(u.hostname)) id = u.pathname.split("/")[1];
  else if (/^((www|m|music)\.)?youtube\.com$|^(www\.)?youtube-nocookie\.com$/.test(u.hostname)) {
    id = u.pathname === "/watch" ? u.searchParams.get("v")
      : u.pathname.match(/^\/(?:shorts|embed|live)\/([^/]+)/)?.[1];
  }
  return /^[a-zA-Z0-9_-]{11}$/.test(id || "") ? "https://www.youtube.com/watch?v="+id : null;
}

// Only the leaf is editable. Never accept a relative directory from the page.
function pdfPath(label) {
  let stem = (label || "").trim().replace(/\.pdf$/i,"")
    .replace(/[\x00-\x1f<>:"/\\|?*\u202a-\u202e\u2066-\u2069]/g,"_")
    .replace(/^[.\s]+/,"").slice(0,145).replace(/[.\s]+$/,"");
  if (!stem) stem="PDF";
  if (/^(?:con|prn|aux|nul|com\d|lpt\d)(?:\.|$)/i.test(stem)) stem="_"+stem;
  return "Documents/"+stem+".pdf";
}
