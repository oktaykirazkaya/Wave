using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
namespace Akis;

// The filled height tracks downloaded bytes, measured from the bottom.
sealed class Tide(Job job,bool demo=false):FrameworkElement{
    readonly DispatcherTimer timer=new(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(40)};
    double phase,level=Math.Max(0,job.Fraction);
    bool Active=>demo||job.Stop!=null&&!job.Stop.IsCancellationRequested;
    internal bool Animating=>timer.IsEnabled;
    bool CanDraw=>IsVisible&&Window.GetWindow(this) is {IsVisible:true,WindowState:not WindowState.Minimized};
    public void Sync(){
        if(!CanDraw||!Active||job.Complete){timer.Stop();InvalidateVisual();return;}
        if(!timer.IsEnabled){
            timer.Tick-=Frame;timer.Tick+=Frame;
            timer.Start();
        }
    }
    void Frame(object? sender,EventArgs args){
        if(!CanDraw||!Active){timer.Stop();return;}
        var target=job.Fraction;
        if(demo)target=(Environment.TickCount64%12000)/12000d;
        if(SystemParameters.ClientAreaAnimation){
            if(demo&&target<level-.3)level=target;
            phase+=.13;level+=(Math.Max(0,target)-level)*.18;
        }else level=Math.Max(0,target);
        InvalidateVisual();
    }
    protected override void OnVisualParentChanged(DependencyObject oldParent){
        base.OnVisualParentChanged(oldParent);
        IsVisibleChanged-=Changed;
        if(Parent!=null)IsVisibleChanged+=Changed;
        Sync();
    }
    void Changed(object sender,DependencyPropertyChangedEventArgs e)=>Sync();
    static readonly LinearGradientBrush Water=new(Color.FromRgb(34,207,215),Color.FromRgb(27,86,201),90);
    static readonly SolidColorBrush Deep=new(Color.FromRgb(24,48,78)),Foam=new(Color.FromRgb(182,252,255)),Back=new(Color.FromArgb(155,42,143,220)),Bubble=new(Color.FromArgb(115,202,255,255));
    static readonly Pen Crest=new(Foam,1.35),Ring=new(Bubble,.75);
    protected override void OnRender(DrawingContext dc){
        double w=ActualWidth,h=ActualHeight;
        if(w<=0||h<=0)return;
        var rect=new Rect(0,0,w,h);
        dc.PushClip(new RectangleGeometry(rect,4,4));
        dc.DrawRectangle(Deep,null,rect);
        bool unknown=job.Fraction<0&&!demo;
        double y=unknown?h*.5:h*(1-level);
        double amp=Math.Min(3.4,Math.Min(y,h-y)*.75);
        StreamGeometry Surface(double angle,double rise,bool fill){
            var curve=new StreamGeometry();
            double At(double t)=>y+amp*(Math.Sin(t*6.283+angle)*.8+.2*Math.Sin(t*12.566-angle))+rise;
            using var ctx=curve.Open();
            ctx.BeginFigure(new Point(0,At(0)),fill,fill);
            for(int i=1;i<=30;i++){
                double t=i/30d;
                ctx.LineTo(new Point(t*w,At(t)),true,true);
            }
            if(fill){ctx.LineTo(new Point(w,h),false,false);ctx.LineTo(new Point(0,h),false,false);}
            return curve;
        }
        if(!unknown && level>0){
            dc.DrawGeometry(Back,null,Surface(-phase*.72, -Math.Min(2,amp),true));
            dc.DrawGeometry(Water,null,Surface(phase,0,true));
            if(h-y>12){
                for(int i=0;i<12;i++){
                    double t=(phase*(.031+i%3*.008)+i*.347)%1;
                    double x=(.12+.76*((i*.383)%1))*w+Math.Sin(phase*.54+i)*1.6;
                    double cy=h-3-(h-y-9)*t;
                    dc.DrawEllipse(null,Ring,new Point(x,cy),1+i%3*.45,1+i%3*.45);
                }
            }
        }
        if(unknown || level>0)dc.DrawGeometry(null,Crest,Surface(phase,0,false));
        dc.Pop();
    }
}
