using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Akis;
public partial class MainWindow {
    void Guide(){
        var pages=new (string Icon,string Title,string Body,string Tip)[]{
            ("\uE896",T("Wave’e hoş geldin","Welcome to Wave"),
            T("Yeni indirme’ye tıkla ve bağlantını yapıştır. Birden fazla dosya için her bağlantıyı ayrı bir satıra yaz.",
              "Select New download and paste your link. For multiple files, enter one link per line."),
            T("Wave, belgeleri Documents, videoları Video ve programları Programs klasörüne kaydeder. Her indirme için farklı bir klasör seçebilirsin.",
              "Wave saves documents in Documents, videos in Video and applications in Programs. You can choose a different folder for each download.")),
            ("\uE774",T("Firefox’tan Wave’e gönder","Send from Firefox"),
            T("Tarayıcıyı bağla → Bağlantıyı etkinleştir’i seç. Firefox bölümünden eklenti klasörünü aç ve ekrandaki yükleme adımlarını izle.",
              "Select Connect browser → Enable integration. Open the extension folder under Firefox and follow the installation steps."),
            T("Eklenti menüsünde İndirmeleri Wave ile yakala’yı aç. Wave’de indirme başladığında tarayıcıyı kapatabilirsin.",
              "Turn on Capture downloads with Wave in the extension menu. Once Wave starts downloading, you can close the browser.")),
            ("\uE768",T("İndirmelerin devam etsin","Keep downloads running"),
            T("Pencereyi kapattığında indirmeler sürer. Wave’i açmak için saat yanındaki simgeye tıkla. Tamamen kapatmak için simgeye sağ tıklayıp Çıkış’ı seç.",
              "Downloads continue when you close the window. Click the tray icon to reopen Wave. Right-click it and select Exit to quit."),
            T("Dosya satırından duraklatabilir veya sürdürebilirsin. Bazı sunucularda ve parçalı videolarda indirme baştan başlar.",
              "Pause or resume from the file row. Some servers and segmented videos require restarting the download.")),
            ("\uE713",T("Wave’i kişiselleştir","Make Wave yours"),
            T("Ayarlar’dan Modern veya Retro görünümü, dili ve renk paletini seç. Hız sınırını KB/sn olarak gir veya sınırsız hız için 0 bırak.",
              "Choose Modern or Retro view, language and colours in Settings. Enter a limit in KB/s or leave it at 0 for unlimited speed."),
            T("Kaydet’e basınca tercihler korunur. Bu rehberi istediğin zaman Ayarlar’dan yeniden açabilirsin.",
              "Select Save to keep your preferences. You can reopen this guide anytime from Settings."))
        };
        var w=Sheet(T("Wave rehberi","Wave guide"),"\uE946",out var body);
        int step=0;
        void Render(){
            body.Children.Clear();
            var page=pages[step];
            var track=new System.Windows.Controls.Primitives.UniformGrid{Columns=pages.Length};
            body.Children.Add(track);
            for(int i=0;i<pages.Length;i++)track.Children.Add(new Border{Height=5,CornerRadius=new CornerRadius(3),Margin=new Thickness(2,3,2,12),Background=Paint(i<=step?"Accent":"Soft")});
            var card=CardPanel(body);
            var head=new DockPanel{Margin=new Thickness(0,6,0,4)};
            card.Children.Add(head);
            var count=Label(head,$"{step+1} / {pages.Length}",13);
            DockPanel.SetDock(count,Dock.Right);
            if(step==0)head.Children.Add(new Image{Source=new BitmapImage(new Uri("pack://application:,,,/Wave.png")),Height=48,Width=48,HorizontalAlignment=HorizontalAlignment.Left});
            else Label(head,page.Icon,32,"Link").FontFamily=new FontFamily("Segoe MDL2 Assets");
            Label(card,page.Title,23,"Text");
            Label(card,page.Body,15).LineHeight=23;
            Label(card,page.Tip,14,"Link").LineHeight=22;
            var actions=new DockPanel{Margin=new Thickness(0,8,0,0)};
            body.Children.Add(actions);
            var skip=Btn(actions,T("Atla","Skip"),w.Close);
            skip.Margin=new Thickness(0,5,10,3);
            skip.Visibility=step==pages.Length-1?Visibility.Collapsed:Visibility.Visible;
            if(step>0)Btn(actions,T("‹   Geri","‹   Back"),()=>{step--;Render();}).Margin=new Thickness(0,5,10,3);
            Btn(actions,step==pages.Length-1?T("Wave’i kullanmaya başla","Start using Wave"):T("İleri   →","Next   →"),()=>{
                if(++step==pages.Length)w.Close();else Render();
            },true).IsDefault=true;
        }
        Render();w.ShowDialog();
        if(!data.GuideSeen){data.GuideSeen=true;Save();}
    }
}
