using System.Windows;
using System.Windows.Controls;

namespace Akis;
public partial class MainWindow
{
    bool selecting;
    readonly HashSet<Job> marked=[];
    HashSet<Job> RetroSelected()=>Table.SelectedItems.OfType<RetroRow>().Select(row=>row.Job).ToHashSet();
    void ToggleSelection(object sender,RoutedEventArgs e){
        selecting=!selecting;
        marked.Clear();Refresh();
    }
    void PrepareSelection(List<Job> visible){
        if(examples||visible.Count==0)selecting=false;
        if(selecting)marked.IntersectWith(visible);else marked.Clear();
        SelectBooks.IsEnabled=!examples&&visible.Count>0;
        SelectBooks.Background=selecting?Paint("Choice"):System.Windows.Media.Brushes.Transparent;
        SelectBooks.ToolTip=selecting?T("Seçimi bitir","Done selecting"):T("Birden çok dosya seç  ·  Ctrl + tık","Select multiple files  ·  Ctrl + click");
        PauseButton.Visibility=ResumeButton.Visibility=selecting?Visibility.Collapsed:Visibility.Visible;
    }
    void SelectionTools(List<Job> list){
        liveDetail=null;ShelfRate.Text=ShelfBytes.Text="";
        ShelfDetail.Background=Paint("Base");
        var panel=new StackPanel{Margin=new Thickness(16)};
        ShelfDetail.Child=panel;
        Label(panel,marked.Count+T(" dosya seçildi"," selected"),18,"Text");
        Label(panel,Bytes(marked.Sum(j=>(double)j.Total)),14);
        bool all=marked.Count==list.Count;
        Btn(panel,all?T("Seçimi temizle","Clear selection"):T("Tümünü seç","Select all"),()=>{
            if(all)marked.Clear();else marked.UnionWith(list);
            Refresh();
        });
        Btn(panel,L("Duraklat"),()=>PauseJobs(marked.ToArray()),true).IsEnabled=marked.Any(j=>j.Stop!=null||j.State=="Sırada");
        Btn(panel,L("Sürdür"),()=>ResumeJobs(marked.ToArray())).IsEnabled=marked.Any(CanResume);
        Btn(panel,L("Listeden kaldır"),()=>RemoveJobs(marked.ToArray())).IsEnabled=marked.Count>0;
    }
    static bool CanResume(Job j)=>!j.Complete&&j.Stop==null&&j.Scheduled==null&&j.State!="Sırada";
    void ResumeJobs(IEnumerable<Job> jobs){
        foreach(var j in jobs.Where(CanResume)){j.State="Sırada";j.Error=null;}
        Pump();
    }
    void PauseJobs(IEnumerable<Job> jobs){
        foreach(var j in jobs){
            if(j.State=="Sırada"){j.State=filters[2];Bridge.Reply(j.Capture,false);j.Capture=null;}
            j.Stop?.Cancel();
        }
        Refresh();
    }
    void RemoveJobs(IReadOnlyCollection<Job> jobs){
        if(jobs.Count==0)return;
        if(jobs.Any(j=>j.Stop!=null)){Notice(T("Önce indirmeleri duraklat.","Pause downloads first."));return;}
        if(!Confirm(L("Listeden kaldır")+" ("+jobs.Count+")",T("Tamamlanan dosyalar diskte kalır. Yarım indirmelerin geçici parçaları silinir.","Completed files stay on disk. Temporary parts of unfinished downloads will be deleted.")))return;
        if(jobs.Any(j=>j.Stop!=null))return;
        try{
            foreach(var j in jobs){
                if(!j.Complete)j.ClearParts();
                Bridge.Reply(j.Capture,false);data.Jobs.Remove(j);
            }
            selecting=false;
        }finally{Save();Refresh();}
    }
}
