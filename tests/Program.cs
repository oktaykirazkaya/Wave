using Akis;
using System.Net;
using System.Net.Http.Headers;

var folder=Directory.CreateTempSubdirectory();
try {
    await Extra.Check(folder.FullName);
    var server=new Server();
    var engine=new Transfer(new HttpClient(server));
    var job=new Job{Folder=folder.FullName,Name="test.bin",Url="https://example.org/test.bin"};
    File.WriteAllText(job.Target,"keep");
    using var stop=new CancellationTokenSource();
    server.Cancel=stop;
    try{await engine.Run(job,()=>{},stop.Token);throw new Exception("No pause");}
    catch(OperationCanceledException){}
    if(job.Size(0)==0 || job.Complete) throw new Exception("Missing partial file");
    // Simulate a partially flushed first segment after an interruption.
    using(var part=File.OpenWrite(job.Part(0))) part.SetLength(job.Size(0)/2);
    server.Cancel=null;
    if(!job.CanRenew(job.Url+"?token=new")||job.CanRenew("https://other.example/test.bin"))throw new Exception("Renew scope");
    job.Url+="?token=new";
    var preserved=job.Size(0);
    server.Version="v2";
    try{await engine.Run(job,()=>{},default);throw new Exception("Changed file accepted");}
    catch(IOException ex) when(ex.Message==Transfer.Changed&&job.Size(0)==preserved){}
    server.Version="v1";
    await engine.Run(job,()=>{},default);
    if(!server.Resumed || job.Parts!=4 || !File.ReadAllBytes(job.Target).SequenceEqual(server.Data) || File.ReadAllText(Path.Combine(job.Folder,"test.bin"))!="keep") throw new Exception("Resume");
    Console.WriteLine("PASS pause, range resume, 4 parts, byte equality, collision");
    server.Full=true;
    job=new Job{Folder=folder.FullName,Name="single.bin",Url=job.Url};
    await engine.Run(job,()=>{},default);
    if(!File.ReadAllBytes(job.Target).SequenceEqual(server.Data) || job.Parts!=1) throw new Exception("Fallback");
    Console.WriteLine("PASS no range fallback");
    foreach(bool reopen in new[]{false,true}){
        job=new Job{Folder=folder.FullName,Name="hold.bin",Url=job.Url,Rate=128};
        server.Requests=0;
        using var pause=new CancellationTokenSource(320);
        try{await engine.Run(job,()=>{},pause.Token);throw new Exception("Expected cancellation");}
        catch(OperationCanceledException){}
        long kept=job.Size(0);
        if(kept<1||job.PausedBody==null)throw new Exception("No retained body");
        job.Rate=0;
        if(reopen){
            job.CloseBody();server.Data[0]^=1;
            try{await engine.Run(job,()=>{},default);throw new Exception("Changed prefix accepted");}
            catch(IOException ex) when(ex.Message==Transfer.Changed&&job.Size(0)==kept){}
            server.Data[0]^=1;
        }
        await engine.Run(job,()=>{},default);
        if(server.Requests!=(reopen?3:1)||!File.ReadAllBytes(job.Target).SequenceEqual(server.Data))throw new Exception("No-range resume failed");
    }
    Console.WriteLine("PASS renewed URL, changed source protection, single connection pause and prefix replay");
    server.Next=HttpStatusCode.ServiceUnavailable;
    server.Requests=0;
    job=new Job{Folder=folder.FullName,Name="download",Url=job.Url};
    await engine.Run(job,()=>{},default);
    if (server.Requests!=2 || job.Name!="örnek.pdf" || !job.Complete) throw new Exception("Retry/name");
    Console.WriteLine("PASS 503 recovery and PDF filename");
    server.Next=HttpStatusCode.Unauthorized;
    server.Requests=0;
    job=new Job{Folder=folder.FullName,Name="private",Url=job.Url};
    try {await engine.Run(job,()=>{},default);throw new Exception("Unexpected success");}
    catch(HttpRequestException e) when(e.StatusCode==HttpStatusCode.Unauthorized && server.Requests==1){}
    Console.WriteLine("PASS 401 without retry");
} finally {folder.Delete(true);}

class Server:HttpMessageHandler {
    public byte[] Data=new byte[5*1024*1024+9];
    public Server()=>new Random(99).NextBytes(Data);
    public CancellationTokenSource? Cancel;
    public bool Full,Resumed;
    public string Version="v1";
    public int Requests;
    public HttpStatusCode? Next;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct) {
        Interlocked.Increment(ref Requests);
        if(Next is {} code){Next=null;return Task.FromResult(new HttpResponseMessage(code));}
        var range=req.Headers.Range!.Ranges.Single();
        int first=(int)range.From!, last=(int)range.To!;
        if(Full) {
            var content=new ByteArrayContent(Data);
            content.Headers.ContentDisposition=new ContentDispositionHeaderValue("attachment"){FileNameStar="örnek.pdf"};
            return Task.FromResult(new HttpResponseMessage{Content=content});
        }
        if(first>0 && first<Data.Length/4) Resumed=true;
        if(first>=Data.Length/4 && Cancel!=null) return WaitForPartial(ct);
        ct.ThrowIfCancellationRequested();
        var r=new HttpResponseMessage(HttpStatusCode.PartialContent){Content=new ByteArrayContent(Data,first,last-first+1)};
        r.Headers.ETag=new EntityTagHeaderValue("\""+Version+"\"");
        r.Content.Headers.ContentRange=new ContentRangeHeaderValue(first,last,Data.Length);
        return Task.FromResult(r);
    }
    async Task<HttpResponseMessage> WaitForPartial(CancellationToken ct) {
        await Task.Delay(100,ct);
        Cancel!.Cancel();
        throw new OperationCanceledException(ct);
    }
}
