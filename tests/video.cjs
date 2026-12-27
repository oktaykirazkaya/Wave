const vm=require('node:vm'),fs=require('node:fs'),assert=require('node:assert/strict');
const ctx={URL,chrome:{runtime:{onMessage:{addListener(){}}}},setInterval(){},document:{addEventListener(){}}};
for(const file of ['sources','video'])vm.runInNewContext(fs.readFileSync('extension/'+file+'.js','utf8'),ctx);
const url="https://example.org/file.mp4?a=1&b=2";
assert.equal(ctx.direct({currentSrc:url}),url);
for(const currentSrc of ["blob:"+url,"file:///a.mp4"])
  assert.equal(ctx.direct({currentSrc}),null);
assert.equal(ctx.direct({currentSrc:url,mediaKeys:{}}),null);
assert.equal(decodeURIComponent(("akis://add/"+encodeURIComponent(url)).slice(11)),url);
for(const currentSrc of ["https://example.org/x.m3u8?test","https://example.org/video.mpd"])assert.equal(ctx.direct({currentSrc}),currentSrc);
console.log("PASS video detection, exclusions, protocol encoding");

const canonical="https://www.youtube.com/watch?v=aB-12cD_345";
ctx.location={href:canonical+"&list=another"};
assert.equal(ctx.direct({currentSrc:"blob:https://www.youtube.com/test"}),canonical);
assert.equal(ctx.direct({currentSrc:url,mediaKeys:{}}),null);
assert.equal(ctx.youtubeVideo("https://youtube.com.evil.example/watch?v=aB-12cD_345"),null);
assert.equal(ctx.youtubeVideo("https://youtu.be/aB-12cD_345?t=20"),canonical);
assert.equal(ctx.youtubeVideo("https://youtube.com/shorts/aB-12cD_345"),canonical);
assert.equal(ctx.youtubeVideo("https://youtube.com/watch?v=invalid"),null);
console.log("PASS YouTube blob player, canonical URL, embed exclusions");

assert.equal(ctx.pdfPath("Ders 1.PDF"),"Documents/Ders 1.pdf");
assert.equal(ctx.pdfPath("con.pdf"),"Documents/_con.pdf");
assert.match(ctx.pdfPath("../dir\\evil.exe"),/^Documents\/[^\\/:]+\.pdf$/);
console.log("PASS PDF filename, extension and directory containment");

ctx.location.href="https://example.org/player";
const player={currentSrc:"blob:https://example.org/abcd",readyState:3,isConnected:true};
const root={querySelectorAll:q=>q==="video"?[player]:[]};
ctx.document.querySelectorAll=q=>q==="*"?[{shadowRoot:root}]:[];
assert.equal(ctx.videos()[0],player);
assert.equal(ctx.playerSource(player),player.currentSrc);
const stream="https://cdn.example.org/play?id=1";
ctx.remember(stream);
assert.equal(ctx.direct(player),null);
ctx.remember(stream,true);
assert.equal(ctx.direct(player),stream);
player.mediaKeys={};
assert.equal(ctx.playerSource(player),null);
console.log("PASS shadow player, unresolved blob, confirmed playlist and media keys");
ctx.document.querySelectorAll=()=>[url,url+"#section","http://name:pass@example.org","javascript:void(0)","file:///a",ctx.location.href+"#here","https://example.org/a.pdf"].map(href=>({href}));
assert.deepEqual([...ctx.pageLinks()],[url,"https://example.org/a.pdf"]);
console.log("PASS page links, deduplication, credentials and scheme filtering");
