using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace Akis;
static class Release {
    // Never accept a key from the release feed.
    public static readonly string Repo="oktaykirazkaya/Wave";
    public static readonly string PublicKey="""
-----BEGIN PUBLIC KEY-----
MIIBojANBgkqhkiG9w0BAQEFAAOCAY8AMIIBigKCAYEA2A6GWJdgQm0ZxRQf69/C
doxACDB3A0eWcKfyuqX9TuEIXeTZ1FwTa+Iue/btEQlrW4POj4DDq5SarDNf9BJK
4Rwgt63wyk6ZV4XM3wTyR1g3NAid7xbt8Q4xdeeV5ZcDIZrd39tLtH6nHxwH3vOZ
NC7i+Z5O6Y5/9lwM9NqICVfBq2kLAz5tIyK0KLuYEGTDaVUkjrLhcVkyvc5xEsbB
zv5nV8+nU6OjTPgLzb/TaP3DgOZfFbHzCUi6Nvr7uDo4Og2jDLXgfLRKtC9YNvzH
+YSn6k1/jiOHlg3v1KrDj+Xg1XWhPUjOFs1U/RUTQNupnIdWDZj0mA/FJhuDIU3k
zSxCut4q+vLBCyq2FyRh0IHyxdu9DlLHZwaiBNjIHadRlyTN9Z8gvMDFLtbEPTEZ
0SkDEGSV9D70ou+dCzTMvVL9KWnIIsk69WlEWXMHlsmO5rqpjwH6A+DMVZeLl68D
U/rvNhOy1MyLZj0PWi+SqEkwr1kh0oqwtb8yawNn8WHNAgMBAAE=
-----END PUBLIC KEY-----
""";
    public static readonly Version Current=Version.Parse(typeof(Release).Assembly.GetName().Version!.ToString(3));
    public static Version? Newer(string json,Version current){
        using var doc=JsonDocument.Parse(json);
        var root=doc.RootElement;
        if(root.GetProperty("prerelease").GetBoolean()||root.GetProperty("draft").GetBoolean())return null;
        string tag=root.GetProperty("tag_name").GetString()!;
        return tag.StartsWith('v')&&Version.TryParse(tag[1..],out var v)&&v>current&&v.Revision==-1&&v.Build>=0&&tag=="v"+v?v:null;
    }
    static readonly HttpClient web=new(){Timeout=TimeSpan.FromMinutes(15)};
    static Release(){web.DefaultRequestHeaders.UserAgent.ParseAdd("Wave/"+Current);}
    public static async Task<Version?> Latest(){
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(15));
        return Newer(await web.GetStringAsync($"https://api.github.com/repos/{Repo}/releases/latest",timeout.Token),Current);
    }
    public static bool Verify(string path,byte[] signature,string key){
        using var rsa=RSA.Create();
        rsa.ImportFromPem(key);
        using var input=File.OpenRead(path);
        return rsa.VerifyData(input,signature,HashAlgorithmName.SHA256,RSASignaturePadding.Pss);
    }
    internal static bool VerifyInstaller(string path,byte[] signature,string key,Version version){
        if(!Verify(path,signature,key))return false;
        // Inno Setup pads the display string with spaces. Compare the numeric resource.
        var info=System.Diagnostics.FileVersionInfo.GetVersionInfo(path);
        return info.FileMajorPart==version.Major && info.FileMinorPart==version.Minor &&
               info.FileBuildPart==version.Build && info.FilePrivatePart==0;
    }
    public static async Task<string> Fetch(Version v,Action<int>? progress=null){
        if(v<=Current)throw new InvalidDataException();
        var name=$"Wave-Setup-{v}.exe";
        string url=$"https://github.com/{Repo}/releases/download/v{v}/{name}";
        var sig=await web.GetByteArrayAsync(url+".sig");
        var path=Path.Combine(Directory.CreateTempSubdirectory("Wave-").FullName,name);
        using var timeout=new CancellationTokenSource(TimeSpan.FromMinutes(15));
        try{
            using var response=await web.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,timeout.Token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            var length=response.Content.Headers.ContentLength;
            const long max=1024L*1024*1024;
            if(length>max)throw new InvalidDataException();
            await using(var input=await response.Content.ReadAsStreamAsync(timeout.Token))
            await using(var output=File.Create(path)){
                var buffer=new byte[131072];
                int count,last=-1;
                while((count=await input.ReadAsync(buffer,timeout.Token))>0){
                    if(output.Position+count>max)throw new InvalidDataException();
                    await output.WriteAsync(buffer.AsMemory(0,count),timeout.Token);
                    if(length is >0){
                        int percent=(int)(output.Position*100/length.Value);
                        if(percent!=last)progress?.Invoke(last=percent);
                    }
                }
            }
            if(!VerifyInstaller(path,sig,PublicKey,v))throw new InvalidDataException();
            return path;
        }catch{
            try{File.Delete(path);Directory.Delete(Path.GetDirectoryName(path)!);}catch(IOException){}
            throw;
        }
    }
}
