using Microsoft.Win32;
using System.IO;
using System.Text.Json;
namespace Akis;

static class Bridge
{
    public static void Register(){
        using var key=Registry.CurrentUser.CreateSubKey(@"Software\Classes\akis");
        key.SetValue("","URL:Wave Download Manager");key.SetValue("URL Protocol","");
        using var cmd=key.CreateSubKey(@"shell\open\command");
        cmd.SetValue("",$"\"{Environment.ProcessPath}\" \"%1\"");
        var manifest=Path.Combine(App.Root,"wave.json");
        File.WriteAllText(manifest,JsonSerializer.Serialize(new {
            name="wave.manager",description="Wave Download Manager",type="stdio",
            path=Path.Combine(AppContext.BaseDirectory,"WaveBridge.exe"),
            allowed_extensions=new[]{"akis-video@akis.local"}
        }));
        using var host=Registry.CurrentUser.CreateSubKey(@"Software\Mozilla\NativeMessagingHosts\wave.manager");
        host.SetValue("",manifest);
        var chromium=Path.Combine(App.Root,"wave-chromium.json");
        File.WriteAllText(chromium,JsonSerializer.Serialize(new {
            name="wave.manager",description="Wave Download Manager",type="stdio",
            path=Path.Combine(AppContext.BaseDirectory,"WaveBridge.exe"),
            allowed_origins=new[]{
                "chrome-extension://olnopocbljpjfaoodegmgnphifgpjjip/", // Bundled Chromium extension
                "chrome-extension://knoffpfahhphklkganefnjnebcenelbh/"  // Microsoft Edge Add-ons
            }
        }));
        foreach(var browser in new[]{@"Google\Chrome",@"Microsoft\Edge"}){
            using var native=Registry.CurrentUser.CreateSubKey($@"Software\{browser}\NativeMessagingHosts\wave.manager");
            native.SetValue("",chromium);
        }
    }
    public static void Reply(string? link,bool ok){
        if(link?.EndsWith(".native.tmp.link")==true){
            try{File.WriteAllText(link+".ack",ok?"1":"0");}catch(IOException){}
        }
    }
}
