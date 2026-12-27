using System.Security.Cryptography;
namespace Akis;
static class Extra {
 public static async Task Check(string folder){
    await FolderTests.Run(folder);
    var sample=new Job{Quality=0};
    var tracker=new VideoProgress(sample);
    tracker.Read("plan|audio|800|200");
    tracker.Read("wave|downloading|400|800|NA|NA|NA");
    if(sample.Fraction!=0.4 || sample.Received!=400)throw new Exception("Video track progress");
    tracker.Read("wave|finished|800|800|NA|NA|NA");
    tracker.Read("wave|downloading|100|NA|NA|5|10");
    if(sample.Fraction!=0.9 || sample.Received!=900 || sample.ProcessingVideo)throw new Exception("Audio track progress");
    tracker.Read("wave|finished|200|200|NA|NA|NA");
    if(!sample.ProcessingVideo || sample.Fraction>=1)throw new Exception("Premature completion");
    sample.Complete=true;
    if(sample.ProgressText!="100%")throw new Exception("Final percent");
    Console.WriteLine("PASS combined video/audio progress and finalization");
    const string id="aB-12cD_345";
    foreach(var prefix in new[]{"https://www.youtube.com/watch?v=","https://youtu.be/","https://m.youtube.com/shorts/","https://www.youtube-nocookie.com/embed/"})
        if(Media.YouTubeId(prefix+id)!=id||!Media.IsStream(prefix+id))throw new Exception("Video routing");
    if(Media.IsStream("https://example.org/watch?v="+id))throw new Exception("False video");
    Console.WriteLine("PASS single video routing");
    foreach(string tag in new[]{"v0.3.0","v0.4.0","v0.5.0","v0.5.1-beta"}){
        var json=System.Text.Json.JsonSerializer.Serialize(new{tag_name=tag,prerelease=false,draft=false});
        if((Release.Newer(json,new Version(0,4,0))!=null)!=(tag=="v0.5.0"))throw new Exception("Version");
    }
    using var key=RSA.Create(2048);
    var path=Path.Combine(folder,"installer");
    File.WriteAllText(path,"test");
    var sig=key.SignData(File.ReadAllBytes(path),HashAlgorithmName.SHA256,RSASignaturePadding.Pss);
    if(!Release.Verify(path,sig,key.ExportSubjectPublicKeyInfoPem()))throw new Exception("Signature");
    File.AppendAllText(path,"bad");
    if(Release.Verify(path,sig,key.ExportSubjectPublicKeyInfoPem()))throw new Exception("Tamper");
    Console.WriteLine("PASS version, signature and corrupt package");
    if(Environment.GetEnvironmentVariable("WAVE_TEST_VERSION") is string expected){
        var version=Version.Parse(expected);
        var installer=Path.Combine("out",$"Wave-Setup-{version}.exe");
        var publicKey=key.ExportSubjectPublicKeyInfoPem();
        using var input=File.OpenRead(installer);
        var signature=key.SignData(input,HashAlgorithmName.SHA256,RSASignaturePadding.Pss);
        if(!Release.VerifyInstaller(installer,signature,publicKey,version))
            throw new Exception("Valid installer rejected");
        if(Release.VerifyInstaller(installer,signature,publicKey,new Version(version.Major,version.Minor,version.Build+1)))
            throw new Exception("Wrong installer version accepted");
        signature[0]^=1;
        if(Release.VerifyInstaller(installer,signature,publicKey,version))
            throw new Exception("Invalid installer signature accepted");
        Console.WriteLine($"PASS installer {version}, version mismatch and invalid signature");
    }
    var timer=System.Diagnostics.Stopwatch.StartNew();
    using(var client=new HttpClient(new SmallFile())){
        var engine=new Transfer(client){Kbps=64};
        await engine.Run(new Job{Url="https://example.org/rate",Folder=folder,Name="rate"},()=>{},default);
        if(timer.ElapsedMilliseconds<900)throw new Exception("Rate limit");
    }
    Console.WriteLine("PASS rate limit");
    if(Environment.GetEnvironmentVariable("WAVE_RESUME_TEST") is string source){
        var media=new Job{Url=source,Name="test.mkv",Folder=folder,Quality=720};
        using var stop=new CancellationTokenSource(30000);
        var run=Media.Run(media,0,stop.Token);
        while(!run.IsCompleted&&media.VideoTenths<220)await Task.Delay(30);
        stop.Cancel();
        try{await run;throw new Exception("No video pause");}catch(OperationCanceledException){}
        if(media.SavedVideoBytes<1||media.VideoTenths<1)throw new Exception("No saved media");
        var fraction=media.Fraction;
        media=System.Text.Json.JsonSerializer.Deserialize<Job>(System.Text.Json.JsonSerializer.Serialize(media))!;
        Media.RestoreProgress(media);
        if(media.Fraction!=fraction||media.Received!=media.SavedVideoBytes)throw new Exception("Lost video progress");
        Console.WriteLine($"PAUSED {fraction:P1} {media.Received}");
        using var timeout=new CancellationTokenSource(45000);
        await Media.Run(media,0,timeout.Token);
        if(!media.Complete||media.Total==0||media.Fraction!=1)throw new Exception("Video resume");
        var tools=Path.Combine(AppContext.BaseDirectory,"media","ffprobe.exe");
        using var probe=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(tools){
            UseShellExecute=false,RedirectStandardOutput=true,ArgumentList={"-v","error","-count_frames","-select_streams","v:0","-show_entries","stream=nb_read_frames","-of","csv=p=0",media.Target}
        })!;
        var frames=probe.StandardOutput.ReadToEnd().Trim();
        if(frames!="300")throw new Exception("Frame count "+frames);
        Console.WriteLine("PASS video resumed, 300 frames");
    }
    if(Environment.GetEnvironmentVariable("WAVE_MEDIA_TEST") is string origin){
        if(Media.IsStream(origin+"/docs/master.txt")||Media.IsStream(origin+"/hls/notes.txt"))throw new Exception("Text classified as video");
        foreach(var ext in new[]{"m3u8","mpd","opaque","txt","php"}){
            var j=new Job{Url=origin+"/test."+ext,Name=ext+".mkv",Folder=folder,Quality=720,SortByType=true,CustomStem="Film "+ext};
            using var timeout=new CancellationTokenSource(30000);
            if(ext=="php"){
                j.Url=origin+"/nm.php?v=1&p=2";
                using var http=new HttpClient();
                if((int)(await http.GetAsync(j.Url)).StatusCode!=404)throw new Exception("Expected missing origin");
                j.Origin="https://player.example";j.Referer=j.Origin;
                await Media.Run(j,0,timeout.Token);
            }else if(ext=="txt"){
                j.Url=origin+"/hls/video/txt/master.txt?s=test%2B1&u=2";
                j.Name=DownloadFolders.Suggest(j.Url);
                if(j.Name!="master.mkv" || !Media.IsStream(j.Url))throw new Exception("HLS preview");
                await Media.Run(j,0,timeout.Token);
            }else if(ext=="opaque"){
                j.Url=origin+"/play?id=1";j.Name="play";j.Quality=-1;
                using var http=new HttpClient();
                await new Transfer(http).Run(j,()=>{},timeout.Token);
                if(j.Quality!=0)throw new Exception("Playlist MIME");
            }else await Media.Run(j,0,timeout.Token);
            if(!j.Complete||j.Total==0||j.Target!=Path.Combine(folder,"Video","Film "+ext+".mkv")||!File.Exists(j.Target))throw new Exception("Video");
            if(!j.ProcessingVideo || j.VideoTenths!=999 || j.Fraction!=1)throw new Exception("Missing progress "+ext);
            Console.WriteLine("PASS "+ext+" "+j.Total);
        }
    }
 }
}

class SmallFile:HttpMessageHandler {
 protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)=>Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new ByteArrayContent(new byte[65536])});
}
