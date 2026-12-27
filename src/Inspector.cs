using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Security.Cryptography;
using System.Windows.Media;
namespace Akis;
public partial class MainWindow{
    void Stats(){
        var win=Sheet(T("İstatistikler","Statistics"),"\uE9D2",out var b);
        var done=data.Jobs.Where(j=>j.Complete).ToList();
        var header=CardPanel(b);
        Label(header,Bytes(done.Sum(j=>(double)j.Total)),28,"Text");
        Label(header,done.Count+T(" tamamlanan dosya   ·   Bugün "," completed files   ·   Today ")+Bytes(done.Where(j=>j.FinishedAt?.Date==DateTime.Today).Sum(j=>(double)j.Total)));
        var groups=done.GroupBy(Category).Select(g=>new {Type=g.Key,Total=g.Sum(j=>(double)j.Total),Count=g.Count()}).OrderByDescending(g=>g.Total);
        var names=new[]{"",T("Arşivler","Archives"),T("Belgeler","Documents"),T("Müzik","Music"),T("Programlar","Programs"),"Video",T("Resimler","Pictures"),T("Diğer","Other")};
        double total=done.Sum(j=>(double)j.Total);
        foreach(var g in groups){
            var line=new DockPanel();b.Children.Add(line);
            var size=Label(line,Bytes(g.Total),14,"Text");DockPanel.SetDock(size,Dock.Right);
            Label(line,names[g.Type]+"   ·   "+g.Count);
            b.Children.Add(new ProgressBar{Maximum=Math.Max(1,total),Value=g.Total,Height=6,Foreground=Paint("Link"),Background=Paint("Line"),BorderThickness=new Thickness(0),Margin=new Thickness(0,0,0,10)});
        }
        Label(b,T("Hesaplama, listede kalan tamamlanmış dosyalara dayanır.","Based on completed files still in the list."));
        Label(b,T("Bekleyen","Queued")+"   "+data.Jobs.Count(x=>x.State=="Sırada")+"       "+T("Planlanan","Scheduled")+"   "+data.Jobs.Count(x=>x.Scheduled!=null)+"       "+T("Hata","Failed")+"   "+data.Jobs.Count(x=>x.Error!=null));
        if(data.Jobs.Any(x=>x.Error!=null))Btn(b,T("Hatalı indirmeleri yeniden dene","Retry failed downloads"),()=>{
            foreach(var j in data.Jobs.Where(x=>x.Error!=null && x.Stop==null && !x.Complete)){j.Error=null;j.State="Sırada";}
            win.Close();Pump();
        });
        Btn(b,T("Listeyi TXT olarak dışa aktar","Export links to TXT"),()=>{
            var dlg=new Microsoft.Win32.SaveFileDialog{Filter="TXT|*.txt",FileName="Wave-links.txt"};
            if(dlg.ShowDialog(win)==true && Confirm(T("Özel bağlantılar","Private links"),T("Adresler erişim bilgileri içerebilir. Dosyayı yalnızca kendin için sakla.","URLs may include access tokens. Keep the file private.")))
                File.WriteAllLines(dlg.FileName,data.Jobs.Where(j=>new Uri(j.Url).Host!=SampleHandler.Host).Select(j=>j.Url));
        });
        win.ShowDialog();
    }
    void Detail(Job j){
        var win=Sheet(T("Dosya ayrıntıları","File details"),"\uE946",out var b);
        var card=CardPanel(b);
        Label(card,j.DisplayName,18,"Text");
        Label(card,new Uri(j.Url).Host+"   ·   "+(j.Total>0?Bytes(j.Total):"—")+"   ·   "+L(j.State));
        Label(card,j.Folder,13);
        Btn(card,T("Bağlantıyı kopyala","Copy link"),()=>Clipboard.SetText(j.Url));
        if(j.Complete){
            Label(b,T("Dosya doğrulama","File verification"),16,"Text");
            var hash=new TextBox{IsReadOnly=true,TextWrapping=TextWrapping.Wrap,Background=Paint("Base")};b.Children.Add(hash);
            Label(b,T("Karşılaştırılacak SHA-256 (isteğe bağlı)","Expected SHA-256 (optional)"));
            var expected=new TextBox{TextWrapping=TextWrapping.Wrap,Background=Paint("Base")};b.Children.Add(expected);
            var status=Label(b,"");
            using var cancel=new CancellationTokenSource();
            win.Closed+=(_,_)=>cancel.Cancel();
            bool busy=false;
            Btn(b,T("SHA-256 hesapla","Calculate SHA-256"),async()=>{
                if(busy)return;
                busy=true;status.Text=T("Hesaplanıyor…","Calculating…");
                try{
                    using var stream=File.OpenRead(j.Target);
                    hash.Text=Convert.ToHexString(await SHA256.HashDataAsync(stream,cancel.Token));
                    status.Text=expected.Text.Trim().Length==0?T("Hesaplandı","Calculated"):hash.Text.Equals(expected.Text.Trim(),StringComparison.OrdinalIgnoreCase)?T("Eşleşti","Match"):T("Eşleşmedi","Mismatch");
                }catch(Exception ex){status.Text=ex.Message;}finally{busy=false;}
            },true);
            win.ShowDialog();return;
        }
        if(j.Stop!=null){
            Label(b,T("Hız ve önceliği değiştirmek için önce duraklat.","Pause before changing speed and priority."));
            Btn(b,L("Duraklat"),()=>{j.Stop?.Cancel();win.Close();},true);
        }else{
            var options=PlanFields(b,j);
            var replace=Toggle(b,T("Süresi dolan bağlantıyı değiştir","Replace expired link"),false);
            var url=new TextBox{TextWrapping=TextWrapping.Wrap,MaxHeight=86,Visibility=Visibility.Collapsed,Background=Paint("Base")};
            b.Children.Add(url);
            var restart=Toggle(b,T("Geçici parçaları silip baştan indir","Discard partial data and start over"),false);
            restart.Visibility=j.Parts>0||j.SavedVideoBytes>0?Visibility.Visible:Visibility.Collapsed;
            replace.Click+=(_,_)=>url.Visibility=replace.IsChecked==true?Visibility.Visible:Visibility.Collapsed;
            Btn(b,T("Değişiklikleri kaydet","Save changes"),()=>{
                if(!data.Jobs.Contains(j)||j.Stop!=null||j.Complete){win.Close();return;}
                if(!options.Read(out var at,out var rate))return;
                var address=replace.IsChecked==true?url.Text.Trim():j.Url;
                if(!Job.Valid(address)){Notice(T("Geçersiz bağlantı","Invalid link"));return;}
                if(restart.IsChecked==true){
                    if(!Confirm(T("Baştan indir","Restart download"),T("Kaydedilen parçalar silinecek. Bu işlem geri alınamaz.","Saved parts will be permanently deleted.")))return;
                    if(!data.Jobs.Contains(j)||j.Stop!=null||j.Complete){win.Close();return;}
                    j.ClearParts();Array.Clear(j.SegmentBytes);
                    j.Parts=0;j.Received=j.Total=j.Previous=0;j.Validator=null;j.VideoTenths=-1;
                }
                if(address!=j.Url){
                    if((j.Parts>0||j.SavedVideoBytes>0)&&!j.CanRenew(address)){
                        Notice(T("Bu adreste dosyanın aynı olduğu doğrulanamıyor. Parçalar korundu. Yeni bir indirme ekleyebilir veya baştan indirmeyi seçebilirsin.","Cannot verify this replacement. Saved parts are intact. Add a separate download or choose to start over."));
                        return;
                    }
                    j.CloseBody();j.Url=address;j.Origin=j.Referer=null;
                    if(Media.IsStream(address)){j.Quality=Math.Max(0,j.Quality);j.Name=Path.ChangeExtension(j.Name,".mkv");}
                    else j.Quality=-1;
                }
                j.Priority=options.Priority();j.Rate=rate;j.Scheduled=at;j.Error=null;
                j.State=at!=null?"Planlandı":j.State=="Sırada"?"Sırada":filters[2];
                Save();win.Close();Pump();
            },true);
        }
        win.ShowDialog();
    }
}
