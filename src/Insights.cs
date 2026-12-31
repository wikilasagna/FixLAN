using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Text.RegularExpressions;

// Reports bytes written to the HTTP stream, not remote acknowledgements.
sealed class UploadBody(byte[] data,Action<int> onBytes):HttpContent {
 protected override bool TryComputeLength(out long length){length=data.Length;return true;}
 protected override Task SerializeToStreamAsync(Stream stream,TransportContext? context)=>SerializeToStreamAsync(stream,context,CancellationToken.None);
 protected override async Task SerializeToStreamAsync(Stream stream,TransportContext? context,CancellationToken ct){
  for(int i=0;i<data.Length;i+=65536){
   int n=Math.Min(65536,data.Length-i);
   await stream.WriteAsync(data.AsMemory(i,n),ct);onBytes(i+n);
  }
 }
}

partial class MainWindow{
 static readonly Regex Address=new(@"(?<![\d.])(?:\d{1,3}\.){3}\d{1,3}(?![\d.])",RegexOptions.CultureInvariant);
 string VisibleText(string s)=>p.Mask?Address.Replace(s,"•••.•••.•••.•••"):s;
 Dictionary<string,Sample> currentSamples=new();
 Sample? Latest(Link n)=>currentSamples.GetValueOrDefault(n.Id)??(p.NoHistory?null:log.LastOrDefault(x=>x.Link==n.Id));
 static string Constraint(Sample? s,long linkSpeed,int plan,double[] values){
  if(linkSpeed>0&&plan>linkSpeed/1e6)return "bottle";
  if(values.Length>=3&&values[2]<100)return "lost";
  if(s?.Load>=50)return "queue";
  if(values.Length>=3&&values[1]<55)return "unstable";
  if(s!=null&&plan>0&&s.Down<plan*.65)return "slow";
  return s==null?"needTest":"stableHint";
 }
 static double? Delay(List<double> idle,List<double> loaded){
  var good=idle.Where(x=>x>0).ToArray();
  return good.Length>=3&&loaded.Count>=3?Median(loaded)-Median(good):null;
 }
 static bool InsightsTests(){
  var s=new Sample(DateTimeOffset.UtcNow,"demo","","",100,40,15,73,100);
  return Delay([10,11,9,10,-1],[78,80,85])==70&&Delay([10,10],[1,1,1])==null
   &&Constraint(s,1_000_000_000,100,[])=="queue"&&Constraint(s,100_000_000,300,[])=="bottle"
   &&Constraint(s,0,0,[100,100,80])=="lost"&&!Address.Replace("192.0.2.1 / 192.0.2.2","x").Contains("192");
 }
 void Quality(Panel parent,Link n){
  var s=Latest(n);
  var v=Metrics(diagnosed==n.Id?timings:[],s);
  var score=Score(v,ActualMode());
  var pane=Card(parent);
  var line=new DockPanel();pane.Children.Add(line);
  var number=Txt(line,score<0?"— / 100":score+" / 100",19,accent,true);
  DockPanel.SetDock(number,Dock.Right);
  Txt(line,T("quality")+"   ·   "+Modes[ActualMode()],17,ink,true);
  var band=new Grid{Height=7,Margin=new Thickness(0,8,0,10)};
  pane.Children.Add(band);
  band.Children.Add(new Border{Background=B(p.Light?"EFEDFF":"303450"),CornerRadius=new CornerRadius(4)});
  var scale=new ScaleTransform(Math.Max(0,score)/100d,1);
  band.Children.Add(new Border{Background=Fade("8062FF","40C9B0"),CornerRadius=new CornerRadius(4),RenderTransform=scale});
  if(motion&&score>0)scale.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(0,scale.ScaleX,TimeSpan.FromMilliseconds(650)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
  Txt(pane,T(diagnosed==n.Id&&timings.Any(x=>x<0)?"lost":Constraint(s,n.Speed,p.Down,v)),14,muted);
  if(s!=null)Txt(pane,T("loadDelta")+"   "+(s.Load is double d?d.ToString("+0.0;-0.0;0.0")+" ms":"—")+"    ·    "+s.Date.LocalDateTime.ToString("g"),14,accent);
  if(v.Length>=3)Txt(pane,$"TCP   {v[2]:F0}% OK    ·    Δ  {Jitter(timings):F1} ms",14,muted);
  Btn(pane,T("stability"),()=>Run(async ct=>{await Stability(n,ct);Render();return T("heuristic");}));
 }
 static double Jitter(List<double> a){
  var ok=a.Where(x=>x>0).ToArray();
  return ok.Zip(ok.Skip(1),(x,y)=>Math.Abs(x-y)).DefaultIfEmpty().Average();
 }
 async Task Stability(Link n,CancellationToken ct){
  Need(Service.Tcp);
  var a=new List<double>();
  for(int i=0;i<10;i++){Info("TCP   "+(i+1)+" / 10");a.Add(await Tick(n,ct));await Task.Delay(140,ct);}
  timings=a;diagnosed=n.Id;
 }

 // Smooth the transition between snapshots without inserting synthetic samples.
 sealed class Trace:FrameworkElement {
  static readonly DependencyProperty ProgressProperty=DependencyProperty.Register("Progress",typeof(double),typeof(Trace),new FrameworkPropertyMetadata(1d,FrameworkPropertyMetadataOptions.AffectsRender));
  double[][] from=[[],[]],to=[[],[]];
  static readonly Pen[] pens=[new Pen(B("856AFF"),2.8),new Pen(B("FF8166"),2.8)];
  double At(int k,int i)=>from[k][i]+(to[k][i]-from[k][i])*(double)GetValue(ProgressProperty);
  public void Set(List<(double down,double up)> points,bool animate){
   int count=Math.Max(2,points.Count);
   double max=Math.Max(1,points.Max(x=>Math.Max(x.down,x.up)));
   for(int k=0;k<2;k++){
    var start=Enumerable.Range(0,count).Select(i=>to[k].Length==0?0:At(k,Math.Min(i,to[k].Length-1))).ToArray();
    from[k]=start;
    to[k]=Enumerable.Range(0,count).Select(i=>i<points.Count?(k==0?points[i].down:points[i].up)/max:0).ToArray();
   }
   BeginAnimation(ProgressProperty,animate?new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(120)){EasingFunction=new SineEase{EasingMode=EasingMode.EaseOut}}:null);
   InvalidateVisual();
  }
  protected override void OnRender(DrawingContext dc){
   var h=ActualHeight-12;var w=ActualWidth;
   if(h<=0||w<=0)return;
   for(int j=0;j<=3;j++)dc.DrawLine(new Pen(B("257F81C4"),1),new Point(0,6+j*h/3),new Point(w,6+j*h/3));
   for(int k=0;k<2;k++){
    if(to[k].Length<2)continue;
    var path=new StreamGeometry();double dx=w/(to[k].Length-1),y=6+h*(1-At(k,0));
    using(var ctx=path.Open()){
     ctx.BeginFigure(new Point(0,y),false,false);
     for(int i=1;i<to[k].Length;i++){
      double next=6+h*(1-At(k,i)),mid=(i-.5)*dx;
      ctx.BezierTo(new Point(mid,y),new Point(mid,next),new Point(dx*i,next),true,true);y=next;
     }
    }
    dc.DrawGeometry(null,pens[k],path);
   }
  }
 }
 Action<double,double>? live;
 void TracePanel(Panel parent){
  var title=Txt(parent,"↓   —      ↑   —     Mbps",15,accent,true);
  var trace=new Trace{Height=95};parent.Children.Add(trace);
  var points=new List<(double down,double up)>();
  live=(d,u)=>{
   if(!double.IsFinite(d+u))return;
   if(d==0&&u==0)points.Clear();
   points.Add((d,u));if(points.Count>64)points.RemoveAt(0);
   title.Text=$"↓  {d:F1}     ↑  {u:F1}    Mbps";
   trace.Set(points,motion);
  };
  if(demo)foreach(var x in log)live(x.Down,x.Up);
 }
}
