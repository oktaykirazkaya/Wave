using System.Diagnostics;
using System.IO;

namespace Akis;
sealed class VideoProgress(Job job){
    long completed,first,second;
    int tracks=1,finished;
    static long Number(string value)=>double.TryParse(value,System.Globalization.CultureInfo.InvariantCulture,out var n)
        && n>0 && n<long.MaxValue?(long)n:0;
    public void Read(string? line){
        if(line==null)return;
        var fields=line.Split('|');
        if(fields.Length==4 && fields[0]=="plan"){
            tracks=fields[1]=="NA"?1:2;
            first=Number(fields[2]);second=Number(fields[3]);
            return;
        }
        if(fields.Length!=7 || fields[0]!="wave" || finished>=tracks)return;
        bool done=fields[1]=="finished";
        if(!done && fields[1]!="downloading")return;
        long bytes=Number(fields[2]),total=Number(fields[3]),estimate=Number(fields[4]);
        long index=Number(fields[5]),count=Number(fields[6]);
        if(completed+bytes>job.Received)Interlocked.Exchange(ref job.Received,completed+bytes);
        double part=done?1:total>0?(double)bytes/total:count>1?(double)index/count:
            estimate>0?(double)bytes/estimate:-1;
        if(part<0)return;
        double weight=tracks==1?1:first>0 && second>0?first/((double)first+second):0.5;
        double fraction=finished==0?weight*part:weight+(1-weight)*part;
        job.VideoEstimate|=tracks>1 || (!done && total==0);
        job.VideoTenths=Math.Max(job.VideoTenths,(int)Math.Clamp(fraction*1000,0,999));
        if(done){
            completed+=bytes;
            job.ProcessingVideo=++finished==tracks;
        }
    }
}
static class Media {
    public static string? YouTubeId(string address){
        if(!Uri.TryCreate(address,UriKind.Absolute,out var uri)||uri.Scheme is not ("https" or "http")||uri.UserInfo!="")return null;
        var pieces=uri.AbsolutePath.Split('/',StringSplitOptions.RemoveEmptyEntries);
        string? id=null;
        if(uri.Host is "youtu.be" or "www.youtu.be")id=pieces.FirstOrDefault();
        else if(uri.Host is "youtube.com" or "www.youtube.com" or "m.youtube.com" or "music.youtube.com" or "youtube-nocookie.com" or "www.youtube-nocookie.com"){
            if(uri.AbsolutePath=="/watch")id=System.Web.HttpUtility.ParseQueryString(uri.Query)["v"];
            else if(pieces.Length>=2 && pieces[0] is "shorts" or "embed" or "live")id=pieces[1];
        }
        return id?.Length==11 && id.All(c=>char.IsAsciiLetterOrDigit(c)||c=='_'||c=='-')?id:null;
    }
    public static bool IsStream(string url){
        if(YouTubeId(url)!=null)return true;
        var path=new Uri(url).AbsolutePath.ToLowerInvariant();
        if(Path.GetExtension(path) is ".m3u8" or ".mpd")return true;
        return path.Contains("/hls/") && Path.GetFileName(path) is "master.txt" or "playlist.txt" or "index.txt";
    }
    static string Staging(Job j){
        if(!Guid.TryParseExact(j.Id,"N",out _))throw new IOException("Invalid job ID");
        return Path.Combine(j.Folder,".wave-"+j.Id);
    }
    public static void Discard(Job j){
        var dir=new DirectoryInfo(Staging(j));
        if(dir.Exists&&!dir.Attributes.HasFlag(FileAttributes.ReparsePoint)){
            foreach(var file in dir.GetFiles("video.*"))file.Delete();
            if(!dir.EnumerateFileSystemInfos().Any())dir.Delete();
        }
        j.SavedVideoBytes=0;j.SavedVideoTenths=-1;j.SavedVideoEstimate=false;
    }
    public static void RestoreProgress(Job j){
        if(j.SavedVideoBytes<=0||!Directory.Exists(Staging(j)))return;
        if(!Directory.EnumerateFiles(Staging(j),"video.*").Any())return;
        j.Received=j.Previous=j.SavedVideoBytes;
        j.VideoTenths=j.SavedVideoTenths;j.VideoEstimate=j.SavedVideoEstimate;
    }
    public static async Task Run(Job j,int limit,CancellationToken ct){
        DownloadFolders.Prepare(j);
        var tools=Path.Combine(AppContext.BaseDirectory,"media");
        var staging=Directory.CreateDirectory(Staging(j));
        if(staging.Attributes.HasFlag(FileAttributes.ReparsePoint))throw new IOException("video-error");
        var info=new ProcessStartInfo(Path.Combine(tools,"yt-dlp.exe")){
            UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=staging.FullName,
            RedirectStandardOutput=true,RedirectStandardError=true
        };
        string cap=j.Quality>0?$"[height<=?{j.Quality}]":"";
        string[] args=["--ignore-config","--no-plugin-dirs","--no-playlist","--part","--hls-prefer-native",
            "--no-simulate","--print","before_dl:plan|%(requested_formats.1.format_id)s|%(requested_formats.0.filesize,requested_formats.0.filesize_approx)s|%(requested_formats.1.filesize,requested_formats.1.filesize_approx)s",
            "--progress","--progress-template","download:wave|%(progress.status)s|%(progress.downloaded_bytes)s|%(progress.total_bytes)s|%(progress.total_bytes_estimate)s|%(progress.fragment_index)s|%(progress.fragment_count)s",
            "--socket-timeout","15","--retries","2","--extractor-retries","2","--newline",
            "--continue","--abort-on-unavailable-fragments","--ffmpeg-location",tools,
            "--merge-output-format","mkv","--remux-video","mkv","-f",$"bv{cap}+ba/b{cap}",
            "--restrict-filenames","-o","video.%(format_id)s.%(ext)s"];
        foreach(var a in args)info.ArgumentList.Add(a);
        if(limit>0){info.ArgumentList.Add("--limit-rate");info.ArgumentList.Add(limit+"K");}
        var youtube=YouTubeId(j.Url);
        if(youtube==null){
            static string? Site(string? value)=>Uri.TryCreate(value,UriKind.Absolute,out var u) &&
                u.Scheme is "https" or "http" && u.UserInfo=="" ? u.GetLeftPart(UriPartial.Authority):null;
            if(Site(j.Referer) is string referer){
                info.ArgumentList.Add("--referer");info.ArgumentList.Add(referer+"/");
            }
            if(Site(j.Origin) is string origin){
                info.ArgumentList.Add("--add-headers");info.ArgumentList.Add("Origin:"+origin);
            }
        }
        if(youtube!=null){
            string node=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"nodejs","node.exe");
            if(File.Exists(node)){info.ArgumentList.Add("--js-runtimes");info.ArgumentList.Add("node:"+node);}
        }
        info.ArgumentList.Add("--");info.ArgumentList.Add(youtube==null?j.Url:"https://www.youtube.com/watch?v="+youtube);
        using var p=new Process{StartInfo=info};
        var progress=new VideoProgress(j);
        p.OutputDataReceived+=(_,e)=>progress.Read(e.Data);
        string failure="video-error";
        p.ErrorDataReceived+=(_,e)=>{
            if(e.Data is not string line || !line.Contains("ERROR:",StringComparison.OrdinalIgnoreCase))return;
            var text=line.ToLowerInvariant();
            failure=text.Contains("sign in") || text.Contains("login")?"video-login":
                text.Contains("404 not found") || text.Contains("http error 404")?"video-missing":
                text.Contains("403")?"video-denied":text.Contains("429")?"video-rate":
                text.Contains("timed out") || text.Contains("timeout")?"video-timeout":
                text.Contains("requested format")?"video-format":text.Contains("unavailable")?"video-unavailable":
                text.Contains("postprocessing")?"video-merge":text.Contains("no space")?"video-space":"video-error";
        };
        try{
            ct.ThrowIfCancellationRequested();
            j.VideoSeconds=0;j.ProcessingVideo=false;
            if(j.SavedVideoBytes>0)RestoreProgress(j);
            else{j.Received=j.Previous=0;j.VideoTenths=-1;j.VideoEstimate=false;}
            var elapsed=Stopwatch.StartNew();
            long changed=0,previous=0;
            p.Start();p.BeginOutputReadLine();p.BeginErrorReadLine();
            using var cancel=ct.Register(()=>{try{p.Kill(true);}catch(InvalidOperationException){}});
            while(!p.HasExited){
                long bytes=Interlocked.Read(ref j.Received);
                if(j.ProcessingVideo)
                    foreach(var file in staging.GetFiles("video.*"))
                        try{bytes+=file.Length;}catch(FileNotFoundException){}
                if(bytes!=previous)changed=elapsed.ElapsedMilliseconds;
                previous=bytes;
                j.VideoSeconds=(int)elapsed.Elapsed.TotalSeconds;
                if(elapsed.ElapsedMilliseconds-changed>180000){
                    if(!p.HasExited)p.Kill(true);
                    await p.WaitForExitAsync();
                    throw new IOException("video-timeout");
                }
                await Task.Delay(250);
            }
            await p.WaitForExitAsync();
            ct.ThrowIfCancellationRequested();
            var outputs=staging.GetFiles("video.*.mkv").Where(f=>!f.Name.EndsWith(".temp.mkv",StringComparison.OrdinalIgnoreCase)).ToArray();
            if(p.ExitCode!=0||outputs.Length!=1||outputs[0].Length==0)throw new IOException(failure);
            var output=outputs[0];
            j.Total=j.Received=output.Length;
            Transfer.Finish(j,output.FullName);
        } finally {
            if(!j.Complete){
                // Keep yt-dlp's .part, fragment index and completed tracks as a unit.
                long saved=staging.GetFiles("video.*").Where(f=>!f.Name.Contains(".temp.")&&!f.Name.EndsWith(".ytdl")&&!f.Name.Contains(".part-Frag")).Sum(f=>f.Length);
                j.SavedVideoBytes=j.Received=saved;
                j.SavedVideoTenths=j.VideoTenths=saved>0?j.VideoTenths:-1;
                j.SavedVideoEstimate=j.VideoEstimate;
                j.ProcessingVideo=false;
            }
        }
    }
}
