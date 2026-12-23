using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Akis;

static class FolderTests {
    class Reply(string type,string? name,bool fallback):HttpMessageHandler {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken ct) {
            if(fallback && r.Headers.Range!=null)return Task.FromResult(new HttpResponseMessage(HttpStatusCode.RequestedRangeNotSatisfiable));
            var res=new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent([1,2,3])};
            res.Content.Headers.ContentType=new MediaTypeHeaderValue(type);
            if(name!=null)res.Content.Headers.ContentDisposition=new ContentDispositionHeaderValue("attachment"){FileNameStar=name};
            return Task.FromResult(res);
        }
    }
    public static async Task Run(string root){
        foreach(var (file,bucket) in new[]{("setup.EXE","Programs"),("report.PDF","Documents"),("file.7z","Compressed"),("a.mp4","Video"),("data.xlsx","Documents"),("photo.jpg","Pictures"),("app.msi","Programs"),("live.mp3","Music"),("unknown.foo","Other")}){
            if(DownloadFolders.Classify(file).ToString()!=bucket)throw new Exception(file);
        }
        async Task Check(string original,string mime,string? header,string? stem,string expected,bool auto=true,bool retry=false){
            var job=new Job{Url="https://example.org/"+original,Name=original,Folder=root,CustomStem=stem,SortByType=auto};
            using var client=new HttpClient(new Reply(mime,header,retry));
            await new Transfer(client).Run(job,()=>{},default);
            if(job.Target!=Path.GetFullPath(Path.Combine(root,expected))||!File.Exists(job.Target)||!job.Complete)throw new Exception(job.Target+" expected "+expected);
            var saved=JsonSerializer.Deserialize<Job>(JsonSerializer.Serialize(job))!;
            if(saved.Target!=job.Target||saved.SortByType)throw new Exception("restore");
        }
        await Check("get","application/pdf",null,"Ders 1","Documents/Ders 1.pdf");
        await Check("get","application/octet-stream","ödev.pdf","Ders 1","Documents/Ders 1 (1).pdf",retry:true);
        await Check("get","application/octet-stream","setup.exe",null,"Programs/setup.exe");
        await Check("download.php","video/mp4",null,"Ders kaydı","Video/Ders kaydı.mp4");
        await Check("docs.pdf","application/pdf","old.pdf","New","New.pdf",false);
        await Check("song","audio/mpeg",null,null,"Music/song.mp3");
        await Check("get","image/png",null,null,"Pictures/get.png");
        await Check("run","application/zip",null,null,"Compressed/run.zip");
        await Check("get","application/octet-stream",null,null,"Other/get");
        var partial=new Job{Folder=root,Name="old.pdf",Parts=1,SortByType=true};
        DownloadFolders.Prepare(partial);
        if(partial.Folder!=root||DownloadFolders.Destination(Path.Combine(root,"Video"),FileGroup.Video)!=Path.Combine(root,"Video"))throw new Exception("nested");
        if(DownloadFolders.Suggest("https://www.youtube.com/watch?v=aB-12cD_345")!="YouTube - aB-12cD_345.mkv")throw new Exception("media filename");
        Console.WriteLine("PASS automatic folders, headers, MIME, naming, duplicates, manual folder, history and partial files");
    }
}
