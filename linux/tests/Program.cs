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
