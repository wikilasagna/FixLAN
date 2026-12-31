using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Documents;
using System.Windows.Threading;
record Sample(DateTimeOffset Date,string Link,string Provider,string Server,double Down,double Up,double Ms,double? Load,int Contract);
partial class MainWindow{
 List<Sample> log=[];
 int labTab;
 string diagnosed="";
 List<double> timings=[];
 static string HistoryFile=>Path.Combine(Folder,"history.json");
 static double Median(IEnumerable<double> numbers){
  var a=numbers.Order().ToArray();return a.Length==0?0:(a[(a.Length-1)/2]+a[a.Length/2])/2;
 }
 void LoadLog(){
  if(!p.NoHistory&&File.Exists(HistoryFile))try{log=JsonSerializer.Deserialize<List<Sample>>(Vault.Read(HistoryFile))?.Where(s=>s!=null&&s.Down>=0&&s.Up>=0).TakeLast(500).ToList()??[];}catch{}
 }
 async Task<double> Tick(Link n,CancellationToken ct){
  using var ttl=CancellationTokenSource.CreateLinkedTokenSource(ct);ttl.CancelAfter(1700);
  try{using var sock=n.Open();var sw=Stopwatch.StartNew();await sock.ConnectAsync(IPAddress.Parse("1.1.1.1"),443,ttl.Token);return sw.Elapsed.TotalMilliseconds;}
  catch(Exception e)when(!ct.IsCancellationRequested&&e is SocketException or OperationCanceledException){return -1;}
 }
 async Task<Reading> Recorded(Link n,Server host,CancellationToken ct){
  Need(Online.TestHost(host));
  var idle=new List<double>();var loaded=new List<double>();
  var draw=live;draw?.Invoke(0,0);
  if(Online.Has(Service.Tcp))for(int i=0;i<5;i++){idle.Add(await Tick(n,ct));await Task.Delay(100,ct);}
  var progress=new Progress<(double d,double u)>(x=>draw?.Invoke(x.d,x.u));
  var task=Task.Run(()=>n.Measure(host,ct,progress),ct);
  while(Online.Has(Service.Tcp)&&!task.IsCompleted){
    await Task.WhenAny(task,Task.Delay(120));
    if(task.IsCompleted)break;
    var ms=await Tick(n,ct);if(!task.IsCompleted&&ms>0)loaded.Add(ms);
  }
  var a=await task;var extra=Delay(idle,loaded);
  timings=idle;diagnosed=n.Id;
  var sample=new Sample(DateTimeOffset.UtcNow,n.Id,"",host.name,a.down,a.up,a.ms,extra,p.Down);
  currentSamples[n.Id]=sample;
  if(p.NoHistory)return new(a.down,a.up,a.ms);
  log.Add(sample);
  log=log.TakeLast(500).ToList();Directory.CreateDirectory(Folder);Vault.Write(HistoryFile,JsonSerializer.Serialize(log));
  return new(a.down,a.up,a.ms);
 }
 static double[] Metrics(List<double> a,Sample? s){
   var ok=a.Where(x=>x>=0).ToArray();
   if(ok.Length<2)return [];
   var jitter=ok.Zip(ok.Skip(1),(x,y)=>Math.Abs(x-y)).Average();
   double latency=Math.Clamp(100-(Median(ok)-10)*.85,0,100);
   return [latency,Math.Clamp(100-jitter*3,0,100),100d*ok.Length/a.Count,
    s is {Contract:>0}?Math.Min(100,s.Down*100/s.Contract):-1];
 }
 static int Score(double[] values,int use){
   if(values.Length<3)return -1;
   double[] weights=use switch{1=>[4,4,3,1],2=>[1,2,3,5],3=>[2,3,5,2],4=>[1,1,1,8],_=>[2,2,3,3]};
   double sum=0,count=0;
   for(int i=0;i<values.Length;i++)if(values[i]>=0){sum+=weights[i]*values[i];count+=weights[i];}
   return (int)Math.Round(sum/count);
 }
 string[] Modes=>[T("balance"),T("game"),T("stream"),T("work"),T("downLabel"),T("eco"),T("auto")];
 int ActualMode()=>p.Use==6?(timings.Any(x=>x<0)?3:Median(timings)>55?1:0):p.Use;
 void SetDemo(Link n){
   timings=[15,18,16,22,17,14,17,15,16,14];diagnosed=n.Id;
   log=Enumerable.Range(0,8).Select(i=>new Sample(DateTimeOffset.Now.AddHours(-14+i*2),n.Id,"Fibra Demo","Roma, Italy",600+Math.Sin(i*2)*165,173+i*4,32+i,8,1000)).ToList();
   origin=new("IT",45.46,9.19);geoId=routeId=n.Id;
   servers=cities.Keys.Where(x=>x!="Rome"&&x!="Milan"&&x!="Milano").Select(x=>new Server(x+", "+cities[x].Country,"https://example.invalid","a","b","c")).ToList();eligible=[servers[0]];rtts[servers[0]]=14;
 }
 void Radar(StackPanel pane,double[] values){
   var graph=new Canvas{Width=240,Height=205};
   pane.Children.Add(graph);
   Point P(int i,double r)=>new(120+Math.Sin(i*Math.PI/2)*r,101-Math.Cos(i*Math.PI/2)*r);
   void Polygon(double[] vs,Brush stroke,Brush fill){
    var poly=new System.Windows.Shapes.Polygon{Stroke=stroke,StrokeThickness=1.6,Fill=fill,StrokeLineJoin=PenLineJoin.Round};
    for(int i=0;i<vs.Length;i++)poly.Points.Add(P(i,vs[i]*.78));
    graph.Children.Add(poly);
   }
   for(int j=1;j<=4;j++)Polygon([25*j,25*j,25*j,25*j],B(p.Light?"DFDEF9":"535580"),Brushes.Transparent);
   if(values.Length>0)Polygon(values.Select(v=>Math.Max(0,v)).ToArray(),accent,B("447668F6"));
   string[] labels=["TCP","Δ","OK","↓"];
   for(int j=0;j<4;j++){var t=Txt(graph,labels[j],12,muted,true);var pt=P(j,91);Canvas.SetLeft(t,pt.X-12);Canvas.SetTop(t,pt.Y-11);}
   Rise(graph);
 }
 void Lab(Link n){
  var nav=new WrapPanel{Margin=new Thickness(0,0,0,10)};body.Children.Add(nav);
  var titles=new[]{T("scoreLabel"),T("monitor"),T("history"),"Wi-Fi","DNS",T("compare"),T("restore")};
  for(int j=0;j<titles.Length;j++){int k=j;Btn(nav,titles[j],()=>{labTab=k;note="";Render();},labTab==k);}
  if(labTab==1){MonitorPanel(n);return;}
  if(labTab==2){History(n);return;}
  if(labTab==3){Wifi(n);return;}
  if(labTab==4){DnsRace(n);return;}
  if(labTab==5){CompareLinks(n);return;}
  if(labTab==6){Archives(n);return;}
  var s=Card(body);
  var measurements=diagnosed==n.Id?timings:new List<double>();
  var lastSample=Latest(n);
  var values=Metrics(measurements,lastSample);
  int score=Score(values,ActualMode());
  var header=new DockPanel();s.Children.Add(header);
  var radar=new StackPanel();DockPanel.SetDock(radar,Dock.Right);header.Children.Add(radar);Radar(radar,values);
  var left=new StackPanel();header.Children.Add(left);
  Txt(left, "FixLAN "+T("scoreLabel")+"   ·   "+Modes[ActualMode()],18,ink,true);
  Txt(left,score<0?"— / 100":score+" / 100",34,accent,true);
  if(values.Length>0){
   Txt(left,$"TCP   {Median(measurements.Where(v=>v>=0)):N1} ms     ·     OK   {values[2]:F0}%");
   var good=measurements.Where(v=>v>=0).ToArray();var jitter=good.Zip(good.Skip(1),(x,y)=>Math.Abs(x-y)).Average(); Txt(left,$"Δ   {jitter:F1} ms    ·    ↓   "+(values[3]<0?"—":values[3].ToString("F0")+"%"));
  }
  Btn(left,T("check"),()=>Run(async ct=>{
   Need(Service.Tcp);var a=new List<double>();for(int i=0;i<10;i++){Info("TCP   "+(i+1)+" / 10");a.Add(await Tick(n,ct));await Task.Delay(140,ct);}
   timings=a;diagnosed=n.Id;Render();return a.Count(x=>x>=0)+" / 10 · 1.1.1.1:443";
  }),true);
  Txt(s,T("heuristic"),13,muted);
  var d=Card(body);Txt(d,T("doctor"),18,ink,true);
  Txt(d,"Internet    →    "+n.Gateway+"    →    "+n.Type+"    →    PC",17,accent,true);
  if(n.Speed>0&&p.Down>n.Speed/1000000)Txt(d,T("bottle")+$"   {n.Speed/1000000} < {p.Down} Mbps",15,ink,true);
  else if(lastSample is {Contract:>0}&&lastSample.Down<lastSample.Contract*.65)Txt(d,T("slow"));
  else Txt(d,n.Name+"    ·    "+n.Speed/1e6+" Mbps     ·     MTU "+n.Mtu);
  if(measurements.Any(x=>x<0))Txt(d,T("lost"));
  if(lastSample?.Load is double extra)Txt(d,T("loadDelta")+"   "+extra.ToString("+0.0;-0.0;0.0")+" ms",14,accent);
  Txt(d,T(Constraint(lastSample,n.Speed,p.Down,values)),14,accent);
  Txt(d,T("usage"),13,muted);
  var modes=Combo(d,Modes,p.Use);
  modes.SelectionChanged+=(_,_)=>{if(modes.SelectedIndex>=0){p.Use=modes.SelectedIndex;Save();Render();}};
 }
 void History(Link n){
  if(p.NoHistory){Txt(Card(body),T("privateSession"));return;}
  var s=Card(body);var data=log.Where(x=>x.Link==n.Id).ToArray();Txt(s,T("history")+"    ·    "+data.Length+"    ·    ≈ "+data.Length*20+" MiB",19,ink,true);
  if(data.Length==0){Txt(s,T("go"));return;}
  var graph=new Bars{Height=100,Light=p.Light,Paired=true};s.Children.Add(graph);graph.Draw(data.TakeLast(20).Select(x=>(x.Down,x.Up)).ToArray(),motion);
  Txt(s,"↓ Download   /   ↑ Upload    ·    Mbps    ·   "+data[0].Date.ToString("d")+" → "+data[^1].Date.ToString("d"),13,muted);
  var rows=data.GroupBy(x=>x.Date.LocalDateTime.Hour/6).OrderBy(g=>g.Key).Select(g=>$"{g.Key*6:00}–{g.Key*6+5:00} h     ↓ {g.Average(x=>x.Down):F1}     ↑ {g.Average(x=>x.Up):F1}    Mbps     ·    n = {g.Count()}").ToList();
  foreach(var r in rows)Txt(s,r);
  var lines=data.Reverse().Select(x=>$"{x.Date.LocalDateTime:g}    ↓ {x.Down:F1}    ↑ {x.Up:F1}    {x.Ms:F0} ms    ·    {x.Provider}    {x.Server}    ·    "+(x.Contract>0?$"{x.Down*100/x.Contract:F0}%":"—")).ToArray();
  Btn(s,T("print"),()=>{
    var pd=new PrintDialog();if(pd.ShowDialog()!=true)return;
    var doc=new FlowDocument{FontFamily=FontFamily,FontSize=12,PageWidth=pd.PrintableAreaWidth,PageHeight=pd.PrintableAreaHeight,ColumnWidth=pd.PrintableAreaWidth,PagePadding=new Thickness(32)};
    foreach(var l in new[]{"FixLAN 2.0    /    "+n.Name+"    ·    Mbps / HTTPS"}.Concat(rows).Concat(lines))doc.Blocks.Add(new Paragraph(new System.Windows.Documents.Run(VisibleText(l))));
    pd.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator,"FixLAN");
  });
  foreach(var l in lines.Take(30))Txt(s,l,13,muted);
 }
}


