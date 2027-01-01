using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using System.Xml.Linq;

namespace FixLinux;

public static class Palette
{
    public static IBrush Ink(string hex)=>Brush.Parse("#"+hex);
    public static LinearGradientBrush Blend(params string[] colors)
    {
        var b=new LinearGradientBrush{StartPoint=new RelativePoint(0,0,RelativeUnit.Relative),
            EndPoint=new RelativePoint(1,.55,RelativeUnit.Relative)};
        for(int i=0;i<colors.Length;i++) b.GradientStops.Add(new GradientStop(Color.Parse("#"+colors[i]),i/(colors.Length-1d)));
        return b;
    }
}
public sealed class Art(int page):Control
{
    public double Time;
    public double? Reading;
    double needle;
    public void Move(double dt){
        if(Reading is double v)needle+=(Math.Log10(1+v)/4*3.35-1.68-needle)*(1-Math.Exp(-10*dt));
    }
    static readonly Dictionary<string,Geometry> Shapes=new();
    static readonly (string path,IBrush brush)[] Logo=ReadLogo();
    static (string,IBrush)[] ReadLogo()
    {
        using var s=typeof(Art).Assembly.GetManifestResourceStream("logo")!;
        var doc=XDocument.Load(s);
        var ns=doc.Root!.Name.Namespace;
        var fills=doc.Descendants(ns+"linearGradient").ToDictionary(e=>"#"+e.Attribute("id")!.Value,
            e=>(IBrush)Palette.Blend(e.Elements(ns+"stop").Select(z=>z.Attribute("stop-color")!.Value[1..]).ToArray()));
        return doc.Descendants(ns+"path").Select(e=>(e.Attribute("d")!.Value,fills[e.Attribute("fill")!.Value[4..^1]])).ToArray();
    }
    static readonly IBrush Violet=Palette.Blend("998AFF","5124EC"), Pink=Palette.Blend("FFB453","FF376A"),
        Milk=Palette.Blend("FFFFFF","DAD8FF"), Base=Palette.Blend("A177FE","392ED7");
    public override void Render(DrawingContext d)
    {
        var size=page<0?100:310;
        double scale=Bounds.Width/size;
        using var transform=d.PushTransform(Matrix.CreateScale(scale,scale));
        void Path(string path,IBrush? fill,IBrush? stroke=null,double width=1)
        {
            if(!Shapes.TryGetValue(path,out var shape)) Shapes[path]=shape=StreamGeometry.Parse(path);
            d.DrawGeometry(fill,stroke==null?null:new Pen(stroke,width,lineCap:PenLineCap.Round,lineJoin:PenLineJoin.Round),shape);
        }
        void Dot(double x,double y,double r,IBrush color)=>d.DrawEllipse(color,null,new Point(x,y),r,r);
        if(page<0)
        {
            int k=0;
            foreach(var part in Logo)
            {
                double u=Math.Clamp(Time*2.6-k++*.11,0,1);
                using var shift=d.PushTransform(Matrix.CreateTranslation(0,22*Math.Pow(1-u,3)));
                using var opacity=d.PushOpacity(u);
                Path(part.path,part.brush);
            }
            return;
        }
        Path("M0 172 Q165 4 310 45 M0 194 Q190 20 310 75",null,Palette.Ink("88FFFFFF"),1.4);
        double wave=Math.Sin(Time*2);
        using(var shift=d.PushTransform(Matrix.CreateTranslation(0,5*wave)))
            Path("M39 60 L50 39 L62 60Z",Pink);
        using(var shift=d.PushTransform(Matrix.CreateTranslation(0,-6*wave)))
            Path("M262 134 l15 8 v17 l-15 9 -15 -9 v-17Z",Violet);
        d.DrawEllipse(Palette.Ink("245338D6"),null,new Point(155,179),86,12);
        if(page==0)
        {
            for(int i=0;i<2;i++)
            {
                using var shift=d.PushTransform(Matrix.CreateTranslation(0,-23*i));
                Path("M53 138 L53 151 Q53 158 62 162 L141 197 Q154 203 167 197 L247 162 Q256 158 256 151 L256 138 Z",i==0?Base:Violet);
                Path("M61 131 L143 96 Q154 91 166 96 L248 131 Q264 138 248 145 L166 182 Q154 187 142 182 L61 145 Q45 138 61 131 Z",i==0?Violet:Milk,Brushes.White,1.4);
            }
            for(int i=0;i<3;i++) Dot(174+i*10,160-i*4.5,2.6,i==0?Brushes.Aquamarine:Brushes.White);
            string[] arcs=["M131 112 Q154 90 177 112","M109 90 Q154 48 199 90","M87 67 Q154 4 221 67"];
            for(int i=0;i<3;i++)
            {
                double u=Math.Clamp((1-Math.Cos(Time*Math.PI/1.8))*1.6-i,0,1);
                using var opacity=d.PushOpacity(.18+.82*u*u*(3-2*u));
                using(var shadow=d.PushTransform(Matrix.CreateTranslation(0,4))) Path(arcs[i],null,Palette.Ink("50442BC4"),14);
                Path(arcs[i],null,Violet,14);
            }
            Dot(154,134,9,Pink);
        }
        if(page==1)
        {
            Path("M81 153 A85 85 0 1 1 229 153 L81 153",Violet);
            Path("M81 145 A85 85 0 1 1 229 145 Z",Milk);
            Path("M94 118 A64 64 0 1 1 216 118",null,Violet,13);
            Path("M196 49 Q224 72 216 118",null,Pink,13);
            using var hand=d.PushTransform(Matrix.CreateTranslation(-155,-102)*Matrix.CreateRotation(Reading==null?wave:needle)*Matrix.CreateTranslation(155,102));
            Path("M146 104 L155 43 L164 104 Z",Base);
            Dot(155,102,12,Pink);
        }
        if(page==2)
        {
            Dot(155,105,83,Violet);Dot(155,98,82,Milk);Dot(155,74,28,Violet);
            Path("M104 139 C110 95 200 95 206 139 Q155 183 104 139",Violet);
            Dot(155+85*Math.Sin(Time),98-85*Math.Cos(Time),12,Pink);
        }
        if(page==4){
            Path("M89 41 H221 Q236 41 236 56 V156 Q236 175 220 175 H90 Q74 175 74 156 V56 Q74 41 89 41Z",Base);
            Path("M89 32 H221 Q236 32 236 47 V147 Q236 166 220 166 H90 Q74 166 74 147 V47 Q74 32 89 32Z",Milk);
            for(int i=0;i<3;i++){
                using var shift=d.PushTransform(Matrix.CreateTranslation(0,i*35));
                Path("M100 64 H210",null,Violet,9);
                double x=155+37*Math.Sin(Time*1.6+i*2);
                Dot(x,64,14,Base);Dot(x,61,13,i==1?Pink:Violet);Dot(x-3,57,4,Milk);
            }
        }
        if(page==3)
        {
            Path("M133 36 V89 L91 150 Q75 180 109 180 H201 Q235 180 219 150 L177 89 V36Z",Milk,Violet,7);
            Path("M121 119 Q139 111 154 118 T189 119 L211 155 Q219 171 197 171 H113 Q91 171 100 155Z",Violet);
            Path("M126 35 H184",null,Violet,16);
            for(int i=0;i<5;i++) Dot(new[]{143,165,155,133,180}[i],new[]{64,84,20,145,151}[i]+11*Math.Sin(Time*2+i),5+i,i<3?Pink:Milk);
        }
    }
}

