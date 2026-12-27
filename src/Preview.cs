using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
namespace Akis;

// The reserved .invalid origin never leaves the process.
sealed class SampleHandler():DelegatingHandler(new HttpClientHandler{UseCookies=false}){
    public const string Host="sample.wave.invalid";
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct){
        if(request.RequestUri?.Host!=Host)return base.SendAsync(request,ct);
#if PREVIEW_SMOKE
        int size=request.RequestUri.AbsolutePath switch{"/Atlas.txt"=>6*1048576,"/Veri.csv"=>3*1048576,_=>1048576};
        var range=request.Headers.Range?.Ranges.FirstOrDefault();
        int start=(int)(range?.From??0),end=(int)(range?.To??size-1);
        if(start<0||end<start||end>=size)return Task.FromResult(new HttpResponseMessage(HttpStatusCode.RequestedRangeNotSatisfiable));
        byte[] bytes=new byte[end-start+1];
        var row="Wave,Preview,2026\r\n"u8;
        for(int i=0;i<bytes.Length;i++)bytes[i]=row[(start+i)%row.Length];
        var result=new HttpResponseMessage(range==null?HttpStatusCode.OK:HttpStatusCode.PartialContent){Content=new ByteArrayContent(bytes)};
        result.Headers.ETag=new EntityTagHeaderValue("\"sample-"+size+"\"");
        if(range!=null)result.Content.Headers.ContentRange=new ContentRangeHeaderValue(start,end,size);
        return Task.FromResult(result);
#else
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Gone));
#endif
    }
}
public partial class MainWindow{
    FileGroup? typeFilter;
    bool scheduledOnly;
    void InitPreview(){
        data.Parallel=Math.Clamp(data.Parallel,1,6);
        AllowDrop=true;
        PreviewDragOver+=(_,e)=>{
            e.Effects=e.Data.GetDataPresent(DataFormats.UnicodeText)||e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;
            e.Handled=true;
        };
        PreviewDrop+=(_,e)=>{
            if(Tour.IsVisible){e.Handled=true;return;}
            e.Handled=true;
            try{
                if(e.Data.GetData(DataFormats.FileDrop) is string[] paths && paths.Length==1)Import(paths[0]);
                else if(e.Data.GetData(DataFormats.UnicodeText) is string text)ImportText(text);
            }catch(Exception ex){Notice(ex.Message);}
        };
        PreviewKeyDown+=(_,e)=>{
            if(Tour.IsVisible){if(e.Key==Key.Escape){e.Handled=true;EndGuide();}else if(Keyboard.Modifiers==ModifierKeys.Control)e.Handled=true;return;}
            if(Keyboard.Modifiers!=ModifierKeys.Control)return;
            if(e.Key==Key.N){e.Handled=true;ShowAdd("");}
            if(e.Key==Key.F){e.Handled=true;Search.Focus();Search.SelectAll();}
            if(e.Key==Key.V && Keyboard.FocusedElement is not TextBox){
                e.Handled=true;
                try{ImportText(Clipboard.GetText());}catch(Exception ex){Notice(ex.Message);}
            }
        };
    }
    void Import(string path){
        if(!path.EndsWith(".txt",StringComparison.OrdinalIgnoreCase)||new FileInfo(path).Length>1048576){
            Notice(T("En fazla 1 MB boyutunda bir TXT dosyası seç.","Choose a TXT file up to 1 MB."));return;
        }
        ImportText(File.ReadAllText(path));
    }
    void ImportText(string text){
        var links=text.Split(['\r','\n','\t',' '],StringSplitOptions.RemoveEmptyEntries).Where(Job.Valid).Distinct().Take(201).ToArray();
        if(links.Length is 0 or >200){Notice(T("1–200 HTTP veya HTTPS adresi gerekli.","Provide 1–200 HTTP or HTTPS links."));return;}
        ShowAdd(string.Join("\n",links));
    }
    void CheckSchedule(){
        var now=DateTime.Now;
        bool changed=false;
        foreach(var item in data.Jobs.Where(x=>x.Scheduled<=now && !x.Complete && x.Stop==null)){
            item.Scheduled=null;item.State="Sırada";changed=true;
        }
        if(changed){Save();Pump();}
    }
    bool MatchesPreview(Job j)=>(data.Retro||((!scheduledOnly||j.Scheduled!=null)&&(typeFilter==null||Category(j)==(int)typeFilter))) &&
        (j.DisplayName.Contains(Search.Text,StringComparison.OrdinalIgnoreCase)||
         Uri.TryCreate(j.Url,UriKind.Absolute,out var u)&&u.Host.Contains(Search.Text,StringComparison.OrdinalIgnoreCase));
    [Flags] enum NavGroup { None=0, Downloads=1, Library=2, Tools=4 }
    void NavHeading(NavGroup group,string text){
        var row=new DockPanel();
        var arrow=new TextBlock{FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=10,VerticalAlignment=VerticalAlignment.Center};
        DockPanel.SetDock(arrow,Dock.Right);
        row.Children.Add(arrow);
        row.Children.Add(new TextBlock{Text=text,FontSize=12,FontWeight=FontWeights.SemiBold});
        var header=Btn(Nav,"",()=>{data.Folded^=group;ApplyFolds();Save();});
        header.Tag=group;
        header.Content=row;
        header.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        header.Background=Brushes.Transparent;
        header.Foreground=Paint("RailText");
        header.Opacity=.85;
        header.Margin=new Thickness(0,group==NavGroup.Downloads?0:5,0,1);
        header.Padding=new Thickness(11,4,12,4);
    }
    void ApplyFolds(){
        LayoutRail();
        bool folded=false;
        foreach(var button in Nav.Children.OfType<Button>()){
            if(button.Tag is NavGroup group){
                folded=!Tour.IsVisible && (data.Folded & group)!=0;
                var row=(DockPanel)button.Content;
                ((TextBlock)row.Children[0]).Text=folded?"\uE76C":"\uE70D";
                var action=folded?T("Genişlet","Expand"):T("Daralt","Collapse");
                button.ToolTip=action;
                System.Windows.Automation.AutomationProperties.SetName(button,((TextBlock)row.Children[1]).Text+" · "+action);
            }else button.Visibility=folded?Visibility.Collapsed:Visibility.Visible;
        }
    }
    void PreviewNav(){
        PauseButton.Content??=PlainIcon("pause");
        ResumeButton.Content??=PlainIcon("resume");
        PlanButton.Content??=PlainIcon("\uE823");
        SelectBooks.Content??=PlainIcon("select");
        PlanButton.ToolTip=T("Kuyruk ve planlama","Queue & schedule");
        try{
            var disk=new DriveInfo(Path.GetPathRoot(data.Folder)!);
            FreeSpace.Text=Bytes(disk.AvailableFreeSpace)+T(" boş alan"," free");
        }catch{FreeSpace.Text="";}
        if(data.Retro){typeFilter=null;scheduledOnly=false;return;}
        if(typeFilter!=null||scheduledOnly||storage)foreach(var b in Nav.Children.OfType<Button>()){b.Background=Brushes.Transparent;b.Foreground=Paint("RailText");}
        void Entry(string title,string glyph,Action run,bool active=false){
            var btn=Btn(Nav,"",run);
            btn.Tag=glyph;
            btn.Background=active?Paint("Choice"):Brushes.Transparent;
            btn.Foreground=Paint(active?"Link":"RailText");
            btn.Margin=new Thickness(0,1,0,1);btn.Padding=new Thickness(11,4,8,4);
            var row=new StackPanel{Orientation=Orientation.Horizontal};
            row.Children.Add(Symbol(glyph));
            row.Children.Add(new TextBlock{Text=title,FontWeight=active?FontWeights.SemiBold:FontWeights.Normal});
            btn.HorizontalContentAlignment=HorizontalAlignment.Left;btn.Content=row;
            if(active)Heading.Text=scheduledOnly?T("Planlananlar","Scheduled"):storage?T("Depo","Archive"):title;
        }
        void Select(FileGroup? group){storage=false;chosen=null;ShelfScroll.ScrollToTop();filter=0;typeFilter=group;scheduledOnly=group==null;Refresh();}
        var jobs=examples?displayBooks:data.Jobs;
        Entry(T("Planlananlar","Scheduled")+"   "+jobs.Count(j=>j.Scheduled!=null),"\uE823",()=>Select(null),scheduledOnly);
        NavHeading(NavGroup.Library,T("Kitaplık","Library"));
        Entry(T("Depo","Archive")+"   "+jobs.Count(j=>Archived(j,DateTime.Now)),"archive",()=>OpenShelf(true,examples),storage);
        if(!examples && jobs.Any(j=>Archived(j,DateTime.Now)&&!j.Reviewed))Entry(T("Toparla","Review"),"shelf",ReviewBooks);
        if(examples)Entry(T("Dosyalarıma dön","My downloads"),"shelf",()=>OpenShelf(false));
        var names=new[]{"",T("Arşivler","Archives"),T("Belgeler","Documents"),T("Müzik","Music"),T("Programlar","Programs"),"Video",T("Resimler","Pictures"),T("Diğer","Other")};
        foreach(var group in jobs.Select(x=>(FileGroup)Category(x)).Distinct().Order())
            Entry(names[(int)group],"kind"+(int)group,()=>Select(group),typeFilter==group);
        NavHeading(NavGroup.Tools,T("Araçlar","Tools"));
        Entry(T("İstatistikler","Statistics"),"\uE9D2",Stats);
        Entry(T("Liste içe aktar","Import list"),"\uE8B5",()=>{
            var dlg=new OpenFileDialog{Filter="TXT|*.txt"};if(dlg.ShowDialog(this)==true)Import(dlg.FileName);
        });
    }
#if PREVIEW_SMOKE
    void QueueSamples(){
            var folder=Path.Combine(App.Root,"Samples");
            foreach(var name in new[]{"Atlas.txt","Veri.csv","Wave.txt"}){
                bool later=name=="Wave.txt";
                data.Jobs.Insert(0,new Job{Name=name,Url="https://"+SampleHandler.Host+"/"+name,Folder=folder,
                    Priority=name=="Atlas.txt"?1:0,Rate=name=="Atlas.txt"?160:96,Scheduled=later?DateTime.Now.AddMinutes(1):null,
                    State=later?"Planlandı":"Sırada"});
            }
            ShowDownloads();filter=category=0;typeFilter=null;scheduledOnly=false;Search.Clear();Save();Pump();
    }
#endif
    void Plans(object sender,RoutedEventArgs args){
        var win=Sheet(T("Kuyruk ve planlama","Queue & schedule"),"\uE823",out var b);
        var card=CardPanel(b);
        Label(card,T("Eşzamanlı indirme sayısı","Concurrent downloads"),16,"Text");
        var count=Choices(card,["1","2","3","4","5","6"],data.Parallel-1,6);
        Label(card,T("Öncelikli dosyalar ilk boş sırayı alır. Sayıyı azaltmak devam eden işleri kesmez.","Priority jobs get the next slot. Lowering the limit does not interrupt active downloads."));
        Label(card,T("Gece indirmesi  ·  HH:mm","Night download  ·  HH:mm"));
        var night=new TextBox{Text=data.Night,Background=Paint("Panel")};card.Children.Add(night);
        Label(card,T("Kuyruk bitince  ·  Tek seferlik","After the queue finishes  ·  Once"));
        var power=Choices(card,[T("Hiçbir şey","Do nothing"),T("Uyku","Sleep"),T("Kapat","Shut down")],powerAction,3);
        Label(card,T("Planlananlar dahil tüm işler başarıyla bitince 60 saniye içinde iptal edebilirsin.","After all jobs including scheduled ones succeed, you have 60 seconds to cancel."));
        var list=CardPanel(b);
        Label(list,T("Başlama sırası","Upcoming transfers"),16,"Text");
        var jobs=data.Jobs.AsEnumerable().Reverse().Where(x=>x.State=="Sırada"||x.Scheduled!=null)
            .OrderBy(x=>x.Scheduled??DateTime.MinValue).ThenByDescending(x=>x.Priority).ToList();
        if(jobs.Count==0)Label(list,T("Kuyruk boş. Yeni indirmede veya dosya ayrıntılarında saat seçebilirsin.","No queued jobs. Set a start time in New download or Details."));
        foreach(var job in jobs)Btn(list,(job.Scheduled?.ToString("dd MMM HH:mm")??T("Sırada","Queued"))+"   ·   "+job.DisplayName,()=>{win.Close();Detail(job);});
        Label(b,T("Planlama Wave açıkken çalışır. Kaçırılan işler açılışta başlar.","Keep Wave running. Missed jobs start on launch."));
        Btn(b,T("Kaydet","Save"),()=>{if(!TimeOnly.TryParseExact(night.Text,"HH:mm",out _)){Notice(T("Saat biçimi HH:mm","Use HH:mm"));return;}if(!ArmPower(power()))return;data.Night=night.Text;data.Parallel=count()+1;Save();win.Close();Pump();},true);
        win.ShowDialog();
    }
    sealed record Options(Func<int> Priority,ReadOptions Read);
    delegate bool ReadOptions(out DateTime? when,out int rate);
    Options PlanFields(Panel parent,Job? job){
        var card=CardPanel(parent);
        Label(card,T("Kuyruk önceliği","Queue priority"),15,"Text");
        var priority=Choices(card,["Normal",T("Yüksek","High")],job?.Priority??0,2);
        Label(card,T("Dosya hız sınırı (KB/sn)   ·   0 sınırsız","File speed limit (KB/s)   ·   0 unlimited"));
        var cap=new TextBox{Text=(job?.Rate??0).ToString(),Background=Paint("Panel")};card.Children.Add(cap);
        DateTime initial=job?.Scheduled??DateTime.Now.AddHours(1);
        var toggle=Toggle(card,T("Başlangıcı planla","Schedule start"),job?.Scheduled!=null);
        var row=new StackPanel{Orientation=Orientation.Horizontal};card.Children.Add(row);
        var date=new DatePicker{SelectedDate=initial.Date,DisplayDateStart=DateTime.Today,Width=175};
        var time=new TextBox{Text=initial.ToString("HH:mm"),Width=96,Margin=new Thickness(10,0,0,0),Background=Paint("Panel")};
        row.Children.Add(date);row.Children.Add(time);Label(row,"   HH:mm");
        void Update()=>row.Visibility=toggle.IsChecked==true?Visibility.Visible:Visibility.Collapsed;
        toggle.Click+=(_,_)=>Update();Update();
        Btn(card,T("Gece indir","Download at night")+"   ·   "+data.Night,()=>{var next=DateTime.Today+TimeOnly.Parse(data.Night).ToTimeSpan();date.SelectedDate=next<=DateTime.Now?next.AddDays(1):next;time.Text=data.Night;toggle.IsChecked=true;Update();});
        bool Read(out DateTime? when,out int rate){
            when=null;
            if(!int.TryParse(cap.Text,out rate)||rate is <0 or >1000000){Notice(T("0 ile 1000000 arasında hız gir.","Enter a rate between 0 and 1000000."));return false;}
            if(toggle.IsChecked==true){
                if(date.SelectedDate==null || !TimeOnly.TryParseExact(time.Text,"HH:mm",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var at)
                    || date.SelectedDate.Value+at.ToTimeSpan()<=DateTime.Now){Notice(T("Gelecek bir tarih ve saat seç.","Choose a future date and time."));return false;}
                when=date.SelectedDate.Value+at.ToTimeSpan();
            }
            return true;
        }
        return new(priority,Read);
    }
}
