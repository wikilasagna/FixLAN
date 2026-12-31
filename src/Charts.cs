using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
partial class MainWindow{
 DispatcherTimer? meter;
 List<(double down,double up)> samples=new();
 string meterId="";
 (double down,double up)? recent,prior;
 sealed class Bars:FrameworkElement{
   public (double down,double up)[] Data=[];
   public bool Light;
   public bool Paired;
   public static readonly DependencyProperty PhaseProperty=DependencyProperty.Register("Phase",typeof(double),typeof(Bars),new FrameworkPropertyMetadata(1d,FrameworkPropertyMetadataOptions.AffectsRender));
   double[] old=[],goal=[];
   static readonly Brush[] paints=[Fade("9F89FF","5140E5",85),Fade("FFB579","EF528A",85),Fade("CCC3FF","7962EA",90),Fade("FFDBB0","FA806A",90)];
   public void Draw((double down,double up)[] data,bool animate){
    Data=data;
    double peak=Math.Max(.001,data.Select(x=>Math.Max(x.down,x.up)).DefaultIfEmpty().Max());
    var next=new double[Paired?data.Length*2:40];
    int k=next.Length-data.Length*2;
    foreach(var v in data){next[k++]=v.down/peak;next[k++]=v.up/peak;}
    double phase=(double)GetValue(PhaseProperty);
    old=goal.Length==next.Length?goal.Select((v,i)=>old[i]+(v-old[i])*phase).ToArray():new double[next.Length];
    goal=next;InvalidateVisual();
    if(animate)BeginAnimation(PhaseProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(Paired?720:780)){EasingFunction=new SineEase{EasingMode=EasingMode.EaseInOut}});
   }
   readonly Pen day=new Pen(B("E8E7F5"),1),night=new Pen(B("42416B"),1);
   readonly Brush glint=B("40FFFFFF");
   protected override void OnRender(DrawingContext dc){
    double h=ActualHeight-12,w=ActualWidth-6;
    if(w<10||h<5||goal.Length==0)return;
    double phase=(double)GetValue(PhaseProperty);
    var pen=Light?day:night;
    for(int i=0;i<4;i++)dc.DrawLine(pen,new Point(0,7+h*i/3),new Point(w,7+h*i/3));
    double cell=w*2/goal.Length,width=Math.Min(Paired?68:20,cell*.35),depth=Math.Min(width*.23,5);
    for(int j=0;j<goal.Length;j++){
     int side=j%2;
     double hh=h*Math.Max(0,old[j]+(goal[j]-old[j])*phase);
     if(hh<.1)continue;
     double x=(j/2+.5)*cell+(side==0?-width-depth:depth*.55),y=h+7-hh;
     double r=Math.Min(Math.Min(width*.12,hh*.2),4),z=Math.Min(hh*.4,depth);
     dc.DrawRoundedRectangle(paints[side+2],null,new Rect(x+z*.65,y-z,width,hh+z*.65),r,r);
     dc.DrawRoundedRectangle(paints[side],null,new Rect(x,y,width,hh),r,r);
     if(z>1){
      var cap=new StreamGeometry();
      using(var t=cap.Open()){
       t.BeginFigure(new Point(x+r,y+.5),true,true);
       t.LineTo(new Point(x+z*.65+r,y-z),true,false);
       t.LineTo(new Point(x+width+z*.65-r,y-z),true,false);
       t.LineTo(new Point(x+width-r,y+.5),true,false);
      }
      dc.DrawGeometry(paints[side+2],null,cap);
     }
     if(hh>12)dc.DrawRoundedRectangle(glint,null,new Rect(x+width*.2,y+2,width*.6,Math.Min(1.6,hh*.035)),.7,.7);
    }
   }
 }
 void Live(Link n){
  var s=Card(body);var header=new DockPanel();s.Children.Add(header);
  var legend=new StackPanel{Orientation=Orientation.Horizontal};DockPanel.SetDock(legend,Dock.Right);header.Children.Add(legend);
  var rates=Txt(legend,"",15,accent,true);
  var outbound=Txt(legend,"",15,B(p.Light?"C03F59":"FFAE87"),true);
  Txt(header,T("traffic")+"    ·    "+T("seconds"),15,ink,true);
  var chart=new Bars{Height=80,Light=p.Light};s.Children.Add(chart);
  if(meterId!=n.Id){meterId=n.Id;samples.Clear();}
  void Show(){
   var v=samples.LastOrDefault();
   rates.Text=$"↓ {v.down:N2} Mbps    ";outbound.Text=$"↑ {v.up:N2} Mbps";
   chart.Draw(samples.ToArray(),motion);
  }
  if(demo){
   samples=Enumerable.Range(0,20).Select(i=>(20+35*Math.Pow(Math.Sin(i*.73),2)+i*1.6,6+10*Math.Pow(Math.Cos(i*.48),2))).ToList();Show();return;
  }
  if(Environment.GetCommandLineArgs().Contains("--check"))return;
  try{
   var adapter=NetworkInterface.GetAllNetworkInterfaces().First(x=>x.Id==n.Id);
   var prev=adapter.GetIPStatistics();long rx=prev.BytesReceived,tx=prev.BytesSent;
   var clock=Stopwatch.StartNew();Show();
   meter=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
   meter.Tick+=(_,_)=>{
    try{
     var stat=adapter.GetIPStatistics();double mult=8e-6/Math.Max(.01,clock.Elapsed.TotalSeconds);clock.Restart();
     samples.Add((Math.Max(0,stat.BytesReceived-rx)*mult,Math.Max(0,stat.BytesSent-tx)*mult));
     rx=stat.BytesReceived;tx=stat.BytesSent;
     if(samples.Count>20)samples.RemoveAt(0);Show();
    }catch{meter?.Stop();rates.Text="—";}
   };meter.Start();
  }catch{rates.Text="—";}
 }
 void Comparison(StackPanel s,Link n){
  if(recent==null||!testId.StartsWith(n.Id+"|"))return;
  DisplayPair(s,prior,recent.Value);
 }
 void DisplayPair(StackPanel s,(double down,double up)? a,(double down,double up) b){
  if(a.HasValue){
   var metrics=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};s.Children.Add(metrics);
   void Gain(string name,double start,double end,Brush hue){
    var tile=new Border{Margin=new Thickness(4,8,4,8),CornerRadius=new CornerRadius(14),Background=B(p.Light?"F5F4FF":"303450"),Padding=new Thickness(14,9,14,9)};
    metrics.Children.Add(tile);var col=new StackPanel();tile.Child=col;
    var row=new DockPanel();col.Children.Add(row);
    double? diff=Delta(start,end);
    string label=diff.HasValue?diff.Value.ToString("+0.0;-0.0;0.0")+"%":"—";
    var amount=Txt(row,label,23,diff>0?B(p.Light?"087956":"75EACE"):diff<0?B(p.Light?"BC304F":"FF96AC"):muted,true);
    DockPanel.SetDock(amount,Dock.Right);
    Txt(row,name,16,hue,true).VerticalAlignment=VerticalAlignment.Center;
    Txt(col,$"{start:N1}   →   {end:N1} Mbps",14,ink,true);
    Rise(tile);
   }
   Gain("↓  "+T("downLabel"),a.Value.down,b.down,accent);
   Gain("↑  "+T("upLabel"),a.Value.up,b.up,B(p.Light?"C03F59":"FFAE87"));
  }
  var chart=new Bars{Height=128,Light=p.Light,Paired=true};s.Children.Add(chart);
  chart.Draw(a.HasValue?[a.Value,b]:[b],motion);
  var labels=new System.Windows.Controls.Primitives.UniformGrid{Columns=a.HasValue?2:1};s.Children.Add(labels);
  if(a.HasValue)Txt(labels,T("before"),14,muted,true).TextAlignment=TextAlignment.Center;
  Txt(labels,a.HasValue?T("after"):$"↓ {b.down:F1}   ↑ {b.up:F1} Mbps",14,muted,true).TextAlignment=TextAlignment.Center;
 }
}

