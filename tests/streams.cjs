const fs=require("node:fs"),path=require("node:path"),cp=require("node:child_process");
const dir=fs.mkdtempSync(path.resolve("out/stream-")),ff=path.resolve("out/media/ffmpeg.exe");
for(const format of ["hls","dash"]){
 cp.execFileSync(ff,["-loglevel","error","-f","lavfi","-i","testsrc=size=320x180:rate=15","-f","lavfi","-i","sine","-t","2","-c:v","libopenh264","-c:a","aac","-f",format,"test."+(format==="hls"?"m3u8":"mpd")],{cwd:dir});
}
const server=require("node:http").createServer((r,s)=>{
 if(r.url==="/nm.php?v=1&p=2"){
   if(r.headers.origin!=="https://player.example" || r.headers.referer!=="https://player.example/"){
     s.writeHead(404);s.end();return;
   }
   s.setHeader("Content-Type","application/vnd.apple.mpegurl");
   s.end("#EXTM3U\n#EXT-X-STREAM-INF:BANDWIDTH=300000,RESOLUTION=320x180\n/test.m3u8\n");return;
 }
 if(r.url==="/hls/video/txt/master.txt?s=test%2B1&u=2"){
   if(r.headers.range){s.writeHead(404);s.end();return;}
   s.setHeader("Content-Type","text/plain");
   s.end("#EXTM3U\n#EXT-X-STREAM-INF:BANDWIDTH=300000,RESOLUTION=320x180\n/test.m3u8\n");return;
 }
 const endpoint=r.url==="/play?id=1";
 if(endpoint)s.setHeader("Content-Type","application/vnd.apple.mpegurl; charset=utf-8");
 const file=path.join(dir,endpoint?"test.m3u8":path.basename(r.url));
 if(!fs.existsSync(file)){s.writeHead(404);s.end();return;}
 s.setHeader("Content-Length",fs.statSync(file).size);
 fs.createReadStream(file).pipe(s);
}).listen(0,"127.0.0.1",()=>{
 const p=cp.spawn("dotnet",["out/tests/Tests.dll"],{stdio:"inherit",env:{...process.env,WAVE_MEDIA_TEST:"http://127.0.0.1:"+server.address().port}});
 p.on("exit",code=>{server.close();process.exitCode=code;});
});
