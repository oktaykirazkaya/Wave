using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Automation;
using Path=System.Windows.Shapes.Path;

namespace Akis;
public partial class MainWindow
{
    sealed class Boat(Job job,Button button,TranslateTransform position,RotateTransform tilt){
        public readonly Job Job=job;
        public readonly Button Button=button;
        public readonly TranslateTransform Position=position;
        public readonly RotateTransform Tilt=tilt;
        public double Target, X=double.NaN;
    }
    readonly List<Boat> fleet=[];
    readonly DispatcherTimer seaTimer=new(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(42)};
    long signalUntil;
    readonly List<(Boat boat,long start,double from)> arrivals=[];
    void DockBoat(Job job){
        if(!job.Complete||!Sailing||!SystemParameters.ClientAreaAnimation)return;
        var boat=fleet.Find(b=>b.Job==job);
        if(boat==null||double.IsNaN(boat.X))return;
        Fleet.Children.Remove(boat.Button);
        boat.Button.IsHitTestVisible=false;boat.Button.Focusable=false;
        Harbour.Children.Add(boat.Button);
        arrivals.Add((boat,Environment.TickCount64,boat.X));
    }
    void MoveArrivals(){
        for(int i=arrivals.Count-1;i>=0;i--){
            var (boat,start,from)=arrivals[i];
            double p=(Environment.TickCount64-start)/720d;
            if(p>=1||!Sailing||!SystemParameters.ClientAreaAnimation){
                Harbour.Children.Remove(boat.Button);arrivals.RemoveAt(i);
                continue;
            }
            double shore=Harbour.ActualWidth-83;
            boat.Position.X=shore-Math.Min(64,Math.Max(0,shore-from))*Math.Pow(1-p,2);
            boat.Position.Y=Harbour.ActualHeight-(graphActive?36:27);
            boat.Button.Opacity=Math.Min(1,(1-p)*2);
        }
    }
    int seaPeriod=-1;
    bool nightPlan;
    bool Sailing=>data.SeaEffects && DrawWindow && Harbour.IsVisible;
    bool Signal=>signalUntil>Environment.TickCount64;
    void BuildHarbour(){
        seaTimer.Tick-=SeaFrame;
        seaTimer.Tick+=SeaFrame;
        Harbour.Visibility=data.SeaEffects?Visibility.Visible:Visibility.Collapsed;
        Beacon.Height=graphActive?45:36;
        Fleet.Children.Clear();fleet.Clear();
        if(data.Retro)return;
        if(data.SeaEffects){
            foreach(var job in (examples?displayBooks:data.Jobs).Where(j=>examples?!j.Complete:j.Stop!=null)){
                var boat=PaperBoat(job);
                fleet.Add(boat);Fleet.Children.Add(boat.Button);
            }
            nightPlan=data.Jobs.Any(j=>j.Scheduled is DateTime d && d.Hour is <6 or >=20);
            var problems=data.Jobs.Any(j=>j.State==filters[4]);
            var title=T("Kuyruk ve planlama","Queue & schedule");
            Beacon.ToolTip=problems?T("İndirme hatası","Download error")+" · "+title:title;
            AutomationProperties.SetName(Beacon,(string)Beacon.ToolTip);
            Lamp.Fill=problems?Ink("#FF923E"):graphActive||Signal?Ink("#FFF4A3"):Ink("#ABBED2");
            Beam.Visibility=graphActive||Signal?Visibility.Visible:Visibility.Hidden;
            Beam.Opacity=.32;
        }
        seaPeriod=-1;
        UpdateSea(true);
    }
    Boat PaperBoat(Job j){
        var paper=new Canvas{Width=32,Height=19,RenderTransformOrigin=new Point(.5,.8)};
        var tilt=new RotateTransform();paper.RenderTransform=tilt;
        void Fold(string d,Brush fill)=>paper.Children.Add(new Path{Data=Geometry.Parse(d),Fill=fill});
        var color=Ink(tones[Category(j) switch{5=>0,2=>1,1 or 4=>2,3=>3,6=>4,_=>5}]);
        Fold("M5,12 L16,0 26,12Z",Ink("#FFF8E8"));
        Fold("M16,0 L26,12 16,14Z",Ink("#ACCAE3"));
        Fold("M0,6 L16,12 32,6 25,18 H7Z",color);
        Fold("M0,6 L16,12 7,18Z",Ink("#99FFFFFF"));
        Fold("M32,6 L25,18 16,12Z",Ink("#46FFFFFF"));
        Fold("M7,18 L16,12 25,18Z",Ink("#22051631"));
        paper.Children.Add(new Path{Data=Geometry.Parse("M0,6 L16,12 32,6"),Stroke=Ink("#ECF9FF"),StrokeThickness=1});
        var pos=new TranslateTransform();
        var b=new Button{Content=paper,Width=38,Height=28,Background=Brushes.Transparent,Padding=new Thickness(0),RenderTransform=pos};
        b.Click+=(_,_)=>GoToBook(j);
        ToolTipService.SetInitialShowDelay(b,180);
        AutomationProperties.SetName(b,j.DisplayName);
        return new Boat(j,b,pos,tilt);
    }
    void GoToBook(Job job){
        if(!examples&&!data.Jobs.Contains(job))return;
        selecting=false;storage=false;filter=0;typeFilter=null;scheduledOnly=false;
        chosen=job.Id;Search.Clear();Refresh();
        var book=Shelves.Children.OfType<ScrollViewer>().Select(s=>s.Content).OfType<StackPanel>()
            .SelectMany(p=>p.Children.OfType<Button>()).FirstOrDefault(b=>b.Tag==job);
        if(book!=null)Dispatcher.InvokeAsync(()=>{book.Focus();book.BringIntoView();});
    }
    void SeaClock(int hour){
        int period=!data.SeaEffects?4:hour switch{>=6 and <11=>0,>=11 and <17=>1,>=17 and <20=>2,_=>3};
        if(period==seaPeriod)return;
        seaPeriod=period;
        var (far,near)=period switch{
            0=>("#36D9C3","#248FC7"),2=>("#FFAA78","#6868BB"),3=>("#5A8AC7","#3254AD"),_=>("#28BCD4","#3975DE")
        };
        void Tint(System.Windows.Shapes.Rectangle sea,string hex){
            var fill=(DrawingBrush)sea.Fill.Clone();
            ((GeometryDrawing)fill.Drawing).Brush=Ink(hex);
            fill.RelativeTransform=sea==FarSea?Flow:Undertow;
            sea.Fill=fill;
        }
        Tint(FarSea,far);Tint(NearSea,near);
        bool moon=data.SeaEffects&&(period==3||nightPlan);
        NightSky.Visibility=moon?Visibility.Visible:Visibility.Collapsed;
        NightClock.Visibility=nightPlan?Visibility.Visible:Visibility.Collapsed;
        SeaLabels.Margin=new Thickness(26,0,!data.SeaEffects?26:moon?100:68,0);
    }
    void UpdateSea(bool reset=false){
        if(data.Retro)return;
        SeaClock(DateTime.Now.Hour);
        if(!data.SeaEffects)return;
        if(signalUntil!=0&&!Signal){
            signalUntil=0;Beam.Visibility=graphActive?Visibility.Visible:Visibility.Hidden;
            Beam.Opacity=.32;Sweep.Angle=0;
            if(!graphActive&&!data.Jobs.Any(j=>j.State==filters[4]))Lamp.Fill=Ink("#ABBED2");
            SyncHarbour();
        }
        if(fleet.Count==0||Harbour.ActualWidth<=0)return;
        double end=Math.Max(0,Harbour.ActualWidth-100);
        double spacing=Math.Min(39,end/Math.Max(1,fleet.Count-1));
        // Pack overlapping hit areas into a small group close to their true position.
        var sorted=fleet.OrderBy(b=>DisplayFraction(b.Job)).ToArray();
        double left=0;
        for(int i=0;i<sorted.Length;i++){
            var boat=sorted[i];var j=boat.Job;
            var fraction=DisplayFraction(j);
            boat.Target=Math.Max(left,Math.Min(end-(sorted.Length-i-1)*spacing,end*Math.Clamp(fraction,0,1)));
            left=boat.Target+spacing;
            if(reset||!seaTimer.IsEnabled||double.IsNaN(boat.X))boat.X=boat.Target;
            var eta=j.Speed>0&&j.Total>j.Received?TimeSpan.FromSeconds(Math.Min(31536000,(j.Total-j.Received)/j.Speed)).ToString(@"hh\:mm\:ss")+T(" kaldı"," left"):T("Süre bilinmiyor","ETA unavailable");
            boat.Button.ToolTip=j.DisplayName+"\n"+(fraction<0?T("Boyut bilinmiyor","Unknown size"):fraction.ToString("P0"))+"  ·  "+Bytes(j.Speed)+T("/sn","/s")+"\n"+eta;
        }
        PositionFleet();
    }
    void PositionFleet(){
        if(Harbour.ActualWidth<=0)return;
        foreach(var boat in fleet){
            if(double.IsNaN(boat.X))continue;
            boat.X+=(boat.Target-boat.X)*.29;
            double phase=2*Math.PI*3*((boat.X+19)/Harbour.ActualWidth-Undertow.X);
            boat.Position.X=boat.X;
            boat.Position.Y=Harbour.ActualHeight-36+6*Math.Sin(phase);
            boat.Tilt.Angle=4*Math.Cos(phase);
        }
    }
    void SignalArrival(Job j){
        if(!j.Complete||PendingJobs().Any()||!Sailing||data.Jobs.Any(x=>x.State==filters[4]))return;
        signalUntil=Environment.TickCount64+4000;
        Beam.Visibility=Visibility.Visible;Beam.Opacity=.9;Lamp.Fill=Ink("#FFF4A3");
        SyncHarbour();
    }
    void SyncHarbour(){
        MoveArrivals();
        if(Sailing && SystemParameters.ClientAreaAnimation && (fleet.Count>0||Signal||arrivals.Count>0))seaTimer.Start();
        else seaTimer.Stop();
    }
    void SeaFrame(object? sender,EventArgs e){
        if(!Sailing||!SystemParameters.ClientAreaAnimation){SyncHarbour();return;}
        PositionFleet();MoveArrivals();
        if(arrivals.Count==0&&fleet.Count==0&&!Signal)seaTimer.Stop();
        if(Signal){
            var turn=(signalUntil-Environment.TickCount64)*Math.PI/1000;
            Sweep.Angle=10*Math.Sin(turn);
            Beam.Opacity=.65+.32*Math.Cos(turn);
        }
    }
}
