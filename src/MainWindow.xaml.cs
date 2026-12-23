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
        public bool Retro {get;set;}
        public bool GuideSeen {get;set;}
        public bool Dark {get;set;}
        public bool Auto {get;set;}
        public int Pack {get;set;}
        public int Limit {get;set;}
        public bool Tray {get;set;}=true;
        public List<Job> Jobs {get;set;} = [];
        public string Folder {get;set;} = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads");
    }
    readonly string file=Path.Combine(App.Root,"library.json");
    readonly Library data;
    readonly Transfer engine=new(new HttpClient(new HttpClientHandler {UseCookies=false}) {Timeout=Timeout.InfiniteTimeSpan});
    readonly string[] filters=["Tüm indirmeler","İndiriliyor","Duraklatıldı","Tamamlandı","Hata"];
    readonly string[] icons=["\uE80A","\uE896","\uE769","\uE73E","\uE783"];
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
        Apply(); SetupTray();
        Application.Current.SessionEnding+=(_,_)=>closing=true;
        Loaded+=async (_,_)=>{
            var check=Check(false);
            if(!data.GuideSeen && !Directory.EnumerateFiles(App.Root,"*.tmp.link").Any())Guide();
            await check;
        };
        foreach(var j in data.Jobs) {
            if(!j.Complete && j.Parts==0 && j.Quality<0 && Job.Valid(j.Url) && Media.IsStream(j.Url)){
                j.Quality=0;
                j.Name=DownloadFolders.Suggest(j.Url);
            }
            j.State=j.Complete?filters[3]:filters[2];
            j.Received=j.Complete?j.Total:Enumerable.Range(0,j.Parts).Sum(j.Size);
        }
        Refresh();
        timer.Tick+=(_,_)=>Tick();
        timer.Start();
        Closing+=(_,e)=>{
            if(!closing){
                e.Cancel=true;
                Hide();
                return;
            }
            closing=true; tray.Visible=false;
            timer.Stop();
            foreach(var j in data.Jobs) j.Stop?.Cancel();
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
        double width=Curve.ActualWidth, height=Math.Max(0,Curve.ActualHeight-2);
        double peak=Math.Max(1,history.Max(p=>p.speed));
        var line=new PointCollection{new Point(0,height),new Point(width*(1-(now-history.Peek().time)/60000d),height)};
        foreach(var sample in history)
            line.Add(new Point(width*(1-(now-sample.time)/60000d),height*(1-sample.speed/peak)));
        Curve.Opacity=history.Any(p=>p.speed>0)?1:0;
        Curve.Points=line;
        Area.Points=new PointCollection(line){new Point(width,height)};
        Rate.Text=Bytes(speed)+T("/sn","/s");
    }
    void Tick() {
        if(App.Wake.WaitOne(0))Restore();
        long now=Environment.TickCount64;
        foreach(var j in data.Jobs.Where(j=>j.Stop!=null)) {
            long n=Interlocked.Read(ref j.Received);
            j.Speed=Math.Max(0,n-j.Previous)*1000d/Math.Max(1,now-last);
            if(n>0 && j.Capture!=null){Bridge.Reply(j.Capture,true);j.Capture=null;}
            j.Previous=n;
        }
        last=now;
        foreach(var update in updates.Values) update();
        Plot(now,data.Jobs.Sum(j=>j.Speed));
        if(dialog || OwnedWindows.Count>0) return;
        var link=Directory.EnumerateFiles(App.Root,"*.tmp.link").FirstOrDefault();
        if(link==null) return;
        var url=File.ReadAllText(link);
        File.Delete(link);
        Restore();
        if(url.StartsWith('{')){
            try{
                var source=JsonSerializer.Deserialize<PlayerLink>(url);
                if(source!=null && Job.Valid(source.Url))ShowAdd(source.Url,link,source);
            }catch(JsonException){}
        }else ShowAdd(url,link);
    }

    void Pump() {
        if(closing) return;
        foreach(var j in data.Jobs.AsEnumerable().Reverse().Where(j=>j.State=="Sırada").Take(3-data.Jobs.Count(j=>j.Stop!=null)).ToList())
            Start(j);
        Refresh();
    }
    async void Start(Job j) {
        j.State=filters[1]; j.Error=null;
        using var stop=new CancellationTokenSource();
        j.Stop=stop;
        try { await Task.Run(()=>j.Quality>=0 ? Media.Run(j,data.Limit,stop.Token) : engine.Run(j,()=>Dispatcher.Invoke(()=>{Save();if(!closing)Refresh();}),stop.Token)); }
        catch(HttpRequestException ex) when((int?)ex.StatusCode is 401 or 403 && j.Capture!=null){
            j.Error=T("İndirme Firefox’a bırakıldı.","Download handed back to Firefox.");
        }
        catch(Exception e) { if(!stop.IsCancellationRequested) j.Error=e is OperationCanceledException?L("Bağlantı zaman aşımına uğradı."):e.Message; }
        Bridge.Reply(j.Capture,j.Complete);j.Capture=null;
        j.Stop=null; j.Speed=0;
        j.State=j.Complete?filters[3]:j.Error!=null?filters[4]:filters[2];
        try { Save(); } catch(IOException e) { Notice(e.Message); }
        if(closing) { if(data.Jobs.All(x=>x.Stop==null)) Close(); return; }
        Pump();
    }
    void PauseAll(object s,RoutedEventArgs e) {
        foreach(var j in data.Jobs) {
            if(j.State=="Sırada"){j.State=filters[2];Bridge.Reply(j.Capture,false);j.Capture=null;}
            j.Stop?.Cancel();
        }
        Refresh();
    }
    void ResumeAll(object s,RoutedEventArgs e) {
        foreach(var j in data.Jobs.Where(j=>!j.Complete && j.Stop==null)) j.State="Sırada";
        Pump();
    }
    void SearchChanged(object s,TextChangedEventArgs e)=>Refresh();

    void QueueScrolled(object sender,ScrollChangedEventArgs e){
        Columns.Margin=new Thickness(0,0,QueueScroll.ComputedVerticalScrollBarVisibility==Visibility.Visible?14:0,0);
    }
    void EmptyClick(object sender,RoutedEventArgs e){
        if(filter==0 && Search.Text.Length==0){Add(sender,e);return;}
        filter=0;Search.Clear();Refresh();Search.Focus();
    }
    void Refresh() {
        QueueTools.Visibility=data.Jobs.Count==0 && Search.Text.Length==0?Visibility.Collapsed:Visibility.Visible;
        PauseButton.IsEnabled=data.Jobs.Any(j=>j.Stop!=null || j.State=="Sırada");
        ResumeButton.IsEnabled=data.Jobs.Any(j=>!j.Complete && j.Stop==null && j.State!="Sırada");
        FileLabel.Text=T("Dosya adı","File name");
        SizeLabel.Text=T("Boyut","Size");
        StateLabel.Text=T("Durum","Status");
        ActionsLabel.Text=T("İşlemler","Actions");
        var focused=Nav.Children.OfType<Button>().FirstOrDefault(b=>b.IsKeyboardFocused);
        var focusIndex=focused==null?-1:Nav.Children.IndexOf(focused);
        LocationLabel.Text=data.Folder;
        LocationLabel.ToolTip=data.Folder;
        Hint.Visibility=Search.Text.Length==0?Visibility.Visible:Visibility.Hidden;
        Heading.Text=L(filters[filter]);
        Nav.Children.Clear();
        for(int i=0;i<filters.Length;i++) {
            int n=i;
            var panel=new DockPanel();
            var count=new TextBlock{Text=data.Jobs.Count(j=>Match(j,n)).ToString(),Opacity=.75};
            DockPanel.SetDock(count,Dock.Right);
            panel.Children.Add(count);
            panel.Children.Add(new TextBlock{FontFamily=new FontFamily("Segoe MDL2 Assets"), Text=icons[i],Margin=new Thickness(0,3,10,0)});
            panel.Children.Add(new TextBlock{Text=L(filters[i])});
            var b=new Button{Content=panel,HorizontalContentAlignment=HorizontalAlignment.Stretch,Padding=new Thickness(12,10,12,10),FontWeight=i==filter?FontWeights.SemiBold:FontWeights.Normal,Margin=new Thickness(0,2,0,2)};
            b.Background=i==filter?Paint("Choice"):Brushes.Transparent; b.Foreground=Paint(i==filter?"Link":"RailText");
            b.Click+=(_,_)=>{filter=n;Refresh();};
            Nav.Children.Add(b);if(i==focusIndex)b.Focus();
        }
        Rows.Children.Clear(); updates.Clear();
        var visible=data.Jobs.Where(j=>Match(j,filter)&&j.DisplayName.Contains(Search.Text,StringComparison.OrdinalIgnoreCase)).ToList();
        if(data.Retro)visible=RefreshRetro(visible);
        else foreach(var j in visible)Card(j);
        Columns.Visibility=visible.Count==0?Visibility.Collapsed:Visibility.Visible;
        Results.Text=filter!=0||Search.Text.Length>0?$"{visible.Count} / {data.Jobs.Count} "+T("dosya","files"):"";
        EmptyAction.Content=filter!=0||Search.Text.Length>0?T("Filtreleri temizle","Clear filters"):L("Bağlantı ekle");
        Empty.Visibility=visible.Count==0?Visibility.Visible:Visibility.Collapsed;
        EmptyTitle.Text=data.Jobs.Count==0?L("İlk indirmeni başlat"):L("Dosya bulunamadı");
        EmptyNote.Text=data.Jobs.Count==0?L("Bir bağlantı yapıştır veya tarayıcıdan gönder."):L("Başka bir filtre veya dosya adı dene.");
        Activity.Text=data.Jobs.Any(j=>j.Stop!=null)?$"{data.Jobs.Count(j=>j.Stop!=null)} {T("dosya indiriliyor","downloading")}":L("Aktif indirme yok");
        Summary.Text=$"{data.Jobs.Count(j=>j.Stop!=null)} {T("etkin","active")}    ·    {data.Jobs.Count(j=>j.State=="Sırada")} {T("sırada","queued")}    ·    {data.Jobs.Count} {T("toplam","total")}";
    }
    bool Match(Job j,int i)=>i==0 || j.State==filters[i] || i==1 && j.State=="Sırada";
    void Card(Job j) {
        var body=new DockPanel();
        Rows.Children.Add(new Border{Background=Paint("Panel"),BorderBrush=Paint("Line"),BorderThickness=new Thickness(0,0,0,1),Padding=new Thickness(0,15,0,15),Child=body});
        var actions=new StackPanel{Width=88,Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        DockPanel.SetDock(actions,Dock.Right);body.Children.Add(actions);
        void ActionButton(string glyph,string label,Action run) {
            var b=new Button{Content=glyph,ToolTip=L(label),FontFamily=new FontFamily("Segoe MDL2 Assets"),Background=Brushes.Transparent,Foreground=Paint("RailText"),FontWeight=FontWeights.Normal,Padding=new Thickness(0),Height=34,Width=38,Margin=new Thickness(3,0,3,0)};
            if(label=="Klasörde göster")b.Content=new System.Windows.Shapes.Path{
                Stroke=Paint("RailText"),StrokeThickness=1.3,StrokeLineJoin=PenLineJoin.Round,
                Data=Geometry.Parse("M1,1 H6 L8,3 H15 V13 H1 Z M1,5 H15")};
            System.Windows.Automation.AutomationProperties.SetName(b,L(label)+" "+j.DisplayName);
            b.MouseEnter+=(_,_)=>b.Background=Paint("Soft");
            b.MouseLeave+=(_,_)=>b.Background=Brushes.Transparent;
            b.Click+=(_,_)=>{try{run();}catch(Exception e){Notice(e.Message);}};
            actions.Children.Add(b);
        }
        if(j.Complete) ActionButton("\uE8DA","Klasörde göster",()=>Process.Start("explorer.exe","/select,\""+j.Target+"\""));
        else if(j.Stop!=null || j.State=="Sırada") ActionButton("\uE769","Duraklat",()=>{
            if(j.Stop!=null) j.Stop.Cancel(); else {j.State=filters[2];Bridge.Reply(j.Capture,false);j.Capture=null;} Refresh();
        });
        else ActionButton("\uE768","Sürdür",()=>{j.State="Sırada";Pump();});
        if(j.Stop==null) ActionButton("\uE711","Listeden kaldır",()=>{
            if(!j.Complete && !Confirm(L("Listeden kaldır"),T("Geçici parçalar da silinecek.","Temporary files will also be deleted."))) return;
            if(j.Stop!=null) return;
            if(!j.Complete) j.ClearParts();
            Bridge.Reply(j.Capture,false);data.Jobs.Remove(j);Save();Refresh();
        });
        var state=new StackPanel{Width=172,VerticalAlignment=VerticalAlignment.Center};
        DockPanel.SetDock(state,Dock.Right);body.Children.Add(state);
        var line=new DockPanel{Margin=new Thickness(0,0,16,0)};
        state.Children.Add(line);
        var amount=new TextBlock{FontSize=13,Foreground=Paint("Muted")};
        DockPanel.SetDock(amount,Dock.Right);line.Children.Add(amount);
        var label=new TextBlock{Text=L(j.State),FontSize=14,Foreground=Paint(j.Complete?"Done":j.Error!=null?"Error":j.Stop!=null?"Link":"Text")};
        if(j.Complete)line.Children.Add(new TextBlock{Text="\uE73E",FontFamily=new FontFamily("Segoe MDL2 Assets"),Foreground=Paint("Done"),VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,7,0)});
        line.Children.Add(label);
        var bar=new ProgressBar{Height=4,Margin=new Thickness(0,8,16,0),BorderThickness=new Thickness(0),Background=Paint("Line"),Foreground=Paint(j.State==filters[2]?"Muted":"Link")};
        state.Children.Add(bar);
        var size=new TextBlock{Width=103,Padding=new Thickness(0,0,26,0),TextAlignment=TextAlignment.Right,VerticalAlignment=VerticalAlignment.Center};
        DockPanel.SetDock(size,Dock.Right);body.Children.Add(size);
        var ext=Path.GetExtension(j.DisplayName).TrimStart('.').ToUpperInvariant();
        var icon=new Grid{Width=34,Height=40,Margin=new Thickness(2,0,14,0),VerticalAlignment=VerticalAlignment.Center};
        var tint=Paint(ext switch{"PDF"=>"Error","ZIP" or "RAR" or "7Z"=>"Muted","MP3" or "WAV" or "FLAC"=>"Done",_=>"Link"});
        icon.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M4,4 Q4,1 7,1 H21 L31,11 V36 Q31,39 28,39 H7 Q4,39 4,36 Z M21,1 V11 H31"),Stroke=tint,StrokeThickness=1.3,StrokeLineJoin=PenLineJoin.Round});
        icon.Children.Add(new Border{Background=tint,CornerRadius=new CornerRadius(2),Height=15,Margin=new Thickness(0,17,4,0),VerticalAlignment=VerticalAlignment.Top,
            Child=new TextBlock{Text=ext.Length is >0 and <=4?ext:"FILE",FontWeight=FontWeights.Bold,FontSize=10,Foreground=Paint("Panel"),HorizontalAlignment=HorizontalAlignment.Center}});
        body.Children.Add(icon);
        var details=new StackPanel{Margin=new Thickness(0,0,6,0),VerticalAlignment=VerticalAlignment.Center};
        body.Children.Add(details);
        details.Children.Add(new TextBlock{Text=j.DisplayName,FontSize=15,FontWeight=FontWeights.SemiBold,TextTrimming=TextTrimming.CharacterEllipsis,ToolTip=j.DisplayName});
        var info=new TextBlock{Margin=new Thickness(0,3,0,0),FontSize=13,Foreground=j.Error==null?Paint("Muted"):Paint("Error"),TextTrimming=TextTrimming.CharacterEllipsis};
        details.Children.Add(info);
        if(j.Error?.StartsWith("HTTP 40")==true){
            var open=new Button{Content=T("Tarayıcıda aç","Open in browser"),Background=Brushes.Transparent,Foreground=Paint("Link"),HorizontalAlignment=HorizontalAlignment.Left,Padding=new Thickness(0,4,0,0)};
            details.Children.Add(open);
            open.Click+=(_,_)=>{
                try{if(Job.Valid(j.Url))Process.Start(new ProcessStartInfo(new Uri(j.Url).AbsoluteUri){UseShellExecute=true});}catch(Exception ex){Notice(ex.Message);}
            };
        }
        updates[j]=()=>{
            var n=Interlocked.Read(ref j.Received);
            var fraction=j.Fraction;
            bar.Value=Math.Max(0,100*fraction);
            bar.IsIndeterminate=fraction<0 && j.Stop!=null && j.Quality>=0;
            bar.Visibility=!j.Complete && j.Error==null && (fraction>=0 || bar.IsIndeterminate)?Visibility.Visible:Visibility.Collapsed;
            size.Text=j.Total>0?Bytes(j.Total):j.Complete?Bytes(n):"—";
            amount.Text=!j.Complete && fraction>=0 && j.Error==null?j.ProgressText:"";
            string status=j.Complete?Path.GetDirectoryName(j.Target)??"":j.Retry>0?$"{T("Yeniden denenecek","Retrying")} ({j.Retry}/2)":Bytes(n)+T(" indirildi"," downloaded");
            if(j.Stop!=null && j.Speed>0 && j.Total>n) status+=$"    ·    {TimeSpan.FromSeconds(Math.Ceiling(Math.Min(31536000,(j.Total-n)/j.Speed))):c} {T("kaldı","left")}";
            if(j.Stop!=null) status+=$"    ·    {Bytes(j.Speed)}{T("/sn","/s")}";
            if(j.Stop!=null && j.Quality<0)status+=$"    ·    {Math.Max(1,j.Parts)} {T("parça","parts")}";
            if(j.Validator==null && !j.Complete && (j.Parts>0||j.Quality>=0)) status+=T("    ·    Sürdürmede baştan başlar","    ·    Restarts on resume");
            if(j.Stop!=null && j.Quality>=0 && j.ProcessingVideo){
                label.Text=T("İşleniyor","Processing");
                status=T("Video dosyası hazırlanıyor","Finalizing video file");
            }else if(j.Stop!=null && j.Quality>=0 && n==0){
                label.Text=T("Hazırlanıyor","Preparing");
                status=T("Video kaynağı bekleniyor","Waiting for video source")+$" · {j.VideoSeconds} "+T("sn","s");
            }else label.Text=L(j.State);
            var fullStatus=status;
            if(j.Stop!=null && j.Speed>0 && j.Retry==0 && !j.ProcessingVideo){
                status=Bytes(j.Speed)+T("/sn","/s");
                if(j.Total>n){
                    var left=TimeSpan.FromSeconds(Math.Ceiling(Math.Min(31536000,(j.Total-n)/j.Speed)));
                    status+="   ·   "+(left.TotalHours>=1?left.ToString("c"):left.ToString(@"mm\:ss"))+T(" kaldı"," left");
                }
            }
            info.Text=j.Error=="video-error"?T("Video indirilemedi. Kaliteyi veya bağlantıyı kontrol et.","Video unavailable. Check quality or URL."):j.Error==null?status:LocalError(j.Error); info.ToolTip=j.Error==null?fullStatus:info.Text;info.Visibility=info.Text.Length==0?Visibility.Collapsed:Visibility.Visible;
        };
        updates[j]();
    }

    string LocalError(string message){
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
