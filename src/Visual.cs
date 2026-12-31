using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PathShape=System.Windows.Shapes.Path;
partial class MainWindow{
 bool motion=>(p.MotionMode==0||(p.MotionMode==1&&SystemParameters.ClientAreaAnimation))&&!Environment.GetCommandLineArgs().Contains("--check");
 static LinearGradientBrush Fade(string a,string b,double angle=30)=>new((Color)ColorConverter.ConvertFromString("#"+a),(Color)ColorConverter.ConvertFromString("#"+b),angle);
 Brush wash=>p.Light?new LinearGradientBrush(new GradientStopCollection{
 new GradientStop(Color.FromRgb(255,230,197),0),new GradientStop(Color.FromRgb(255,220,232),.36),
 new GradientStop(Color.FromRgb(224,210,255),.68),new GradientStop(Color.FromRgb(159,178,255),1)},18):Fade("3E294A","24357A");
 DropShadowEffect Shadow(double depth=6)=>new(){BlurRadius=24,ShadowDepth=depth,Direction=270,Opacity=p.Light?.10:.23,Color=Color.FromRgb(27,25,82)};
 static PathShape Shape(Panel c,string path,Brush? fill,Brush? pen=null,double width=1){
  var e=new PathShape{Data=Geometry.Parse(path),Fill=fill,Stroke=pen,StrokeThickness=width,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
  c.Children.Add(e);return e;
 }
 Canvas Logo(){
  var slot=new Canvas{Width=46,Height=40,VerticalAlignment=VerticalAlignment.Center};
  var c=new Canvas{Width=100,Height=100,RenderTransform=new ScaleTransform(.40,.40)};
  slot.Children.Add(c);
  using var src=typeof(MainWindow).Assembly.GetManifestResourceStream("FixLAN.svg")!;
  var svg=System.Xml.Linq.XDocument.Load(src);
  var ns=svg.Root!.Name.Namespace;
  var gradients=svg.Descendants(ns+"linearGradient").ToArray();
  foreach(var path in svg.Descendants(ns+"path")){
   var id=path.Attribute("fill")!.Value[5..^1];
   var colors=gradients.Single(g=>g.Attribute("id")!.Value==id).Elements(ns+"stop")
    .Select(x=>(Color)ColorConverter.ConvertFromString(x.Attribute("stop-color")!.Value)).ToArray();
   Shape(c,path.Attribute("d")!.Value,new LinearGradientBrush(colors[0],colors[1],new Point(.30,0),new Point(.65,1)));
  }
  return slot;
 }
 sealed class SignalRamp(int level):IEasingFunction{
  public double Ease(double t){
   double x=Math.Clamp((t-.245*level)/.51,0,1);
   return .14+.86*(.5-.5*Math.Cos(Math.PI*x));
  }
 }
 Canvas Router(double? preview=null){
  var c=new Canvas{Width=310,Height=210,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false};
  var thin=B("88FFFFFF");
  Shape(c,"M-36 174 C51 167 88 -12 343 37 M-12 214 C96 191 152 -7 355 65",null,thin);
  var obj=new Canvas{Width=310,Height=210};c.Children.Add(obj);
  Shape(obj,"M61 151 L153 110 L250 150 Q268 159 250 167 L164 204 Q153 209 142 204 L61 167 Q43 159 61 151",B("363B24BD")).Effect=new BlurEffect{Radius=14};
  for(int i=0;i<2;i++){
   var layer=new Canvas{Width=310,Height=210};obj.Children.Add(layer);Canvas.SetTop(layer,-i*23);
   Shape(layer,"M53 138 L53 151 Q53 158 62 162 L141 197 Q154 203 167 197 L247 162 Q256 158 256 151 L256 138 Z",i==0?Fade("9F84FC","392ED7",0):Fade("F6F4FF","8272F9",0));
   Shape(layer,"M61 131 L143 96 Q154 91 166 96 L248 131 Q264 138 248 145 L166 182 Q154 187 142 182 L61 145 Q45 138 61 131 Z",i==0?Fade("DC90FF","655BFA"):Fade("FFFFFF","C3CDFF",65),B("EAFFFFFF"),1.4);
  }
  for(int i=0;i<3;i++){var led=new System.Windows.Shapes.Ellipse{Width=5,Height=5,Fill=i==0?B("39FADC"):Brushes.White};obj.Children.Add(led);Canvas.SetLeft(led,174+10*i);Canvas.SetTop(led,160-i*4.5);}
  var signal=new Canvas{Width=310,Height=210};obj.Children.Add(signal);
  string[] arcs=["M131 112 Q154 90 177 112","M109 90 Q154 48 199 90","M87 67 Q154 4 221 67"];
  for(int j=0;j<arcs.Length;j++){
   var layer=new Canvas{Width=310,Height=210};signal.Children.Add(layer);
   var shade=Shape(layer,arcs[j],null,B("82442BC4"),14);
   shade.RenderTransform=new TranslateTransform(0,4);
   shade.Effect=new DropShadowEffect{BlurRadius=12,Opacity=.28,ShadowDepth=6,Color=Colors.DarkBlue};
   Shape(layer,arcs[j],null,Fade("786FFF","5124EC",80),14);
   var ramp=new SignalRamp(j);
   if(preview.HasValue)layer.Opacity=ramp.Ease(preview.Value);
   else if(motion)layer.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromSeconds(1.8)){
    EasingFunction=ramp,AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever});
  }
  Shape(signal,"M154 134 L154 134.2",null,Fade("FF9A5E","FF458B"),17);
  Shape(obj,"M54 46 L66 66 L43 67 Z",Fade("FFB954","F74989"));
  Shape(obj,"M260 79 L274 86 L274 102 L260 110 L246 102 L246 86 Z",Fade("FFFFFF","7552FA",75));
  Shape(obj,"M246 86 L260 94 L274 86 L260 79 Z",Brushes.White);
  return c;
 }
 void Rise(FrameworkElement el){
  if(!motion)return;
  var tr=new TranslateTransform();el.RenderTransform=tr;
  tr.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(page<priorPage?-14:14,0,TimeSpan.FromMilliseconds(330)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
  priorPage=page;
  tr.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(6,0,TimeSpan.FromMilliseconds(410)){EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}});
  el.BeginAnimation(OpacityProperty,new DoubleAnimation(.70,1,TimeSpan.FromMilliseconds(370)));
 }
 void Hover(Button b){
  if(!motion)return;
  var tr=new TranslateTransform();b.RenderTransform=tr;
  void Move(double y)=>tr.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(y,TimeSpan.FromMilliseconds(135)){EasingFunction=new QuadraticEase()});
  b.MouseEnter+=(_,_)=>Move(-2);b.MouseLeave+=(_,_)=>Move(0);
 }
 void Banner(){
  var grid=new Grid{ClipToBounds=true};
  body.Children.Add(new Border{Background=wash,CornerRadius=new CornerRadius(23),Margin=new Thickness(0,0,0,17),Child=grid});
  var text=new StackPanel{Margin=new Thickness(30,18,300,18),VerticalAlignment=VerticalAlignment.Center};grid.Children.Add(text);
  if(page==0 && link!=null){
    grid.Children.Add(Router());
    Txt(text,T("local"),16,ink,true);
    var row=Row(text);Txt(row,link.Speed>0?$"{link.Speed/1e6:N0}":"—",45,ink,true);
    Txt(row,"  Mbps",20,ink,true).VerticalAlignment=VerticalAlignment.Bottom;
    Txt(text,link.Type+"   /   "+link.IP+(p.Provider==""?"":"   /   "+p.Provider),14,ink);
    Btn(text,T("test")+"   →",()=>{page=1;note="";Render();},true);
  }else{
    Txt(text,T(pages[page]),28,ink,true);
    if(link!=null)Txt(text,link.Name+"    ·    "+link.IP,14,ink);
    var art=Art(page);art.LayoutTransform=new ScaleTransform(.54,.54);art.Margin=new Thickness(0,0,32,0);grid.Children.Add(art);
  }
 }
 void Overview(Link n){
   var metrics=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,Margin=new Thickness(-6,0,-6,0)};body.Children.Add(metrics);
   void Field(string title,string v,string glyph,string light,string dark){
    var slot=new StackPanel{Margin=new Thickness(6,0,6,0)};if(motion){var t=new TranslateTransform();slot.RenderTransform=t;slot.MouseEnter+=(_,_)=>t.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(-4,TimeSpan.FromMilliseconds(155)));slot.MouseLeave+=(_,_)=>t.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(0,TimeSpan.FromMilliseconds(180)));}metrics.Children.Add(slot);var s=Card(slot);
    var h=Row(s);
    var icon=new Border{Background=Fade(light,dark),CornerRadius=new CornerRadius(10),Width=32,Height=32,Child=new TextBlock{Text=glyph,FontFamily=new FontFamily("Segoe MDL2 Assets"),Foreground=Brushes.White,FontSize=17,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};h.Children.Add(icon);
    Txt(h,title,14,muted,true).Margin=new Thickness(10,6,0,4);
    Txt(s,v,v.Length>20?15:19,ink,true).Margin=new Thickness(0,10,0,0);
   }
   Field(T("gateway"),n.Gateway,"\uE968","FFA956","FF6183");Field("DNS IPv4",n.Dns==""?"—":n.Dns,"\uE774","5ADEBB","159CA6");Field("MTU",n.Mtu+" B","\uE9D9","9B8CFF","5954F7");
   Live(n);Quality(body,n);
  var s=Card(body);var line=new DockPanel();s.Children.Add(line);
   var btn=Btn(line,T("check")+"   →",()=>{Need(Service.Tcp);Run(n.Probe);},true);DockPanel.SetDock(btn,Dock.Right);
   var stack=new StackPanel{Margin=new Thickness(0,0,15,0)};line.Children.Add(stack);
   Txt(stack,"TCP   /   1.1.1.1",16,ink,true);Txt(stack,T("probe"),13,muted);
   if(p.Down>0||p.Up>0)Txt(body,$"{p.Tech}    ↓ {p.Down}   ↑ {p.Up} Mbps",14,muted,true);
 }
}










