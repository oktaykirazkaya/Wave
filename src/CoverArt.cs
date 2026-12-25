using System.Windows;
using System.Windows.Media;

namespace Akis;
public partial class MainWindow{
    // Six category colours share the same landscape at any display scale.
    static readonly Dictionary<Color,DrawingImage> landscapes=new();
    static Color Shade(Color c,double f)=>Color.FromRgb((byte)(c.R*f),(byte)(c.G*f),(byte)(c.B*f));
    static DrawingImage CoverLandscape(Color color){
        if(landscapes.TryGetValue(color,out var existing))return existing;
        var scene=new DrawingGroup();
        using(var dc=scene.Open()){
            dc.PushClip(new RectangleGeometry(new Rect(0,0,260,124),5,5));
            dc.DrawRectangle(new LinearGradientBrush(Shade(color,.78),color,90),null,new Rect(0,0,260,124));
            var random=new Random(72);
            var moon=Ink("#FFE0A2");
            for(int i=0;i<54;i++){
                double r=.25+random.NextDouble()*.55;
                dc.DrawEllipse(moon,null,new Point(random.Next(260),random.Next(60)),r,r);
            }
            dc.DrawEllipse(moon,null,new Point(156,32),21,21);
            for(int layer=0;layer<4;layer++){
                var ridge=new StreamGeometry();
                using(var path=ridge.Open()){
                    path.BeginFigure(new Point(0,92),true,true);
                    double noise=0;
                    for(int x=0;x<=260;x+=2){
                        noise=noise*.78+random.NextDouble()*5-2.5;
                        double y=45+layer*12+11*Math.Sin(x*.034+layer*2)+9*Math.Cos(x*.073+layer)+noise;
                        path.LineTo(new Point(x,Math.Min(92,y)),false,false);
                    }
                    path.LineTo(new Point(260,92),false,false);
                }
                dc.DrawGeometry(new SolidColorBrush(Shade(color,1-layer*.19)),null,ridge);
                if(layer==0)dc.DrawGeometry(Ink("#51FFFFFF"),null,ridge);
            }
            var trees=new SolidColorBrush(Shade(color,.34));
            for(int i=0;i<100;i++){
                double x=random.Next(260),h=Math.Abs(x-141)*(.07+.25*random.NextDouble());
                var tree=new StreamGeometry();
                using(var path=tree.Open()){
                    path.BeginFigure(new Point(x-3,92),true,true);
                    path.LineTo(new Point(x,92-h),false,false);
                    path.LineTo(new Point(x+3,92),false,false);
                }
                dc.DrawGeometry(trees,null,tree);
            }
            dc.DrawRectangle(new LinearGradientBrush(Shade(color,.72),Shade(color,.42),90),null,new Rect(0,92,260,32));
            var gold=new Pen(Ink("#BAFFE2A4"),.8);
            var light=new Pen(Ink("#55D4EFFF"),.6);
            for(int i=0;i<115;i++){
                int x=i%4==0?random.Next(134,167):random.Next(260),y=random.Next(93,124);
                dc.DrawLine(i%4==0?gold:light,new Point(x,y),new Point(x+random.Next(3,19),y));
            }
            dc.Pop();
        }
        var image=new DrawingImage(scene);
        image.Freeze();
        return landscapes[color]=image;
    }
}
