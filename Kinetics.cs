using System;

namespace MikuDesk
{
    internal sealed class MotionClock
    {
        readonly Random dice;
        double phase,breathPeriod=3.3,nextSaccade,nextBlink,blinkDuration=.19,instant=-1;
        double eyesX,eyesY,oldX,attention,swingVelocity,oldMouseVelocity;
        double rate=1,paceTarget,paceTime;
        bool doubleBlink;
        internal MotionClock(Random random){
            dice=random;phase=R(0,.95);nextSaccade=R(1.8,3.5);nextBlink=R(1.3,3.3);paceTarget=R(.9,1.1);
        }
        double R(double lo,double hi){return Fx.Mix(lo,hi,dice.NextDouble());}
        internal void React(double now,bool soft){
            if(now>=nextBlink&&now<nextBlink+blinkDuration)return;
            if(soft&&dice.NextDouble()<.6) {instant=now+.02;return;}
            if(nextBlink<now+.5)nextBlink=now+R(.65,1.45);
        }
        internal void Tick(Frame f,Pose pose,double now,double dt,double targetX,double targetY,double interest,double proximity,double focusBias){
            bool sleepy=pose==Pose.Sleep;
            bool quiet=pose==Pose.Focus||pose==Pose.Office;
            bool live=pose==Pose.Dance||pose==Pose.Cheer;
            double youth=f.Look==2?.93:1;
            if(now>=paceTime){
                paceTarget=R(.82,1.15)*youth;
                paceTime=now+R(3.4,9.3);
            }
            double a=interest*.14+.88;
            if(sleepy)a=.69;
            if(quiet)a=.79;
            if(live)a=1.08;
            rate=Fx.Decay(rate,paceTarget*a,1.6,dt);
            f.Pace=rate;
            f.Flow+=dt*rate;
            phase+=dt*rate/breathPeriod;
            if(phase>=1){
                phase-=1;
                breathPeriod=R(2.45,3.46)*(quiet?1.08:1);
            }
            // Inhale a little more quickly than the release; leave a pause at the bottom.
            double hold=phase<.39?Fx.Smooth(phase/.39):1-Fx.Smooth((phase-.39)/.56);
            f.Breath=Fx.Unit(hold*(.72+.28*interest)+(f.Touch?f.W:0)*.08);
            if(now>=nextBlink+blinkDuration+.025){
                bool second=doubleBlink;
                doubleBlink=!second&&dice.NextDouble()<(quiet?.14:.086);
                nextBlink=now+(second?R(.048,.119):R(2.1,5.35)*(quiet?1.23:1));
                blinkDuration=R(.138,.214)*(quiet?1.27:1);
            }
            f.Blink=Math.Max(Blink(now-nextBlink,blinkDuration),Blink(now-instant,.216));
            if(now>=nextSaccade) {
                nextSaccade=now+R(.72,2.88)*(quiet?1.55:1);
                bool centre=dice.NextDouble()<.35;
                eyesX=centre?0:R(-.55,.55);
                eyesY=centre?.03:R(-.37,.31);
                if(quiet){eyesX=f.Look==2?R(-.59,-.18):R(-.38,.39);eyesY=R(.19,.6);}
            }
            f.WanderX=Fx.Decay(f.WanderX,eyesX,8,dt);
            f.WanderY=Fx.Decay(f.WanderY,eyesY,8,dt);
            double want=Fx.Unit(proximity*interest+.11*interest);
            if(quiet)want*=.38+.39*f.Warmth;
            if(f.Touch)want=Math.Max(want,.48);
            if(sleepy)want=0;
            attention=Fx.Decay(attention,want,want>attention?8.1:2,dt);
            double x=Fx.Mix(f.WanderX,targetX,attention);
            double y=Fx.Mix(f.WanderY,targetY,attention);
            if(f.Cue!=Cue.None){
                double look=f.Side*f.W;
                switch(f.Cue){
                    case Cue.Dream:case Cue.Yawn:case Cue.Doze:x*=1-f.W*.77;y+=.27*f.W;break;
                    case Cue.Listen:case Cue.Ponder:case Cue.Curious:x=Fx.Mix(x,look*.72,f.W*.61);y-=.15*f.W;break;
                    case Cue.Look:x=Fx.Mix(x,look*.94,f.W);y=Fx.Mix(y,-.18,f.W);break;
                    case Cue.Peek:case Cue.Tug:case Cue.Boop: x=Fx.Mix(x,look*.62,f.W*.70);break;
                    case Cue.Busy:case Cue.Think:y=Fx.Mix(y,.54,f.W);break;
                    case Cue.Bashful:x=Fx.Mix(x,-look*.35,f.W);y+=f.W*.35;break;
                    case Cue.Nuzzle:y-=f.W*.42;break;
                }
            }
            if(f.Scene!=Scene.None){
                double trackX,trackY;
                Scenes.Gaze(f,out trackX,out trackY);
                x=Fx.Mix(x,trackX,f.SceneGain);
                y=Fx.Mix(y,trackY,f.SceneGain);
            }
            double responsiveness=(quiet?6.4:9.7)*youth;
            f.X=Fx.Decay(f.X,Fx.Clamp(x,-1,1),responsiveness,dt);
            f.Y=Fx.Decay(f.Y,Fx.Clamp(y+focusBias,-1,1),responsiveness*.87,dt);
            // Inertial hair signal in the opposite direction of the head acceleration.
            double v=(f.X-oldX)/Math.Max(.004,dt);oldX=f.X;
            double dv=Fx.Clamp((v-oldMouseVelocity)/Math.Max(.004,dt),-100,100);
            oldMouseVelocity=v;
            int n=(int)Math.Ceiling(dt/.009);
            for(int i=0;i<n;i++){
                double step=dt/n;
                swingVelocity+=(-48*f.Hair-7.8*swingVelocity-.43*dv-5.8*v)*step;
                f.Hair=Fx.Clamp(f.Hair+swingVelocity*step,-1,1);
            }
        }
        static double Blink(double t,double length){
            if(t<0||t>length)return 0;
            return Frame.Arch(t,0,.33*length,.49*length,length);
        }
    }

