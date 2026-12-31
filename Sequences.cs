using System;
using System.Windows;

namespace MikuDesk
{
    // Timed vignettes are made of an anticipation, the action itself, and a quiet
    // payoff. The head, eyes, effects and props all use the same local timeline.
    internal static class Scenes
    {
        internal static double Length(Scene s){
            switch(s){
                case Scene.Tea:return 6.8;
                case Scene.Kitten:return 7;
                case Scene.Sketch:return 7.2;
                case Scene.Snapshot:return 7.4;
                case Scene.Drizzle:return 7.65;
                case Scene.Comet:return 4.25;
                case Scene.Leek:return 5.52;
                case Scene.Bubbles:return 6.4;
                case Scene.Hammock:return 7.4;
                case Scene.Fireflies:return 6.1;
                case Scene.Cloud:return 6.6;
                case Scene.Stage:return 6.25;
                case Scene.Teeter:return 4.65;
                case Scene.Cable:return 5.8;
                case Scene.Figurine:return 5.66;
                case Scene.Valentines:return 6.2;
                default:return 5.1;
            }
        }
        static double S(double x){return Math.Sin(x);}
        static double C(double x){return Math.Cos(x);}
        internal static Point Pilot(Frame f,double u){
            double sign=f.SceneSide,h=Stature(f.Look);
            double x=0,y=0;
            double t=Fx.Unit(u);
            double z=Fx.Smooth(t/.31);
            double p=Fx.Smooth((t-.31)/.38),q=Fx.Smooth((t-.69)/.31);
            double v=f.SceneVariant*.62,arch=S(Fx.Tau*t*.5);
            switch(f.Scene){
                case Scene.Leek:
                    x=134-68*z+12*S(11*t+v)*arch+29*q; y=-22-107*z-17*S(21*t+v)*arch+127*q;
                    if(f.Look==2){ x-=18*arch;y-=18*arch; }
                    else x+=16*arch;
                    break;
                case Scene.PaperBird:
                    x=138-218*z+103*p+102*q+9*S(t*31+v);
                    y=-74-(h-32)*z+21*S(t*17+v)*arch+46*q-35*p;
                    if(t>.54&&t<.84){double r=Frame.Arch(t,.54,.635,.77,.84);x=Fx.Mix(x,-31,r);y=Fx.Mix(y,-h+4+S(27*t)*2,r);}
                    break;
                case Scene.Plane:
                    x=-152+236*z-183*p+247*q;
                    y=-62-(h-36)*z+41*S(t*14+v)*arch+92*p-66*q;
                    break;
                case Scene.Comet:
                    x=144-186*z-30*p-60*S(Math.PI*p)+207*q;
                    y=-259+156*z-(h-61)*p-67*S(Fx.Tau*z*.5)-14*S(21*t)*arch-36*q;
                    break;
                case Scene.Bubbles:
                    x=96-43*z-92*p+108*q+S(10*t)*13;
                    y=-28-(h-70)*z-83*p+18*S(17*t)-52*q;
                    break;
                case Scene.Snapshot:
                    x=76+15*p;y=-48-99*Fx.Smooth((u-f.LightAt)/.19);break;
                case Scene.Drizzle:
                    x=-63+39*S(8*t+v);y=-h-22+21*S(17*t);break;
                case Scene.Fireflies:
                    x=80*C(9.8*t+v);y=-h*.76-45*S(17*t+v);
                    break;
                case Scene.Cloud:x=68*C(8*t+v);y=-h-14+S(t*4)*6;break;
                case Scene.Stage:x=84*S(t*13);y=-h*.66+24*C(t*8.3);break;
                default: x=48*S(t*8+v);y=-h*.61-20*C(11*t);break;
            }
            double touch=t*f.SceneDuration-f.EncoreTime;
            if(touch>0&&touch<1.26&&f.Scene!=Scene.Drizzle&&f.Scene!=Scene.Snapshot){
                double v1=Fx.Pulse(touch,.307,1.26);
                x+=v1*(f.PointX*sign*18-15*sign);y-=v1*(f.Scene==Scene.Leek?43:21);
            }
            return new Point(Fx.Clamp(x,-146,146)*sign,Fx.Clamp(y,f.ClockVisible?-245:-264,-21));
        }
        internal static double Stature(int look){return look==2?214:145;}
        internal static void Gaze(Frame f,out double x,out double y) {
            Point a=Pilot(f,Math.Min(1,f.SceneU+.023));
            x=Fx.Clamp(a.X/72,-1,1);
            y=Fx.Clamp((a.Y+Stature(f.Look)*.68)/57,-1,1);
        }
        internal static Cue Gesture(Scene scene,int step,int look,int v) {
            bool first=step==0,last=step==2;
            switch(scene){
                case Scene.Snapshot:return first?Cue.Curious:last?Cue.Giggle:v%3==1?Cue.Wink:v%3==2?Cue.Bashful:Cue.Greet;
                case Scene.Drizzle:return first?Cue.Surprise:last?Cue.Wave:look==0?Cue.Giggle:v%2==0?Cue.Listen:Cue.Hum;
                case Scene.Leek: return first?Cue.Curious:last?Cue.Giggle:v%2==0?Cue.Bounce:Cue.Catch;
                case Scene.Comet: return first?Cue.Look:last?Cue.Wave:Cue.Catch;
                case Scene.Plane:return first?Cue.Surprise:last?Cue.Wave:Cue.Look;
                case Scene.PaperBird:return first?Cue.Listen:last?Cue.Bashful:Cue.Curious;
                case Scene.Bubbles:return first?Cue.Curious:last?Cue.Surprise:Cue.Play;
                case Scene.Cloud:return first?Cue.Stretch:last?Cue.Wake:Cue.Yawn;
                case Scene.Fireflies:return first?Cue.Look:last?Cue.Wink:Cue.Hum;
                case Scene.Stage:return first?Cue.Greet:last?Cue.Encore:v%2==0?Cue.Play:Cue.Hum;
                default:return first?Cue.Peek:last?Cue.Greet:Cue.Wink;
            }
        }
        internal static void Animate(Frame f,double u){
            int step=u<.243?0:u<.751?1:2;
            f.SceneU=Fx.Unit(u);
            f.SceneT=f.SceneDuration*f.SceneU;
            f.EncoreAge=Math.Max(0,f.SceneT-f.EncoreTime);
            f.PlayImpulse=f.EncoreAge>2.4?0:Math.Sin(f.EncoreAge*11.6)*Math.Exp(-3.25*f.EncoreAge);
            f.SceneGain=f.Scene==Scene.Folder?Frame.Arch(u,0,.146,.838,1):Frame.Arch(u,0,.095,.88,1);
            f.Cue=Gesture(f.Scene,step,f.Look,f.SceneVariant);
            f.U=Fx.Unit(step==0?u/.243:step==1?(u-.243)/.508:(u-.751)/.249);
            f.W=Frame.Arch(f.U,0,.169,.71,1);
            f.Power=.96;
            f.Side=(step==1?-1:1)*f.SceneSide;
            f.Variation=f.SceneVariant;
            f.Touch=false;
            f.Lift=0;
            if(f.Scene==Scene.Cloud){
                double l=Frame.Arch(u,.05,.29,.72,.98);
                f.Lift=l*(26+6*S(u*16.5+f.SceneVariant));
            }else if(f.Scene==Scene.Bubbles){
                f.Lift=Frame.Arch(u,.16,Math.Min(.32,f.BubbleEnd-.008),f.BubbleEnd-.004,f.BubbleEnd+.111)*(16+S(u*17.6)*5.5);
            }else if(f.Scene==Scene.Stage){
                f.Lift=Frame.Arch(u,.03,.19,.80,1)*(5+Math.Abs(S(f.SceneT*5.61))*9);
            }
        }
    }
}
