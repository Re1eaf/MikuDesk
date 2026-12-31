using System;
using System.Windows;
using System.Windows.Media;

namespace MikuDesk
{
    // Pose IDs 0 and 2 match saved appearances. ID 1 stays unused.
    internal enum Pose { Seat=0, Classic=2, Focus, Dance, Sleep, Drag, Cheer, Office }
    internal enum Cue {
        None, Look, Listen, Hum, Stretch, Bashful, Wink, Ponder, Wave, Yawn, Balance, Giggle, Curious, Doze, Surprise, Play,
        Greet, Nuzzle, Boop, Tug, Bounce, Tickle, Encore, Dream, Snore, Wake, Busy, Think, Pause, Solo, Hop, Sway, Spin,
        Dizzy, Land, Catch, Salute, Shake, Guard, Shine, Relax, Peek, Hush, Chase, Float, Flick
    }
    internal partial class Frame
    {
        internal double Time, X, Y, Blink, Energy, Swing, Lag, Beat, PatX;
        internal double Pat=90, Land=90, Enter=90, Party=90, GripScale=1;
        internal bool Paused, Hat, Plain;
        internal double Happy { get {return Fx.Pulse(Pat,.105,.96);} }
        internal double Excited { get {return Fx.Pulse(Pat,.075,.48);} }
        internal int Look, Skin, PlushSkin, Variation;
        internal Frame WithOutfit(int id){
            var sample=(Frame)MemberwiseClone();
            sample.Skin=id;
            return sample;
        }
        internal Frame WithPlushOutfit(int id){
            var sample=(Frame)MemberwiseClone();
            sample.PlushSkin=id;
            return sample;
        }
        internal Cue Cue;
        internal double U, W, Side=1, Power=1, Breath, Flow, Pace=1, BeatHit, Progress, DragSpeed, Hair, Warmth;
        internal bool Touch;
        // The envelopes below fade naturally even if a gesture is cut short.
        internal double Ease(double start,double peak,double end) {
            return Fx.Pulse(U-start,peak-start,end-start);
        }
    }
    internal abstract class PetRig : Ink
    {
        protected readonly double sampling;
        protected PetRig(DrawingContext dc,double px):base(dc){sampling=px;}
        protected static double S(double x){return Math.Sin(x);}
        protected static double C(double x){return Math.Cos(x);}
        protected static double E(double u,double start,double peak,double end){return Fx.Pulse(u-start,peak-start,end-start);}
        protected static double Mix(double x,double y,double f){return x+(y-x)*f;}
        internal abstract void Draw(Pose p, Frame f);
    }
}
