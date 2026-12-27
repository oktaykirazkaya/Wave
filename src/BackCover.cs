using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;
using System.Diagnostics;
namespace Akis;
public partial class MainWindow{
    void Selection(Job j,DateTime now){
        var color=(Color)ColorConverter.ConvertFromString(tones[Category(j) switch{5=>0,2=>1,1 or 4=>2,3=>3,6=>4,_=>5}]);
        ShelfDetail.Background=new LinearGradientBrush(color,Shade(color,.52),90);
        var panel=new DockPanel{Margin=new Thickness(10)};
        ShelfDetail.Child=new Border{BorderBrush=Ink("#51000000"),BorderThickness=new Thickness(9,0,0,0),
            Child=new Border{Margin=new Thickness(6,8,8,8),CornerRadius=new CornerRadius(2,8,8,2),
                BorderBrush=Ink("#75F7E3B2"),BorderThickness=new Thickness(1),Child=panel}};
        var content=new StackPanel();
        var actions=new StackPanel{Margin=new Thickness(0,9,0,0)};
        var page=new DockPanel();
        DockPanel.SetDock(actions,Dock.Bottom);page.Children.Add(actions);page.Children.Add(content);
        panel.Children.Add(new ScrollViewer{Content=page,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
        TextBlock Line(string text,int size=14,bool muted=false){
            var l=Label(content,text,size);
            l.Foreground=Brushes.White;l.Opacity=muted?.82:1;l.Margin=new Thickness(0,muted?13:2,0,2);
            l.FontWeight=muted?FontWeights.Normal:FontWeights.SemiBold;return l;
        }
        void Option(string title,Action run,bool primary=false){
            var b=Btn(actions,title,run);b.Foreground=primary?new SolidColorBrush(color):Brushes.White;
            b.Background=primary?Brushes.White:Brushes.Transparent;b.BorderThickness=new Thickness(1);
            b.BorderBrush=new SolidColorBrush(Color.FromArgb(125,255,255,255));b.Padding=new Thickness(6,6,6,6);b.Margin=new Thickness(0,4,0,0);
        }
        Line(Path.GetExtension(j.DisplayName).TrimStart('.').ToUpperInvariant()+"   ·   "+(j.Total>0?Bytes(j.Total):"—"),12).TextAlignment=TextAlignment.Center;
        var title=Line(Path.GetFileNameWithoutExtension(j.DisplayName),21);
        title.TextAlignment=TextAlignment.Center;title.FontFamily=new FontFamily("Georgia, Segoe UI");
        title.Foreground=Ink("#FFF1CE");
        content.Children.Add(new Image{Source=CoverLandscape(color,(FileGroup)Category(j)),Height=examples?126:98,Stretch=Stretch.Fill,Margin=new Thickness(0,6,0,8)});
        var status=new DockPanel();
        content.Children.Add(status);
        var progress=new TextBlock{Foreground=Brushes.White,FontWeight=FontWeights.SemiBold,FontSize=15,
            Text=Archived(j,now)?T("Depoda","Archived"):j.Pinned?T("Sabitlendi","Pinned"):j.FinishedAt is DateTime d?Math.Ceiling((d.AddDays(7)-now).TotalDays)+T(" gün"," days"):""};
        DockPanel.SetDock(progress,Dock.Right);status.Children.Add(progress);
        status.Children.Add(new TextBlock{Foreground=Brushes.White,TextWrapping=TextWrapping.Wrap,
            Text=j.Complete?T("Rafta kalan","Time on shelf"):L(j.State)});
        var fill=new ScaleTransform(0,1);
        var track=new Border{Height=5,CornerRadius=new CornerRadius(2),Background=Ink("#55000000"),Margin=new Thickness(0,7,0,2),
            Child=new Border{Background=Ink("#8FEFFF"),CornerRadius=new CornerRadius(2),RenderTransform=fill}};
        if(!j.Complete)content.Children.Add(track);
        else Line(j.FinishedAt?.ToString("dd MMM yyyy, HH:mm")??"—",12);
        Line(T("Kaynak","Source"),12,true);Line(SourceName(j));
        Line(T("Konum","Location"),12,true);Line(examples?@"D:\Downloads\"+(j.Group??DownloadFolders.Classify(j.Name)):j.Folder,13);
        var updateParts=SegmentView(j,content);
        if(j.Error!=null)Line(LocalError(j.Error),12);
        if(!examples&&!j.Complete&&j.Stop==null&&j.Received>0){
            var saved=Bytes(j.Received);
            Line(j.Quality>=0?T(saved+" kayıtlı · Yarım video parçası yeniden alınabilir.",saved+" saved · An unfinished fragment may be fetched again."):
                j.Validator==null&&j.PausedBody==null?T(saved+" kayıtlı · Sunucu aralık desteklemiyor. Önceki veri tekrar okunup doğrulanacak.",saved+" saved · No range support. Earlier bytes will be fetched again for verification."):
                T(saved+" kayıtlı · Kaldığın yerden sürdür",saved+" saved · Resume where you left off"),12);
        }
        if(j.Scheduled!=null)Line(j.Scheduled.Value.ToString("dd MMM HH:mm"),13);
        if(j.Priority>0&&!j.Complete)Line(T("Yüksek öncelik","High priority"),12);
        if(j.Rate>0&&!j.Complete)Line(T("Hız sınırı  ","Speed limit  ")+Bytes(j.Rate*1024d)+T("/sn","/s"),12);
        if(examples){
            Option(T("Dosyalarıma dön","My downloads"),()=>OpenShelf(storage));
        }else{
            if(j.Complete){
                Option(L("Klasörde göster"),()=>{if(File.Exists(j.Target))Process.Start("explorer.exe","/select,\""+j.Target+"\"");else Notice(T("Dosya bulunamadı.","File missing."));},true);
                if(Path.GetExtension(j.Target).ToLowerInvariant() is ".txt" or ".jpg" or ".png" or ".pdf" or ".mp4" or ".mkv" or ".mov" or ".mp3" or ".wav")
                    Option(T("Aç","Open"),()=>Process.Start(new ProcessStartInfo(j.Target){UseShellExecute=true}));
                Option(j.Pinned?T("Sabitlemeyi kaldır","Unpin"):T("Rafta tut","Keep on shelf"),()=>{j.Pinned=!j.Pinned;j.Reviewed=false;Save();OpenShelf(Archived(j,DateTime.Now));});
            }
            else if(j.Stop!=null || j.State=="Sırada")Option(L("Duraklat"),()=>{
                if(j.Stop!=null)j.Stop.Cancel();
                else{j.State=filters[2];Bridge.Reply(j.Capture,false);j.Capture=null;}
                Refresh();
            },true);
            else Option(j.Scheduled!=null?T("Şimdi başlat","Start now"):L("Sürdür"),()=>{
                j.Scheduled=null;j.Error=null;j.State="Sırada";Save();Pump();
            },true);
            Option(T("Ayrıntılar","Details"),()=>Detail(j));
            if(j.Stop==null)Option(L("Listeden kaldır"),()=>{
                if(!j.Complete&&!Confirm(L("Listeden kaldır"),T("Geçici parçalar da silinecek.","Temporary files will also be deleted.")))return;
                if(j.Stop!=null||!data.Jobs.Contains(j))return;
                if(!j.Complete)j.ClearParts();
                Bridge.Reply(j.Capture,false);data.Jobs.Remove(j);Save();Refresh();
            });
            if(Uri.TryCreate(j.Url,UriKind.Absolute,out var u)&&u.Host!=SampleHandler.Host&&Job.Valid(j.Url)){
                var url=Media.YouTubeId(j.Url) is string id?"https://www.youtube.com/watch?v="+id:u.GetLeftPart(UriPartial.Authority);
                Option(T("Kaynak siteyi aç","Open source site"),()=>Process.Start(new ProcessStartInfo(url){UseShellExecute=true}));
            }
        }
        liveDetail=()=>{
            updateParts();double f=DisplayFraction(j);
            fill.ScaleX=Math.Clamp(f,0,1);
            track.Visibility=f<0?Visibility.Collapsed:Visibility.Visible;
            long n=examples?(long)(f*j.Total):j.Received;
            if(!j.Complete)progress.Text=f<0?"—":examples?(data.English?$"{f*100:0}%":$"%{f*100:0}"):j.ProgressText;
            ShelfRate.Text=j.Complete?L("Tamamlandı"):examples?T("Örnek indirme","Sample download"):Bytes(j.Speed)+T("/sn","/s")+(j.Speed>0&&j.Total>n?"   ·   "+TimeSpan.FromSeconds(Math.Min(31536000,(j.Total-n)/j.Speed)).ToString("c").Split('.')[0]+T(" kaldı"," left"):"");
            ShelfBytes.Text=(j.Complete?"":Bytes(n)+" / ")+(j.Total>0?Bytes(j.Total):"—");
        };
        liveDetail();
    }
}
