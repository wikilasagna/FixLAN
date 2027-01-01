using Avalonia;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using FixLinux;
using Avalonia.VisualTree;
using System.Net;

Checks.Run().GetAwaiter().GetResult();
AppBuilder.Configure<App>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions{UseHeadlessDrawing=false}).WithInterFont().SetupWithoutStarting();
if(Link.Route(["eth0 00000000 0 0003 0 0 80 00000000","wlan0 00000000 0 0003 0 0 10 00000000"])!="wlan0"
   || Link.Rate(5,10,1)!=0 || Link.Rate(125000,0,1)!=1) throw new Exception("Network math");

Directory.CreateDirectory("artifacts");
var win=new Dashboard(()=>[new Link("enp3s0",IPAddress.Loopback,1000000000,1500,"Ethernet",0,0)]);
win.Show();
win.last=new Sample(410,90,17);
for(int theme=0;theme<2;theme++)
for(int l=0;l<9;l++)
for(int page=0;page<5;page++)
{
    win.dark=theme==1;
    win.Width=l==3?780:1060;
    win.ShowPage(page,l);
    ((Avalonia.Controls.Control)win.Content!).Opacity=1;
    win.UpdateLayout();
    if(page==0){
        var chart=win.GetVisualDescendants().OfType<Bars>().Single();
        for(int i=0;i<20;i++)chart.Add(25+17*Math.Sin(i*2.7),7+4*Math.Cos(i));
        chart.Step(1);
    }
    foreach(var art in win.GetVisualDescendants().OfType<Art>()){art.Time=1.65;art.InvalidateVisual();}
    using var image=win.CaptureRenderedFrame()??throw new Exception("No render");
    if(l==0||l==3) image.Save($"artifacts/alpha-{theme}-{l}-{page}.png");
}
win.Close();
var list=new List<Link>{new("mock0",IPAddress.Loopback,0,1500,"Ethernet",0,0),new("mock1",IPAddress.Loopback,0,1500,"Ethernet",0,0)};
var changes=new Dashboard(()=>list.ToList());
changes.Show();
changes.ShowPage(1,1);
changes.UpdateLayout();
var pick=changes.GetVisualDescendants().OfType<Avalonia.Controls.ComboBox>().First();
pick.SelectedIndex=1;
list.RemoveAt(0);
changes.Poll();
changes.UpdateLayout();
if (!changes.GetVisualDescendants().OfType<Avalonia.Controls.TextBlock>().Any(x=>x.Text?.StartsWith("Adapter disconnected")==true))
    throw new Exception("Silent adapter change");
list.Clear();
for(int i=0;i<60;i++){
    changes.ShowPage(i%5,i%9);
    changes.Poll();
    changes.UpdateLayout();
}
changes.Close();
Console.WriteLine("PASS adapter loss and 60 page switches");
Console.WriteLine("PASS 90 screens, route, rates");

var nic=new Link("eth0",IPAddress.Loopback,1000000000,1500,"Ethernet",0,0);
var current=nic;
var tune=new Dashboard(()=>[current]);
tune.Show();
tune.manual=true;tune.server=1;
tune.ShowPage(4,0);
int writes=0,probes=0;
tune.measure=(adapter,host,token)=>{
    if(host!=0||adapter!=current)throw new Exception("Test changed endpoint");
    probes++;
    return Task.FromResult(new Sample(100,50,12));
};
tune.setMtu=(adapter,size)=>{
    if(adapter!=current)throw new Exception("Stale adapter");
    writes++;current=current with{Mtu=size};
    return Task.CompletedTask;
};
void Pump(Task task){
    var sw=System.Diagnostics.Stopwatch.StartNew();
    while(!task.IsCompleted && sw.ElapsedMilliseconds<4000){
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();Thread.Sleep(10);
    }
    if(!task.IsCompleted)throw new Exception("Timeout");
    task.GetAwaiter().GetResult();
}
Pump(tune.Tune(nic,false,default));
if(!tune.CanRestore||current.Mtu!=1492||probes!=2||writes!=1)throw new Exception("Apply");
current=current with{Mtu=1400};
try{Pump(tune.Tune(current,true,default));throw new Exception("Overwrote external MTU");}catch(IOException){}
current=current with{Mtu=1492};
Pump(tune.Tune(current,true,default));
if(tune.CanRestore||current!=nic||writes!=2)throw new Exception("Restore");
tune.measure=(_,_,_)=>throw new IOException();
try{Pump(tune.Tune(nic,false,default));throw new Exception("Missing baseline");}catch(IOException){}
if(writes!=2||tune.CanRestore)throw new Exception("Unsafe baseline");
tune.measure=(adapter,_,_)=>adapter.Mtu==1500?Task.FromResult(new Sample(5,2,20)):throw new IOException();
try{Pump(tune.Tune(nic,false,default));throw new Exception("Expected interrupted transfer");}catch(IOException){}
if(!tune.CanRestore||writes!=3)throw new Exception("Lost backup");
Pump(tune.Tune(current,true,default));
tune.Close();
Console.WriteLine("PASS simulated MTU apply, comparison, conflict, failed baseline, interrupted retest and restore");
