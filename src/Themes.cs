using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;

namespace Akis;
public partial class MainWindow {
    const int Shape=8;
    record Skin(string Base,string Panel,string Text,string Muted,string Line,string Soft,string Link,
                string Rail,string RailText,string Choice,string Accent,string Hero,string Signal,string Done);
    // Same layout in every palette. Columns are light and dark respectively.
    static readonly Skin[,] skins={
        {new("#F3F6FA","#FFFFFF","#162339","#51647D","#DFE6EF","#EAF1FF","#2159AE","#F4F6F9","#283C56","#DFE9FC","#185ADB","#1D3555","#A6D3FF","#208164"),
         new("#101622","#1B2433","#EEF4FD","#A9BBD1","#2C394D","#263B58","#A7CDFF","#161E2C","#D3E0F2","#284164","#3665CC","#20334F","#A6D3FF","#67CCA9")},
        {new("#F4F4F5","#FFFFFF","#202124","#555961","#E1E2E5","#EEEFF1","#393F4A","#FAFAFA","#33363C","#E5E7EB","#373E49","#282C33","#E1E5EC","#37806F"),
         new("#151618","#202225","#F2F3F5","#B7BBC3","#36383F","#32353B","#E5E8EF","#1A1B1E","#DDDFE4","#383C45","#565E70","#2A2D33","#D4D9E2","#78C7AB")},
        {new("#F1F5F3","#FFFFFF","#192E28","#50655C","#DBE6E0","#E4F1EA","#21634D","#F9FCFA","#30483F","#D8EDE2","#24674F","#203F37","#A7E2C3","#35825D"),
         new("#101B18","#1B2A25","#EEF6F2","#ADC6BA","#2E433B","#263F35","#9EDFC2","#16231F","#D5E9DE","#2A493C","#287657","#1D3C33","#A7E2C3","#82CBA1")},
        {new("#F7F4F0","#FFFDFC","#332924","#695A51","#E9DFD7","#F6EBE3","#8C462C","#FFFBF7","#4A3931","#F3E1D5","#984D31","#47332B","#F6C7A7","#477B63"),
         new("#1E1917","#2B2522","#F6EFEA","#CABBB1","#433731","#443129","#F3BC9D","#251E1B","#E9DBD0","#51392E","#A45133","#422E26","#F6C7A7","#96CBAC")}
    };
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);

    void ColourCaption(Skin skin,bool dark){
        var hwnd=new WindowInteropHelper(this).Handle;
        if(hwnd==IntPtr.Zero || SystemParameters.HighContrast)return;
        void Set(int key,int value)=>DwmSetWindowAttribute(hwnd,key,ref value,sizeof(int));
        static int Rgb(string hex){
            var c=(Color)ColorConverter.ConvertFromString(hex);
            return c.R | (c.G<<8) | (c.B<<16);
        }
        if(OperatingSystem.IsWindowsVersionAtLeast(10,0,19041))Set(20,dark?1:0);
        if(!OperatingSystem.IsWindowsVersionAtLeast(10,0,22000))return;
        Set(34,Rgb(skin.Line));
        Set(35,Rgb(skin.Rail));
        Set(36,Rgb(skin.Text));
    }
    void StyleScreen(){
        data.Pack=Math.Clamp(data.Pack,0,skins.GetLength(0)-1);
        SetColours(data.Pack,data.Dark);
    }
    readonly Dictionary<string,SolidColorBrush> paletteSources=[];
    void SetColours(int pack,bool dark){
        var skin=skins[pack,dark?1:0];
        ColourCaption(skin,dark);
        var resources=Application.Current.Resources;
        // Update the brushes already held by controls, including open dialogs.
        void Set(string key,string value){
            var color=(Color)ColorConverter.ConvertFromString(value);
            if(!paletteSources.TryGetValue(key,out var source)){
                // WPF may freeze a plain brush in a resource dictionary. Bind it once instead.
                source=paletteSources[key]=new SolidColorBrush(color);
                var target=new SolidColorBrush();
                System.Windows.Data.BindingOperations.SetBinding(target,SolidColorBrush.ColorProperty,
                    new System.Windows.Data.Binding("Color"){Source=source,Mode=System.Windows.Data.BindingMode.OneWay});
                resources[key]=target;
            }else source.Color=color;
        }
        foreach(var property in typeof(Skin).GetProperties())
            Set(property.Name,(string)property.GetValue(skin)!);
        Set("Error",dark?"#FFA6AD":"#AF283B");
    }
    Button ThemeSample(int n,bool dark,bool selected,string name,Action click){
        var t=skins[n,dark?1:0];
        var body=new StackPanel();
        var mock=new DockPanel{Background=Ink(t.Panel),Height=52};
        mock.Children.Add(new Border{Width=19,Background=Ink(t.Rail)});
        var page=new StackPanel{Margin=new Thickness(5)};
        page.Children.Add(new Border{Background=Ink(t.Hero),Height=13,
            Child=new Border{Background=Ink(t.Signal),Height=3,Width=21,Margin=new Thickness(5,0,0,0),HorizontalAlignment=HorizontalAlignment.Right,CornerRadius=new CornerRadius(2)}});
        for(int i=0;i<3;i++)page.Children.Add(new Border{Background=Ink(t.Base),Height=6,Margin=new Thickness(0,3,0,0),Child=new Border{Background=Ink(t.Muted),HorizontalAlignment=HorizontalAlignment.Left,Height=2,Width=i==0?34:18,Margin=new Thickness(4,0,0,0)}});
        mock.Children.Add(page);body.Children.Add(mock);
        body.Children.Add(new TextBlock{Text=name,Foreground=Ink(t.Text),Background=Ink(t.Panel),TextAlignment=TextAlignment.Center,Padding=new Thickness(0,4,0,5),FontSize=13});
        var b=new Button{Content=body,HorizontalContentAlignment=HorizontalAlignment.Stretch,Padding=new Thickness(3),Margin=new Thickness(2),Background=Ink(selected?t.Link:t.Line)};
        System.Windows.Automation.AutomationProperties.SetName(b,name);
        b.ToolTip=name;
        b.Click+=(_,_)=>click();
        return b;
    }
}
