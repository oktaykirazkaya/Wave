using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ShapePath=System.Windows.Shapes.Path;
namespace Akis;
public partial class MainWindow{
    FrameworkElement PlainIcon(string key){
        var icon=Symbol(key);icon.Margin=new Thickness(0);return icon;
    }
    FrameworkElement Symbol(string key){
        string path=key switch{
            "\uE80A"=>"M3 4H9V10H3Z M14 4H20V10H14Z M3 15H9V21H3Z M14 15H20V21H14Z",
            "\uE896"=>"M12 3V15 M7 10L12 15 17 10 M3 15V18Q3 21 6 21H18Q21 21 21 18V15",
            "\uE769"=>"M12 3A9 9 0 1 0 12 21A9 9 0 1 0 12 3 M9.5 9V15 M14.5 9V15",
            "\uE73E"=>"M12 3A9 9 0 1 0 12 21A9 9 0 1 0 12 3 M7.5 12L11 15.5 17 9",
            "\uE783"=>"M10 4Q12 1 14 4L22 18Q23 21 20 21H4Q1 21 2 18Z M12 9V13 M12 17V17.2",
            "\uE8FD"=>"M3 6H20 M3 12H15 M3 18H11 M19 13V21 M15 17L19 21 23 17",
            "\uE823"=>"M12 3A9 9 0 1 0 12 21A9 9 0 1 0 12 3 M12 7V12L16 14",
            "\uE9D2"=>"M4 3V20H22 M9 15V10 M14 15V5 M19 15V8",
            "\uE8B5"=>"M4 5H12 M4 10H10 M4 15H9 M4 20H13 M17 6V17 M13 13L17 17 21 13",
            "\uE768"=>"M9 3V9L3 19Q2 21 5 21H19Q22 21 21 19L15 9V3 M7 3H17 M7 13Q10 11 13 13T18 13",
            "pause"=>"M6 4H9V20H6Z M15 4H18V20H15Z",
            "resume"=>"M6 4L20 12 6 20Z",
            "select"=>"M20 12V19Q20 21 18 21H5Q3 21 3 19V6Q3 4 5 4H15 M8 11L12 15 22 4",
            "shelf"=>"M3 4H7V19H3Z M10 3H14V19H10Z M16 6L19 5 22 18 19 19Z M2 22H23",
            "archive"=>"M3 4H21V9H3Z M5 9V20H19V9 M10 13H14",
            "browser"=>"M12 2A10 10 0 1 0 12 22A10 10 0 1 0 12 2 M2 12H22 M12 2C6 7 6 17 12 22C18 17 18 7 12 2",
            "settings"=>"M3 6H7 M11 6H21 M3 17H13 M17 17H21 M7 6A2 2 0 1 1 11 6A2 2 0 1 1 7 6 M13 17A2 2 0 1 1 17 17A2 2 0 1 1 13 17",
            "kind5"=>"M3 5H21V19H3Z M10 9L15 12 10 15Z",
            "kind2"=>"M5 3H14L19 8V21H5Z M14 3V8H19 M9 12H15 M9 16H14",
            "kind3"=>"M9 17V6L21 3V15 M9 17A3 3 0 1 1 3 17A3 3 0 1 1 9 17 M21 15A3 3 0 1 1 15 15A3 3 0 1 1 21 15",
            "kind6"=>"M3 4H21V20H3Z M3 17L8 12 11 15 16 10 21 15 M9 8A1 1 0 1 1 7 8A1 1 0 1 1 9 8",
            "kind1"=>"M3 7L12 3 21 7V17L12 21 3 17Z M3 7L12 11 21 7 M12 11V21",
            "kind4"=>"M3 4H21V20H3Z M3 9H21 M7 6.5H8",
            _=>"M2 7Q2 5 4 5H9L12 8H20Q22 8 22 10V18Q22 20 20 20H4Q2 20 2 18Z M3 11H21"
        };
        var canvas=new Canvas{Height=24,Width=24};
        var line=new ShapePath{Data=Geometry.Parse(path),StrokeThickness=1.85,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
        line.SetBinding(ShapePath.StrokeProperty,new System.Windows.Data.Binding("Foreground"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor,typeof(Button),1)});
        canvas.Children.Add(line);
        return new Viewbox{Width=19,Height=19,Child=canvas,Margin=new Thickness(0,0,10,0),VerticalAlignment=VerticalAlignment.Center};
    }
    Action SegmentView(Job j,Panel state){
        if(j.Parts!=4)return ()=>{};
        var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=4,Margin=new Thickness(0,6,13,0)};
        state.Children.Add(grid);
        var tracks=new Border[4];
        for(int i=0;i<4;i++){
            var fill=new Border{Background=new LinearGradientBrush(Color.FromRgb(69,135,249),Color.FromRgb(38,197,193),0),CornerRadius=new CornerRadius(3),
                RenderTransform=new ScaleTransform(0,1)};
            tracks[i]=new Border{Height=6,CornerRadius=new CornerRadius(3),Background=Paint("Line"),Child=fill,Margin=new Thickness(0,0,3,0)};
            grid.Children.Add(tracks[i]);
        }
        return ()=>{
            grid.Visibility=j.Complete||j.Error!=null||j.Total<=0?Visibility.Collapsed:Visibility.Visible;
            if(grid.Visibility!=Visibility.Visible)return;
            long step=j.Total/4;
            for(int i=0;i<4;i++){
                long done=Interlocked.Read(ref j.SegmentBytes[i]),size=i==3?j.Total-3*step:step;
                var ratio=Math.Clamp((double)done/Math.Max(1,size),0,1);
                ((ScaleTransform)tracks[i].Child.RenderTransform).ScaleX=ratio;
                tracks[i].ToolTip=$"{T("Parça","Part")} {i+1}   ·   {ratio:P1}   ·   {Bytes(done)} / {Bytes(size)}";
            }
        };
    }
}
