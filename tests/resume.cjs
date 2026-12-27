const {spawn,execFileSync}=require('node:child_process'),fs=require('node:fs'),http=require('node:http'),assert=require('node:assert/strict');
const folder='out/qa-resume';
fs.mkdirSync(folder,{recursive:true});
execFileSync('out/media/ffmpeg.exe',['-v','error','-y','-f','lavfi','-i','testsrc2=size=320x180:rate=25','-t','12','-c:v','mpeg2video','-g','25','-sc_threshold','0','-f','hls','-hls_time','1','-hls_list_size','0',folder+'/film.m3u8']);
const hits=[];
const server=http.createServer((req,res)=>{
  const name=req.url;
  if(!/^\/film(\d+\.ts|\.m3u8)$/.test(name)){res.writeHead(404);res.end();return}
  const playlist=name.endsWith('m3u8'),body=fs.readFileSync(folder+name);
  if(!playlist)hits.push(name);
  setTimeout(()=>{res.writeHead(200,{'Content-Length':body.length,'Content-Type':playlist?'application/vnd.apple.mpegurl':'video/mp2t'});res.end(body)},playlist?0:230);
});
server.listen(0,'127.0.0.1',()=>{
  const test=spawn('dotnet',['out/tests/Tests.dll'],{env:{...process.env,WAVE_RESUME_TEST:'http://127.0.0.1:'+server.address().port+'/film.m3u8'},stdio:'inherit'});
  test.on('exit',code=>{server.close();console.log(hits);assert.equal(code,0);assert.equal(hits.filter(n=>n==='/film0.ts').length,1)});
});
