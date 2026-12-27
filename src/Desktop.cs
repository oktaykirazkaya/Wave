using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using System.Runtime.InteropServices;

namespace Akis;
public partial class MainWindow
{
    bool Compact=>data.CompactRail && !Tour.IsVisible && !data.Retro;
    void ToggleRail(object sender,RoutedEventArgs e){
        data.CompactRail=!data.CompactRail;
        ApplyFolds();Save();
    }
    void LayoutRail(){
        bool small=Compact;
        var label=small?Visibility.Collapsed:Visibility.Visible;
        Side.Width=new GridLength(small?78:218);
        RailFrame.Padding=new Thickness(small?7:14,22,small?7:14,14);
        RailToggle.Content=small?"\uE76C":"\uE76B";
        RailToggle.ToolTip=small?T("Menüyü genişlet","Expand sidebar"):T("Menüyü daralt","Collapse sidebar");
        System.Windows.Automation.AutomationProperties.SetName(RailToggle,(string)RailToggle.ToolTip);
        Wordmark.Visibility=LocationLabel.Visibility=FreeSpace.Visibility=label;
        foreach(var b in Nav.Children.OfType<Button>()){
            if(b.Tag is NavGroup){b.Visibility=label;continue;}
            var row=(Panel)b.Content;
            var title=(TextBlock)row.Children[row.Children.Count-1];
            title.Visibility=label;
            if(row is DockPanel)row.Children[0].Visibility=label;
            var icon=(FrameworkElement)row.Children[row is DockPanel?1:0];
            icon.Margin=new Thickness(0,0,small?0:10,0);
            b.ToolTip=small?title.Text:null;
            System.Windows.Automation.AutomationProperties.SetName(b,title.Text);
            if(small){
                b.Padding=new Thickness(0,7,0,7);
                b.HorizontalContentAlignment=HorizontalAlignment.Center;
            }else{
                b.Padding=new Thickness(11,4,8,4);
                b.HorizontalContentAlignment=row is DockPanel?HorizontalAlignment.Stretch:HorizontalAlignment.Left;
            }
        }
        foreach(var b in new[]{FolderTarget,ConnectTarget,SettingsTarget}){
            var row=(StackPanel)b.Content;
            var caption=(TextBlock)row.Children[1];
            caption.Visibility=label;
            ((Grid)row.Children[0]).Margin=new Thickness(0,0,small?0:10,0);
            b.HorizontalContentAlignment=small?HorizontalAlignment.Center:HorizontalAlignment.Left;
            b.ToolTip=small?caption.Text:null;
            System.Windows.Automation.AutomationProperties.SetName(b,caption.Text);
        }
    }

    bool DrawWindow=>IsVisible&&WindowState!=WindowState.Minimized;
    readonly List<Tide> tides=[];
    bool graphActive,flowing;
    void UpdateChrome(){
        graphActive=data.Jobs.Any(j=>j.Stop!=null)||examples;
        SpeedTarget.Height=data.SeaEffects?(graphActive?66:38):(graphActive?55:32);
        SpeedGraph.Height=graphActive?32:10;
        BuildHarbour();
        Peak.Visibility=Rate.Visibility=graphActive?Visibility.Visible:Visibility.Collapsed;
        if(!graphActive){
            history.Clear();Curve.Points.Clear();Area.Points.Clear();
            Rate.Text="0 B"+T("/sn","/s");
        }
        SyncWaves();
        UpdateTaskbar();
    }
    void SyncWaves(){
        foreach(var tide in tides)tide.Sync();
        SyncHarbour();
        bool run=data.SeaEffects && graphActive && SpeedGraph.IsVisible && DrawWindow && SystemParameters.ClientAreaAnimation;
        if(flowing==run)return;
        flowing=run;
        void Drift(TranslateTransform layer,double by,int seconds){
            var motion=new DoubleAnimation(0,by,TimeSpan.FromSeconds(seconds)){RepeatBehavior=RepeatBehavior.Forever};
            Timeline.SetDesiredFrameRate(motion,24);
            layer.BeginAnimation(TranslateTransform.XProperty,run?motion:null);
        }
        Drift(Flow,.25,9);
        Drift(Undertow,-.333333,14);
    }
    void UpdateTaskbar(){
        TaskbarItemInfo??=new TaskbarItemInfo();
        var running=data.Jobs.Where(j=>j.Stop!=null).ToList();
        if(running.Count==0){TaskbarItemInfo.ProgressState=TaskbarItemProgressState.None;return;}
        if(running.Any(j=>j.Fraction<0)){TaskbarItemInfo.ProgressState=TaskbarItemProgressState.Indeterminate;return;}
        TaskbarItemInfo.ProgressValue=running.All(j=>j.Total>0)
            ? running.Sum(j=>j.Fraction*j.Total)/running.Sum(j=>(double)j.Total)
            : running.Average(j=>j.Fraction);
        TaskbarItemInfo.ProgressState=TaskbarItemProgressState.Normal;
    }

