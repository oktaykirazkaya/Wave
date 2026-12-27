using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Diagnostics;
using System.IO;

namespace Akis;
public partial class MainWindow {
    int browserChoice;
    void BrowserSteps(Panel parent){
        string[] names=["Firefox","Chrome","Edge"];
        string[] addresses=["https://addons.mozilla.org/"+T("tr","en-US")+"/firefox/addon/wave-download-manager/",
            "chrome://extensions","https://microsoftedge.microsoft.com/addons/detail/knoffpfahhphklkganefnjnebcenelbh"];
        var tabs=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};
        parent.Children.Add(tabs);
        var path=Label(parent,"",14,"Link");
        var instructions=Label(parent,"",14,"Text");
        var row=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
        parent.Children.Add(row);
        var open=Btn(row,"",()=>{
            if(browserChoice==1){
                Process.Start(new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory,"extension")){UseShellExecute=true});
                return;
            }
            try{
                var url=addresses[browserChoice];
                var start=browserChoice==2?new ProcessStartInfo("microsoft-edge:"+url):new ProcessStartInfo("firefox.exe",url);
                start.UseShellExecute=true;
                Process.Start(start);
            }catch(System.ComponentModel.Win32Exception){
                Notice(T("Tarayıcı açılamadı. Adresi kopyalayıp tarayıcıya yapıştır.","Could not open the browser. Copy the address and paste it into your browser."));
            }
        },true);
        open.Margin=new Thickness(2);open.Padding=new Thickness(3,8,3,8);
        Btn(row,T("Adresi kopyala","Copy address"),()=>Clipboard.SetText(addresses[browserChoice])).Margin=new Thickness(2);
        void Select(int n){
            browserChoice=n;
            for(int i=0;i<3;i++){
                var tab=(Button)tabs.Children[i];
                tab.Background=Paint(i==n?"Accent":"Soft");
                tab.Foreground=i==n?Brushes.White:Paint("Link");
            }
            path.Text=n==1?addresses[n]:"";
            path.Visibility=n==1?Visibility.Visible:Visibility.Collapsed;
            open.Content=n switch{
                0=>T("Firefox’ta aç","Open in Firefox"),
                2=>T("Edge’de aç","Open in Edge"),
                _=>T("Eklenti klasörünü aç","Open extension folder")
            };
            instructions.Text=n switch{
                0=>T("Mozilla mağazasında Firefox’a ekle’ye bas ve izinleri onayla.","Select Add to Firefox on Mozilla Add-ons and confirm the permissions."),
                2=>T("Edge mağazasında Al’a, ardından Uzantı ekle’ye bas.","Select Get on Microsoft Edge Add-ons, then Add extension."),
                _=>T("Bu adresi Chrome’da aç. Geliştirici modunu aç, Paketlenmemiş öğe yükle’ye bas ve extension klasörünü seç.",
                    "Open this address in Chrome. Enable Developer mode, click Load unpacked and select the extension folder.")
            };
            if(Tour.IsVisible)Dispatcher.InvokeAsync(PositionGuide);
        }
        for(int i=0;i<3;i++){
            int index=i;
            Btn(tabs,names[i],()=>Select(index)).Margin=new Thickness(2,5,2,2);
        }
        Select(browserChoice);
    }

    void EnableBrowser(Panel parent){
        Button? enable=null;
        enable=Btn(parent,T("Bağlantıyı etkinleştir","Enable integration"),()=>{
            Bridge.Register();
            enable!.Content=T("✓  Wave bağlantısı etkin","✓  Wave integration enabled");
            enable.IsEnabled=false;
        });
        enable.IsEnabled=!App.Isolated;
    }

    record GuideStep(Func<FrameworkElement> Target,string Title,string Body,bool Browser=false);
    readonly List<GuideStep> steps=new();
    int guideIndex;
    double previousScroll;
    readonly System.Windows.Shapes.Path shade=new(){Fill=new SolidColorBrush(Color.FromArgb(172,4,10,21))};
    readonly Border outline=new(){BorderThickness=new Thickness(2),CornerRadius=new CornerRadius(9)};
    readonly Border note=new(){Width=396,Padding=new Thickness(18,12,18,14),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(13)};
    void Guide(){
        if(Tour.IsVisible||closing)return;
        steps.Clear();
        previousScroll=NavScroll.VerticalOffset;
        FrameworkElement NavItem(string id)=>Nav.Children.OfType<Button>().First(x=>Equals(x.Tag,id));
        FrameworkElement Tool(string id)=>RetroTools.Children.OfType<Button>().First(x=>Equals(x.Tag,id));
        void AddStep(Func<FrameworkElement> target,string title,string text,bool browser=false)=>steps.Add(new(target,title,text,browser));
        AddStep(()=>data.Retro?Tool("\uE710"):AddTarget,T("İlk bağlantını ekle","Add your first link"),
            T("Buradan indirme penceresini aç. Her satıra bir bağlantı yapıştır, dosya adını ve klasörü kontrol et. İndirmeyi başlat’a bas.",
              "Open this control and paste one link per line. Check the file name and folder, then select Start download."));
        if(data.Retro){
            AddStep(()=>Tool("\uE946"),T("Dosyayı incele","Inspect a file"),T("Tablodan bir satır seç. Ayrıntılar’dan önceliği ve hız sınırını düzenle. Üst çubuktan duraklatabilir veya sürdürebilirsin.","Select a row and open Details to adjust priority and speed. Use the toolbar to pause or resume."));
        }else{
            AddStep(()=>SpeedTarget,T("Hızını izle","Track your speed"),T("İndirme başlayınca alttaki dalga genişler. Çizgi son 60 saniyedeki hızı, tepe değeri en yüksek hızı gösterir.","The wave expands during downloads. The line shows speed over the last 60 seconds, alongside the peak speed."));
            AddStep(()=>ShelfScroll,T("Dosyaların bu rafta","Your download shelf"),T("Her dosya bir kitap. Boyut biliniyorsa su seviyesi ilerledikçe yükselir. Ayrıntılar için kitaba tıkla. Birden çok dosya için Seç’e bas veya Ctrl ile tıkla.","Each file is a book. When the size is known, water rises with progress. Click a book for details. Use Select or Ctrl+click for multiple files."));
            AddStep(()=>NavItem("archive"),T("Depo nasıl çalışır?","Find older files"),T("Yedi gün önce veya daha önce tamamlanan kitapları burada bulursun. Rafta tut ile bir kitabı bu filtreden çıkarabilirsin. Dosya taşınmaz veya silinmez.","Find downloads completed at least seven days ago. Select Keep on shelf to exclude a book from Archive. Files stay in place."));
        }
        AddStep(()=>data.Retro?Tool("\uE823"):PlanButton,T("Kuyruğunu ayarla","Set up your queue"),T("Aynı anda 1–6 dosya indir. Gece indirmesi saatini burada kaydet. Yeni bir indirmede Gece indir’i seçersen dosya bu saatin bir sonraki gelişinde kuyruğa girer.","Set 1–6 simultaneous downloads and save your night start time. Choose Download at night on a new download to queue it at the next occurrence."));
        if(!data.Retro)AddStep(()=>NavItem("\uE823"),T("Planlananları kontrol et","Check scheduled downloads"),T("Yeni indirme’de Başlangıcı planla’yı açıp tarih ve saat seç. O zamana kadar dosya burada bekler. Wave’i açık veya sistem tepsisinde bırak. Erken başlatmak için kitabı seçip Şimdi başlat’a bas.","In New download, enable Schedule start and choose a date and time. Files wait here until then. Leave Wave running in the tray, or select a book and choose Start now."));
        AddStep(()=>data.Retro?Tool("\uE774"):ConnectTarget,T("Tarayıcını bağla","Connect your browser"),T("Tarayıcını seç. Eklentiyi yükledikten sonra aşağıdan Bağlantıyı etkinleştir’e bas.","Choose a browser. After loading the extension, select Enable integration."),true);
        AddStep(()=>data.Retro?Tool("\uE713"):SettingsTarget,T("Wave’i kişiselleştir","Make Wave yours"),T("Görünümü, dili ve hız sınırını buradan değiştir. Güncellemeleri kontrol edebilir veya Wave rehberini aç ile bu turu tekrar başlatabilirsin.","Change layout, language and speed limits here. Check for updates or select Open Wave guide to replay this tour."));
        outline.Background=Brushes.Transparent;
        outline.MouseLeftButtonUp+=UseTarget;
        Tour.Visibility=Visibility.Visible;
        ApplyFolds();
        Tour.Children.Add(shade);Tour.Children.Add(outline);Tour.Children.Add(note);
        Tour.SizeChanged+=ResizeGuide;
        guideIndex=0;
        DrawGuide();
    }
    void UseTarget(object sender,MouseButtonEventArgs args){
        if(steps[guideIndex].Target() is not Button target)return;
        args.Handled=true;
        EndGuide();
        target.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    void ResizeGuide(object sender,SizeChangedEventArgs args)=>PositionGuide();
    void EndGuide(){
        outline.MouseLeftButtonUp-=UseTarget;
        Tour.SizeChanged-=ResizeGuide;
        Tour.Children.Clear();Tour.Visibility=Visibility.Collapsed;
        ApplyFolds();
        NavScroll.ScrollToVerticalOffset(previousScroll);
        if(!data.GuideSeen){data.GuideSeen=true;Save();}
        if(!data.Retro)Search.Focus();else Table.Focus();
    }
    void DrawGuide(){
        var step=steps[guideIndex];
        var body=new StackPanel();
        note.Child=body;note.Background=Paint("Panel");note.BorderBrush=Paint("Line");outline.BorderBrush=Paint("Link");
        Label(body,T("WAVE REHBERİ","WAVE GUIDE")+$"     {guideIndex+1} / {steps.Count}",12,"Link").FontWeight=FontWeights.Bold;
        Label(body,step.Title,21,"Text");
        Label(body,step.Body,14).LineHeight=21;
        if(step.Browser){BrowserSteps(body);EnableBrowser(body);}
        var actions=new DockPanel{Margin=new Thickness(0,9,0,0)};
        body.Children.Add(actions);
        var skip=Btn(actions,T("Atla","Skip"),EndGuide);
        skip.Background=Brushes.Transparent;
        if(guideIndex>0)Btn(actions,T("Geri","Back"),()=>{guideIndex--;DrawGuide();}).Margin=new Thickness(4,5,12,3);
        var next=Btn(actions,guideIndex+1==steps.Count?T("Bitir","Finish"):T("İleri  →","Next  →"),()=>{
            if(guideIndex+1==steps.Count)EndGuide();
            else{guideIndex++;DrawGuide();}
        },true);
        step.Target().BringIntoView();
        next.Focus();
        Dispatcher.InvokeAsync(PositionGuide,System.Windows.Threading.DispatcherPriority.Loaded);
    }
    void PositionGuide(){
        if(!Tour.IsVisible||Tour.ActualWidth<1||WindowState==WindowState.Minimized)return;
        var target=steps[guideIndex].Target();
        outline.Cursor=target is Button?Cursors.Hand:Cursors.Arrow;
        target.BringIntoView();Tour.UpdateLayout();
        var box=new Rect(target.TranslatePoint(new Point(),Tour),target.RenderSize);
        if(target==ShelfScroll)box.Height=Math.Min(174,box.Height);
        box.Inflate(4,4);
        double w=Tour.ActualWidth,h=Tour.ActualHeight;
        shade.Data=new CombinedGeometry(GeometryCombineMode.Exclude,new RectangleGeometry(new Rect(0,0,w,h)),new RectangleGeometry(box,9,9));
        Canvas.SetLeft(outline,box.Left);Canvas.SetTop(outline,box.Top);
        outline.Width=box.Width;outline.Height=box.Height;
        note.Measure(new Size(note.Width,double.PositiveInfinity));
        double cw=note.Width,ch=note.DesiredSize.Height;
        double x=box.Left+box.Width/2-cw/2,y=box.Top+box.Height/2-ch/2;
        if(box.Right+cw+30<=w)x=box.Right+16;
        else if(box.Left>=cw+30)x=box.Left-cw-16;
        else if(box.Bottom+ch+30<=h)y=box.Bottom+16;
        else if(box.Top>=ch+30)y=box.Top-ch-16;
        else{x=w-cw-16;y=h-ch-16;}
        Canvas.SetLeft(note,Math.Clamp(x,12,Math.Max(12,w-cw-12)));
        Canvas.SetTop(note,Math.Clamp(y,12,Math.Max(12,h-ch-12)));
    }
}
