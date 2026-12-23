using System.IO;
using System.Windows;
namespace Akis;
public partial class MainWindow{
    string SourceName(Job job){
        if(!Uri.TryCreate(job.Url,UriKind.Absolute,out var u))return T("Bilinmeyen kaynak","Unknown source");
        return u.Host==SampleHandler.Host?T("Yerel örnek","Local sample"):u.Host;
    }
    bool CheckCopies(string[] links){
        foreach(var link in links){
            var uri=new Uri(link);
            var found=data.Jobs.OrderByDescending(j=>j.Complete).FirstOrDefault(j=>j.Url==link||
                (j.Complete && !Media.IsStream(link) && Path.HasExtension(uri.AbsolutePath) &&
                 Uri.TryCreate(j.Url,UriKind.Absolute,out var other) && other.GetLeftPart(UriPartial.Path)==uri.GetLeftPart(UriPartial.Path) &&
                 j.DisplayName==DownloadFolders.Suggest(link)));
            if(found==null)continue;
            var title=!found.Complete?T("Bu bağlantı zaten listede","Already in your queue"):
                Archived(found,DateTime.Now)?T("Bu zaten depoda","Already archived"):T("Bu zaten rafında","Already on your shelf");
            var body=found.DisplayName+"   ·   "+SourceName(found)+"\n"+
                (found.Url!=link?T("Aynı adreste farklı parametreler var. ","The URL parameters differ. "):"")+
                T("Yeniden eklemek istiyor musun?","Add it again?");
            if(!Confirm(title,body))return false;
        }
        return true;
    }
    void ShelfTick(){
        var now=DateTime.Now;
        if(!data.Retro){
            UpdateLabels();liveDetail?.Invoke();
            if((now-lastShelf).TotalMinutes>=1)Refresh();
        }
        if(Tour.IsVisible||data.Retro||dialog||!IsActive||OwnedWindows.Count>0||closing||examples)return;
        if(now.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))return;
        var saturday=now.Date.AddDays(now.DayOfWeek==DayOfWeek.Sunday?-1:0);
        if(data.LastReview>=saturday||!data.Jobs.Any(j=>Archived(j,now)&&!j.Reviewed))return;
        data.LastReview=now;Save();ReviewBooks();
    }
    void ReviewBooks(){
        var w=Sheet(T("Hafta sonu toparlama","Weekend review"),"\uE8B7",out var b);
        Label(b,T("İstediğin kitapları rafta tut. Diğerleri Depo’da kalır. Bilgisayarından dosya silinmez.","Keep selected books on the shelf. The rest stay in Archive. No files are deleted."));
        var rows=data.Jobs.Where(j=>Archived(j,DateTime.Now)&&!j.Reviewed).Select(j=>(Job:j,Keep:Toggle(b,j.DisplayName,false))).ToList();
        Btn(b,T("Seçilenleri rafta tut","Keep selected on shelf"),()=>{
            foreach(var row in rows){row.Job.Pinned=row.Keep.IsChecked==true;row.Job.Reviewed=true;}
            Save();w.Close();Refresh();
        },true);
        Btn(b,T("Daha sonra","Later"),w.Close);w.ShowDialog();
    }
}
