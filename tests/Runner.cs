using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace MikuDesk
{
    internal partial class Studio:Ink{
        static int asserts;
        internal Studio(DrawingContext dc):base(dc){}
        internal static void Verify(bool state,string what){
            if(!state)throw new InvalidOperationException(what);
            asserts++;
        }
        static RenderTargetBitmap Image(int w,int h,double z,Action<Studio> fn){
            var group=new DrawingVisual();
            using(var dc=group.RenderOpen()){
                dc.PushTransform(new ScaleTransform(z,z));
                fn(new Studio(dc));dc.Pop();
            }
            var surface=new RenderTargetBitmap((int)(w*z),(int)(h*z),96,96,PixelFormats.Pbgra32);
            surface.Render(group);return surface;
        }
        internal static void FilePng(string name,BitmapSource img){
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(img));
            using(var output=File.Create(name))encoder.Save(output);
        }
        static Companion NewPet(int index,int seed,int life=1){
            var c=new Companion(new Preferences{Look=index,Life=life,IdleNap=false,X=500,Y=430,First=false,Minutes=25},seed);
            Run(c,.61);return c;
        }
        static void Run(Companion c,double dt,double peak=0,double x=.31,double y=-.18){
            double target=c.Now+dt;
            while(c.Now<target-.000001){
                double step=Math.Min(1.0/30,target-c.Now);
                c.Tick(c.Now+step,step,x,y,peak,0,true);
            }
        }
        [STAThread] public static int Main(string[] args){
            try{
                Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
                Directory.CreateDirectory("checks");
                CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
                Art.Load();
                CheckStartup();
                CheckUpdater();
                CheckUpdateUI();
                ValidateEdition();
                SkinCheck.Evaluate();
                SeatedLookCheck.Evaluate();
                ClosetCheck.Evaluate();
                FabricCheck.Evaluate();
                OfficeCheck.Evaluate();
                CheckPair();
                OfficeJoints.Evaluate();
                new DanceCheck().Evaluate();
                Observation(new[]{"observe","daily","7200"});
                JointReport.Evaluate("clicks",23);
                if(args.Length>0&&args[0]=="full")Perimeter(new[]{"edge","all","60","4"});
                return Environment.ExitCode;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
        }
    }
}
