using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
partial class MainWindow{
 Canvas Art(int section){
  var c=new Canvas{Width=310,Height=210,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Right};
  var violet=Fade("A295FF","4720DC",70);var coral=Fade("FFB453","FF376A",70);var milk=Fade("FFFFFF","DAD8FF",70);
  void Loop(Animatable target,DependencyProperty prop,double a,double b,double seconds,bool reverse=true){
   if(motion)target.BeginAnimation(prop,new DoubleAnimation(a,b,TimeSpan.FromSeconds(seconds)){AutoReverse=reverse,RepeatBehavior=RepeatBehavior.Forever,EasingFunction=reverse?new SineEase{EasingMode=EasingMode.EaseInOut}:null});
  }
  void Slide(FrameworkElement obj,double x,double y,double t){
   var tr=new TranslateTransform();obj.RenderTransform=tr;
   Loop(tr,TranslateTransform.XProperty,-x,x,t);Loop(tr,TranslateTransform.YProperty,-y,y,t);
  }
  Shape(c,"M0 172 Q165 4 310 45 M0 194 Q190 20 310 75",null,B("88FFFFFF"),1.4);
  Slide(Shape(c,"M39 60 L50 39 L62 60Z",coral),0,5,2);
  Slide(Shape(c,"M262 134 l15 8 v17 l-15 9 -15 -9 v-17Z",violet),0,6,1.8);
  Shape(c,"M76 177 Q155 151 234 177 Q155 202 76 177",B("665338D6")).Effect=new System.Windows.Media.Effects.BlurEffect{Radius=14};
  if(section==1){
   Shape(c,"M81 153 A85 85 0 1 1 229 153 L81 153",violet).Effect=Shadow();
   Shape(c,"M81 145 A85 85 0 1 1 229 145 Z",milk);
   Shape(c,"M94 118 A64 64 0 1 1 216 118",null,violet,13);
   Shape(c,"M196 49 Q224 72 216 118",null,coral,13);
   var hand=Shape(c,"M146 104 L155 43 L164 104 Z",B("312480"));
   var rot=new RotateTransform(32,155,102);hand.RenderTransform=rot;Loop(rot,RotateTransform.AngleProperty,-52,60,1.7);
   Shape(c,"M155 102 h.1",null,coral,23);
  }else if(section==2){
   for(int i=0;i<3;i++){
    var rail=new Canvas();c.Children.Add(rail);Canvas.SetTop(rail,48+i*54);
    Shape(rail,"M85 5 H225",null,violet,32);Shape(rail,"M85 0 H225",null,milk,31);
    Shape(rail,"M88 0 H222",null,B("BCB7ED"),6);
    var knob=new Canvas();rail.Children.Add(knob);Canvas.SetLeft(knob,i==1?182:132);
    Shape(knob,"M0 2 h.1",null,i==1?coral:violet,43).Effect=Shadow(3);
    Shape(knob,"M0 0 h.1",null,Brushes.White,14);
    Slide(knob,i==1?-32:38,0,1.35+.31*i);
   }
  }else if(section==3){
   Shape(c,"M155 105 h.1",null,violet,166).Effect=Shadow();
   Shape(c,"M155 98 h.1",null,milk,164);
   Shape(c,"M155 74 h.1",null,violet,55);
   Shape(c,"M104 139 C110 95 200 95 206 139 Q155 183 104 139",violet);
   var orbit=new Canvas();c.Children.Add(orbit);Shape(orbit,"M155 13 A85 85 0 0 1 240 98",null,coral,8);
   Shape(orbit,"M240 98 h.1",null,coral,24);
   var r=new RotateTransform(0,155,98);orbit.RenderTransform=r;Loop(r,RotateTransform.AngleProperty,0,360,6,false);
  }else{
   Shape(c,"M133 36 V89 L91 150 Q75 180 109 180 H201 Q235 180 219 150 L177 89 V36Z",milk,violet,7).Effect=Shadow();
   Shape(c,"M121 119 Q139 111 154 118 T189 119 L211 155 Q219 171 197 171 H113 Q91 171 100 155Z",violet);
   Shape(c,"M126 35 H184",null,violet,16);
   for(int i=0;i<5;i++){
    var bubble=Shape(c,"M0 0 h.1",null,i<3?coral:milk,10+i*2);
    Canvas.SetLeft(bubble,new[]{143,165,155,133,180}[i]);Canvas.SetTop(bubble,new[]{64,84,20,145,151}[i]);
    Slide(bubble,3,i==2?10:14,1+i*.22);
   }
  }
  return c;
 }
 int Launch(Application app){
  if(!motion)return app.Run(this);
  var logo=Logo();logo.LayoutTransform=new ScaleTransform(4,4);
  var art=(Canvas)logo.Children[0];
  var splash=new Window{WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,SizeToContent=SizeToContent.WidthAndHeight,WindowStartupLocation=WindowStartupLocation.CenterScreen,ShowInTaskbar=false,ShowActivated=false,Content=logo};
  app.MainWindow=this;app.ShutdownMode=ShutdownMode.OnMainWindowClose;
  splash.Closed+=(_,_)=>Show();
  splash.Loaded+=(_,_)=>{
   int i=0;foreach(FrameworkElement piece in art.Children){
    var delay=TimeSpan.FromMilliseconds(i++*105);
    var scale=new ScaleTransform(0,0,50,50);piece.RenderTransform=scale;
    var enter=new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(540)){BeginTime=delay,EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut}};
    scale.BeginAnimation(ScaleTransform.ScaleXProperty,enter);scale.BeginAnimation(ScaleTransform.ScaleYProperty,enter);
    piece.Opacity=0;piece.BeginAnimation(OpacityProperty,enter);
   }
   var exit=new DoubleAnimation(1,0,TimeSpan.FromMilliseconds(240)){BeginTime=TimeSpan.FromMilliseconds(1150)};
   exit.Completed+=(_,_)=>{if(splash.IsVisible)splash.Close();};splash.BeginAnimation(OpacityProperty,exit);
  };
  splash.Show();return app.Run();
 }
}
