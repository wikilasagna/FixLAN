using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
namespace FixLinux;

public sealed partial class Dashboard
{
    internal bool dark;
    bool banner,keep,changing,exitAnyway;
    internal bool manual;
    double entered;
    int? suggestion;
    int target=1492;
    (Link old,int target)? backup;
    readonly List<string> history=[];
    internal Sample? last;
    string quality="—";
    string? comparison;
    (Sample a,Sample b)? pair;
    static readonly string[] Servers=["Roma · GARR","Frankfurt · Clouvider"];
    TextBlock[] figures=[];
    Grid Metrics(){
        var grid=new Grid{ColumnDefinitions=new ColumnDefinitions("*,*,*"),ColumnSpacing=13};
        figures=[Text("",22,"604AE8",true),Text("",22,"E53873",true),Text("",22,"604AE8",true)];
        var titles=new[]{"↓  "+T("downLabel"),"↑  "+T("upLabel"),"HTTPS"};
        for(int i=0;i<3;i++){
            var item=Card(new StackPanel{Spacing=5,Children={Text(titles[i],14),figures[i]}});
            Grid.SetColumn(item,i);grid.Children.Add(item);
        }
        Fill(last);
        return grid;
    }
    void Fill(Sample? r){
        if(figures.Length!=3)return;
        figures[0].Text=r==null?"—":$"{r.Down:N2} Mbps";
        figures[1].Text=r==null?"—":$"{r.Up:N2} Mbps";
        figures[2].Text=r==null?"—":$"{r.Delay:N1} ms";
    }
    void BuildTools(StackPanel root){
        var box=new StackPanel{Spacing=12};
        status=Text(page==4?comparison??"":"",16,"5140DC",true);
        if(page!=3){
            hosts=Select([T("fast"),..Servers],server,n=>{server=n;status.Text="";});
            lockedDuringTest.Add(hosts);
            box.Children.Add(Spread(Text("LibreSpeed    ·    HTTPS",18,"191637",true),hosts));
            box.Children.Add(Text(page==1?T("quota"):T("compare"),14));
        }
        if(page==4){
            if(backup is { } saved){
                box.Children.Add(Spread(ActionButton(T("restore"),()=>Run("restore")),ActionButton(T("exit"),()=>{exitAnyway=true;Close();},false)));
            }else{
                var mode=Select([T("auto"),T("manual")],manual?1:0,n=>{manual=n==1;ShowPage(page,language);});
                box.Children.Add(Spread(Text("MTU"),mode));
                if(manual){
                    int[] sizes=[1500,1492,1472,1450,1400,1280];
                    box.Children.Add(Spread(Text(T("manual")),Select(sizes.Select(i=>i.ToString()).ToArray(),Array.IndexOf(sizes,target),n=>{target=sizes[n];ShowPage(page,language);})));
                }
                var mtu=manual?target:suggestion;
                if(link!=null && mtu!=null && mtu!=link.Mtu){
                    if(LinuxTools.Physical(link)&&link.Mtu is >=1280 and <=9000 && mtu<link.Mtu && File.Exists("/usr/bin/pkexec") && File.Exists("/usr/sbin/ip"))
                        box.Children.Add(ActionButton($"{T("apply")}   {link.Mtu} → {mtu}",()=>Run("apply")));
                    else box.Children.Add(Text(T("unsupported")));
                }
            }
            box.Children.Add(Text(T("warning"),14,"E53873",true));
        }
        if(page==3){
            box.Children.Add(Text(T("labText")));
            box.Children.Add(Text("Bufferbloat   ·   Roma / Frankfurt (auto)   ·   "+T("quota"),14));
            box.Children.Add(ActionButton("Bufferbloat  ·  Δ TCP",()=>Run("queue")));
        }
        if(page!=1)box.Children.Add(Text("1.1.1.1   ·   ICMP   ·   TCP 443   ·   DNS (GARR)",14));
        box.Children.Add(Text(T("direct")+" "+T("privacy"),14,"554F80"));
        lockedDuringTest.Add(box);
        run=ActionButton(T(page==1?"go":page==3?"stability":"scan"),()=>Run("main"));
        run.IsEnabled=link!=null;
        var panel=new StackPanel{Spacing=12,Children={box,run,status}};
        root.Children.Add(Card(panel));
        if(page==1)root.Children.Add(Metrics());
        if(page==4 && pair is {} p && comparison!=null){
            double max=Math.Max(Math.Max(p.a.Down,p.a.Up),Math.Max(p.b.Down,p.b.Up));
            foreach(var (label,v) in new[]{(T("before"),p.a),(T("after"),p.b)}){
                var plot=new StackPanel{Spacing=8};
                plot.Children.Add(Text(label,16,"604AE8",true));
                foreach(var (key,value,color) in new[]{("↓",v.Down,"7255EE"),("↑",v.Up,"FA5881")}){
                    var bar=new ProgressBar{Maximum=Math.Max(.01,max),Value=value,Height=12,Foreground=Palette.Ink(color)};
                    plot.Children.Add(Spread(bar,Text($"{key}  {value:N2} Mbps")));
                }
                root.Children.Add(Card(plot));
            }
        }
        if(page!=4)root.Children.Add(Card(new StackPanel{Spacing=7,Children={
            Text(page==1?"↓ Mbps    /    ↑ Mbps":"TCP   ·   ms",15,"604AE8",true),graph}}));
    }
    void Plot(double a,double b){
        graph.Add(a,b);
        if(!motion)graph.Step(10);
    }
    internal static string Change(double a,double b,bool lower=false)=>a<=0?"—":((lower?a-b:b-a)*100/a).ToString("+0.0;-0.0;0.0")+"%";
    string Compare(Sample a,Sample b){
        string Line(Sample s)=>$"↓ {s.Down:N2} Mbps   ↑ {s.Up:N2} Mbps   HTTPS {s.Delay:N1} ms";
        return T("before")+"   "+Line(a)+"\n"+T("after")+"   "+Line(b)+"\n↓ "+Change(a.Down,b.Down)+"     ↑ "+Change(a.Up,b.Up)+"     HTTPS "+Change(a.Delay,b.Delay,true);
    }
    void Record(Sample s,int host){
        last=s;
        if(!keep)return;
        history.Insert(0,$"{DateTime.Now:HH:mm}   ·   {Servers[host]}     ↓ {s.Down:N2} Mbps     ↑ {s.Up:N2} Mbps     HTTPS {s.Delay:N1} ms");
        if(history.Count>20)history.RemoveAt(20);
    }
    async Task Lab(Link current,CancellationToken ct){
        var times=await Probe.Series(current,20,x=>Plot(x,0),ct);
        double jitter=times.Length<2?0:times.Zip(times.Skip(1),(a,b)=>Math.Abs(a-b)).Average();
        quality=times.Length<2?"—":$"{Math.Clamp(100-(20-times.Length)*5-(int)(jitter+times.Average()/5),0,100)}/100";
        status.Text=$"TCP   {times.Length}/20   ·   "+T("quality")+" "+quality;
        if(times.Length>=2)status.Text+=$"   ·   Ø {times.Average():N1} ms   ·   Jitter {jitter:N1} ms";
        var lost=await LinuxTools.Echo(current,84,10,ct);
        status.Text+="\n"+T("loss")+"   "+(lost==null?"—":lost*10+"%");
        status.Text+="    DNS   "+await DnsTime(ct);
    }
    async Task<string> DnsTime(CancellationToken ct){
        try{return $"{await Probe.Resolve(ct):N1} ms";}
        catch(System.Net.Sockets.SocketException){return T("dnsError");}
    }
    internal Func<Link,int,Task> setMtu=LinuxTools.Set;
    internal Func<Link,int,CancellationToken,Task<Sample>> measure=(nic,host,token)=>Probe.Test(nic,host,token);
    internal bool CanRestore=>backup!=null;
    internal async Task Tune(Link current,bool restore,CancellationToken ct){
        var old=backup;
        if(restore){
            if(old==null)throw new IOException();
            current=source().Single(x=>LinuxTools.Same(x,old.Value.old));
            if(current.Mtu==old.Value.old.Mtu){backup=null;status.Text=T("restored");return;}
            if(current.Mtu!=old.Value.target)throw new IOException();
            try{
                changing=true;
                await setMtu(current,old.Value.old.Mtu);
                if(!source().Any(x=>LinuxTools.Same(x,current)&&x.Mtu==old.Value.old.Mtu))throw new IOException();
                backup=null;status.Text=T("restored");
            }finally{changing=false;}
            return;
        }
        int size=manual?target:suggestion??0;
        if(old!=null||size<1280||size>=current.Mtu||current.Mtu>9000)throw new IOException();
        int host=server==0?await Probe.Fastest(current,ct):server-1;
        status.Text=T("before")+"   "+Servers[host];
        var first=await measure(current,host,ct);
        ct.ThrowIfCancellationRequested();
        if(!source().Any(x=>LinuxTools.Same(x,current)&&x.Mtu==current.Mtu))throw new IOException();
        try{
            changing=true;
            run.IsEnabled=false;
            await setMtu(current,size);
            backup=(current,size);
        }finally{changing=false;run.IsEnabled=true;}
        await Task.Delay(900,ct);
        var next=source().Single(x=>LinuxTools.Same(x,current)&&x.Mtu==size);
        status.Text=T("after")+"   "+Servers[host];
        var second=await measure(next,host,ct);
        if(!source().Any(x=>LinuxTools.Same(x,next)&&x.Mtu==size))throw new IOException();
        link=next;pair=(first,second);
        Record(first,host);Record(second,host);
        status.Text=Servers[host]+"\n"+Compare(first,second);
    }
    async void Run(string mode){
        if(active!=null){userCancelled=true;active.Cancel();return;}
        var current=Current(source());
        if(mode=="restore"&&backup is {} saved)current=saved.old;
        else if(current==null||link==null||!LinuxTools.Same(current,link)||current.Mtu!=link.Mtu){
            Refresh();status.Text=T("missing");return;
        }
        if(current==null)return;
        using var cts=new CancellationTokenSource(TimeSpan.FromSeconds(page==4?150:60));
        var ct=cts.Token;
        active=cts;userCancelled=false;
        foreach(var c in lockedDuringTest)c.IsEnabled=false;
        if(page==3&&mode=="main")quality="—";
        status.Text=T("wait");run.Content=T("stop");run.IsEnabled=true;
        graph.Reset();if(page==4)pair=null;
        try{
            if(page==1){
                Fill(null);hero.Reading=0;
                int host=server==0?await Probe.Fastest(current,ct):server-1;
                status.Text=Servers[host]+"   ·   "+T("wait");
                var r=await Probe.Test(current,host,ct,(upload,value)=>Dispatcher.UIThread.Post(()=>{
                    if(active!=cts||closed)return;
                    hero.Reading=value;
                    Plot(upload?0:value,upload?value:0);
                    figures[upload?1:0].Text=$"{value:N2} Mbps";
                }));
                if(!source().Any(x=>LinuxTools.Same(x,current)&&x.Mtu==current.Mtu))throw new IOException();
                Record(r,host);Fill(r);hero.Reading=r.Down;
                status.Text=Servers[host]+"   ·   "+T("last");
            }else if(mode=="queue"){
                int host=await Probe.Fastest(current,ct);
                var delta=await Probe.Queue(current,host,ct,v=>Plot(v,0));
                status.Text=Servers[host]+"   ·   Δ TCP   "+(delta==null?T("unsupported"):$"{delta:+0.0;-0.0;0.0} ms");
            }else if(page==3)await Lab(current,ct);
            else if(mode=="main"){
                suggestion=null;
                var dns=await DnsTime(ct);
                suggestion=await LinuxTools.Suggest(current,ct);
                status.Text="DNS   "+dns+"     MTU   "+(suggestion==null?T("unsupported"):suggestion==current.Mtu?T("same"):current.Mtu+" → "+suggestion);
            }else await Tune(current,mode=="restore",ct);
        }catch(Exception error){
            if(!closed){
                status.Text=T(Failure.Key(error,userCancelled));
                if(page==1){Fill(null);hero.Reading=null;graph.Reset();}
            }
        }finally{
            foreach(var c in lockedDuringTest)c.IsEnabled=true;
            active=null;
            run.Content=T(page==1?"go":page==3?"stability":"scan");
            if(page==4&&!closed){
                var message=status.Text;
                Refresh();comparison=message;status.Text=message;
            }
        }
    }
}
