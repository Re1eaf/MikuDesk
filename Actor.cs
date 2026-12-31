using System;
using System.Windows;
using System.Windows.Media;

namespace MikuDesk
{
    internal sealed class Actor : Ink
    {
        readonly double sampling;
        readonly Reactions reactions;
        internal const double RingOffset=192.78;
        internal Actor(DrawingContext dc,double pxPerUnit=1):base(dc){
            sampling=pxPerUnit;reactions=new Reactions(dc);
        }
        static readonly Brush shade=MakeShade();
        static Brush MakeShade(){
            var sh=new RadialGradientBrush(Color.FromArgb(63,16,42,54),Color.FromArgb(0,16,41,55));
            sh.GradientStops.Insert(1,new GradientStop(Color.FromArgb(35,16,42,54),.58));sh.Freeze();return sh;
        }
        internal static int Style(Pose p,Frame f){return p==Pose.Seat?0:p==Pose.Classic?2:f.Look==0?0:2;}
        internal static double Height(Pose p,Frame f){
            int n=Style(p,f);
            if(n==0&&f.PlushSkin>0&&p!=Pose.Drag){
                double extra=PlushWardrobe.Extra(f.PlushSkin);
                return (p==Pose.Office?155:p==Pose.Focus?148:p==Pose.Dance||p==Pose.Cheer?168:p==Pose.Sleep?131:145)+extra;
            }
            return FaceLine(p,f);
        }
        internal static double FaceLine(Pose p,Frame f){
            int n=Style(p,f);
            switch(p){
                case Pose.Office:return n==2?f.Skin>0?228:214:155;
                case Pose.Focus:return n==2?147:148;
                case Pose.Dance:case Pose.Cheer:return n==0?168:209;
                case Pose.Sleep:return n==0?(f.Hat&&f.PlushSkin==0?170:129):(f.Hat?145:103);
                case Pose.Drag:return 220;
                default:return Scenes.Stature(n);
            }
        }
        internal static double Height(Pose p,bool hat=false){
            switch(p){
                case Pose.Classic:return 214;
                case Pose.Focus:return 147;
                case Pose.Office:return 215;
                case Pose.Dance:case Pose.Cheer:return 209;
                case Pose.Sleep:return hat?145:103;
                case Pose.Drag:return 220;
                default:return 145;
            }
        }
        internal static double ChipHeight(Pose p,Frame f){
            double h=Height(p,f);
            if(p==Pose.Drag)return h;
            if(f.Scene!=Scene.None&&Moves.AltBody(f.Scene))return 230;
            if(p==Pose.Sleep)return h+5;
            if(p==Pose.Focus)return h+(f.Look==2?14:7);
            if(p==Pose.Cheer||p==Pose.Dance)return h+14;
            return h+(f.Look==2?19:14);
        }
        void Ground(Pose p,Frame f,double lift){
            if(f.Plain||p==Pose.Drag||p==Pose.Office)return;
            int n=Style(p,f);
            double width=p==Pose.Focus?(n==2?106:65):
                p==Pose.Sleep?(n==0?60:92):n==0?69:49;
            if(f.Scene!=Scene.None&&Moves.AltBody(f.Scene))width+=34*f.SceneGain;
            double softness=Fx.Clamp(1-lift*.009,.63,1);
            Alpha(softness*softness);
            Oval(0,-.75,width*softness,5.35*softness,shade);
            Pop();
        }
        PetRig Body(Pose p,Frame f){
            int n=Style(p,f);
            if(n==0)return new PlushRig(d,sampling);
            return new ClassicRig(d,sampling);
        }
        void Person(Pose pose,Frame f){
            if(pose==Pose.Drag&&f.Look==2) {
                if(f.Skin>0&&Costumes.Valid(f.Skin))new ClassicRig(d,sampling).DressCarry(f);
                else new Vignette(d,sampling).Carry(f);
                return;
            }
            if(!f.Plain&&Moves.Tailored(f.Scene)){
                new PlushShorts(d,sampling).Draw(f);return;
            }
            if(f.Scene==Scene.None || !Moves.AltBody(f.Scene) || f.Plain){
                Body(pose,f).Draw(pose,f);return;
            }
            double g=f.SceneGain;
            if(g<.68){
                double fold=Fx.Smooth(g/.68);
                Move(-6*fold*f.SceneSide,1.3*fold);
                Scale(1-.16*fold,1-.13*fold);
                Alpha(1-Fx.Smooth((g-.24)/.44));
                Body(pose,f).Draw(pose,f);Pop(3);
            }
            if(g>.18){
                double appear=Fx.Smooth((g-.18)/.82);
                Move(6*(1-appear)*f.SceneSide,0);
                Scale(.81+.19*appear,.85+.15*appear);
                Alpha(Fx.Smooth((g-.18)/.40));
                new Vignette(d,sampling).Act(f);
                Pop(3);
            }
        }
        void DrawChange(Pose pose,Frame f){
            if(f.Plain||f.Previous==null||f.Transition>=1){Person(pose,f);return;}
            double u=f.Transition;
            if(pose==Pose.Sleep&&f.PreviousPose!=Pose.Sleep){
                // The previous body keeps its neck pivot. Soften the old gesture, close
                // the eyes first, then settle into the curled silhouette at ground level.
                Frame before=f.Previous.FreezePose();
                before.Flow+=u*.26;
                before.Blink=Math.Max(before.Blink,Fx.Smooth((u-.05)/.32));
                if(before.Scene==Scene.None&&(f.PreviousPose==Pose.Seat||f.PreviousPose==Pose.Classic)){
                    if(u<.28)before.W*=1-Fx.Smooth(u/.28);
                    else{
                        before.Cue=Cue.Doze;before.Touch=false;before.Power=.78;
                        before.W=Fx.Smooth((u-.28)/.36);before.U=.52*before.W;
                    }
                }
                double k=Fx.Smooth((u-.16)/.59);
                if(u<.78){
                    Turn(2.3*k*before.Side);Scale(1-.05*k,1-.14*k);
                    Alpha(1-Fx.Smooth((u-.405)/.368));Person(f.PreviousPose,before);Pop(3);
                }
                if(u>.388){
                    double rest=Fx.Smooth((u-.388)/.59);
                    Scale(.95+.05*rest,.93+.07*rest);Alpha(Fx.Smooth((u-.388)/.318));
                    Person(pose,f);Pop(2);
                }
                return;
            }
            if(u<.635){
                double k=Fx.Smooth(u/.635);
                Scale(1-.23*k,1-.18*k);Alpha(1-Fx.Smooth((u-.24)/.395));
                Person(f.PreviousPose,f.Previous);Pop(2);
            }
            if(u>.245){
                double appear=Fx.Smooth((u-.245)/.658);
                double catchUp=Math.Sin(u*Math.PI*2.8)*Frame.Arch(u,.43,.76,.8,1);
                Scale(.76+.24*appear+.014*catchUp,.84+.16*appear+.024*catchUp);
                Alpha(Fx.Smooth((u-.245)/.29));Person(pose,f);Pop(2);
            }
        }
        internal void Paint(Pose pose, Frame f) {
            if(f.Plain){Person(pose,f);return;}
            double h=Height(pose,f);
            double land=f.Land<.62&&pose!=Pose.Drag?Math.Exp(-f.Land*8.3)*Math.Sin(f.Land*20):0;
            if(pose==Pose.Office)land=0;
            double jump=f.Lift;
            if(pose==Pose.Cheer)
                jump+=Math.Max(0,-Math.Cos(f.Beat*2))*(1.1+f.Energy*(f.Look==0?2.2:4.6));
            if(pose!=Pose.Dance&&pose!=Pose.Focus&&pose!=Pose.Sleep&&pose!=Pose.Drag)jump+=Math.Max(0,-land)*15;
            Ground(pose,f,jump);
            World story=null;
            if(f.Scene!=Scene.None) {
                story=new World(d,sampling);
                story.Behind(f);
            }
            Move(0,-jump);
            if(pose==Pose.Drag){
                double g=f.GripScale;
                double pop=f.Enter<.49?Math.Exp(-f.Enter*11.5)*(-.13*Math.Cos(f.Enter*19)):0;
                Scale((1+pop)*g,(1+pop)*g,0,-RingOffset*g);
                Move(0,RingOffset*(1-g));
            }else{
                bool planted=pose==Pose.Dance||pose==Pose.Office;
                double squash=planted?0:.086*land+.017*f.Compression;
                Scale(1+squash*.39,1-squash);Turn(planted?0:land*1.58+f.LeanImpact*.64);
            }
            DrawChange(pose,f);
            Pop(3);
            if(story!=null)story.Front(f);
            if(pose==Pose.Sleep) {
                Alpha(Fx.Smooth((f.Enter-.46)/.51));reactions.Snooze(f,h);Pop();
            }
            if(pose==Pose.Dance)reactions.Music(f,h);
            if(pose==Pose.Cheer&&f.Party<3.4)reactions.Confetti(f,sampling);
            if(f.Bursts!=null&&pose!=Pose.Drag) {
                foreach(var item in f.Bursts)reactions.Burst(item,f,h,sampling);
            }
        }
        internal void Note(double x,double y,double s,double degrees,Brush brush){
            reactions.Note(x,y,s,degrees,brush);
        }
    }
}
