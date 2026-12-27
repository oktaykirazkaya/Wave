using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;
using System.Diagnostics;
using Microsoft.Win32;
using Forms=System.Windows.Forms;

namespace Akis;
public partial class MainWindow
{
    readonly Forms.NotifyIcon tray=new();
    void SetupTray(){
        tray.Icon=System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        tray.Text=App.Isolated?"Wave 0.6 · Raf":"Wave Download Manager";
        tray.MouseClick+=(_,e)=>{if(e.Button==Forms.MouseButtons.Left)Restore();};
        tray.Visible=true;
        StateChanged+=(_,_)=>{
            if(!closing && data.Tray && WindowState==WindowState.Minimized)Hide();
        };
        Closed+=(_,_)=>{tray.Visible=false;tray.ContextMenuStrip?.Dispose();tray.Dispose();};
    }
    void Restore(){
        if(closing)return;
        if(!IsVisible)Show();
        if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
        (OwnedWindows.OfType<Window>().LastOrDefault(w=>w.IsVisible)??this).Activate();
    }
    void ExitWave(){
        if(closing)return;
        closing=true;
        Close();
    }
    bool askingClose;
    void AskClose(){
        if(closing||askingClose)return;
        askingClose=true;
        int choice=0;
        bool remember=false;
        try{
            // The taskbar can close a minimized window, which would hide its dialog too.
            Restore();
            var w=Sheet(T("Wave kapatılsın mı?","Close Wave?"),"\uE7E8",out var b);
            var options=CardPanel(b);
            Label(options,T("Wave sistem tepsisinde çalışıp indirmelere devam edebilir. Tamamen kapatırsan etkin indirmeler duraklatılır.",
                "Wave can stay in the system tray and keep downloading. If you exit, active downloads are paused."),15);
            var rememberChoice=Toggle(options,T("Seçimimi hatırla","Remember my choice"),false);
            Label(options,T("Bu tercihi Ayarlar → Pencere kapatılınca bölümünden değiştirebilirsin.",
                "Change this later in Settings → When closing the window."),12);
            Btn(b,T("Sistem tepsisine küçült","Minimize to tray"),()=>{choice=1;w.Close();},true);
            Btn(b,T("Wave’den çık","Exit Wave"),()=>{choice=2;w.Close();});
            w.ShowDialog();
            remember=rememberChoice.IsChecked==true;
        }finally{askingClose=false;}
        if(choice==0||closing)return;
        if(remember){
            data.CloseAction=choice;
            try{Save();}
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){
                data.CloseAction=0;
                Notice(T("Kapatma tercihi kaydedilemedi.","Could not save your closing preference.")+"\n"+ex.Message);
            }
        }
        if(choice==1)Hide();else ExitWave();
    }
    string T(string tr,string en)=>data.English?en:tr;
    static readonly Dictionary<string,string> English=new(){
        ["Tarayıcıyı bağla"]="Connect browser",["İndirme klasörü"]="Download folder",["KİTAPLIK"]="LIBRARY",
        ["＋   Yeni indirme"]="＋   New download",["Toplam indirme hızı"]="Total download speed",
        ["Son 60 saniye"]="Last 60 seconds",["Tümünü sürdür"]="Resume all",["Tümünü duraklat"]="Pause all",
        ["Dosya ara"]="Search files",["Bağlantı ekle"]="Add link",["Tüm indirmeler"]="All downloads",
        ["İndiriliyor"]="Downloading",["Sırada"]="Queued",["Duraklatıldı"]="Paused",["Tamamlandı"]="Completed",["Hata"]="Error",
        ["İlk indirmeni başlat"]="Start your first download",["Dosya bulunamadı"]="No files found",
        ["Bir bağlantı yapıştır veya tarayıcıdan gönder."]="Paste a link or send it from your browser.",
        ["Başka bir filtre veya dosya adı dene."]="Try a different filter or file name.",["Aktif indirme yok"]="No active downloads",
        ["Planlandı"]="Scheduled",["Yeni indirmelerin konumu"]="Choose download folder",["Klasörde göster"]="Show in folder",["Duraklat"]="Pause",
        ["Sürdür"]="Resume",["Varsayılan tarayıcıda aç"]="Open in browser",["Listeden kaldır"]="Remove from list",
        ["Bağlantı zaman aşımına uğradı."]="Connection timed out."
    };
    string L(string key)=>data.English?English.GetValueOrDefault(key,key):key;
    Brush Paint(string key)=>(Brush)FindResource(key);
    void Apply(){
        var res=Application.Current.Resources;
        foreach(var key in English.Keys) res[key.Replace(' ','_')]=L(key);
        res["Settings"]=T("Ayarlar","Settings");
        StyleScreen();SetupRetro();
        engine.Kbps=data.Limit;
        tray.ContextMenuStrip?.Dispose();
        var menu=tray.ContextMenuStrip=new Forms.ContextMenuStrip();
        menu.Items.Add(T("Wave’i aç","Open Wave"),null,(_,_)=>Restore());
        menu.Items.Add(T("Çıkış","Exit"),null,(_,_)=>ExitWave());
    }
    TextBlock Label(Panel panel,string text,int size=14,string color="Muted"){
        var t=new TextBlock{Text=text,FontSize=size,TextWrapping=TextWrapping.Wrap,Foreground=Paint(color),
            Margin=new Thickness(0,6,0,6),FontWeight=color=="Text"?FontWeights.SemiBold:FontWeights.Normal};
        panel.Children.Add(t);return t;
    }
    Button Btn(Panel panel,string caption,Action run,bool primary=false){
        var b=new Button{Content=caption,Background=Paint(primary?"Accent":"Soft"),Foreground=primary?Brushes.White:Paint("Link"),
            Margin=new Thickness(0,5,0,3),Padding=new Thickness(14,10,14,10)};
        b.Click+=(_,_)=>{try{run();}catch(Exception ex){Notice(ex.Message);}};
        panel.Children.Add(b);return b;
    }
    StackPanel CardPanel(Panel parent){
        var body=new StackPanel();
        parent.Children.Add(new Border{Child=body,Padding=new Thickness(16,10,16,12),Background=Paint("Base"),
            CornerRadius=new CornerRadius(Shape),Margin=new Thickness(0,6,0,8)});
        return body;
    }
    Window Sheet(string title,string glyph,out StackPanel body){
        body=new StackPanel();
        var host=new DockPanel{Margin=new Thickness(26,20,26,24)};
        var top=new DockPanel{Margin=new Thickness(0,0,0,12)};
        DockPanel.SetDock(top,Dock.Top);host.Children.Add(top);
        host.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        var win=new Window{Owner=OwnedWindows.OfType<Window>().LastOrDefault(w=>w.IsVisible)??this,
            Title=title,Width=548,MaxHeight=Math.Min(770,SystemParameters.WorkArea.Height-20),SizeToContent=SizeToContent.Height,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,WindowStyle=WindowStyle.None,AllowsTransparency=true,
            ShowInTaskbar=false,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,FontSize=14,Foreground=Paint("Text"),
            Content=new Border{Child=host,Background=Paint("Panel"),CornerRadius=new CornerRadius(Shape+4),BorderThickness=new Thickness(1),
                BorderBrush=Paint("Line"),Margin=new Thickness(12),Effect=new System.Windows.Media.Effects.DropShadowEffect{BlurRadius=22,ShadowDepth=3,Opacity=.22}}};
        var close=Btn(top,"✕",win.Close);DockPanel.SetDock(close,Dock.Right);close.IsCancel=true;
        top.Children.Add(new Border{Background=Paint("Soft"),CornerRadius=new CornerRadius(12),Padding=new Thickness(13),Margin=new Thickness(0,0,13,0),
            Child=new TextBlock{Text=glyph,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=20,Foreground=Paint("Link")}});
        Label(top,title,22,"Text").VerticalAlignment=VerticalAlignment.Center;
        top.MouseLeftButtonDown+=(_,e)=>{if(e.LeftButton==System.Windows.Input.MouseButtonState.Pressed)win.DragMove();};
        return win;
    }
    bool Confirm(string title,string message,bool ask=true){
        var w=Sheet(title,"\uE946",out var b);
        Label(CardPanel(b),message,15);
        Btn(b,ask?T("Onayla","Confirm"):T("Tamam","OK"),()=>w.DialogResult=true,true);
        if(ask)Btn(b,T("Vazgeç","Cancel"),w.Close);
        return w.ShowDialog()==true;
    }
    void Notice(string message)=>Confirm("Wave",message,false);
    Func<int> Choices(Panel parent,string[] labels,int selected,int columns){
        var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=columns};
        parent.Children.Add(grid);
        void Render(){
            grid.Children.Clear();
            for(int i=0;i<labels.Length;i++){
                int index=i;
                var b=Btn(grid,labels[i],()=>{selected=index;Render();},selected==index);
                b.Margin=new Thickness(2);b.Padding=new Thickness(4,8,4,8);
            }
        }
        Render();return ()=>selected;
    }
    CheckBox Toggle(Panel panel,string text,bool value){
        var c=new CheckBox{Content=text,Foreground=Paint("Text"),IsChecked=value,Margin=new Thickness(0,6,0,6)};
        panel.Children.Add(c);return c;
    }
    string SortLabel=>T("Dosya türüne göre alt klasörlere ayır","Group downloads in folders by file type");
    void AddSupportButton(DockPanel actions){
        const string profile="https://buymeacoffee.com/oktaykirazkaya";
        var title=T("Bir kahve ısmarla","Buy me a coffee");
        var button=Btn(actions,title,()=>Process.Start(new ProcessStartInfo(profile){UseShellExecute=true}));
        DockPanel.SetDock(button,Dock.Left);
        button.Margin=new Thickness(10,5,0,3);
        button.Background=new SolidColorBrush(Color.FromRgb(255,221,0));
        button.Foreground=new SolidColorBrush(Color.FromRgb(31,28,22));
        button.ToolTip=T("Wave’e destek ol","Support Wave")+" · "+profile;
        System.Windows.Automation.AutomationProperties.SetName(button,title+" · Buy Me a Coffee");
        var row=new StackPanel{Orientation=Orientation.Horizontal};
        row.Children.Add(new System.Windows.Shapes.Path{
            Data=Geometry.Parse("M2,6 H14 V11 Q14,16 8,16 Q2,16 2,11 Z M14,7 H16 A2.5,2.5 0 0 1 16,12 H14 M5,1 V3 M9,1 V3 M1,18 H16"),
            Stroke=button.Foreground,StrokeThickness=1.5,StrokeLineJoin=PenLineJoin.Round,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
            Margin=new Thickness(0,0,9,0),VerticalAlignment=VerticalAlignment.Center});
        row.Children.Add(new TextBlock{Text=title,VerticalAlignment=VerticalAlignment.Center});
        button.Content=row;
    }
    void Settings(object s,RoutedEventArgs e){
        var w=Sheet(T("Ayarlar","Settings"),"\uE713",out var b);
        w.Width=Math.Min(912,SystemParameters.WorkArea.Width-14);
        var host=(DockPanel)((Border)w.Content).Child;
        var scroll=(ScrollViewer)host.Children[1];
        scroll.Content=null;
        host.Children.Remove(scroll);
        // Scale as a single surface only on small screens, without a scroll gutter.
        b.Width=834;
        host.Children.Add(new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,Child=b});
        var columns=new Grid();
        columns.ColumnDefinitions.Add(new ColumnDefinition());
        columns.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(16)});
        columns.ColumnDefinitions.Add(new ColumnDefinition());
        b.Children.Add(columns);
        var right=new StackPanel();
        Grid.SetColumn(right,2);columns.Children.Add(right);
        var look=CardPanel(columns);
        Label(look,T("Dil ve görünüm","Language and appearance"),15,"Text");
        var lang=Choices(look,["Türkçe","English"],data.English?1:0,2);
        Label(look,T("Görünüm","Layout"));
        var layout=Choices(look,["Modern","Retro"],data.Retro?1:0,2);
        var dark=Toggle(look,T("Karanlık tema","Dark mode"),data.Dark);
        var sea=Toggle(look,T("Deniz efektleri","Sea effects"),data.SeaEffects);
        Label(look,T("Renk paleti","Colour palette"));
        var colors=new System.Windows.Controls.Primitives.UniformGrid{Columns=4};
        look.Children.Add(colors);
        var names=data.English?new[]{"Cobalt","Graphite","Pine","Clay"}:new[]{"Kobalt","Grafit","Çam","Kil"};
        int pack=data.Pack;
        bool saved=false;
        void Preview()=>SetColours(pack,dark.IsChecked==true);
        void Swatches(){
            colors.Children.Clear();
            for(int i=0;i<4;i++){
                int n=i;
                colors.Children.Add(ThemeSample(i,dark.IsChecked==true,pack==i,names[i],()=>{pack=n;Swatches();Preview();}));
            }
        }
        dark.Click+=(_,_)=>{Swatches();Preview();};
        Swatches();
        var prefs=CardPanel(right);
        Label(prefs,T("İndirmeler","Downloads"),15,"Text");
        var sort=Toggle(prefs,SortLabel,data.SortByType);
        Label(prefs,T("PDF → Documents    ·    Video → Video    ·    EXE → Programs","PDF → Documents    ·    Video → Video    ·    EXE → Programs"),12);
        var minimize=Toggle(prefs,T("Küçültünce sistem tepsisine gönder","Minimize to system tray"),data.Tray);
        Label(prefs,T("Pencere kapatılınca","When closing the window"));
        var closeAction=Choices(prefs,[T("Her seferinde sor","Always ask"),T("Tepsiye küçült","Minimize to tray"),T("Wave’den çık","Exit Wave")],data.CloseAction is 1 or 2?data.CloseAction:0,3);
        Label(prefs,T("Hız sınırı (KB/sn)  ·  0 sınırsız","Speed limit (KB/s)  ·  0 unlimited"));
        var limit=new TextBox{Text=data.Limit.ToString(),Background=Paint("Panel")};prefs.Children.Add(limit);
        var startup=Toggle(prefs,T("Windows ile başlat","Start with Windows"),StartsWithWindows());
        startup.IsEnabled=!App.Isolated;
        var detect=Toggle(prefs,T("Panodaki bağlantıları öner","Suggest clipboard links"),data.DetectLinks);
        var releases=CardPanel(right);
        Label(releases,"Wave   ·   "+Release.Current,15,"Text");
        var auto=Toggle(releases,T("Otomatik güncelleme","Automatic updates"),data.Auto);
        updateLabel=Label(releases,updateStatus);
        w.Closed+=(_,_)=>updateLabel=null;
        var check=Btn(releases,T("Güncellemeleri kontrol et","Check for updates"),async()=>await Check(true,w));
        check.ToolTip="github.com/"+Release.Repo+"/releases";
        var notify=Toggle(releases,T("İndirme bildirimleri","Download notifications"),data.Notify);
        var actions=new DockPanel{Margin=new Thickness(0,6,0,0)};
        b.Children.Add(actions);
        var guide=Btn(actions,T("Wave rehberini aç","Open Wave guide"),()=>{w.Close();Dispatcher.InvokeAsync(Guide);});
        DockPanel.SetDock(guide,Dock.Left);
        AddSupportButton(actions);
        var error=Label(b,"",13,"Error");error.Visibility=Visibility.Collapsed;
        var saveButton=Btn(actions,T("Kaydet","Save"),()=>{
            if(!int.TryParse(limit.Text,out int rate)||rate<0){error.Visibility=Visibility.Visible;error.Text=T("Geçerli bir sayı gir.","Enter a valid number.");return;}
            if(!App.Isolated && startup.IsChecked!=StartsWithWindows()){
                try{SetStartup(startup.IsChecked==true);}
                catch(Exception ex){Notice(ex.Message);return;}
            }
            if(data.DetectLinks!=detect.IsChecked){
                data.DetectLinks=detect.IsChecked==true;
                clipboardSequence=GetClipboardSequenceNumber();
                pendingLink=null;
            }
            data.Retro=layout()==1;data.English=lang()==1;data.Dark=dark.IsChecked==true;data.SeaEffects=sea.IsChecked==true;data.Pack=pack;
            data.SortByType=sort.IsChecked==true;
            data.Limit=rate;data.Auto=auto.IsChecked==true;data.Notify=notify.IsChecked==true;data.Tray=minimize.IsChecked==true;data.CloseAction=closeAction();
            Save();saved=true;Apply();Refresh();w.Close();
        },true);
        DockPanel.SetDock(saveButton,Dock.Right);saveButton.Width=154;
        var cancel=Btn(actions,T("Vazgeç","Cancel"),w.Close);
        DockPanel.SetDock(cancel,Dock.Right);cancel.Width=112;cancel.Margin=new Thickness(0,5,10,3);
        actions.Children.Add(new Border());
        w.ShowDialog();
        if(!saved)StyleScreen();
    }
    void Connect(object s,RoutedEventArgs e){
        var win=Sheet(L("Tarayıcıyı bağla"),"\uE774",out var b);
        Label(b,T("Wave’e bağlantı göndermek için tarayıcını seç.","Choose your browser to send links to Wave."));
        BrowserSteps(b);
        if(App.Isolated){Label(b,T("Tarayıcı bağlantısı kurulu sürümde kalır.","The installed version keeps browser integration."));win.ShowDialog();return;}
        EnableBrowser(b);
        win.ShowDialog();
    }
    void Add(object s,RoutedEventArgs e)=>ShowAdd("");
    sealed record PlayerLink(string Url,string? Origin,string? Referer,bool Playlist);
    void ShowAdd(string url,string? link=null,PlayerLink? source=null){
        dialog=true;
        var win=Sheet(T("Yeni indirme","New download"),"\uE896",out var b);
        var c=CardPanel(b);
        var input=new TextBox{Text=url,Background=Paint("Panel"),Height=66,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalContentAlignment=VerticalAlignment.Top};
        var header=new DockPanel();c.Children.Add(header);
        var paste=Btn(header,T("Yapıştır","Paste"),()=>{input.Text=Clipboard.GetText().Trim();input.Focus();});
        DockPanel.SetDock(paste,Dock.Right);
        Label(header,T("Bağlantılar","Links"),16,"Text").VerticalAlignment=VerticalAlignment.Center;
        c.Children.Add(input);
        Label(c,T("Her satıra bir HTTP veya HTTPS adresi gir.","Enter one HTTP or HTTPS address per line."),13);
        var filenameLabel=Label(c,T("Dosya adı","File name"),14,"Text");
        var editors=new StackPanel();
        c.Children.Add(new ScrollViewer{Content=editors,MaxHeight=126,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        var edits=new Dictionary<string,(TextBox Field,string Name)>();
        bool Stream(string address)=>source?.Playlist==true && address==url || Media.IsStream(address);
        string Suggest(string address){
            var name=DownloadFolders.Suggest(address);
            return Stream(address)?Path.ChangeExtension(name,".mkv"):name;
        }
        string[] Links()=>input.Text.Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Distinct().ToArray();
        void UpdateNames(){
            var lines=Links();
            var previous=edits;
            edits=new();editors.Children.Clear();
            filenameLabel.Visibility=Visibility.Collapsed;
            foreach(var line in lines){
                if(!Job.Valid(line))continue;
                filenameLabel.Visibility=Visibility.Visible;
                string name=Suggest(line);
                string ext=Path.GetExtension(name);
                string stem=Path.GetFileNameWithoutExtension(name);
                var row=new DockPanel{Margin=new Thickness(0,1,0,3)};
                if(lines.Length>1)Label(row,(editors.Children.Count+1)+".  ",13);
                var suffix=Label(row,ext==""?T("  Otomatik","  Auto"):"  "+ext,13,"Link");
                suffix.MaxWidth=104;suffix.TextWrapping=TextWrapping.NoWrap;suffix.TextTrimming=TextTrimming.CharacterEllipsis;
                DockPanel.SetDock(suffix,Dock.Right);
                var field=new TextBox{Background=Paint("Panel"),MaxLength=160,Text=previous.TryGetValue(line,out var old)?old.Field.Text:stem,ToolTip=name};
                field.GotKeyboardFocus+=(_,_)=>field.SelectAll();
                row.Children.Add(field);editors.Children.Add(row);
                edits[line]=(field,name);
            }
        }
        input.TextChanged+=(_,_)=>UpdateNames();UpdateNames();
        var folder=CardPanel(b);
        Label(folder,L("İndirme klasörü"),15,"Text");
        string root=data.Folder;
        var location=Label(folder,root);
        var autoFolder=Toggle(folder,SortLabel,data.SortByType);
        void PreviewFolder(){
            location.Text=root;
            if(autoFolder.IsChecked!=true)return;
            var lines=input.Text.Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
            if(lines.Length!=1||!Job.Valid(lines[0]))return;
            var group=DownloadFolders.Classify(Suggest(lines[0]));
            if(group!=FileGroup.Other)location.Text=DownloadFolders.Destination(root,group);
            else location.Text+=T("  ·  Tür indirme başlayınca belirlenir","  ·  Type detected on download");
        }
        autoFolder.Click+=(_,_)=>PreviewFolder();
        input.TextChanged+=(_,_)=>PreviewFolder();
        PreviewFolder();
        Btn(folder,T("Klasörü değiştir","Change folder"),()=>{
            var picker=new OpenFolderDialog{InitialDirectory=root};
            if(picker.ShowDialog(win)==true){root=picker.FolderName;autoFolder.IsChecked=false;PreviewFolder();}
        });
        var video=CardPanel(b);
        Label(video,T("Video  ·  En yüksek çözünürlük","Video  ·  Maximum resolution"));
        var quality=Choices(video,[T("En iyi","Best"),"2160p","1440p","1080p","720p","480p","360p"],0,4);
        void Detect()=>((Border)video.Parent).Visibility=input.Text.Split('\n').Any(x=>Job.Valid(x.Trim())&&Stream(x.Trim()))?Visibility.Visible:Visibility.Collapsed;
        input.TextChanged+=(_,_)=>Detect(); Detect();
        var error=Label(b,"",13,"Error");error.Visibility=Visibility.Collapsed;
        var options=PlanFields(b,null);
        bool accepted=false;
        var startButton=Btn(b,T("↓   İndirmeyi başlat","↓   Start download"),()=>{
            var lines=Links();
            if(lines.Length==0||!lines.All(Job.Valid)){error.Visibility=Visibility.Visible;error.Text=T("Bağlantıları kontrol et.","Check the links.");return;}
            if(!options.Read(out var when,out var rate))return;
            if(!CheckCopies(lines))return;
            var batch=new List<Job>();
            foreach(var line in lines){
                var (field,name)=edits[line];
                var custom=field.Text.Trim();
                var ext=Path.GetExtension(name);
                if(custom!=Path.GetFileNameWithoutExtension(name) && ext!="" && custom.EndsWith(ext,StringComparison.OrdinalIgnoreCase))custom=custom[..^ext.Length];
                if(custom.Length==0 || Job.Safe(custom)!=custom || (ext=="" && DownloadFolders.Classify(custom)==FileGroup.Programs)){
                    error.Visibility=Visibility.Visible;
                    error.Text=T("Geçerli bir dosya adı gir. Uzantı otomatik eklenir.","Enter a valid file name. The extension is added automatically.");
                    field.Focus();field.SelectAll();return;
                }
                var changed=custom!=Path.GetFileNameWithoutExtension(name);
                int q=Stream(line)?new[]{0,2160,1440,1080,720,480,360}[quality()]:-1;
                var player=line==url?source:null;
                batch.Add(new Job{Url=line,Scheduled=when,State=when==null?"Sırada":"Planlandı",Rate=rate,Priority=options.Priority(),Folder=root,SortByType=autoFolder.IsChecked==true,Name=name,CustomStem=changed?custom:null,Quality=q,Origin=player?.Origin,Referer=player?.Referer});
            }
            foreach(var job in batch)data.Jobs.Insert(0,job);
            Save();accepted=lines.Contains(url);if(accepted && when!=null){Bridge.Reply(link,true);link=null;}if(accepted && link?.EndsWith(".native.tmp.link")==true){data.Jobs.First(j=>j.Url==url).Capture=link;link=null;}win.Close();ShowDownloads();filter=0;category=0;typeFilter=null;scheduledOnly=false;Search.Clear();Pump();
        },true);
        var dock=(DockPanel)((Border)win.Content).Child;
        b.Children.Remove(startButton);b.Children.Remove(error);
        DockPanel.SetDock(startButton,Dock.Bottom);dock.Children.Insert(1,startButton);
        DockPanel.SetDock(error,Dock.Bottom);dock.Children.Insert(2,error);
        if(link!=null){
            // Raise the owned dialog once, without keeping it above other apps.
            win.Topmost=true;
            win.ContentRendered+=(_,_)=>{
                win.Activate();
                win.Topmost=false;
                input.Focus();
            };
        }
        win.Loaded+=(_,_)=>input.Focus();
        try{win.ShowDialog();}finally{dialog=false;Bridge.Reply(link,accepted);}
    }
}
