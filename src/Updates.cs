using System.Diagnostics;
using System.IO;
namespace Akis;
public partial class MainWindow {
    string lastUpdate="";
    System.Windows.Controls.TextBlock? updateLabel;
    string updateStatus{
        get=>lastUpdate;
        set{lastUpdate=value;if(updateLabel!=null)updateLabel.Text=value;}
    }
    bool checking;
    async Task Check(bool manual,System.Windows.Window? settings=null){
        if(App.Isolated){updateStatus=T("Güncellemeler kurulu sürümden yönetilir.","Updates are managed by the installed version.");return;}
        if(checking||closing||(!manual&&!data.Auto))return;
        checking=true;
        try{
            updateStatus=T("Kontrol ediliyor…","Checking…");
            var version=await Release.Latest();
            if(version==null){updateStatus=T("Wave güncel.","Wave is up to date.");return;}
            updateStatus=T("Yeni sürüm mevcut","Update available")+"  ·  "+version;
            if(closing||(!manual&&!data.Auto)||settings?.IsVisible==false)return;
            if(manual&&!Confirm(updateStatus,T("İndirip kurmak istiyor musun?","Download and install?")))return;
            updateStatus=T("Güncelleme indiriliyor…","Downloading update…");
            var installer=await Release.Fetch(version,percent=>Dispatcher.InvokeAsync(()=>{
                if(checking)updateStatus=percent==100?T("İmza doğrulanıyor…","Verifying signature…"):
                    T("Güncelleme indiriliyor","Downloading update")+$"  {percent}%";
            }));
            updateStatus=T("İndirmeler ve açık pencereler bekleniyor.","Waiting for downloads and dialogs to finish.");
            if(settings?.IsVisible==true)settings.Close();
            while(!closing && (OwnedWindows.Count>0||data.Jobs.Any(j=>j.Stop!=null||j.State=="Sırada")))await Task.Delay(1000);
            if(closing||(!manual&&!data.Auto))return;
            Save();
            Process.Start(new ProcessStartInfo(installer,"/VERYSILENT /NORESTART /SUPPRESSMSGBOXES /UPDATE=1"){UseShellExecute=false});
            ExitWave();
        }catch(Exception){
            updateStatus=T("Güncelleme alınamadı veya doğrulanamadı.","Unable to fetch or verify the update.");
        }finally{checking=false;}
    }
}
