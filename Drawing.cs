using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;

namespace MikuDesk
{
    internal sealed class Piece
    {
        internal readonly Rect Box;
        readonly byte[] png;
        readonly BitmapSource[] levels=new BitmapSource[6];
        internal Piece(Rect r,byte[] bytes){Box=r;png=bytes;}
        // Decode only the requested level. Static WPF drawings retain their own references.
        // The high-resolution source lives on disk in the assembly, not as an idle bitmap.
        internal BitmapSource At(double requested) {
            int n=0;double w=Box.Width,h=Box.Height;
            while(n<levels.Length-1&&requested<=.52&&w>=6&&h>=6){
                n++;requested*=2;w=Math.Round(w*.5,MidpointRounding.AwayFromZero);h=Math.Round(h*.5,MidpointRounding.AwayFromZero);
            }
            if(levels[n]!=null)return levels[n];
            using(var s=new MemoryStream(png,false)){
                var frame=BitmapFrame.Create(s,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
                if(frame.PixelWidth!=Box.Width||frame.PixelHeight!=Box.Height)throw new InvalidDataException("Invalid art bounds.");
                BitmapSource src=new FormatConvertedBitmap(frame,PixelFormats.Pbgra32,null,0);
                for(int i=0;i<n;i++){
                    if(levels[i]!=null)src=levels[i];
                    src=new WriteableBitmap(new TransformedBitmap(src,new ScaleTransform(.5,.5)));
                }
                if(n==0)src=new WriteableBitmap(src);
                src.Freeze();
                levels[n]=src;
                return src;
            }
        }
    }
    internal static class Art
    {
        static readonly Dictionary<int,Piece> pieces = new Dictionary<int,Piece>();
        internal static void Load()
        {
            if (pieces.Count>0) return;
            using(var bin=new BinaryReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("art.bin"))) {
                int count=bin.ReadInt32();
                for(int i=0; i<count; i++){
                    int key=bin.ReadInt32(),x=bin.ReadInt32(),y=bin.ReadInt32(),w=bin.ReadInt32(),h=bin.ReadInt32();
                    pieces.Add(key,new Piece(new Rect(x,y,w,h),bin.ReadBytes(bin.ReadInt32())));
                }
            }
        }
        internal static Piece Get(int key) {return pieces[key];}
    }

    internal static class Fx
    {
        internal const double Tau=Math.PI*2;
        internal static double Sin(double angle) { return Math.Sin(angle); }
        internal static double Cos(double angle) { return Math.Cos(angle); }
        internal static double Clamp(double x,double a,double b){return Math.Max(a,Math.Min(b,x));}
        internal static double Unit(double x){return Clamp(x,0,1);}
        internal static double Smooth(double x){x=Unit(x);return x*x*(3-2*x);}
        internal static double Mix(double a,double b,double f){return a+(b-a)*f;}
        internal static double Decay(double old,double to,double k,double dt){return to+(old-to)*Math.Exp(-k*dt);}
        internal static double Pulse(double time,double attack,double release) {
            return time < 0 || time>release ? 0 : Smooth(time/attack)*Smooth((release-time)/(release-attack));
        }
    }

