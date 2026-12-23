using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Data;
using System.IO;
using System.Diagnostics;
using System.ComponentModel;

namespace Akis;
public partial class MainWindow {
    int category;
    bool retroReady;
    Job? Selected=>(Table.SelectedItem as RetroRow)?.Job;
    class RetroRow(MainWindow owner,Job job):INotifyPropertyChanged {
        public Job Job=>job;
        public long ByteCount=>job.Received;
        public double BytesPerSecond=>job.Speed;
        public double Progress=>Math.Max(0,job.Fraction);
        public double Seconds=>job.Speed>0?Math.Max(0,(job.Total-job.Received)/job.Speed):double.MaxValue;
        public string Name=>job.DisplayName;
        public string Size=>job.Total>0?Bytes(job.Total):"—";
        public string Received=>Bytes(job.Received);
        public string State=>job.Stop!=null && job.ProcessingVideo?owner.T("İşleniyor","Processing"):owner.L(job.State);
        public string Percent=>job.ProgressText;
        public string Speed=>job.Speed>0?Bytes(job.Speed)+owner.T("/sn","/s"):"—";
        public string Left=>job.Speed>0 && job.Total>job.Received ? TimeSpan.FromSeconds(Math.Min(31536000,Math.Ceiling((job.Total-job.Received)/job.Speed))).ToString("c"):"—";
        public string Source=>Uri.TryCreate(job.Url,UriKind.Absolute,out var uri)?uri.Host:"";
        public string Folder=>job.Folder;
        public event PropertyChangedEventHandler? PropertyChanged;
        public void Tick()=>PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(null));
    }
    static int Category(Job j)=>(int)(j.Group??DownloadFolders.Classify(j.Name));
    void RetroAction(Action<Job> action){
        if(Selected is not Job job){RetroDetail.Text=T("Önce bir dosya seç.","Select a file first.");return;}
        try{action(job);}catch(Exception ex){Notice(ex.Message);}
    }
    void RetroOpen(Job j){
        if(j.Complete)Process.Start("explorer.exe","/select,\""+j.Target+"\"");
        else if(j.Error?.StartsWith("HTTP 40")==true&&Job.Valid(j.Url))Process.Start(new ProcessStartInfo(new Uri(j.Url).AbsoluteUri){UseShellExecute=true});
        else if(j.Stop==null){j.Scheduled=null;j.State="Sırada";Save();Pump();}
    }
    void SetupRetro(){
        Modern.Visibility=data.Retro?Visibility.Collapsed:Visibility.Visible;
        Retro.Visibility=data.Retro?Visibility.Visible:Visibility.Collapsed;
        if(!data.Retro){category=0;return;}
        if(!retroReady){
            Table.SelectionChanged+=(_,_)=>{
                var j=Selected;
                RetroDetail.Text=j?.Error is string message?message=="video-error"?T("Video indirilemedi.","Video unavailable."):LocalError(message):j?.Target??data.Folder;
                RetroDetail.ToolTip=RetroDetail.Text;
            };
            Table.PreviewKeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Enter && Selected!=null){e.Handled=true;RetroAction(RetroOpen);}};
            Table.MouseDoubleClick+=(_,e)=>{
                if(e.OriginalSource is DependencyObject o && ItemsControl.ContainerFromElement(Table,o) is DataGridRow)RetroAction(RetroOpen);
            };
            retroReady=true;
        }
        RetroTools.Children.Clear();
        void Tool(string icon,string text,Action onClick){
            var box=new StackPanel();
            box.Children.Add(new TextBlock{Text=icon,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=23,Foreground=Paint("Link"),HorizontalAlignment=HorizontalAlignment.Center});
            box.Children.Add(new TextBlock{Text=text,FontWeight=FontWeights.Normal,FontSize=12,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,5,0,0)});
            var button=Btn(RetroTools,"",onClick);button.Content=box;button.MinWidth=68;button.Background=Brushes.Transparent;
            button.Padding=new Thickness(8,5,8,5);button.Margin=new Thickness(1);
        }
        Tool("\uE710",T("URL ekle","Add URL"),()=>ShowAdd(""));
        Tool("\uE768",L("Sürdür"),()=>RetroAction(j=>{if(!j.Complete&&j.Stop==null){j.Scheduled=null;j.State="Sırada";Save();Pump();}}));
        Tool("\uE769",L("Duraklat"),()=>RetroAction(j=>{
            if(j.Stop!=null)j.Stop.Cancel();
            else if(j.State=="Sırada"){j.State=filters[2];Bridge.Reply(j.Capture,false);j.Capture=null;Refresh();}
        }));
        Tool("\uE71A",T("Hepsini durdur","Pause all"),()=>PauseAll(this,new()));
        Tool("\uE72C",T("Hepsini sürdür","Resume all"),()=>ResumeAll(this,new()));
        Tool("\uE74D",T("Kaldır","Remove"),()=>RetroAction(j=>{
            if(j.Stop!=null){Notice(T("Önce indirmeyi duraklat.","Pause the download first."));return;}
            if(!Confirm(L("Listeden kaldır"),j.Complete?T("Dosya diskte kalacak.","The file will stay on disk."):T("Geçici parçalar silinecek.","Temporary parts will be deleted."))||j.Stop!=null)return;
            if(!j.Complete)j.ClearParts();
            Bridge.Reply(j.Capture,false);data.Jobs.Remove(j);Save();Refresh();
        }));
        Tool("\uE838",T("Klasör","Folder"),()=>Process.Start(new ProcessStartInfo(Selected?.Folder??data.Folder){UseShellExecute=true}));
        Tool("\uE8B7",T("Konum seç","Save to"),()=>Choose(this,new()));
        Tool("\uE774",T("Tarayıcı","Browser"),()=>Connect(this,new()));
        Tool("\uE823",T("Kuyruk","Queue"),()=>Plans(this,new()));
        Tool("\uE946",T("Ayrıntılar","Details"),()=>RetroAction(Detail));
        Tool("\uE713",T("Ayarlar","Settings"),()=>Settings(this,new()));
        Tool("\uE9D2",T("İstatistik","Stats"),Stats);
        Tool("\uE7C1",T("Örnek","Sample"),Samples);
        Table.Columns.Clear();
        void Column(string label,string key,int width,string? sort=null){
            Table.Columns.Add(new DataGridTextColumn{Header=label,Binding=new Binding(key){Mode=BindingMode.OneWay},Width=width==0?new DataGridLength(1,DataGridLengthUnitType.Star):new DataGridLength(width),MinWidth=width==0?200:65,SortMemberPath=sort??key});
        }
        Column(T("Dosya adı","File name"),"Name",0);
        Column(T("Boyut","Size"),"Size",90,"Job.Total");
        Column(T("Durum","Status"),"State",112);
        Column(T("İlerleme","Progress"),"Percent",84,"Progress");
        Column(T("Kalan süre","Time left"),"Left",94,"Seconds");
        Column(T("Hız","Speed"),"Speed",98,"BytesPerSecond");
        Column(T("İndirilen","Received"),"Received",90,"ByteCount");
        Column(T("Kaynak","Source"),"Source",170);
        Column(T("Klasör","Folder"),"Folder",245);
    }
    List<Job> RefreshRetro(List<Job> visible){
        var names=data.English?new[]{"All downloads","Archives","Documents","Music","Programs","Video","Images","Other"}:
            new[]{"Tüm indirmeler","Arşivler","Belgeler","Müzik","Programlar","Video","Görseller","Diğer"};
        RetroNav.Children.Clear();
        void Entry(string text,int count,bool active,Action action){
            var b=Btn(RetroNav,"",action);
            b.Background=active?Paint("Choice"):Brushes.Transparent;b.Foreground=Paint(active?"Link":"RailText");
            b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Padding=new Thickness(9,6,9,6);b.Margin=new Thickness(0,1,0,1);
            var p=new DockPanel();
            var total=new TextBlock{Text=count.ToString(),Opacity=.8};DockPanel.SetDock(total,Dock.Right);p.Children.Add(total);
            p.Children.Add(new TextBlock{Text=text,TextTrimming=TextTrimming.CharacterEllipsis,FontWeight=active?FontWeights.SemiBold:FontWeights.Normal});
            b.Content=p;
        }
        Label(RetroNav,T("KATEGORİLER","CATEGORIES"),11);
        for(int i=0;i<names.Length;i++){
            int k=i;
            Entry(names[i],data.Jobs.Count(j=>k==0||Category(j)==k),category==i&&filter==0,()=>{category=k;filter=0;Refresh();});
        }
        Label(RetroNav,T("DURUM","STATUS"),11);
        for(int i=1;i<filters.Length;i++){
            int k=i;
            Entry(L(filters[i]),data.Jobs.Count(j=>Match(j,k)),filter==i,()=>{category=0;filter=k;Refresh();});
        }
        if(category!=0)visible=visible.Where(j=>Category(j)==category).ToList();
        RetroHeading.Text=filter>0?L(filters[filter]):names[category];
        var selected=Selected;
        var list=visible.Select(j=>new RetroRow(this,j)).ToList();
        foreach(var row in list)if(row.Job.Stop!=null)updates[row.Job]=row.Tick;
        var sort=Table.Items.SortDescriptions.ToArray();
        Table.ItemsSource=list;
        foreach(var order in sort){
            Table.Items.SortDescriptions.Add(order);
            var column=Table.Columns.FirstOrDefault(c=>c.SortMemberPath==order.PropertyName);
            if(column!=null)column.SortDirection=order.Direction;
        }
        Table.SelectedItem=list.FirstOrDefault(r=>r.Job==selected);
        if(Selected==null)RetroDetail.Text=data.Folder;
        return visible;
    }
}
