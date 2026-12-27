using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Path=System.IO.Path;
namespace Akis;
public partial class MainWindow{
    bool storage,examples;
    internal void InitialShelf()=>OpenShelf(false,data.Jobs.Count==0);
    string? chosen;
    DateTime lastShelf;
    Action? liveDetail;
    readonly Dictionary<Job,TextBlock> bookLabels=new();
    double DisplayFraction(Job j)=>examples&&!j.Complete?(Environment.TickCount64%12000)/12000d:j.Fraction;
    void UpdateLabels(){
        foreach(var (job,label) in bookLabels){
            var fraction=DisplayFraction(job);
            var status=examples||job.Stop!=null?"":job.Scheduled!=null?"◷ ":job.State=="Sırada"?"⋯ ":job.State=="Hata"?"! ":"Ⅱ ";
            label.Text=status+(fraction<0?(status==""?"•••":""):data.English?$"{fraction*100:0}%":$"%{fraction*100:0}");
        }
    }
    readonly List<Job> displayBooks=Examples();
    static List<Job> Examples(){
        (string name,double mb,int age)[] files=[
            ("Atlas - Bölüm 04.mkv",1638,-1),("Atlas - Bölüm 03.mkv",1062,1),("Ders kaydı 12.mp4",380,1),("Lab videosu.mp4",142,2),("Kamp çekimi.mov",2300,3),("Fragman.mp4",47,4),
            ("Kullanım Kılavuzu.pdf",16,0),("Statik notları.pdf",7,1),("Mukavemet föyü.pdf",12,2),("Rapor taslağı.docx",1,4),
            ("Blender Studio.zip",744,0),("Tasarım Arşivi.7z",350,1),("Sürücü paketi.exe",480,3),("Kurulum.msi",54,5),
            ("Atlas - Bölüm 02.mkv",1450,9),("Proje dosyaları.zip",213,11),("Notlar.pdf",4,15)];
        return files.Select(x=>new Job{Name=x.name,Url="https://example.org/sample",Total=(long)(x.mb*1048576),Complete=x.age>=0,FinishedAt=x.age<0?null:DateTime.Now.AddDays(-x.age),State=x.age<0?"İndiriliyor":"Tamamlandı"}).ToList();
    }
    static bool Archived(Job j,DateTime now)=>j.Complete&&!j.Pinned&&(j.FinishedAt==null||j.FinishedAt.Value.AddDays(7)<=now);
    void ShowDownloads(){
        storage=examples=false;liveDetail=null;chosen=null;bookLabels.Clear();
    }
    internal void OpenShelf(bool old,bool demo=false){
        storage=old;examples=demo;chosen=null;filter=0;typeFilter=null;scheduledOnly=false;
        Search.Clear();ShelfScroll.ScrollToTop();Refresh();
    }
    void FitShelves(object sender,SizeChangedEventArgs? e){
        double zoom=Shelves.Children.Count>=9?Math.Clamp((ShelfScroll.ActualHeight-4)/624,.78,1):1;
        Shelves.LayoutTransform=new ScaleTransform(zoom,zoom);
    }
    void DrawBooks(List<Job> visible){
        if(FolderIcon.Children.Count==0){FolderIcon.Children.Add(PlainIcon("folder"));SettingsIcon.Children.Add(PlainIcon("settings"));BrowserIcon.Children.Add(PlainIcon("browser"));}
        PrepareSelection(visible);
        var now=DateTime.Now;
        lastShelf=now;liveDetail=null;bookLabels.Clear();ShelfBytes.Text=ShelfRate.Text="";
        tides.Clear();Shelves.Children.Clear();Shelves.LayoutTransform=Transform.Identity;ShelfDetail.Child=null;
        var list=visible.OrderBy(j=>j.Complete).ThenByDescending(j=>j.Stop!=null||examples&&!j.Complete).ThenByDescending(j=>j.Priority).ThenByDescending(j=>j.FinishedAt).ToList();
        ShelfDetail.Visibility=list.Count==0?Visibility.Collapsed:Visibility.Visible;
        Grid.SetColumnSpan((Grid)ShelfScroll.Parent, list.Count==0?2:1);
        if(list.Count==0){
            var card=CardPanel(Shelves);
            bool empty=!examples && data.Jobs.Count==0;
            Label(card,empty?L("İlk indirmeni başlat"):L("Dosya bulunamadı"),18,"Text");
            if(empty){
                Label(card,T("Bağlantı bırak, Ctrl + V ile yapıştır veya Yeni indirme’yi seç.","Drop a link, paste with Ctrl + V or select New download."));
                Btn(card,L("Bağlantı ekle"),()=>ShowAdd(""),true);
            }else Btn(card,T("Filtreleri temizle","Clear filters"),()=>OpenShelf(false,examples),true);
            return;
        }
        var selected=list.FirstOrDefault(x=>x.Id==chosen)??list[0];
        var spines=new List<(Job job,Border spine,TranslateTransform offset)>();
        void Select(Job j){
            if(!selecting)chosen=j.Id;
            foreach(var item in spines){
                bool on=selecting?marked.Contains(item.job):item.job==j;
                item.spine.BorderBrush=on?Paint("Link"):Brushes.Transparent;
                item.offset.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(on?-6:0,TimeSpan.FromMilliseconds(SystemParameters.ClientAreaAnimation?145:0)));
            }
            if(selecting)SelectionTools(list);else Selection(j,now);
        }
        int Group(Job j)=>Category(j) switch{5=>0,2=>1,1 or 4=>2,3=>3,6=>4,_=>5};
        string[] names=[T("Videolar","Videos"),T("Belgeler","Documents"),T("Arşiv ve programlar","Archives & apps"),T("Müzik","Music"),T("Resimler","Images"),T("Diğer","Other")];
        foreach(var group in list.GroupBy(Group).OrderBy(g=>g.Any(x=>!x.Complete)?0:1).ThenBy(g=>g.Key)){
            var header=new DockPanel{Margin=new Thickness(0,3,6,0)};
            Shelves.Children.Add(header);
            var total=Label(header,Bytes(group.Sum(j=>(double)j.Total)),12);DockPanel.SetDock(total,Dock.Right);
            Label(header,names[group.Key]+"   ·   "+group.Count(),14,"Text").FontWeight=FontWeights.SemiBold;
            var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto};
            var rail=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(9,8,9,0)};
            scroll.Content=rail;Shelves.Children.Add(scroll);
            int index=0;
            foreach(var j in group){
                var button=Book(j,group.Key,index++,out var spine,out var offset);
                spines.Add((j,spine,offset));
                button.Click+=(_,_)=>{
                    if(!examples && !selecting && Keyboard.Modifiers.HasFlag(ModifierKeys.Control)){
                        selecting=true;marked.Add(list.First(x=>x.Id==chosen));PrepareSelection(list);
                    }
                    if(selecting && !marked.Add(j))marked.Remove(j);
                    Select(j);
                };
                button.PreviewKeyDown+=(_,e)=>{
                    if(e.Key is not (Key.Left or Key.Right))return;
                    int i=rail.Children.IndexOf(button)+(e.Key==Key.Left?-1:1);
                    if(i>=0&&i<rail.Children.Count){var next=(Button)rail.Children[i];next.Focus();next.BringIntoView();Select((Job)next.Tag);e.Handled=true;}
                };
                rail.Children.Add(button);
            }
            var edge=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(0,1)};
            edge.GradientStops.Add(new GradientStop(data.Dark?Colors.LightSlateGray:Colors.White,0));
            edge.GradientStops.Add(new GradientStop(data.Dark?Color.FromRgb(65,85,111):Color.FromRgb(193,205,221),.32));
            edge.GradientStops.Add(new GradientStop(data.Dark?Color.FromRgb(24,35,52):Color.FromRgb(139,157,180),1));
            Shelves.Children.Add(new Border{Height=10,CornerRadius=new CornerRadius(3),Background=edge,Margin=new Thickness(0,0,0,5),
                Effect=new System.Windows.Media.Effects.DropShadowEffect{Direction=270,ShadowDepth=3,BlurRadius=7,Opacity=.35}});
        }
        FitShelves(ShelfScroll,null);UpdateLabels();Select(selected);
    }
    static string[] tones=["#295AB5","#B43D5C","#98601B","#007870","#7647B5","#425F79"];
    Button Book(Job j,int group,int index,out Border spine,out TranslateTransform offset){
        double weight=Math.Log2(1+j.Total/1048576d);
        double width=Math.Clamp(43+weight*2.9,37,86),height=Math.Clamp(117+weight*2.3+index%3*4,117,156);
        var colour=(Color)ColorConverter.ConvertFromString(tones[group]);
        Color Tone(double f)=>Color.FromRgb((byte)Math.Min(255,colour.R*f),(byte)Math.Min(255,colour.G*f),(byte)Math.Min(255,colour.B*f));
        double shade=1.03-index%4*.055;
        var paint=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,0)};
        foreach(var (stop,level) in new[]{(0d,.68),(.065,1.18),(.14,.94),(.72,1.06),(1d,.8)})paint.GradientStops.Add(new GradientStop(Tone(level*shade),stop));
        var face=new DockPanel{Margin=new Thickness(3,6,3,5)};
        var ext=Path.GetExtension(j.DisplayName).TrimStart('.').ToUpperInvariant();
        var label=new TextBlock{Text=ext.Length is >0 and <=5?ext:"FILE",FontSize=ext.Length>=4?9:10,HorizontalAlignment=HorizontalAlignment.Center,FontWeight=FontWeights.Bold};
        DockPanel.SetDock(label,Dock.Bottom);face.Children.Add(label);
        var wave=new System.Windows.Shapes.Path{Data=Geometry.Parse("M1 4 C6 -3 11 11 19 3"),Stroke=Brushes.White,StrokeThickness=1.4,Opacity=.75,Width=20,Height=8,Margin=new Thickness(0,3,0,3)};
        DockPanel.SetDock(wave,Dock.Bottom);face.Children.Add(wave);
        face.Children.Add(new TextBlock{Text=Path.GetFileNameWithoutExtension(j.DisplayName),TextTrimming=TextTrimming.CharacterEllipsis,FontSize=12.5,FontWeight=FontWeights.SemiBold,Width=height-45,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,TextAlignment=TextAlignment.Center,LayoutTransform=new RotateTransform(-90)});
        offset=new TranslateTransform();
        var layers=new Grid();
        if(!j.Complete){var tide=new Tide(j,examples);tides.Add(tide);layers.Children.Add(tide);}
        if(!j.Complete)face.Effect=new System.Windows.Media.Effects.DropShadowEffect{Color=Colors.Black,Opacity=.85,BlurRadius=3,ShadowDepth=1};
        layers.Children.Add(face);
        spine=new Border{Child=layers,Background=j.Complete?paint:Brushes.Transparent,BorderBrush=Brushes.Transparent,BorderThickness=new Thickness(2),CornerRadius=new CornerRadius(5,5,1,1),Width=width,Height=height,RenderTransform=offset};
        var stack=new StackPanel();
        if(!j.Complete){
            var percent=new TextBlock{FontSize=13,Foreground=Paint("Link"),HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,8),FontWeight=FontWeights.SemiBold};
            bookLabels[j]=percent;stack.Children.Add(percent);
        }
        stack.Children.Add(spine);
        var button=new Button{Content=stack,Tag=j,ToolTip=j.DisplayName+"   ·   "+L(j.State)+"   ·   "+Bytes(j.Total),Padding=new Thickness(0),VerticalAlignment=VerticalAlignment.Bottom,Background=Brushes.Transparent,Foreground=Brushes.White,Margin=new Thickness(0,0,4,0)};
        System.Windows.Automation.AutomationProperties.SetName(button,j.DisplayName);
        return button;
    }
}