    // All drawing is shared by the transparent surface, pose thumbnails and the offline film.
    internal class Ink
    {
        protected readonly DrawingContext d;
        internal Ink(DrawingContext dc) {d=dc;}
        internal static SolidColorBrush ColorBrush(string s)
        {
            var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(s)); b.Freeze();return b;
        }
        internal static readonly Brush Graphite=ColorBrush("#18353E"), Deep=ColorBrush("#142F39"), Secondary=ColorBrush("#59717B"), Quiet=ColorBrush("#789198"),
            Teal=ColorBrush("#079F9C"), Lagoon=ColorBrush("#087D7C"), Mint=ColorBrush("#43DED2"), Ice=ColorBrush("#E0F8F5"),
            Red=ColorBrush("#F05979"), Coral=ColorBrush("#FF7895"), Snow=ColorBrush("#F2F7F8"), Edge=ColorBrush("#DBE8E9"), Paper=Brushes.White,Clear=Brushes.Transparent;
        internal static Pen Stroke(Brush b,double width)
        {
            var p=new Pen(b,width) {StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
            p.Freeze();return p;
        }
        internal void Move(double x,double y){d.PushTransform(new TranslateTransform(x,y));}
        internal void Turn(double degrees,double x=0,double y=0){d.PushTransform(new RotateTransform(degrees,x,y));}
        internal void Size(double s){d.PushTransform(new ScaleTransform(s,s));}
        internal void Scale(double x,double y,double cx=0,double cy=0){d.PushTransform(new ScaleTransform(x,y,cx,cy));}
        internal void Alpha(double opacity){d.PushOpacity(Fx.Unit(opacity));}
        internal void Pop(int n=1){while(n-->0)d.Pop();}
        internal void Line(double x,double y,double x2,double y2,Brush b,double width) {
            d.DrawLine(Stroke(b,width),new Point(x,y),new Point(x2,y2));
        }
        internal void Box(double x,double y,double w,double h,double r,Brush b,Brush line=null,double width=1)
        {
            d.DrawRoundedRectangle(b,line==null?null:Stroke(line,width),new Rect(x,y,w,h),r,r);
        }
        internal void Dot(double x,double y,double r,Brush b,Brush line=null,double sw=1) {
            d.DrawEllipse(b,line==null?null:Stroke(line,sw),new Point(x,y),r,r);
        }
        internal void Oval(double x,double y,double w,double h,Brush b) {
            d.DrawEllipse(b,null,new Point(x,y),w,h);
        }
        static readonly Dictionary<string,Geometry> shapes=new Dictionary<string,Geometry>();
        internal static Geometry Shape(string data)
        {
            Geometry g; if(!shapes.TryGetValue(data,out g)){g=Geometry.Parse(data); g.Freeze(); shapes[data]=g;}return g;
        }
        internal void Path(string data,Brush fill,Brush stroke=null,double thickness=1) {
            d.DrawGeometry(fill,stroke==null?null:Stroke(stroke,thickness),Shape(data));
        }
        internal static readonly Typeface Normal=new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.Normal,FontStretches.Normal),
            Bold=new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),
            Latin=new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal),
            Display=new Typeface(new FontFamily("Bahnschrift"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal),
            Black=new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.Black,FontStretches.Normal),
            Code=new Typeface(new FontFamily("Consolas"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
        static readonly CultureInfo Culture=CultureInfo.GetCultureInfo("zh-CN");
        internal static FormattedText Run(string s,double size,Brush b,Typeface face=null) {
            return new FormattedText(s,Culture,FlowDirection.LeftToRight,face??Normal,size,b,1.0);
        }
        internal void Text(string s,double x,double y,double size,Brush b,Typeface face=null,double align=0.5)
        {
            var t=Run(s,size,b,face);
            d.DrawText(t,new Point(x-t.Width*align,y-t.Height/2));
        }
        protected double detail=1;
        internal void Part(int key) { Piece p=Art.Get(key);d.DrawImage(p.At(detail),p.Box); }
        internal void Sprite(int key,double x,double y,double w,double h) {
            Piece p=Art.Get(key);d.DrawImage(p.At(detail*w/p.Box.Width),new Rect(x,y,w,h));
        }
        internal void Pivot(int key,double x,double y,double deg) {
            Turn(deg,x,y);Part(key);Pop();
        }
        internal void Offset(int key,double x,double y) {
            Piece p=Art.Get(key); Rect r=p.Box;r.Offset(x,y); d.DrawImage(p.At(detail),r);
        }
        internal void Stretch(int key,double dx,double dy,double sx,double sy) {
            Piece p=Art.Get(key); Rect r=p.Box;
            d.DrawImage(p.At(detail),new Rect(r.X+dx+r.Width*(1-sx)/2,r.Y+dy+r.Height*(1-sy)/2,r.Width*sx,r.Height*sy));
        }
        internal void WaveLogo(double x,double y,double h,Brush brush,double phase=0)
        {
            for(int i=-2;i<=2;i++) {
                double l=h*(i==-2?.38:i==-1?.92:i==0?.55:i==1?.76:.32);
                if(phase>0) l*=.9+.22*Math.Sin(phase+i*1.7);
                double w=h*.137;
                Box(x+i*h*.245-w/2,y-l/2,w,l,w/2,brush);
            }
        }
        internal void Spark(double x,double y,double size,Brush b) {
            Move(x,y); Size(size/10);Path("M0 -10 C1 -3 2 -2 8 0 C2 2 1 3 0 10 C-1 3 -2 2 -8 0 C-2 -2 -1 -3 0 -10Z",b);Pop(2);
        }
    }
}
