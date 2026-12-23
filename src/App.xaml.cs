using System.IO;
using System.Windows;
namespace Akis;

public partial class App : Application
{
    public static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Akis");
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool AllowSetForegroundWindow(int processId);
    Mutex? instance;
    internal static readonly EventWaitHandle Wake=new(false,EventResetMode.AutoReset,@"Local\AkisDownloaderWake");
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Directory.CreateDirectory(Root);
        if(e.Args is ["--register-browser"]){Bridge.Register();Shutdown();return;}
        if(e.Args.Length==1 && e.Args[0].StartsWith("akis://add/",StringComparison.OrdinalIgnoreCase)) {
            var url=Uri.UnescapeDataString(e.Args[0][11..]);
            if(Job.Valid(url)) {
                var path=Path.Combine(Root, Guid.NewGuid()+".tmp");
                File.WriteAllText(path,url);
                File.Move(path,path+".link");
            }
        }
        instance=new Mutex(true,@"Local\AkisDownloaderDesktop",out bool first);
        if(!first) {
            // Pass the browser launch's foreground permission to the existing instance.
            using var self=System.Diagnostics.Process.GetCurrentProcess();
            foreach(var other in System.Diagnostics.Process.GetProcessesByName(self.ProcessName)){
                using(other){
                    try{
                        if(other.Id!=self.Id && other.SessionId==self.SessionId &&
                           string.Equals(other.MainModule?.FileName,Environment.ProcessPath,StringComparison.OrdinalIgnoreCase))
                            AllowSetForegroundWindow(other.Id);
                    }catch(Exception ex) when(ex is InvalidOperationException or System.ComponentModel.Win32Exception){}
                }
            }
            Wake.Set();
            Shutdown(); return;
        }
        _=Wake;
        new MainWindow().Show();
    }
}
