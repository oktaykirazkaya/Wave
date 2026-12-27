using System.Text.Json;
using System.Text;

static bool Capture(){
    var input=Console.OpenStandardInput();
    using var reader=new BinaryReader(input);
    int size=reader.ReadInt32();
    if(size<=0 || size>65536)return false;
    using var json=JsonDocument.Parse(reader.ReadBytes(size));
    var message=json.RootElement;
    bool open=message.ValueKind==JsonValueKind.Object;
    string[] links=null;
    if(open&&message.TryGetProperty("links",out var batch)){
        links=batch.EnumerateArray().Select(x=>x.GetString()).ToArray();
        if(links.Length is 0 or >200 || links.Any(x=>string.IsNullOrEmpty(x)||x.Length>16384||x.Any(char.IsWhiteSpace)||
            !Uri.TryCreate(x,UriKind.Absolute,out var target)||target.Scheme is not ("http" or "https")||target.UserInfo!=""))return false;
    }
    var url=links!=null?links[0]:open?message.GetProperty("open").GetString():message.GetString();
    if(!Uri.TryCreate(url,UriKind.Absolute,out var u)||u.Scheme is not ("https" or "http")||u.UserInfo!=""||url.Length>16384)return false;
    var root=Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Akis"));
    var tmp=Path.Combine(root.FullName,Guid.NewGuid()+(open?".tmp":".native.tmp"));
    var file=tmp+".link";
    var payload=url;
    if(links!=null)payload=JsonSerializer.Serialize(links);
    else if(open && message.TryGetProperty("site",out var site) && site.ValueKind==JsonValueKind.Object){
        string Site(string key)=>site.TryGetProperty(key,out var value) && value.ValueKind==JsonValueKind.String &&
            Uri.TryCreate(value.GetString(),UriKind.Absolute,out var source) && source.Scheme is "http" or "https" && source.UserInfo==""
                ?source.GetLeftPart(UriPartial.Authority):null;
        payload=JsonSerializer.Serialize(new {Url=url,Origin=Site("origin"),Referer=Site("referer"),
            Playlist=site.TryGetProperty("playlist",out var flag) && flag.ValueKind==JsonValueKind.True});
    }
    File.WriteAllText(tmp,payload);
    File.Move(tmp,file);
    bool dispatched=false;
    try {
        var exe=Path.Combine(AppContext.BaseDirectory,"Wave.exe");
        if(!File.Exists(exe))return false;
        // Explorer keeps Wave alive after the browser closes its native messaging host.
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
        shell.ShellExecute(exe,"",AppContext.BaseDirectory,"open",1);
        // Confirm that a desktop instance started before accepting the handoff.
        bool ready=false;
        for(int i=0;i<80;i++){
            if(EventWaitHandle.TryOpenExisting(@"Local\AkisDownloaderWake",out var wake)){
                using(wake)wake.Set();
                ready=true;
                break;
            }
            Thread.Sleep(100);
        }
        if(!ready)return !File.Exists(file);
        // A direct handoff belongs to Wave even if its dialog is later dismissed.
        if(open){dispatched=true;return true;}
        for(int i=0;i<3000;i++){
            if(File.Exists(file+".ack"))return File.ReadAllText(file+".ack")=="1";
            Thread.Sleep(200);
        }
        return false;
    } finally {if(!dispatched){File.Delete(file);File.Delete(file+".ack");}}
}
bool ok=false;
try{ok=Capture();}catch(Exception){ }
using var writer=new BinaryWriter(Console.OpenStandardOutput());
var result=Encoding.UTF8.GetBytes(ok?"true":"false");
writer.Write(result.Length);
writer.Write(result);
