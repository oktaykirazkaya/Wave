using System.Windows;
using System.Windows.Media;

namespace Akis;
public partial class MainWindow{
    // Cache frozen vector scenes across selection changes and display scales.
    static readonly Dictionary<(Color,FileGroup),DrawingImage> landscapes=new();
    static Color Shade(Color c,double f)=>Color.FromRgb((byte)(c.R*f),(byte)(c.G*f),(byte)(c.B*f));
    static DrawingImage CoverLandscape(Color color,FileGroup group){
        if(landscapes.TryGetValue((color,group),out var existing))return existing;
        var scene=new DrawingGroup();
        using(var dc=scene.Open()){
            dc.PushClip(new RectangleGeometry(new Rect(0,0,260,124),5,5));
            dc.DrawRectangle(new LinearGradientBrush(Shade(color,.78),color,90),null,new Rect(0,0,260,124));
            var random=new Random(group==FileGroup.Other?72:91*(int)group);
            int sun=group switch{FileGroup.Documents=>58,FileGroup.Pictures=>192,FileGroup.Programs=>210,FileGroup.Music=>102,_=>156};
            var dark=new SolidColorBrush(Shade(color,.28));
            var pale=Ink("#FFF0C8");
            void Shape(Brush brush,string path)=>dc.DrawGeometry(brush,null,Geometry.Parse(path));
            var moon=Ink("#FFE0A2");
            for(int i=0;i<54;i++){
                double r=.25+random.NextDouble()*.55;
                dc.DrawEllipse(moon,null,new Point(random.Next(260),random.Next(60)),r,r);
            }
            dc.DrawEllipse(moon,null,new Point(sun,34),19,19);
            if(group==FileGroup.Video)Shape(dark,"M151,25 L165,34 151,43 Z");
            if(group==FileGroup.Music){
                for(int r=10;r<19;r+=3)dc.DrawEllipse(null,new Pen(dark,1.6),new Point(sun,34),r,r);
                dc.DrawEllipse(dark,null,new Point(sun,34),2,2);
            }
            for(int layer=0;layer<4;layer++){
                var ridge=new StreamGeometry();
                using(var path=ridge.Open()){
                    path.BeginFigure(new Point(0,92),true,true);
                    double noise=0;
                    int stride=group switch{FileGroup.Programs=>10,FileGroup.Compressed=>48,_=>2};
                    for(int x=0;x<=260;x+=stride){
                        noise=noise*.78+random.NextDouble()*5-2.5;
                        double y=(group==FileGroup.Video?59:45)+layer*12+11*Math.Sin(x*.034+layer*2)+9*Math.Cos(x*.073+layer)+noise;
                        if(group==FileGroup.Music)y=83-(4-layer)*(4+Math.Sin(x*.09)+Math.Cos(x*.15)+random.NextDouble()*5);
                        if(group==FileGroup.Compressed)y=48+layer*12+(x/48%3)*5;
                        if(group==FileGroup.Programs)y=40+layer*14+random.Next(30);
                        path.LineTo(new Point(x,Math.Min(92,y)),false,false);
                        if(stride>2)path.LineTo(new Point(Math.Min(x+stride,260),Math.Min(92,y)),false,false);
                    }
                    path.LineTo(new Point(260,92),false,false);
                }
                dc.DrawGeometry(new SolidColorBrush(Shade(color,1-layer*.19)),null,ridge);
                if(layer==0)dc.DrawGeometry(Ink("#51FFFFFF"),null,ridge);
            }
            var trees=new SolidColorBrush(Shade(color,.34));
            int treesCount=group is FileGroup.Music or FileGroup.Programs or FileGroup.Compressed?0:100;
            for(int i=0;i<treesCount;i++){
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
                int x=i%4==0?random.Next(sun-16,sun+16):random.Next(260),y=random.Next(93,124);
                dc.DrawLine(i%4==0?gold:light,new Point(x,y),new Point(x+random.Next(3,19),y));
            }
            switch(group){
                case FileGroup.Video:
                    foreach(int y in new[]{0,114}){
                        dc.DrawRectangle(dark,null,new Rect(0,y,260,10));
                        for(int x=6;x<260;x+=14)dc.DrawRoundedRectangle(pale,null,new Rect(x,y+3,7,4),1,1);
                    }
                    break;
                case FileGroup.Documents:
                    Shape(pale,"M106,73 L140,80 163,55 187,80 214,73 194,96 128,96 Z");
                    Shape(moon,"M128,96 L163,55 163,86 Z");
                    Shape(Ink("#C38C64"),"M163,55 L187,80 163,86 Z");
                    Shape(Ink("#E2B48B"),"M128,96 L214,73 194,96 Z");
                    break;
                case FileGroup.Compressed:
                    for(int y=0;y<70;y+=6)dc.DrawRectangle(pale,null,new Rect(y%12==0?65:71,y,6,4));
                    dc.DrawRoundedRectangle(dark,new Pen(moon,2),new Rect(60,66,22,28),4,4);
                    dc.DrawRoundedRectangle(moon,null,new Rect(68,77,6,11),2,2);
                    break;
                case FileGroup.Programs:
                    for(int x=3;x<260;x+=10)
                        for(int y=78;y<92;y+=5)
                            if(random.Next(3)==0)dc.DrawRectangle(moon,null,new Rect(x,y,3,2));
                    Shape(pale,"M28,17 L44,29 28,41 25,37 36,29 25,21 Z M46,37 H64 V41 H46 Z");
                    break;
                case FileGroup.Pictures:
                    dc.DrawGeometry(null,new Pen(pale,2),Geometry.Parse("M12,30 V12 H34 M226,12 H248 V30 M248,94 V112 H226 M34,112 H12 V94"));
                    dc.DrawEllipse(null,new Pen(pale,1),new Point(130,62),13,13);
                    break;
            }
            dc.Pop();
        }
        var image=new DrawingImage(scene);
        image.Freeze();
        return landscapes[(color,group)]=image;
    }
}
