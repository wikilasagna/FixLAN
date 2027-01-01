using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.Themes.Fluent;
using System.Diagnostics;
using System.Globalization;
using static FixLinux.Palette;

namespace FixLinux;

public sealed class App:Application
{
    [STAThread]
    public static void Main(string[] args) => AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont()
        .StartWithClassicDesktopLifetime(args);
    public override void Initialize()
    {
        RequestedThemeVariant=Avalonia.Styling.ThemeVariant.Light;
        Styles.Add(new FluentTheme());
    }
    public override void OnFrameworkInitializationCompleted()
    {
        if(ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) desktop.MainWindow=new Dashboard();
        base.OnFrameworkInitializationCompleted();
    }
}

public sealed class Dashboard:Window
{
    static readonly string[] Codes=["it","en","fr","de","es","pt","zh","ja","ko"];
    static readonly string[] Names=["Italiano","English","Français","Deutsch","Español","Português","简体中文","日本語","한국어"];
    static readonly string[] Pages=["home","test","profile","lab"];
    static readonly Dictionary<string,string[]> Labels=ReadLabels();
    static Dictionary<string,string[]> ReadLabels()
    {
        using var r=new StreamReader(typeof(App).Assembly.GetManifestResourceStream("labels")!);
        return r.ReadToEnd().Split('\n',StringSplitOptions.RemoveEmptyEntries).Select(l=>l.Trim().Split('|')).ToDictionary(p=>p[0],p=>p[1..]);
    }
    int language=Array.IndexOf(Codes,CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
    int page,server;
    bool motion=Environment.GetEnvironmentVariable("FIXLAN_REDUCED_MOTION")!="1";
    string? preferred;
    Link? link;
    List<Link> links=[];
    Bars graph=new();
    Art hero=new(0), logo=new(-1);
    TextBlock down=new(),up=new(),status=new(),speed=new(),identity=new();
    Button run=new();
    ComboBox picker=new(),hosts=new();
    readonly Stopwatch clock=Stopwatch.StartNew();
    double previous,measured;
    CancellationTokenSource? active;
    bool userCancelled;
    readonly List<Control> lockedDuringTest = [];
    readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(1)};
    bool drawing,closed;
    string T(string k)=>Labels[k][language];
    static TextBlock Text(string text,int size=16,string color="121538",bool bold=false)=>new(){
        Text=text,FontSize=size,Foreground=Ink(color),FontWeight=bold?FontWeight.SemiBold:FontWeight.Normal,
        VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap};
    static StackPanel Row(params Control[] items)
    {
        var row=new StackPanel{Orientation=Orientation.Horizontal,Spacing=10,VerticalAlignment=VerticalAlignment.Center};
        foreach(var c in items)row.Children.Add(c);
        return row;
    }
    static Grid Spread(Control left,Control right)
    {
        var grid=new Grid{ColumnDefinitions=new ColumnDefinitions("*,Auto"),ColumnSpacing=12};
        grid.Children.Add(left);Grid.SetColumn(right,1);grid.Children.Add(right);return grid;
    }
    static Border Card(Control c)=>new(){Child=c,Background=Brushes.White,Padding=new Thickness(22,18),CornerRadius=new CornerRadius(17),
        BoxShadow=BoxShadows.Parse("0 6 22 0 #101c1952")};
    static Button ActionButton(string name,Action action,bool selected=true)
    {
        var b=new Button{Content=name,CornerRadius=new CornerRadius(25),Padding=new Thickness(17,11),FontWeight=FontWeight.SemiBold,
            Background=selected?Blend("7968FF","4A2AE5"):Brushes.Transparent,Foreground=selected?Brushes.White:Ink("17173E"),BorderThickness=new Thickness(0)};
        b.Click+=(_,_)=>action();return b;
    }
    static ComboBox Select(string[] items,int index,Action<int> change)
    {
        var box=new ComboBox{ItemsSource=items,SelectedIndex=index,MinWidth=185,MaxWidth=340,CornerRadius=new CornerRadius(12),Padding=new Thickness(14,9),Background=Ink("F6F5FF")};
        box.SelectionChanged+=(_,_)=>{if(box.SelectedIndex>=0) change(box.SelectedIndex);};return box;
    }
    readonly Func<List<Link>> source;
    public Dashboard(Func<List<Link>>? devices=null)
    {
        source=devices??Scan;
        if(language<0)language=1;
        Title="FixLAN · Linux Alpha 1";Width=1060;Height=790;MinWidth=780;MinHeight=590;
        Background=Ink("F8F8FF");WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Refresh();
        timer.Tick+=(_,_)=>Poll();
        Opened+=(_,_)=>{timer.Start();Animate();};
        Closed+=(_,_)=>{closed=true;timer.Stop();active?.Cancel();};
    }
    void Animate()
    {
        if(drawing||!motion||closed)return;
        drawing=true;
        RequestAnimationFrame(_=>{
            drawing=false;
            if(closed||!motion)return;
            double now=clock.Elapsed.TotalSeconds;
            if(WindowState!=WindowState.Minimized)
            {
                logo.Time=hero.Time=now;
                if(previous<1)logo.InvalidateVisual();
                hero.InvalidateVisual();
                if(page==0)graph.Step(now-previous);
            }
            previous=now;Animate();
        });
    }
    static List<Link> Scan()
    {
        try{return Link.All();}catch{return [];}
    }
    Link? Current(List<Link> all)=>preferred==null?all.FirstOrDefault():all.FirstOrDefault(x=>x.Name==preferred);
    void Refresh()
    {
        links=source();
        // Keep a manual selection even if its adapter disappears.
        link=Current(links);measured=clock.Elapsed.TotalSeconds;
        ShowPage(page,language);
    }
    internal void Poll()
    {
        if(active!=null)return;
        var all=source();
        var next=Current(all);
        if(next?.Name!=link?.Name || !Equals(next?.Address,link?.Address) || !links.Select(x=>x.Name).SequenceEqual(all.Select(x=>x.Name)))
        {
            Refresh();return;
        }
        if(next==null||link==null)return;
        double now=clock.Elapsed.TotalSeconds;
        double rx=Link.Rate(next.Rx,link.Rx,now-measured),tx=Link.Rate(next.Tx,link.Tx,now-measured);
        link=next;measured=now;
        if(page!=0)return;
        graph.Add(rx,tx);
        if(!motion)graph.Step(10);
        down.Text=$"↓ {rx:N2} Mbps";up.Text=$"↑ {tx:N2} Mbps";
        speed.Text=Speed();
    }
    string Speed()=>link?.Speed>0?$"{link.Speed/1e6:N0} Mbps":"—";
    public void ShowPage(int index,int locale)
    {
        if(active!=null)return;
        lockedDuringTest.Clear();
        page=index;language=locale;
        var root=new StackPanel{Margin=new Thickness(30,22),Spacing=17};
        logo=new Art(-1){Width=42,Height=42,Time=motion?clock.Elapsed.TotalSeconds:2};
        var nav=Row();
        for(int i=0;i<Pages.Length;i++){int j=i;nav.Children.Add(ActionButton(T(Pages[i]),()=>ShowPage(j,language),i==page));}
        lockedDuringTest.Add(nav);
        var top=Spread(Row(logo,Text("FixLAN",27,"0E1234",true),Text("α1",15,"6550ED",true)),nav);

        root.Children.Add(top);
        var head=new StackPanel{Spacing=8,VerticalAlignment=VerticalAlignment.Center};
        head.Children.Add(Text(T(page==0?"local":Pages[page]),page==0?17:29,"151736",true));
        speed=Text(Speed(),38,"111638",true);
        if(page==0)head.Children.Add(speed);
        string info=link==null?T(preferred==null?"none":"missing"):string.Join("    ·    ",new[]{link.Name,link.Type,$"MTU {link.Mtu}"}.Distinct());
        identity=Text(info,15);
        head.Children.Add(identity);
        hero=new Art(page){Width=page==0?255:205,Height=page==0?173:139,Time=motion?clock.Elapsed.TotalSeconds:1.8};
        root.Children.Add(new Border{Background=Blend("FFE6C5","FFDCE8","E0D2FF","9FB2FF"),CornerRadius=new CornerRadius(26),
            Padding=new Thickness(30,4,22,4),Child=Spread(head,hero)});
        if(page!=2)
        {
            var choices=links.Select(x=>x.Name).ToList();
            if(preferred!=null && !choices.Contains(preferred)) choices.Add(preferred);
            picker=Select([T("auto"),..choices],preferred==null?0:1+choices.IndexOf(preferred),
                n=>{preferred=n==0?null:choices[n-1];Refresh();});
            var controls=Row(picker,ActionButton(T("refresh"),Refresh,false));
            lockedDuringTest.Add(controls);
            root.Children.Add(Card(Spread(Text(T("link"),16,"181738",true),controls)));
        }
        if(page==0)
        {
            root.Children.Add(Text(T("offline"),14,"5D45EB",true));
            graph=new Bars{Height=148};
            down=Text("↓ — Mbps",16,"604AE8",true);up=Text("↑ — Mbps",16,"E53873",true);
            var panel=new StackPanel{Spacing=14};
            panel.Children.Add(Spread(Text(T("traffic")+"   ·   "+T("seconds"),17,"111638",true),Row(down,up)));
            panel.Children.Add(graph);
            panel.Children.Add(Spread(Text(T("downLabel")+"   ↓     "+T("upLabel")+"   ↑",14,"514E77"),ActionButton(T("test")+"  →",()=>ShowPage(1,language))));
            root.Children.Add(Card(panel));
        }
        else if(page==2)
        {
            root.Children.Add(Card(Spread(Text(T("lang")),Select(Names,language,n=>ShowPage(page,n)))));
            root.Children.Add(Card(Spread(Text(T("motion")),Select([T("enabled"),T("disabled")],motion?0:1,n=>{
                motion=n==0;ShowPage(page,language);Animate();
            }))));
            root.Children.Add(Card(Text(T("privateSession")+"   ·   "+T("read"))));
        }
        else
        {
            var box=new StackPanel{Spacing=15};
            if(page==1)
            {
                hosts=Select(["Roma · GARR","Frankfurt · Clouvider"],server,n=>{server=n;status.Text="";});
                lockedDuringTest.Add(hosts);
                box.Children.Add(Spread(Text("LibreSpeed    ·    HTTPS",18,"191637",true),hosts));
                box.Children.Add(Text(T("quota"),15));
            }
            else box.Children.Add(Text(T("probe"),17));
            box.Children.Add(Text(T("direct")+" "+T("privacy"),15,"554F80"));
            run=ActionButton(T(page==1?"go":"check"),Run);run.IsEnabled=link!=null;
            status=Text("",17,"5140DC",true);
            box.Children.Add(run);box.Children.Add(status);
            root.Children.Add(Card(box));
        }
        root.Children.Add(Text("FixLAN    /    Linux Alpha 1    ·    GPL-3.0",13,"666486"));
        root.MinWidth=715;
        Content=new ScrollViewer{Content=root,HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Auto};
    }
    async void Run()
    {
        if(active!=null){userCancelled=true;active.Cancel();return;}
        if(link==null)return;
        var current=Current(source());
        if(current?.Name!=link.Name || !Equals(current.Address,link.Address))
        {
            Refresh();
            status.Text=T("missing");
            return;
        }
        using var cts=new CancellationTokenSource(TimeSpan.FromSeconds(45));
        active=cts;userCancelled=false;
        foreach(var c in lockedDuringTest)c.IsEnabled=false;
        status.Text=T("wait");run.Content=T("stop");
        try
        {
            if(page==1)
            {
                var r=await Probe.Test(link,server,cts.Token);
                status.Text=$"↓ {r.Down:N2} Mbps      ↑ {r.Up:N2} Mbps      HTTPS {r.Delay:N0} ms";
            }
            else
            {
                var t=await Probe.Latency(link,cts.Token);
                double jitter=t.Zip(t.Skip(1),(a,b)=>Math.Abs(a-b)).Average();
                status.Text=$"TCP   {t.Average():N1} ms     Δ {jitter:N1} ms\n"+string.Join("    ",t.Select(x=>$"{x:N1} ms"));
            }
        }
        catch(Exception error)
        {
            if(!closed) status.Text=T(Failure.Key(error,userCancelled));
        }
        finally
        {
            foreach(var c in lockedDuringTest)c.IsEnabled=true;
            active=null;
            run.Content=T(page==1?"go":"check");
        }
    }
}
