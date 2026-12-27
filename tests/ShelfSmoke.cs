#if PREVIEW_SMOKE
using System.Windows;
using System.Windows.Controls;
using System.IO;
using System.Windows.Media.Imaging;
namespace Akis;
public partial class MainWindow{
    public async Task Smoke(){
        data.LastReview=DateTime.Today;
        data.Notify=false;data.Parallel=1;
        if(graphActive||SpeedTarget.Height!=38)throw new Exception("Idle wave");
        QueueSamples();
        if(!graphActive||SpeedTarget.Height!=66||!ArmPower(1))throw new Exception("Active wave / queue");
        var high=data.Jobs.Single(j=>j.Priority==1);
        var scheduled=data.Jobs.Single(j=>j.Scheduled!=null);
        if(data.Jobs.Count(j=>Match(j,1))!=1 || data.Jobs.Count(j=>Match(j,5))!=1)throw new Exception("Filter count");if(high.Stop==null||data.Jobs.Count(j=>j.Stop!=null)!=1)throw new Exception("Priority");
        await Task.Delay(900);
        if(TaskbarItemInfo?.ProgressState!=System.Windows.Shell.TaskbarItemProgressState.Normal||TaskbarItemInfo.ProgressValue<=0)throw new Exception("Taskbar progress");
        if(fleet.Count!=1||fleet[0].Job!=high||SystemParameters.ClientAreaAnimation&&!seaTimer.IsEnabled)throw new Exception("Paper boat");
        Hide();
        await Task.Delay(100);
        if(seaTimer.IsEnabled||flowing||tides.Any(t=>t.Animating)||DrawWindow)throw new Exception("Animation in tray");
        Show();
        data.Tray=false;
        if(SystemParameters.ClientAreaAnimation&&(!flowing||!tides.Any(t=>t.Animating)))throw new Exception("Animation start");
        WindowState=WindowState.Minimized;
        await Task.Delay(270);
        if(seaTimer.IsEnabled||flowing||tides.Any(t=>t.Animating)||DrawWindow)throw new Exception("Animation while minimized");
        WindowState=WindowState.Normal;
        await Task.Delay(530);
        if(!DrawWindow||!tides.Any(t=>t.Animating))throw new Exception("Animation resume");
        if(high.Received<1||high.Received>650000)throw new Exception("Rate");
        marked.UnionWith(data.Jobs.Where(j=>j.Scheduled==null));
        selecting=true;Refresh();
        if(marked.Count!=2)throw new Exception("Multi selection");
        PauseJobs(marked.ToArray());
        selecting=false;Refresh();
        await Task.Delay(500);
        if(high.Stop!=null||high.Parts!=4||scheduled.Scheduled==null)throw new Exception("Pause");
        if(powerAction!=0||graphActive)throw new Exception("Cancel power on pause");
        foreach(var j in data.Jobs)j.Rate=2048;
        data.Parallel=2;
        scheduled.Scheduled=DateTime.Now.AddSeconds(-1);
        CheckSchedule();
        if(scheduled.Stop==null)throw new Exception("Schedule");
        ResumeAll(this,new());
        ArmPower(2);
        await Task.Delay(860);
        UpdateLayout();
        var root=(FrameworkElement)Content;
        if(fleet.Count!=2||Math.Abs(fleet[0].Target-fleet[1].Target)<38)throw new Exception("Boat spacing");
        var picked=fleet.Last();
        picked.Button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(chosen!=picked.Job.Id)throw new Exception("Boat selection");
        UpdateLayout();
        var bmp=new RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        bmp.Render(root);
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
        using(var output=File.Create("out/preview.png"))enc.Save(output);
        OpenShelf(false);await Task.Delay(500);Snapshot("shelf-active");
        ShowDownloads();Refresh();
        for(int i=0;i<60 && data.Jobs.Any(j=>!j.Complete);i++)await Task.Delay(200);
        if(countdown==null||Prompt.Visibility!=Visibility.Visible)throw new Exception("Queue countdown");
        if(!Signal||fleet.Count!=0)throw new Exception("Beacon");
        DismissPrompt(this,new());
        if(powerAction!=0||countdown!=null)throw new Exception("Cancel countdown");
        foreach(var job in data.Jobs){
            if(!job.Complete||job.FinishedAt==null)throw new Exception(job.Name+" "+job.Error);
            var bytes=File.ReadAllBytes(job.Target);
            var row="Wave,Preview,2026\r\n"u8.ToArray();
            if(bytes.Length!=job.Total)throw new Exception("Size");
            for(int k=0;k<bytes.Length;k++)if(bytes[k]!=row[k%row.Length])throw new Exception("Integrity");
        }
        void Snapshot(string name){
            UpdateLayout();
            var img=new RenderTargetBitmap((int)root.ActualWidth,(int)root.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
            img.Render(root);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(img));
            using var save=File.Create("out/"+name+".png");encoder.Save(save);
        }
        OpenShelf(false,true);await Task.Delay(400);while(DisplayFraction(displayBooks[0]) is <.53 or >.78)await Task.Delay(80);Snapshot("shelf");
        ToggleRail(this,new());await Task.Delay(200);Snapshot("slim");
        foreach(var holder in new[]{FolderIcon,BrowserIcon,SettingsIcon}){
            if(holder.ActualWidth<19||((FrameworkElement)holder.Children[0]).ActualWidth<19)throw new Exception("Cropped icon");
        }
        data.Folded=NavGroup.Library|NavGroup.Tools;ApplyFolds();
        if(Nav.Children.OfType<Button>().Count(b=>b.IsVisible)!=filters.Length+1||!SettingsTarget.IsVisible||!ConnectTarget.IsVisible||!FolderTarget.IsVisible)throw new Exception("Compact folds");
        Width=890;Height=655;await Task.Delay(150);Snapshot("small-rail");
        if(Side.Width.Value!=78||Wordmark.IsVisible)throw new Exception("Compact rail");
        ToggleRail(this,new());
        await Task.Delay(150);Snapshot("small-wide");
        if(data.Folded!=(NavGroup.Library|NavGroup.Tools))throw new Exception("Expanded folds");
        data.Folded=NavGroup.None;ApplyFolds();
        Width=1190;Height=810;await Task.Delay(150);
        UpdateLayout();SeaClock(18);Snapshot("sunset");
        SeaClock(7);Snapshot("dawn");
        SeaClock(22);Snapshot("midnight");
        if(NightSky.Visibility!=Visibility.Visible)throw new Exception("Night");
        data.SeaEffects=false;Refresh();
        if(seaTimer.IsEnabled||flowing||Harbour.IsVisible||fleet.Count!=0)throw new Exception("Sea switch");
        data.SeaEffects=true;Refresh();
        if(!DownloadPage.IsVisible||!ShelfPage.IsVisible)throw new Exception("Inline shelf");
        Search.Text="Ders kaydı";
        if(!displayBooks.Any(x=>x.Id==chosen&&x.Name.StartsWith("Ders")))throw new Exception("Shelf search");
        Search.Clear();filter=3;Refresh();
        if(bookLabels.Count!=0||chosen==null)throw new Exception("Shelf filter");
        data.English=true;Apply();
        string[] names=["Atlas - Episode 04","Atlas - Episode 03","Lecture 12","Lab video","Camping trip","Trailer","User guide","Statics notes","Materials lab","Draft report","Blender Studio","Design assets","Drivers","Setup","Atlas - Episode 02","Project files","Notes"];
        for(int i=0;i<names.Length;i++)displayBooks[i].Name=names[i]+Path.GetExtension(displayBooks[i].Name);
        OpenShelf(false,true);await Task.Delay(400);while(DisplayFraction(displayBooks[0]) is <.53 or >.78)await Task.Delay(80);Snapshot("shelf-en");
        data.English=false;Apply();
        OpenShelf(false);await Task.Delay(400);Snapshot("real");
        if(high.SegmentBytes.Sum()!=high.Total || high.SegmentBytes.Any(x=>x!=high.Total/4))throw new Exception("Segment counters");
        high.FinishedAt=DateTime.Now.AddDays(-8);
        if(!Archived(high,DateTime.Now))throw new Exception("Archive");
        OpenShelf(true);await Task.Delay(250);Snapshot("archive");
        high.Pinned=true;
        if(Archived(high,DateTime.Now))throw new Exception("Pin");
        ShowDownloads();Refresh();
        void Inspect(Action open){
            var close=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(200)};
            close.Tick+=(_,_)=>{
                foreach(Window w in OwnedWindows.Cast<Window>().ToArray())w.Close();
            };
            close.Start();
            try{open();}finally{close.Stop();}
        }
        async Task TestTour(){
            Width=900;Height=665;
            Guide();
            for(int i=0;i<steps.Count;i++){
                guideIndex=i;DrawGuide();await Task.Delay(100);UpdateLayout();
                if(!Tour.IsVisible||Canvas.GetTop(note)+note.ActualHeight>Tour.ActualHeight||Canvas.GetLeft(note)+note.ActualWidth>Tour.ActualWidth||outline.Width<10)throw new Exception("Tour placement "+i);
                if(steps[i].Browser){
                    var panel=(StackPanel)note.Child;
                    var tabs=panel.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().First();
                    for(int n=0;n<3;n++){
                        ((Button)tabs.Children[n]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        var actions=panel.Children.OfType<System.Windows.Controls.Primitives.UniformGrid>().Last();
                        var caption=(string)((Button)actions.Children[0]).Content;
                        if(!caption.Contains(new[]{"Firefox",data.English?"folder":"klasör","Edge"}[n]))throw new Exception("Browser "+caption);
                    }
                }
                if(!data.Retro)Snapshot("tour"+i);
            }
            EndGuide();
        }
        foreach(var group in Enum.GetValues<FileGroup>())
            if(!CoverLandscape(System.Windows.Media.Colors.SteelBlue,group).IsFrozen)throw new Exception("Cover "+group);
        foreach(var header in Nav.Children.OfType<Button>().Where(b=>b.Tag is NavGroup).ToList())
            header.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Refresh();
        if(Nav.Children.OfType<Button>().Count(b=>b.Visibility==Visibility.Visible)!=3)throw new Exception("Fold");
        await TestTour();
        if(Nav.Children.OfType<Button>().Count(b=>b.Visibility==Visibility.Visible)!=3)throw new Exception("Restoring folds");
        Inspect(Stats);Inspect(()=>Detail(high));Inspect(()=>Plans(this,new()));Inspect(()=>ShowAdd("https://example.org/test.zip"));
        data.English=true;data.Retro=true;Apply();Refresh();await TestTour();Inspect(()=>Settings(this,new()));
        File.WriteAllText("out/qa-result.txt","PASS compact folds, footer icons, boats, click, clock, beacon, disable, tray, taskbar, minimize/restore, wave, compact rail, selection, power countdown cancellation, tour, browsers, shelf, archive, pinning, part counters, priority, parallel limit, scheduled start, rate, pause/resume, 10 MiB byte comparison, dialogs, EN retro.");
    }
}
#endif