    const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run",RunName="WaveDownloadManager";
    static bool StartsWithWindows(){
        using var key=Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(RunName) is string;
    }
    static void SetStartup(bool enabled){
        using var key=Registry.CurrentUser.CreateSubKey(RunKey);
        if(enabled)key.SetValue(RunName,$"\"{Environment.ProcessPath}\" --startup");
        else key.DeleteValue(RunName,false);
    }

    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    uint clipboardSequence;
    string? pendingLink;
    void ReadLink(){
        if(!data.DetectLinks||!IsActive||dialog||Tour.IsVisible)return;
        uint seq=GetClipboardSequenceNumber();
        if(seq==clipboardSequence)return;
        try{
            var link=Clipboard.GetText().Trim();
            pendingLink=Job.Valid(link)&&!link.Any(char.IsWhiteSpace)&&!data.Jobs.Any(j=>j.Url==link)?link:null;
            clipboardSequence=seq;
        }catch(ExternalException){pendingLink=null;}
    }
    void AcceptClipboard(object sender,RoutedEventArgs e){
        ReadLink();
        var link=pendingLink;
        pendingLink=null;Prompt.Visibility=Visibility.Collapsed;
        if(link!=null&&powerAction==0)ShowAdd(link);
    }
    void DismissPrompt(object sender,RoutedEventArgs e){
        if(powerAction!=0)CancelPower();
        pendingLink=null;Prompt.Visibility=Visibility.Collapsed;
    }

    int powerAction;
    readonly HashSet<Job> powerJobs=[];
    long? countdown;
    IEnumerable<Job> PendingJobs()=>data.Jobs.Where(j=>j.Stop!=null||j.State=="Sırada"||j.Scheduled!=null);
    void CancelPower(){
        powerAction=0;powerJobs.Clear();countdown=null;
        Prompt.Visibility=Visibility.Collapsed;
    }
    bool ArmPower(int choice){
        if(choice!=0&&!PendingJobs().Any()){
            Notice(T("Önce bir indirme başlat veya planla.","Start or schedule a download first."));return false;
        }
        CancelPower();
        powerAction=choice;
        if(choice!=0)powerJobs.UnionWith(PendingJobs());
        return true;
    }
    void TrackQueue(){
        if(powerAction==0)return;
        if(countdown!=null && PendingJobs().Any()){CancelPower();return;}
        powerJobs.UnionWith(PendingJobs());
        if(powerJobs.Any(j=>!data.Jobs.Contains(j)||(!j.Complete&&j.Stop==null&&j.State!="Sırada"&&j.Scheduled==null)))CancelPower();
    }
    void FinishQueueJob(Job job){
        if(!powerJobs.Contains(job)||closing)return;
        if(!job.Complete){CancelPower();return;}
        if(PendingJobs().Any()||powerJobs.Any(j=>!j.Complete))return;
        countdown=Environment.TickCount64+60000;
        Restore();CheckDesktopActions();
    }
    void CheckDesktopActions(){
        if(powerAction!=0 && countdown==null){
            PromptText.Text=powerAction==1?T("Kuyruk bitince uyku moduna geçilecek","Sleep after downloads finish"):T("Kuyruk bitince bilgisayar kapanacak","Shut down after downloads finish");
            Dismiss.Content=T("İptal et","Cancel");AcceptLink.Visibility=Visibility.Collapsed;
            Prompt.Visibility=Visibility.Visible;
            return;
        }
        if(countdown is long end){
            var left=(int)Math.Ceiling((end-Environment.TickCount64)/1000d);
            if(!IsVisible||WindowState==WindowState.Minimized||OwnedWindows.Count>0||Tour.IsVisible||PendingJobs().Any()||closing){
                CancelPower();return;
            }
            if(left<=0){
                int action=powerAction;
                CancelPower();
                if(App.Isolated)return;
                try{
                    Save();
                    if(action==1){
                        if(!System.Windows.Forms.Application.SetSuspendState(System.Windows.Forms.PowerState.Suspend,false,false))
                            Notice(T("Uyku modu kullanılamıyor.","Sleep is unavailable."));
                    }else if(action==2)System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                        System.IO.Path.Combine(Environment.SystemDirectory,"shutdown.exe"),"/s /t 0"){UseShellExecute=false,CreateNoWindow=true});
                }catch(Exception ex){Notice(ex.Message);}
                return;
            }
            PromptText.Text=(powerAction==1?T("Uyku modu","Sleep"):T("Bilgisayar kapanacak","Shut down"))+"  ·  "+left+T(" saniye"," seconds");
            Dismiss.Content=T("İptal et","Cancel");AcceptLink.Visibility=Visibility.Collapsed;
        }else{
            ReadLink();
            if(pendingLink==null){Prompt.Visibility=Visibility.Collapsed;return;}
            PromptText.Text=T("Panodaki bağlantı  ·  ","Clipboard link  ·  ")+new Uri(pendingLink).Host;
            Dismiss.Content=T("Gizle","Dismiss");AcceptLink.Content=T("Yeni indirme","New download");
            AcceptLink.Visibility=Visibility.Visible;
        }
        Prompt.Visibility=Visibility.Visible;
    }
}
