using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Text.RegularExpressions;
partial class MainWindow{
 DispatcherTimer watch=new(){Interval=TimeSpan.FromSeconds(2)};
 Link? watched;
 List<double> samplesMs=[];
 TextBlock? liveText,widgetLabel;
 Canvas? pulse;
 Window? widget;
 bool checking;
 int missed,lag,total;
 CancellationTokenSource? monitoring;
 void Halt(){monitoring?.Cancel();monitoring?.Dispose();monitoring=null;watch.Stop();watched=null;widget?.Close();}
 void Track(){
  if(watched==null||checking||p.LocalOnly)return;
  Observe(watched);
 }
 async void Observe(Link n){
  checking=true;
  try{
   double value;
   try{value=await Tick(n,(monitoring??=new()).Token);}catch{value=-1;}
   if(watched!=n)return;
   total++;if(value<0)missed++;else if(value>Math.Max(100,Median(samplesMs.Where(x=>x>=0))*3))lag++;
   samplesMs.Add(value);if(samplesMs.Count>90)samplesMs.RemoveAt(0);PaintPulse();
  }finally{checking=false;}
 }
 void PaintPulse(){
  var last=samplesMs.LastOrDefault();
  string text=$"{watched?.Name}    TCP    "+(last>0?$"{last:F1} ms":"—")+$"     ·     × {missed}/{total}     ·     Lag {lag}";
  if(widgetLabel!=null)widgetLabel.Text=text;
  if(liveText==null||pulse==null)return;
  liveText.Text=text;pulse.Children.Clear();
  double x=0,peak=Math.Max(30,samplesMs.DefaultIfEmpty().Max());
  var path=new System.Windows.Shapes.Polyline{Stroke=accent,StrokeThickness=2.8,StrokeLineJoin=PenLineJoin.Round};
  foreach(double v in samplesMs){
   path.Points.Add(new Point(x,v<0?4:111-100*v/peak));
   if(v<0){var dot=new System.Windows.Shapes.Ellipse{Width=10,Height=10,Fill=Brushes.OrangeRed};Canvas.SetLeft(dot,x-5);pulse.Children.Add(dot);}
   x+=8;
  }
  pulse.Children.Insert(0,path);
 }
 void MonitorPanel(Link n){
  var s=Card(body);Txt(s,"1.1.1.1:443   /   TCP   ·   2 s",16,ink,true);Txt(s,T("watch"),14,muted);
  liveText=Txt(s,"",16,accent,true);
  pulse=new Canvas{Width=720,Height=120,Background=B(p.Light?"F4F4FF":"141931")};s.Children.Add(new Viewbox{Height=132,Child=pulse});
  var r=Row(s);
  Btn(r,watched==null?T("start"):T("stop"),()=>{
   if(watched==null){Need(Service.Tcp);watched=n;samplesMs.Clear();missed=lag=total=0;watch.Start();Track();}else Halt();
   Render();
  },true);
  Btn(r,T("widget"),()=>{
   widget?.Close();var panel=new StackPanel{Margin=new Thickness(10)};
   widgetLabel=Txt(panel,"",13,ink,true);
   widget=new Window{Title="FixLAN · TCP",Owner=this,Width=420,Height=98,Topmost=true,Content=panel,Background=card};
   widget.Closed+=(_,_)=>{widget=null;widgetLabel=null;};widget.Show();PaintPulse();
  }).IsEnabled=watched!=null;
  PaintPulse();
 }
 async Task<double> DnsTime(Link n,string ip,CancellationToken ct){
  using var local=CancellationTokenSource.CreateLinkedTokenSource(ct);local.CancelAfter(1700);
  Online.Require(Online.Dns(ip));using var udp=new UdpClient(new IPEndPoint(n.IP,0));
  udp.Client.SetSocketOption(SocketOptionLevel.IP,(SocketOptionName)31,IPAddress.HostToNetworkOrder(n.Index));
  udp.Connect(IPAddress.Parse(ip),53);
  var query=Convert.FromHexString("000001000001000000000000076578616D706C6503636F6D0000010001");
  System.Security.Cryptography.RandomNumberGenerator.Fill(query.AsSpan(0,2));
  var sw=Stopwatch.StartNew();
  try{
   await udp.SendAsync(query,query.Length);var res=(await udp.ReceiveAsync(local.Token)).Buffer;
   if(res.Length>12&&res[0]==query[0]&&res[1]==query[1]&&(res[2]&128)!=0&&(res[3]&15)==0&&(res[6]+res[7])>0)return sw.Elapsed.TotalMilliseconds;
  }catch(OperationCanceledException)when(!ct.IsCancellationRequested){}catch(SocketException){}
  return -1;
 }
 void DnsRace(Link n){
  var s=Card(body);Txt(s,T("dnsRace")+"    ·    example.com    /    UDP 53",18,ink,true);
  Txt(s,T("dnsnote"),14,muted);
  var output=Txt(s,"");
  Btn(s,T("start"),()=>Run(async ct=>{
   EnsureOnline();
   var allowed=new[]{"1.1.1.1","8.8.8.8","9.9.9.9"}.Where(ip=>Online.Has(Online.Dns(ip))).ToArray();
   if(allowed.Length==0)return T("services")+" · "+T("dnsRace");
   var data=await Task.WhenAll(allowed.Select(async ip=>{
    var times=new List<double>();for(int i=0;i<3;i++){var ms=await DnsTime(n,ip,ct);if(ms>0)times.Add(ms);}
    return(ip,median:times.Count==0?double.PositiveInfinity:Median(times),count:times.Count);
   }));
   output.Text=string.Join("\n\n",data.OrderByDescending(x=>x.count).ThenBy(x=>x.median).Select(x=>x.ip+"    ·    "+(x.count==0?"—":x.median.ToString("F1")+" ms")+"    ·    "+x.count+"/3"));
   return T("dnsRace");
  }),true);
 }
 void CompareLinks(Link n){
  var s=Card(body);Txt(s,T("compare"),18,ink,true);Txt(s,T("probe"),14,muted);
  var output=Txt(s,"");Btn(s,T("start"),()=>Run(async ct=>{
   Need(Service.Tcp);output.Text="";
   foreach(var x in links){try{output.Text+=x.Name+"    "+await x.Probe(ct)+"\n\n";}catch(SocketException){output.Text+=x.Name+" —\n";}}
   return T("compare");
  }),true);
 }
 Dictionary<string,int> rooms=new();
 void Wifi(Link n){
  var s=Card(body);Txt(s,"Wi-Fi    ·    2.4 / 5 / 6 GHz",18,ink,true);
  if(n.Type!="Wi-Fi"){Txt(s,T("wifi"));return;}
  Txt(s,T("wireless"),14,muted);var room=Box(s,"");var result=Txt(s,"");var table=new StackPanel();s.Children.Add(table);
  void Show(){table.Children.Clear();foreach(var pair in rooms){Txt(table,pair.Key+"    "+pair.Value+"%");table.Children.Add(new ProgressBar{Minimum=0,Maximum=100,Value=pair.Value,Height=8,Foreground=accent});}}
  Show();
  Btn(s,T("scan"),()=>Run(async ct=>{
    async Task<string> Read(string args){
     using var net=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"netsh.exe"),"wlan show "+args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true})!;
     var raw=await net.StandardOutput.ReadToEndAsync(ct);await net.WaitForExitAsync(ct);return raw;
    }
    var lines=await Read("interfaces");
    var sections=Regex.Split(lines,@"\r?\n\s*\r?\n");
    var chunk=sections.FirstOrDefault(x=>x.Contains(n.Id.Trim('{','}'),StringComparison.OrdinalIgnoreCase));
    var sig=Regex.Match(chunk??"",@"(\d{1,3})\s*%");
    if(!sig.Success)return T("wireless");
    int signal=int.Parse(sig.Groups[1].Value);
    if(room.Text.Trim().Length>0)rooms[n.Name+" · "+room.Text.Trim()]=signal;
    Show();
    var nearby=await Read("networks mode=bssid");
    var counts=Regex.Matches(nearby,@"(?im)^\s*(?:Channel|Canale|Canal|Kanal)\s*:\s*(\d+)\s*$").Select(m=>int.Parse(m.Groups[1].Value)).GroupBy(k=>k).ToDictionary(g=>g.Key,g=>g.Count());
    string insight=counts.Count==0?"":string.Join("    ",counts.OrderBy(g=>g.Key).Select(g=>$"CH {g.Key} × {g.Value}"));
    result.Text=signal+"%   ·   "+n.Speed/1e6+" Mbps\n"+insight;
    return "Wi-Fi";
  }),true);
 }
 void Archives(Link n){
  var s=Card(body);Txt(s,T("restore"),18,ink,true);
  Txt(s,T("safety"),14,muted);
  if(demo||!Directory.Exists(Folder))return;
  var files=Directory.GetFiles(Folder,Path.GetFileName(Backup(Guid.Parse(n.Id)))+"*").Where(x=>!x.EndsWith(".tmp")).OrderByDescending(File.GetLastWriteTimeUtc).Take(20);
  foreach(var file in files){
   Plan? saved;try{saved=JsonSerializer.Deserialize<Plan>(Vault.Read(file));}catch(Exception e)when(e is JsonException or IOException or UnauthorizedAccessException){continue;}
   if(saved==null||!Guard.Valid(saved)||saved.Adapter!=Guid.Parse(n.Id))continue;
   Txt(s,File.GetLastWriteTime(file).ToString("g")+"     "+string.Join("  ·  ",saved.Apply.Select(x=>x.Key+" "+x.Was+" → "+x.Value)));
   Btn(s,T("undo"),()=>Run(async ct=>{
    var now=await Tuner.Inspect(new(saved.Adapter,[]),ct);var back=Tuner.Reverse(now,saved.Apply);
    if(back.Length==0)return T("restorefail");
    if(MessageBox.Show(string.Join("\n",back.Select(x=>x.Key+" "+x.Was+" → "+x.Value))+"\n"+T("warn"),"FixLAN",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return "—";
    bool ok=await WithBackup(Backup(saved.Adapter),new Plan(saved.Adapter,back),Tuner.Send);
    var result=await Tuner.Inspect(new(saved.Adapter,[]),ct);settings=null;
    if(!ok||!back.All(x=>result.Any(z=>z.Key==x.Key&&z.Current==x.Value)))return T("pending");
    Retire(n);Render();return T("restart");
   },false));
  }
 }
}

