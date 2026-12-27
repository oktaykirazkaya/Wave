using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Akis;

public partial class MainWindow : Window
{
    class Library
    {
        public bool English {get;set;} = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Wave","Language","tr") as string=="en";
        public bool SortByType {get;set;}=true;
        public NavGroup Folded {get;set;}
        public bool Retro {get;set;}
        public bool SeaEffects {get;set;}=true;
        public bool CompactRail {get;set;}
        public bool DetectLinks {get;set;}
        public bool GuideSeen {get;set;}
        public bool Dark {get;set;}=true;
        public DateTime LastReview {get;set;}
        public string Night {get;set;}="02:00";
        public int Parallel {get;set;}=3;
        public bool Notify {get;set;}=true;
        public bool Auto {get;set;}
        public int Pack {get;set;}
        public int Limit {get;set;}
        public bool Tray {get;set;}=true;
        // 0 asks on the next close, 1 keeps Wave in the tray, 2 exits.
        public int CloseAction {get;set;}
        public List<Job> Jobs {get;set;} = [];
        public string Folder {get;set;} = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads");
    }
    readonly string file=Path.Combine(App.Root,"library.json");
    readonly Library data;
    readonly Transfer engine=new(new HttpClient(new SampleHandler()) {Timeout=Timeout.InfiniteTimeSpan});
    readonly string[] filters=["Tüm indirmeler","İndiriliyor","Duraklatıldı","Tamamlandı","Hata","Sırada"];
    readonly string[] icons=["\uE80A","\uE896","\uE769","\uE73E","\uE783","\uE8FD"];
    readonly Dictionary<Job,Action> updates=[];
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(600)};
    int filter;
    bool dialog,closing;
    long last=Environment.TickCount64;
    static Brush Ink(string color)=>(Brush)new BrushConverter().ConvertFromString(color)!;
    static string Bytes(double n) {
        string[] units=["B","KB","MB","GB","TB"];
        int i=0;
        while(n>=1024 && i<4){ n/=1024; i++; }
        return $"{n:0.#} {units[i]}";
    }

    protected override void OnSourceInitialized(EventArgs e){
        base.OnSourceInitialized(e);
        ColourCaption(skins[data.Pack,data.Dark?1:0],data.Dark);
    }

    public MainWindow()
    {
        InitializeComponent();
        try { data=File.Exists(file)?JsonSerializer.Deserialize<Library>(File.ReadAllText(file))! : new(); }
        catch(Exception e) { data=new();Apply();Loaded+=(_,_)=>{Notice(T("Kayıtlar yüklenemedi.","Could not load library.")+"\n"+e.Message);Close();};return; }
        Apply(); SetupTray();InitPreview();
        Harbour.SizeChanged+=(_,_)=>UpdateSea(true);
        SpeedGraph.IsVisibleChanged+=(_,_)=>SyncWaves();
        StateChanged+=(_,_)=>SyncWaves();
        clipboardSequence=GetClipboardSequenceNumber();
        Application.Current.SessionEnding+=(_,_)=>closing=true;
        Loaded+=async (_,_)=>{
            var check=Check(false);
            if(!App.Isolated && (!data.GuideSeen || Environment.GetCommandLineArgs().Contains("--guide")) && !Directory.EnumerateFiles(App.Root,"*.tmp.link").Any())Guide();
            await check;
        };
        foreach(var j in data.Jobs) {
            if(j.Complete && j.FinishedAt==null)try{if(File.Exists(j.Target))j.FinishedAt=File.GetCreationTime(j.Target);}catch(IOException){}catch(UnauthorizedAccessException){}
            if(!j.Complete && j.Parts==0 && j.Quality<0 && Job.Valid(j.Url) && Media.IsStream(j.Url)){
                j.Quality=0;
                j.Name=DownloadFolders.Suggest(j.Url);
            }
            j.State=j.Complete?filters[3]:j.Scheduled!=null?"Planlandı":filters[2];
            if(!j.Complete && j.Parts==4)for(int k=0;k<4;k++)j.SegmentBytes[k]=j.Size(k);
            j.Received=j.Complete?j.Total:Enumerable.Range(0,j.Parts).Sum(j.Size);
            if(!j.Complete&&j.Quality>=0)Media.RestoreProgress(j);
        }
        Refresh();CheckSchedule();
        timer.Tick+=(_,_)=>Tick();
        timer.Start();
        Closing+=(_,e)=>{
            if(!closing && data.CloseAction!=2){
                e.Cancel=true;
                if(data.CloseAction==1)Hide();
                // A dialog cannot be opened reliably until this close has been cancelled.
                else Dispatcher.InvokeAsync(AskClose);
                return;
            }
            closing=true; tray.Visible=false;
            timer.Stop();
            foreach(var j in data.Jobs){j.Stop?.Cancel();j.CloseBody();}
            e.Cancel=data.Jobs.Any(j=>j.Stop!=null);
        };
    }

    void Save() {
        File.WriteAllText(file+".tmp",JsonSerializer.Serialize(data));
        File.Move(file+".tmp",file,true);
    }
    readonly Queue<(long time,double speed)> history=new();
    void Plot(long now,double speed) {
        history.Enqueue((now,speed));
        while(history.Peek().time<now-60000) history.Dequeue();
        if(!DrawWindow)return;
        Rate.Text=Bytes(speed)+T("/sn","/s");
        if(data.Retro)return;
        double width=SpeedGraph.ActualWidth, height=Math.Max(0,SpeedGraph.ActualHeight-2);
        double max=history.Max(p=>p.speed);
        Peak.Text=T("60 sn tepe  ","60s peak  ")+Bytes(max)+T("/sn","/s");
        double peak=Math.Max(1,max);
        var line=new PointCollection{new Point(0,height),new Point(width*(1-(now-history.Peek().time)/60000d),height)};
        // Ease between measurements without overshooting the measured peak.
        foreach(var sample in history){
            var previous=line[^1];
            var next=new Point(width*(1-(now-sample.time)/60000d),height*(1-sample.speed/peak));
            for(int step=1;step<6;step++){
                double t=step/6d;
                line.Add(new Point(previous.X+(next.X-previous.X)*t,previous.Y+(next.Y-previous.Y)*t*t*(3-2*t)));
            }
            line.Add(next);
        }
        Curve.Opacity=history.Any(p=>p.speed>0)?1:0;
        Curve.Points=line;
        Area.Points=new PointCollection(line){new Point(width,height)};
    }
    void Tick() {
        CheckSchedule();
        if(DrawWindow){ShelfTick();UpdateSea();}
        if(App.Wake.WaitOne(0))Restore();
        long now=Environment.TickCount64;
        foreach(var j in data.Jobs.Where(j=>j.Stop!=null)) {
            long n=Interlocked.Read(ref j.Received);
            j.Speed=Math.Max(0,n-j.Previous)*1000d/Math.Max(1,now-last);
            if(n>0 && j.Capture!=null){Bridge.Reply(j.Capture,true);j.Capture=null;}
            j.Previous=n;
        }
        last=now;
        if(DrawWindow)foreach(var update in updates.Values)update();
        if(graphActive)Plot(now,data.Jobs.Sum(j=>j.Speed));
        UpdateTaskbar();
        CheckDesktopActions();
        if(dialog || OwnedWindows.Count>0) return;
        var link=Directory.EnumerateFiles(App.Root,"*.tmp.link").FirstOrDefault();
        if(link==null) return;
        var url=File.ReadAllText(link);
        File.Delete(link);
        Restore();
        if(Tour.IsVisible)EndGuide();
        if(url.StartsWith('[')){
            try{
                if(JsonSerializer.Deserialize<string[]>(url) is {Length:>0 and <=200} batch && batch.All(Job.Valid))
                    ShowAdd(string.Join("\n",batch.Distinct()));
            }catch(JsonException){}
            return;
        }
        if(url.StartsWith('{')){
            try{
                var source=JsonSerializer.Deserialize<PlayerLink>(url);
                if(source!=null && Job.Valid(source.Url))ShowAdd(source.Url,link,source);
            }catch(JsonException){}
        }else ShowAdd(url,link);
    }

    void Pump() {
        if(closing) return;
        foreach(var j in data.Jobs.AsEnumerable().Reverse().Where(j=>j.State=="Sırada").OrderByDescending(j=>j.Priority).Take(data.Parallel-data.Jobs.Count(j=>j.Stop!=null)).ToList())
            Start(j);
        Refresh();
    }
    async void Start(Job j) {
        j.State=filters[1]; j.Error=null;j.Scheduled=null;j.NextSlot=0;
        using var stop=new CancellationTokenSource();
        j.Stop=stop;
        try { await Task.Run(()=>j.Quality>=0 ? Media.Run(j,j.EffectiveRate(data.Limit),stop.Token) : engine.Run(j,()=>Dispatcher.Invoke(()=>{Save();if(!closing)Refresh();}),stop.Token)); }
        catch(HttpRequestException ex) when((int?)ex.StatusCode is 401 or 403 && j.Capture!=null){
            j.Error=T("İndirme Firefox’a bırakıldı.","Download handed back to Firefox.");
        }
        catch(Exception e) { if(!stop.IsCancellationRequested) j.Error=e is OperationCanceledException?L("Bağlantı zaman aşımına uğradı."):e.Message; }
        if(j.Complete)j.FinishedAt=DateTime.Now;
        if(data.Notify && !closing && (j.Complete||j.Error!=null))
            try{tray.ShowBalloonTip(3000,j.Complete?T("İndirme tamamlandı","Download complete"):T("İndirme hatası","Download failed"),j.DisplayName,System.Windows.Forms.ToolTipIcon.Info);}catch(System.ComponentModel.Win32Exception){}
        Bridge.Reply(j.Capture,j.Complete);j.Capture=null;
        j.Stop=null; j.Speed=0;
        j.State=j.Complete?filters[3]:j.Error!=null?filters[4]:filters[2];
        try { Save(); } catch(IOException e) { Notice(e.Message); }
        if(closing) { if(data.Jobs.All(x=>x.Stop==null)) Close(); return; }
        DockBoat(j);
        Pump();
        FinishQueueJob(j);
        SignalArrival(j);
    }
    void PauseAll(object s,RoutedEventArgs e)=>PauseJobs(data.Jobs);
    void ResumeAll(object s,RoutedEventArgs e) {
        foreach(var j in data.Jobs.Where(j=>!j.Complete && j.Stop==null && j.Scheduled==null)){j.State="Sırada";j.Error=null;}
        Pump();
    }
    void SearchChanged(object s,TextChangedEventArgs e)=>Refresh();

    void Refresh() {
        if(data.Retro){ShowDownloads();marked.Clear();selecting=false;}
        var jobs=examples?displayBooks:data.Jobs;
        PauseButton.IsEnabled=!examples&&data.Jobs.Any(j=>j.Stop!=null || j.State=="Sırada");
        ResumeButton.IsEnabled=!examples&&data.Jobs.Any(j=>!j.Complete && j.Stop==null && j.Scheduled==null && j.State!="Sırada");
        var focused=Nav.Children.OfType<Button>().FirstOrDefault(b=>b.IsKeyboardFocused);
        var focusIndex=focused==null?-1:Nav.Children.IndexOf(focused);
        LocationLabel.Text=data.Folder;
        LocationLabel.ToolTip=data.Folder;
        Hint.Visibility=Search.Text.Length==0?Visibility.Visible:Visibility.Hidden;
        Heading.Text=L(filters[filter]);
        Nav.Children.Clear();
        if(!data.Retro)NavHeading(NavGroup.Downloads,T("İndirmeler","Downloads"));
        for(int i=0;i<filters.Length;i++) {
            int n=i;
            var panel=new DockPanel();
            var count=new TextBlock{Text=jobs.Count(j=>Match(j,n)).ToString(),Opacity=.75};
            DockPanel.SetDock(count,Dock.Right);
            panel.Children.Add(count);
            panel.Children.Add(Symbol(icons[i]));
            panel.Children.Add(new TextBlock{Text=L(filters[i])});
            var b=new Button{Content=panel,HorizontalContentAlignment=HorizontalAlignment.Stretch,Padding=new Thickness(11,4,11,4),FontWeight=i==filter?FontWeights.SemiBold:FontWeights.Normal,Margin=new Thickness(0,1,0,1)};
            b.Background=i==filter?Paint("Choice"):Brushes.Transparent; b.Foreground=Paint(i==filter?"Link":"RailText");
            b.Click+=(_,_)=>{storage=false;chosen=null;ShelfScroll.ScrollToTop();filter=n;typeFilter=null;scheduledOnly=false;Refresh();};
            Nav.Children.Add(b);
        }
        PreviewNav();
        ApplyFolds();
        if(focusIndex>=0 && focusIndex<Nav.Children.Count)Nav.Children[focusIndex].Focus();
        if(Tour.Visibility==Visibility.Visible)Dispatcher.InvokeAsync(PositionGuide);
        TrackQueue();UpdateChrome();
        updates.Clear();
        var visible=jobs.Where(j=>Match(j,filter)&&MatchesPreview(j)&&(!storage||Archived(j,DateTime.Now))).ToList();
        if(data.Retro)visible=RefreshRetro(visible);
        else DrawBooks(visible);
        Results.Text=visible.Count==jobs.Count?"":$"{visible.Count} / {jobs.Count} "+T("dosya","files");
        EmptyTitle.Text=data.Jobs.Count==0?L("İlk indirmeni başlat"):L("Dosya bulunamadı");
        EmptyTitle.Visibility=visible.Count==0?Visibility.Visible:Visibility.Collapsed;
        if(examples)Heading.Text+="  ·  "+T("Örnek","Sample");

        Summary.Text=examples?T("Örnek dosyalar   ·   Gerçek indirme yapılmıyor","Sample files   ·   No real transfers in this demo"):$"{data.Jobs.Count(j=>j.Stop!=null)} {T("etkin","active")}    ·    {data.Jobs.Count(j=>j.State=="Sırada")} {T("sırada","queued")}    ·    {data.Jobs.Count} {T("toplam","total")}";
    }
    bool Match(Job j,int i)=>i==0 || j.State==filters[i];
    string LocalError(string message){
        if(message==Transfer.Changed)return T(message,"File or range support changed. Parts were kept. Check the link in Details.");
        if(message.StartsWith("video-"))return message switch {
            "video-timeout"=>T("Video yanıt vermedi. Yeniden dene.","Video timed out. Try again."),
            "video-login"=>T("Video için oturum açılması gerekiyor.","This video requires sign-in."),
            "video-denied"=>T("Video sunucusu erişimi reddetti (403).","Video server denied access (403)."),
            "video-missing"=>T("Video bağlantısı bulunamadı (404). Sayfayı yenileyip videoyu tekrar Wave’e gönder.","Video link not found (404). Refresh the page and send the video to Wave again."),
            "video-rate"=>T("Çok fazla istek (429). Daha sonra dene.","Too many requests (429). Try later."),
            "video-format"=>T("Bu kalite bulunamadı. Başka bir kalite seç.","Format unavailable. Select another quality."),
            "video-space"=>T("Diskte yer kalmadı.","Disk is full."),
            "video-merge"=>T("Video işlenemedi. Ses ve görüntü dosyalarını kontrol et.","Video processing failed. Check audio and video files."),
            "video-unavailable"=>T("Video kullanılamıyor.","Video unavailable."),
            _=>T("Video indirilemedi.","Video download failed.")};
        if(!data.English)return message;
        if(message.StartsWith("HTTP 40"))return message.Split('·')[0]+"· Access denied. Sign in and refresh the link or save in your browser.";
        return message switch {
            "Bağlantı kesildi."=>"Disconnected.", "Beklenmeyen veri boyutu."=>"Unexpected data size.",
            "Aktarım yarıda kesildi."=>"Transfer interrupted.", "Dosya yanıtı geçersiz."=>"Invalid file response.",
            "Dosya boyutu doğrulanamadı."=>"Could not verify file size.",
            "Sunucu dosyayı veya istenen aralığı değiştirdi. Yeniden deneyin."=>"File or range changed. Please retry.",_=>message};
    }
    void Choose(object s,RoutedEventArgs e) {
        var picker=new OpenFolderDialog{Title=L("Yeni indirmelerin konumu")};
        if(picker.ShowDialog(this)==true) {data.Folder=picker.FolderName;Save();Refresh();}
    }
}