public sealed class Bars:Control
{
    readonly double[] heights=new double[40],target=new double[40];
    readonly IBrush[] colors=[Palette.Blend("9883FF","5131ED"),Palette.Blend("FFBC90","FF437A")];
    public void Reset(){Array.Clear(target);Array.Clear(heights);InvalidateVisual();}
    public void Add(double down,double up)
    {
        Array.Copy(target,2,target,0,38);
        target[^2]=down;target[^1]=up;
    }
    public void Step(double dt)
    {
        for(int i=0;i<40;i++) heights[i]+=(target[i]-heights[i])*(1-Math.Exp(-dt*8));
        InvalidateVisual();
    }
    public override void Render(DrawingContext d)
    {
        double w=Bounds.Width/20, unit=(Bounds.Height-8)/Math.Max(.01,Math.Max(target.Max(),heights.Max()));
        for(int j=1;j<=3;j++)
            d.DrawLine(new Pen(Palette.Ink("207E78DC"),1),new Point(0,j*Bounds.Height/4),new Point(Bounds.Width,j*Bounds.Height/4));
        for(int i=0;i<40;i++)
        {
            double h=Math.Max(2,heights[i]*unit);
            var rect=new Rect((i/2+.06+.44*(i%2))*w,Bounds.Height-h-2,.39*w,h);
            if(h>6)d.DrawRectangle(Palette.Ink(i%2==0?"885226B6":"88BA2850"),null,new Rect(rect.X+2,rect.Y-2,rect.Width,h),2,2);
            d.DrawRectangle(colors[i%2],null,rect,2.5,2.5);
            if(h>6)d.DrawRectangle(Palette.Ink("52FFFFFF"),null,new Rect(rect.X+1,rect.Y+1,Math.Max(1,rect.Width-2),3),1,1);
        }
    }
}