    // Only the output peak number is observed. There is no audio stream or recording.
    // A slowly moving threshold, a refractory period and plausible intervals prevent
    // every loud sample from being treated as a new beat.
    internal sealed class PulseFollower
    {
        readonly Random r;
        double floor=.014,mean=.048,peak=.09,fast=.02,previous,beatPhase,tempo=5.62,target=5.62;
        double lastOnset=-10,changeAt=-1,kick,softPulse,previousVisual,hit,localTime;
        int valid;
        bool started;
        internal PulseFollower(Random random){r=random;}
        internal void Reset(){
            started=false;valid=0;lastOnset=-10;kick=0;hit=0;localTime=0;
            fast=previous=0;mean=.048;peak=.09;floor=.014;
        }
        internal void Tick(Frame f,Pose pose,double level,double dt){
            if(pose!=Pose.Dance && pose!=Pose.Cheer){
                if(started)Reset();
                f.BeatHit=0; f.Beat=0;f.Energy=Fx.Decay(f.Energy,.24,4,dt);return;
            }
            if(!started){
                started=true;tempo=target=f.Look==0?5.4:5.80;
                previousVisual=beatPhase=0;changeAt=3+r.NextDouble()*5;
            }
            localTime+=dt;
            if(pose==Pose.Cheer){
                f.Beat=beatPhase+=dt*5.64;
                f.Energy=.86+.14*Math.Pow(Math.Cos(beatPhase),4);
                f.BeatHit=Math.Pow(Math.Max(0,Math.Cos(2*beatPhase)),5);return;
            }
            double x=Fx.Clamp(level,0,1);
            floor=Fx.Decay(floor,Math.Max(.002,x),x<floor?8:.65,dt);
            mean=Fx.Decay(mean,x,2.1,dt);
            peak=Fx.Decay(peak,Math.Max(.017,x),x>peak?42:1.05,dt);
            fast=Fx.Decay(fast,x,x>fast?39:8.8,dt);
            double strength=Fx.Unit((fast-floor)/Math.Max(.012,peak-floor));
            double delta=fast-previous;previous=fast;
            double since=localTime-lastOnset;
            bool onset=since>.285 && fast>.008 && fast>mean*1.09 && strength>.47 && delta>Math.Max(.003,(peak-floor)*.09);
            if(onset){
                if(since>=.315&&since<=1.41) {
                    if(since>.794)since/=2;
                    double next=Fx.Clamp(Math.PI/since,4.38,7.62);
                    if(Math.Abs(next-target)<2.92||valid<2) {
                        target=Fx.Mix(target,next,valid<2?.38:.22);valid=Math.Min(valid+1,9);
                    }
                }else valid=0;
                lastOnset=localTime;
                double error=Math.Round((beatPhase-Math.PI*.5)/Math.PI)*Math.PI+Math.PI*.5-beatPhase;
                kick=Fx.Clamp(error*2.9,-1.75,1.75);
                hit=1;
            }
            if(localTime>changeAt){
                changeAt=localTime+4.5+6*r.NextDouble();
                if(localTime-lastOnset>2.25){
                    target=(f.Look==0?5.06:5.46)+.66*r.NextDouble();
                }
            }
            tempo=Fx.Decay(tempo,target,2.15,dt);
            kick=Fx.Decay(kick,0,5,dt);
            beatPhase+=dt*Fx.Clamp(tempo+kick,3.98,7.97);
            if(Math.Floor(beatPhase/Math.PI)>Math.Floor(previousVisual/Math.PI))softPulse=.85;
            previousVisual=beatPhase;
            softPulse=Fx.Decay(softPulse,0,10,dt);
            hit=Fx.Decay(hit,0,7,dt);
            bool silence=peak<.028&&mean<.011;
            double quiet=.25+.135*Math.Sin(1.84*localTime+.5*Math.Sin(localTime))+.17*softPulse;
            double drive=silence?quiet:.09+.54*strength+.28*hit+.10*softPulse;
            f.Energy=Fx.Decay(f.Energy,Fx.Unit(drive),drive>f.Energy?21:5,dt);
            f.BeatHit=Math.Max(hit,softPulse*(silence?.84:.61));
            f.Beat=beatPhase;
        }
    }
}
