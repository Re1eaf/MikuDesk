using System;
using System.Windows;
using System.Windows.Media;

namespace MikuDesk
{
    // The seated doll uses the original #12 drawing at its own PSD coordinates.
    // The motor for a gesture is separate from the actual drawing order so that
    // the two ponytails can move from behind the doll to the front of its lap.
    internal sealed partial class PlushRig : PetRig
    {
        const double ScaleAtRest=.342, DragScale=.320, LoopScale=.315;
        const double Rad=Math.PI/180.0, OriginX=568, FloorY=1110;
        const double NeckX=567,NeckY=943,BodyBaseX=566,BodyBaseY=1105;
        internal struct Motion
        {
            public double Lean, Lift, Push, Stretch, X, Y, Roll, Zoom, Fringe;
            public double GazeX, GazeY, LidL, LidR, Sleep, Smile, Hush, Round, Blush;
            public double Speak, Wide, EyeSize, BrowL, BrowR;
            public double ArmL, ArmR, Fan, Drift, TailL, TailR;
            public double FoldL, FoldR, CurtainL, CurtainR, Gather;
            public double Bun, Toss, TossSide, Snore;
            public double BookY, BookTilt, Page, Scan;
            public double DrumHit, MalletL, MalletR, Accent, Mic;
            public double Grip;
            public Point PawL,PawR;
        }
        internal interface IInterlude {
            void Choreograph(ref Motion motion);
            void Props();
        }
        IInterlude performance;
        Motion a;
        Pose pose;
        Frame f;
        double t, u, w, k, side;
        bool rhythm;

        internal PlushRig(DrawingContext dc,double px):base(dc,px){}
        internal void DrawWith(Frame frame,IInterlude session){
            performance=session;
            try { Draw(Pose.Seat,frame); }
            finally { performance=null; }
        }
        static double Ramp(double x,double lo,double hi){return Fx.Smooth((x-lo)/(hi-lo));}
        static double Arc(double x,double begin,double end){
            double h=Fx.Unit((x-begin)/(end-begin));return 4*h*(1-h);
        }
        static double Cycle(double x){return x-Math.Floor(x);}
        void Reach(double direction,double hand,double hair){
            if(direction<0){a.ArmL+=hand;a.TailL+=hair;}else{a.ArmR+=hand;a.TailR+=hair;}
        }
        void Both(double hand,double fan){a.ArmL+=hand;a.ArmR+=hand;a.Fan+=fan;}
        void Hide(double direction,double fold,double curtain){
            if(direction<0){a.FoldL+=fold;a.CurtainL+=curtain;}
            else{a.FoldR+=fold;a.CurtainR+=curtain;}
        }
        void Wink(double direction,double amount){
            if(direction<0)a.LidL+=amount;else a.LidR+=amount;
        }
        void LeanTo(double degrees) {
            a.Lean+=degrees*.24;a.Roll+=degrees*.76;
        }

        internal override void Draw(Pose p,Frame frame) {
            suit=PlushWardrobe.Get(frame.PlushSkin);
            if(p==Pose.Office){OfficePlush(frame);return;}
            f=frame;pose=f.Plain?Pose.Seat:p;
            rhythm=pose==Pose.Cheer;
            t=f.Flow;u=Fx.Unit(f.U);side=f.Side<0?-1:1;
            w=f.Cue==Cue.None?0:Fx.Unit(f.W);
            k=w*Fx.Clamp(f.Power,.75,1.12);
            a=new Motion();
            if(!f.Plain){
                switch(pose) {
                    case Pose.Focus: Read();break;
                    case Pose.Dance: Rock();break;
                    case Pose.Cheer: Rhythm();break;
                    case Pose.Drag: Carry();break;
                    case Pose.Sleep: Nap();break;
                    default:
                        if(performance!=null){Idle(.16);performance.Choreograph(ref a);}
                        else if(f.Scene==Scene.None)Nest();else Story();
                        break;
                }
                if(pose!=Pose.Drag&&pose!=Pose.Sleep){
                    double anticipate=Fx.Pulse(f.Pat,.051,.145);
                    double glow=f.Happy*(f.Touch?.36:1);
                    a.Stretch-=anticipate*.025;
                    a.Y+=anticipate*1.5;
                    a.Blush+=.72*glow;
                    a.Roll+=f.PatX*.95*glow;
                    a.Fan+=3.5*glow;
                    if(!f.Touch)a.Smile+=glow;
                }
            }
            // Transfer the intended head drift to the whole spine. The chin
            // rotates around the same cloth seam used by the stretched shirt.
            double follow=pose==Pose.Drag?0:Math.Atan2(.56*Fx.Clamp(a.X,-19,19),168)/Rad;
            a.Roll=Fx.Clamp(.78*a.Roll-.25*follow,-13.5,13.5);
            a.Lean=Fx.Clamp(a.Lean+follow,-8.7,8.7);
            if(pose!=Pose.Drag)a.Stretch=Fx.Clamp(.74*a.Stretch-a.Y*.0038,-.103,.081);
            a.Zoom=Fx.Clamp(a.Zoom,0,.046);
            a.GazeX=Fx.Clamp(a.GazeX,-10,10);
            a.GazeY=Fx.Clamp(a.GazeY,-9,6);
            a.FoldL=Fx.Unit(a.FoldL);a.FoldR=Fx.Unit(a.FoldR);
            a.CurtainL=Fx.Unit(a.CurtainL);a.CurtainR=Fx.Unit(a.CurtainR);
            if(pose==Pose.Drag){
                DrawLoop();
                detail=sampling*DragScale;
                Move(0,-192.78+80*LoopScale);
                Turn(f.Swing);
                DrawClasp();
                Move(-3.7,25.6);
                Size(DragScale);
                Move(-566,-693);
                Turn(a.Lean,566,693);
                DrawPieces();Pop(6);
            }else{
                detail=sampling*ScaleAtRest;
                Size(ScaleAtRest);
                if(pose==Pose.Dance)Move(-OriginX,-FloorY);
                else Move(-OriginX+a.Push,-FloorY-a.Lift-1.24*Math.Abs(a.Lean));
                Turn(a.Lean,566,pose==Pose.Dance?1050:1098);
                DrawPieces();Pop(3);
                if(a.Mic>.001)Microphone();
            }
            detail=sampling;
        }

        // The props in these short scenes belong to the shared stage. In
        // particular, a catch here follows the comet or leek, not a second toy.
        void Story(){
            bool replace=f.Cue==Cue.Catch||f.Cue==Cue.Play||
                (f.Scene==Scene.PaperBird&&f.Cue==Cue.Bashful);
            if(replace)Idle(1);else Nest();
            double m=Fx.Unit(f.SceneU),g=Fx.Unit(f.SceneGain),sec=f.SceneT;
            double n=f.SceneSide<0?-1:1;
            double act=Frame.Arch(m,.16,.30,.705,.83)*g;
            double x=Fx.Clamp(f.X,-1,1),y=Fx.Clamp(f.Y,-1,1);
            if(f.Scene!=Scene.Stage&&f.Scene!=Scene.Cloud){
                a.GazeX=Mix(a.GazeX,x*11.2,g);a.GazeY=Mix(a.GazeY,y*6.8,g);
                a.Roll=Mix(a.Roll,x*5.8,.54*g);
            }
            switch(f.Scene){
                case Scene.Leek:
                    double beat=S(sec*8.5-.24);
                    a.Roll+=n*act*(4+3.2*beat);
                    a.Push+=n*10*act;
                    a.Speak+=.41*act*S(sec*8.5);
                    a.Fan+=3*act;
                    Reach(n,act*(58+17*beat),act*(8+4*S(sec*8.5-.85)));
                    Reach(-n,act*(11-8*beat),act*1.4);
                    break;
                case Scene.Comet:
                    double jump=Arc(m,.42,.656)*g,bam=E(m,.623,.693,.805)*g;
                    a.Stretch+=.05*jump-.048*bam-.04*E(m,.29,.41,.52);
                    a.Lift+=51*jump;
                    a.Round+=act*(1-.12*jump);
                    a.Smile+=bam;
                    a.X+=6*x*act;a.Drift+=3.7*x*act;
                    Both(31*act+18*jump,7*act+5*jump);
                    a.ArmL-=23*x*act;a.ArmR+=23*x*act;
                    break;
                case Scene.Plane:
                    double duck=E(m,.42,.558,.685);
                    a.Stretch-=.087*duck;a.Y+=13*duck;a.Sleep+=duck;
                    a.Drift-=5.6*x*act;
                    a.Roll+=4.1*x*act;a.Push+=x*7*act;
                    a.ArmR+=act*(24+23*x);a.ArmL+=act*(24-23*x);
                    break;
                case Scene.PaperBird:
                    double land=Frame.Arch(m,.50,.626,.767,.852)*g;
                    a.Roll=Mix(a.Roll,-n*5,land);a.Lean=Mix(a.Lean,-n*3.5,land);
                    a.Push-=n*16*land;a.Stretch-=.032*land;
                    a.Round+=.94*land;a.Blush+=.64*land;
                    a.Fringe+=1.19*S(sec*18-.56)*land;
                    a.Y+=land*2.3*S(sec*8.8);a.GazeY=Mix(a.GazeY,-8,land);
                    Both(7.3*land,3.2*land);
                    break;
                case Scene.Bubbles:
                    double floating=Frame.Arch(m,.192,.354,.674,.769)*g;
                    double burst=E(m,.68,.763,.87);
                    a.FoldL=Mix(a.FoldL,.512+.044*S(sec*3),floating);
                    a.FoldR=Mix(a.FoldR,.512-.044*S(sec*3),floating);
                    a.Lean+=4.8*S(sec*2.77)*floating;
                    a.Smile+=floating;a.Speak+=.23*floating;
                    a.Stretch-=burst*.077;a.Y+=7*burst;
                    a.ArmL+=floating*(54+13*S(sec*3.1));
                    a.ArmR+=floating*(54-13*S(sec*3.1));
                    break;
                case Scene.Cloud:
                    a.FoldL+=act*.58;a.FoldR+=act*.70;
                    a.Drift+=act*4*S(sec*1.8);
                    a.Roll+=act*4*S(sec*1.25);
                    break;
                case Scene.Snapshot:
                    double phase=m-f.LightAt;
                    double poseForLens=Frame.Arch(phase,-.13,-.051,.014,.106)*g;
                    double flash=E(phase,.009,.04,.11)*g;
                    double checkPhoto=Frame.Arch(phase,.063,.198,.32,.46)*g;
                    a.GazeX=Mix(a.GazeX,4*n,poseForLens);
                    a.GazeY=Mix(a.GazeY,2,poseForLens);
                    a.GazeX=Mix(a.GazeX,9*n,checkPhoto);
                    a.GazeY=Mix(a.GazeY,-5,checkPhoto);
                    a.Blush+=.56*poseForLens+.47*checkPhoto;
                    a.Stretch+=.019*poseForLens-.038*flash;
                    a.Smile+=flash;a.Lean+=n*2.4*checkPhoto;
                    a.Fringe-=n*1.15*flash;
                    break;
                case Scene.Drizzle:
                    double wet=Frame.Arch(m,.111,.241,.477,.642)*g;
                    double dry=Frame.Arch(m,.522,.68,.801,.942)*g;
                    double drops=wet*S(5.91*sec-.34);
                    a.FoldL*=1-.75*wet;a.FoldR*=1-.75*wet;
                    a.GazeY=Mix(a.GazeY,-7,wet+.61*dry);
                    a.Roll+=n*(3.3*wet-3.1*dry)+1.8*drops;
                    a.ArmL+=wet*31-9*drops;a.ArmR+=wet*31+9*drops;
                    a.Fan+=wet*6+dry*3;
                    a.TailL+=3.3*drops;a.TailR-=3.3*drops;
                    a.Blush+=.34*dry;a.Fringe+=drops*1.35;
                    break;
                case Scene.Fireflies:
                    double chase=7.8*act*S(sec*1.68);
                    a.Smile*=1-.91*act;
                    a.Lean+=1.5*x*act;a.Roll+=3.1*x*act;
                    a.ArmL+=act*(22-23*x)+chase;
                    a.ArmR+=act*(22+23*x)-chase;
                    a.Blush+=.36*act;
                    break;
                case Scene.Stage:
                    double count=sec*5.59;
                    a.Mic=Frame.Arch(m,.136,.263,.71,.84)*g;
                    a.Speak=Mix(a.Speak,.13+.48*S(2*count)+.11*S(3*count-.4),a.Mic);
                    a.Smile+=act*(.5-.5*C(count*.62));
                    a.Lean+=act*(n*2.5+3.4*S(count));
                    a.Roll+=3.0*act*S(count-.39);
                    a.Fan+=act*(5+3.4*C(2*count-.62));
                    a.Drift+=act*3.5*S(count-.77);
                    a.Blush+=act*.58;
                    Reach(-n,act*(47+18*S(count*.94)),act*2);
                    Reach(n,act*(7+6*C(2*count)),act*5);
                    break;
            }
        }

        // Independent clocks keep slow breathing, looking, hair settling and hands
        // from reaching their extremes together.
        void Idle(double tracking){
            double breath=f.Breath, roll=S(1.56*t)+.54*S(.78*t+.93);
            double x=f.X*tracking,y=f.Y*tracking;
            a.Stretch=.026*breath;
            a.Lean=1.0*S(t*.92-.41)+x*1.2;
            a.Roll=1.64*roll+x*4.8;
            a.X=5.6*x+2.1*S(1.56*t+.31);
            a.Y=4.0*y-3.25*breath;
            a.GazeX=9*x;a.GazeY=5.3*y;
            a.Fringe=.72*S(t*1.98-.5)-.09*a.Roll;
            a.Speak=.104*S(t*2.01+.52);
            a.Drift=2.22*S(t*1.56-.83)+1.08*S(t*2.27)+f.Hair*3.8;
            a.Fan=1.3+1.85*S(t*1.91-.92)+f.Warmth*.73;
            a.ArmL=1.4+2.1*S(t*1.91-.38);
            a.ArmR=1.12+1.8*S(t*1.91-.67);
            a.Blush=.22*f.Warmth;
        }
        void Nest(){
            Idle(1);
            if(w<=0)return;
            double n=side, v=f.Variation, q=Fx.Tau*u;
            double early=f.Ease(0,.145,.36), mid=f.Ease(.12,.43,.86);
            double late=f.Ease(.47,.72,.98), echo=f.Ease(.28,.53,.8);
            double sweep=S(q*2.0-.7), laugh=S(q*(v%2==0?3:4)-.74);
            double hit=Ramp(u,.085,.29), spring=hit+.12*early-.08*echo;
            switch(f.Cue){
                case Cue.Look:
                    double scan=n*(1-1.55*late);
                    a.GazeX=Mix(a.GazeX,scan*11.4,w);a.GazeY-=k*3;
                    a.X+=scan*k*9;LeanTo(scan*k*7.2);
                    a.Drift+=5.0*k*S(q-.8);a.Round+=.84*early*w;
                    Reach(-n,5*k,5*k);break;
                case Cue.Listen:
                    LeanTo(n*k*(12+3*S(q-.6)));
                    a.GazeX=Mix(a.GazeX,n*6.5,w);a.GazeY-=3.7*k;
                    a.Hush+=w;a.X+=n*k*7.4;
                    Reach(n,k*(55+19*hit+5*sweep),k*15);
                    Reach(-n,3*k,-4*k);a.BrowL-=8*k;a.BrowR-=9*k;break;
                case Cue.Hum:
                    LeanTo(n*k*(6*S(q*1.7)+4));a.Smile+=w;
                    a.Speak+=k*(.24+.56*S(3*q));a.Wide-=.17*w;
                    a.Y+=3.5*k*C(3*q);a.Drift+=3.3*k*S(1.7*q-.74);
                    Both((6+6*S(3*q-.3))*k,5*k);break;
                case Cue.Stretch:
                case Cue.Wake:
                    bool wake=f.Cue==Cue.Wake;
                    double open=Ramp(u,.12,.41);
                    a.Y+=k*(11-20*open);a.Stretch+=k*(-.066+.134*open);
                    LeanTo(n*k*(-5+8*late));
                    a.Sleep+=w*(1-open);a.Smile+=w*open;
                    a.Round+=w*early;a.Speak+=.42*mid*w;
                    Both(k*(59*open+12*mid),k*(17*open-4*early));
                    Reach(n,k*6*late,1.8*k);
                    if(wake){Wink(-n,w*.68*late);a.EyeSize+=.3*late*w;}
                    break;
                case Cue.Bashful:
                case Cue.Peek:
                    bool peek=f.Cue==Cue.Peek;
                    double cover=Ramp(u,.04,.29),peekOut=f.Ease(.37,.62,.9);
                    double mask=w*cover;
                    a.Y+=13*k*cover;a.Stretch-=.041*k*cover;
                    a.GazeX=Mix(a.GazeX,n*7,w);a.GazeY-=k*3.1;
                    LeanTo(n*k*(4+8*peekOut));a.Blush+=k*1.6;
                    a.Hush+=w;a.Smile+=w*(peek?1-peekOut:.93-.72*peekOut);
                    Hide(-n,0,mask*(peek?1:.79));
                    Hide(n,0,mask*(peek?1-.69*peekOut:.78-.21*peekOut));
                    Both(k*(12-32*cover),k*4*early);break;
                case Cue.Wink:
                    Wink(n,w);LeanTo(-n*k*11.7);
                    a.Blush+=k;a.Wide+=.15*w;a.Speak+=.22*k;
                    a.Lift+=k*11*mid;
                    Reach(n,(65+16*sweep)*k,13*k);
                    Reach(-n,2*k,4*k);break;
                case Cue.Ponder:case Cue.Think:
                    LeanTo(-n*k*(8+3*late));
                    a.GazeY=Mix(a.GazeY,-8,w);a.GazeX=Mix(a.GazeX,9*n,w);
                    a.Round+=w;a.Speak-=.33*w;
                    a.BrowL+=n*5*k;a.BrowR-=n*6*k;
                    Reach(n,k*79,k*12);Hide(-n,.52*w,0);break;
                case Cue.Wave:case Cue.Greet:
                    double wave=64+19*S(q*(v==2?3.0:2.5)-.9);
                    bool greet=f.Cue==Cue.Greet;
                    LeanTo(-n*k*(8+2*sweep));a.Smile+=w*(greet?1:.95*mid);
                    a.Speak+=k*(.16+.27*late);a.Blush+=k*.43;
                    Reach(n,k*wave,k*(14+3*S(q*2.5-1.42)));
                    Reach(-n,k*(greet?56+18*S(q*2.5-2):5),k*(greet?14:3));
                    a.Stretch+=k*.039*mid;break;
                case Cue.Yawn:
                    a.Sleep+=w;a.Round+=w;a.Speak+=w*(1.2*mid-.19);
                    a.GazeY-=k*4;a.Y+=k*(9-20*mid);
                    a.Stretch+=k*(.083*mid-.035);LeanTo(-n*k*(8+4*late));
                    Reach(-n,k*(16+62*mid),k*(10*mid));
                    Reach(n,10*k,6*k);break;
                case Cue.Balance:case Cue.Dizzy:case Cue.Shake:
                    bool dizzy=f.Cue==Cue.Dizzy, shake=f.Cue==Cue.Shake;
                    double count=dizzy?2.25:shake?2.7:1.3;
                    double rock=n*k*S(count*q-.6), lag=n*k*S(count*q-1.23);
                    a.Lean+=rock*(shake?2:8.4);a.Roll+=lag*(dizzy?13:shake?7:6);
                    a.X+=rock*(shake?13:6);a.Drift+=lag*(dizzy?8:5);
                    a.GazeX=Mix(a.GazeX,-9*rock,w);
                    a.Hush+=shake?w:0;a.Round+=shake?0:w;a.Sleep+=dizzy?w:.4*mid*w;
                    Both(k*(shake?11:40),k*7);a.ArmL+=rock*16;a.ArmR-=rock*16;
                    break;
                case Cue.Giggle:case Cue.Tickle:
                    bool tickle=f.Cue==Cue.Tickle;
                    a.Smile+=w;a.Blush+=k*1.2;
                    a.Stretch+=k*(.042*laugh-.016);a.Y+=k*(4-6*laugh);
                    LeanTo(n*k*(tickle?9*sweep:7+3*sweep));
                    a.Speak+=k*(.23+.42*laugh);a.Wide+=.13*w;
                    Both(k*(10+10*laugh),k*(6+4*S(q*3-1.22)));
                    if(tickle){a.Lift+=k*13*(1-laugh);a.ArmL+=11*k*sweep;a.ArmR-=11*k*sweep;}
                    else{a.FoldL=.65*w;a.FoldR=.65*w;}
                    break;
                case Cue.Curious:
                    LeanTo(n*k*(12+3*echo));
                    a.GazeX=Mix(a.GazeX,n*6,w);a.GazeY+=3*k;
                    a.X+=n*k*8;a.Y+=8*k;a.Zoom+=.068*k;
                    a.Round+=w;a.EyeSize+=.21*w;a.BrowL-=7*k;a.BrowR-=7*k;
                    Reach(-n,8*k,11*k);Reach(n,2*k,-4*k);break;
                case Cue.Doze:case Cue.Relax:
                    a.Sleep+=w;a.Hush+=w;
                    LeanTo(n*k*(8+8*mid-5*late));
                    a.Y+=k*(10+14*mid-8*late);a.Stretch-=k*(.053+.036*mid);
                    Hide(n,.82*w,0);Hide(-n,.5*w,0);a.Gather+=w*.65;break;
                case Cue.Surprise:case Cue.Boop:
                    bool pop=f.Cue==Cue.Surprise;
                    double surprise=f.Ease(.07,.36,.88);
                    a.Stretch+=k*(.103*surprise-.088*early);
                    a.Y+=k*(12*early-9*surprise);a.Round+=w;a.EyeSize+=.38*k*surprise;
                    a.Speak+=k*(.3*surprise-.22*late);a.Blush+=1.18*k;
                    if(!pop){a.LidL+=w*early;a.LidR+=w*early;a.Hush+=late*w;}
                    LeanTo(-n*k*(pop?8:5)*mid);
                    a.Lift+=k*(pop?42:13)*Arc(u,.13,.67);
                    Both(k*((pop?74:38)*surprise+5*late),k*(14*surprise+8*echo));break;
                case Cue.Play:case Cue.Catch:
                    bool toss=f.Cue==Cue.Catch;
                    a.Bun=w;a.Toss=toss?w*Arc(u,.2,.64):0;
                    a.TossSide=n;a.Gather=w;
                    a.FoldL=a.FoldR=w*(.88-.72*a.Toss);
                    a.Smile+=w*(toss?late:mid*.97);a.Blush+=k*.84;
                    a.Hush+=w*(1-a.Toss);a.Round+=a.Toss;
                    a.GazeY=Mix(a.GazeY,5-12*a.Toss,w);
                    a.GazeX=Mix(a.GazeX,9*n*a.Toss,w);
                    LeanTo(n*k*(4.1*S(q*1.25)+7*a.Toss));
                    a.Y+=k*(8-13*a.Toss);Both(k*(-15+51*a.Toss),0);break;
                case Cue.Nuzzle:
                    a.Smile+=w;a.Hush+=w;a.Blush+=k*1.24;
                    LeanTo(n*k*(10+4.1*sweep));
                    a.X+=n*k*(10+4*sweep);a.Y+=k*(9+4*C(q*2));
                    a.Zoom+=.045*w;a.Stretch-=k*.044;
                    Hide(n,.84*w,0);Hide(-n,.42*w,0);
                    a.Gather+=w*.92;break;
                case Cue.Tug:
                    a.X+=n*k*(16*mid-9*late);LeanTo(n*k*(10*mid-8*late));
                    a.GazeX=Mix(a.GazeX,11*n,w);a.Round+=w;
                    a.Sleep+=early*w;Wink(n,echo*w);
                    Reach(n,34*k*spring,k*(20*hit+5*mid-12*late));
                    Reach(-n,12*k,3*k);a.Drift-=n*k*6.8*late;break;
                case Cue.Bounce:case Cue.Encore:case Cue.Hop:
                    bool proud=f.Cue==Cue.Encore;
                    double jump=Arc(u,.095,.52)+.63*Arc(u,.535,.88);
                    double load=early*.83+echo+f.Ease(.78,.89,.99);
                    a.Lift+=k*jump*(proud?60:74);a.Stretch+=k*(.066*jump-.082*load);
                    LeanTo(n*k*(8*S(q*1.4)+2));a.Smile+=w;
                    a.Speak+=k*.37*jump;a.Blush+=k*.67;
                    Both(k*((proud?32:17)+jump*43),k*(4+14*jump));
                    a.Drift+=n*k*2.8*S(2*q-1.2);break;
                case Cue.Land:
                    a.Sleep+=w*(1-hit);a.Smile+=w*hit;
                    a.Stretch-=.048*k*early;LeanTo(n*k*5.5*late);
                    Both(k*(10+8*sweep),k*(8+7*early-5*echo));break;
            }
        }

        void Read() {
            Idle(f.Paused?.72:.22);
            double q=Fx.Tau*u,n=side;
            double scan=Cycle(.36*t+.06*S(t*.62));
            double line=Ramp(scan,0,.84)-Ramp(scan,.85,1);
            double turn=Ramp(Cycle(t/11.4+.16),.905,.996);
            a.Page=turn;
            a.Scan=line;
            a.BookY=-3.1*f.Breath;
            a.BookTilt=1.4*S(t*.95);
            a.ArmL=-13.5+.76*S(t*1.21);a.ArmR=-12.8-.64*S(t*1.21);
            a.Hush=1;
            if(f.Paused) {
                a.ArmL-=9.1;a.ArmR-=10.1;
                a.Roll+=6.1+.8*S(t*1.13);
                a.Stretch-=.044;a.Smile=.89+.11*S(t*1.31);
                a.FoldL=.62;a.FoldR=.62;
                a.BookY+=16;a.BookTilt+=2;
            }else{
                a.GazeX+=(line-.5)*14;a.GazeY+=5;
                a.Roll+=(line-.5)*5;
                a.Y+=6.1+1.5*S(t*2.3);
                a.Stretch-=.026;a.Fan-=1.4;
                a.Blush+=.33;
                if(turn>0)a.BookY-=3.1*S(Math.PI*turn);
            }
            if(w<=0)return;
            switch(f.Cue){
                case Cue.Busy:
                    a.Page=Ramp(u,.22,.63);
                    a.BookTilt+=k*(2.6*S(q*1.5-.7));
                    a.BookY-=k*(7+3*S(q*2));
                    a.GazeX=Mix(a.GazeX,9*S(q-.71),w);
                    a.Roll+=5*k*S(q-.96);
                    a.Y+=3*k*C(q*2);
                    Reach(1,1.4*k,6*k*S(q));break;
                case Cue.Think:case Cue.Ponder:
                    LeanTo(n*k*9.1);
                    a.GazeX=Mix(a.GazeX,9*n,w);a.GazeY=Mix(a.GazeY,-8,w);
                    a.Hush-=w;a.Round+=w;a.Speak-=.29*k;
                    a.BrowL-=n*4*k;a.BrowR+=n*4*k;
                    a.BookY+=4*k;a.BookTilt-=n*3*k;
                    Reach(n,0,10*k);break;
                case Cue.Pause:case Cue.Yawn:
                    bool yawn=f.Cue==Cue.Yawn;
                    double inhale=f.Ease(.12,.47,.86);
                    a.Sleep+=w;
                    if(yawn){a.Hush-=w;a.Round+=w;a.Speak+=.92*inhale*w;}
                    LeanTo(n*k*7.8);
                    a.Stretch+=k*(.084*inhale-.04);a.Y-=k*(11*inhale);
                    a.BookY+=5*k*inhale;a.Fan+=6*k*inhale;break;
                case Cue.Hum:
                    a.Hush-=w;a.Smile+=w;a.Speak+=.33*k*S(3*q);
                    LeanTo(n*k*6*S(1.3*q));a.BookTilt+=3*k*S(1.3*q-.63);
                    a.Fan+=k*(4+2*S(q*2));break;
                case Cue.Listen:case Cue.Stretch:
                    bool stretch=f.Cue==Cue.Stretch;
                    LeanTo(n*k*(stretch?5:12));a.GazeY-=7*k;
                    a.GazeX=Mix(a.GazeX,8*n,w);
                    a.BookTilt-=n*k*3;
                    if(stretch){a.Stretch+=.084*k;a.Smile+=w;a.Fan+=k*18;}
                    else{Reach(n,0,15*k);Reach(-n,0,4*k);}
                    break;
                case Cue.Wink:case Cue.Greet:
                    a.Hush-=w;a.GazeY-=k*5;LeanTo(-n*k*7.3);
                    if(f.Cue==Cue.Wink)Wink(n,w);else a.Smile+=w;
                    Reach(n,k*(76+17*S(2.4*q)),k*(14+3*S(2.4*q-.6)));
                    a.BookTilt+=n*k*6;a.BookY+=4*k;break;
                case Cue.Nuzzle:case Cue.Boop:
                    a.Blush+=k; a.Smile+=w;LeanTo(n*k*9);
                    a.Y+=5.2*k;a.BookY-=5*k;
                    a.GazeY-=6*k; a.Fan+=6*k;
                    a.Hush-=w;break;
            }
        }

        void Nap() {
            double breath=.48*f.Breath+.52*(.5-.5*C(1.47*t));
            double q=Fx.Tau*u,n=side;
            a.Sleep=1;a.Hush=1;a.Blush=.75;
            a.Lean=2.8+.89*S(t*.74-.4);
            a.Roll=12.1+1.52*S(t*1.47-.77);
            a.X=10+1.6*S(t*.74);
            a.Y=21-5.4*breath;
            a.Stretch=-.096+.041*breath;
            a.Fringe=-1+S(t*1.47-.65);
            a.GazeY=-1.5;
            a.FoldL=.68+.012*S(t*1.48-.92);
            a.FoldR=.89+.021*S(t*1.48-.55);
            a.Gather=.92+.045*breath;
            a.ArmL=-13;a.ArmR=-11;a.Drift=1.2*S(t*1.27);
            if(w<=0)return;
            switch(f.Cue){
                case Cue.Dream:
                    a.Sleep-=w;a.Smile+=w;
                    a.Hush-=w;a.Wide-=.31*w;a.Speak+=.21*k*S(2*q);
                    a.Roll+=k*(2+3*S(q*1.6));
                    a.Y+=3*k*S(q*2);
                    a.FoldL-=.14*k*(1+S(q));
                    a.Blush+=.42*k;break;
                case Cue.Snore:
                    double inflate=Ramp(u,.03,.65)*(1-Ramp(u,.65,.8));
                    a.Hush-=w;a.Round+=w;a.Speak+=w*(.36*inflate-.29);
                    a.Snore=inflate*w;
                    a.Stretch+=k*(.05*inflate-.015);
                    a.Roll-=3.5*k*inflate;a.Y-=7*k*inflate;break;
                case Cue.Relax:case Cue.Doze:
                    LeanTo(-k*(4.6+7*f.Ease(.18,.5,.89)));
                    a.X-=13*k;a.Y+=5*k;a.Stretch-=.02*k;
                    a.FoldL+=k*.19;a.FoldR-=k*.25;break;
                case Cue.Float:
                    a.Lift+=k*(13+8*S(q-.77));a.Roll-=k*5;
                    a.FoldL-=.51*k;a.FoldR-=.67*k;
                    a.Drift+=6*n*k*S(q);
                    a.Gather-=.39*k;break;
                case Cue.Flick:
                    double flick=k*f.Ease(.11,.39,.73);
                    Hide(n,-.75*flick,0);
                    Reach(n,11*flick,18*flick);
                    a.Roll+=n*k*2.2*S(2*q-.9);
                    a.Fringe+=3.3*k*S(2*q-1.1);break;
            }
        }

        void Carry() {
            double speed=Fx.Unit(f.DragSpeed);
            double lag=f.Lag-f.Swing;
            double pulse=S(t*4.7),n=side,q=u*Fx.Tau;
            // The loop itself stays under the pointer. Only the suspended links,
            // doll and the hair trailing behind them receive the pendulum angle.
            a.Lean=Fx.Clamp(lag*.135,-3.2,3.2);
            a.Y=1.2*S(t*2.77);a.GazeX=f.X*6;a.GazeY=-3+3*f.Y;
            a.Fan=2.8+1.6*S(t*2.21)+6.2*speed;
            a.Drift=Fx.Clamp(.34*lag+.19*f.Lag,-8.5,8.5)+2*S(t*2.6-.63);
            a.ArmL=6+16*speed+5*pulse+a.Drift*.79;
            a.ArmR=6+16*speed-4*pulse-a.Drift*.79;
            a.EyeSize=.1*speed;
            a.Round=Ramp(speed,.15,.66);
            a.Speak=.16*S(t*3.13);
            a.Fringe=Fx.Clamp(-lag*.13,-3.6,3.6);
            a.Blush=.32+.34*speed;
            if(w<=0)return;
            switch(f.Cue){
                case Cue.Surprise:
                    a.EyeSize+=k*.39;a.Round+=w;a.Speak+=.27*k;
                    Both(k*37,4*k);break;
                case Cue.Dizzy:
                    a.Sleep+=w;a.Round+=w;
                    a.Lean+=n*k*4*S(2*q);
                    a.Drift+=n*k*5.6*S(2*q-.87);
                    Both(k*(19+9*S(q*3)),2*k);break;
                case Cue.Flick:
                    Reach(n,k*(61+13*S(q*2.2)),k*8);
                    Wink(-n,w);a.Round*=1-w;break;
                case Cue.Balance:
                    a.Round+=w;a.GazeY-=4*k;
                    Both(k*31,3*k);Reach(n,19*k,1*k);
                    a.ArmL+=18*k*S(q);a.ArmR-=17*k*S(q);break;
                case Cue.Shake:
                    a.Lean+=3*n*k*S(q*2.8);
                    a.Drift+=5*n*k*S(q*2.8-.74);
                    a.Hush+=w;a.Round*=1-w;
                    Both(k*13,1.3*k);break;
                case Cue.Float:
                    a.Smile+=w;a.Round*=1-w;a.Blush+=.6*k;
                    Both(k*(46+8*S(q)),k*7);break;
            }
        }

        // A supported rock. The lap and both hands stay planted throughout.
        // The hips lead, followed by the head and then the ends of the twin tails.
        void Rock(){
            double v=f.Beat,e=.75+.25*Fx.Unit(f.Energy);
            double s=S(v), swing=s*(1+.135*C(v)*C(v));
            double accent=.5-.5*C(2*v-.27);
            double down=.5-.5*C(2*v-.53);
            double lag=S(v-.17)*s*s+.6*s*C(v)*C(v);
            double phrase=.5+.5*S(.47*v-.7);
            double big=0,tilt=0;
            a.Blush=.38+.23*phrase;
            a.Speak=-.14+.21*accent+.14*S(.5*v);
            a.GazeX=3.1*S(v+.21)+3.4*f.X;
            a.GazeY=-.8+1.25*down+2.9*f.Y;
            a.Wide=.06+.09*phrase;
            if(w>0)switch(f.Cue){
                case Cue.Solo: case Cue.Play:
                    a.Speak+=k*(.27+.35*S(2*v-.23));
                    a.Round=w*(f.Cue==Cue.Solo?.94:.3);
                    a.Smile=w*f.Ease(.25,.46,.79);break;
                case Cue.Wave: case Cue.Salute:
                    Wink(side,w);tilt=side*.9*w;a.Blush+=.36*w;break;
                case Cue.Shine: case Cue.Encore:
                    a.Smile=w;a.Blush+=.36*w;a.Speak+=.22*accent*w;big=.5*w;break;
                case Cue.Hop: case Cue.Spin:
                    big=w;a.Smile=w*accent;break;
                case Cue.Sway:
                    a.Hush=w;a.Sleep=w*Frame.Arch(u,.08,.27,.64,.92);break;
            }
            a.Lean=e*(6.5+.79*big+.48*phrase)*swing;
            a.Roll=e*((6.95+big)*lag+1.55*s)+tilt;
            a.Stretch=e*(.023-(.055+.015*big)*down)+f.Breath*.008;
            a.Y=e*(3.1*down-.85);
            a.Fringe=-1.63*S(v-.43)+.5*S(2*v-.6);
            a.Drift=e*(7.7*C(v-.53)+1.8*S(v-.76))+1.4*f.Hair;
            a.Fan=e*(2.5+4*(.5+.5*C(2*v-.6))+1.5*big);
        }

        static readonly Geometry DancerTop=Shape("M78 -5 H195 L185 32 L188 42 Q200 84 206 109 L221 138 L176 176 L157 159 L141 168 L121 158 L109 176 L59 138 L70 113 L77 87 L89.5 42 L89 31 Z");
        static readonly Geometry DancerLap=Shape("M4 165 L19 155 Q37 137 63 138 H211 Q239 137 256 155 L270 165 V210 H4 Z");
        static readonly Geometry BackL=Shape("M-4 14 H86 L95 41 L82 83 L75 107 L44 141 L37 143 L5 117 L-4 117 Z");
        static readonly Geometry BackR=Shape("M185 15 H280 V117 H267 L236 143 L231 141 L203 106 L192 63 L183 40 Z");
        void Brace(bool left){
            double n=left?-1:1,x=left?LeftX:RightX;
            // Map the sleeve seam to its shoulder and the cuff to a fixed point
            // hidden behind the knee. No skin or duplicate palm peeks out.
            double ax=BodyBaseX+(429+x-BodyBaseX)*(1-.2*a.Stretch);
            double ay=BodyBaseY+(908+ShoulderY-BodyBaseY)*(1+a.Stretch);
            double c=C(a.Lean*Rad),sn=S(a.Lean*Rad);
            double sx=566+(ax-566)*c-(ay-1050)*sn,sy=1050+(ax-566)*sn+(ay-1050)*c;
            double dx=566+n*87-sx,dy=1070-sy;
            double vx=n*66,vy=87,source=vx*vx+vy*vy;
            double factor=1/Math.Sqrt(source*(dx*dx+dy*dy));
            double m11=vx*dx/source+vy*dy*factor,m12=vx*dy/source-vy*dx*factor;
            double m21=vy*dx/source-vx*dy*factor,m22=vy*dy/source+vx*dx*factor;
            d.PushTransform(new MatrixTransform(m11,m12,m21,m22,sx-x*m11-ShoulderY*m21,sy-x*m12-ShoulderY*m22));
            BodyPiece(left?BackL:BackR);Pop();
        }
        void RockBody(){
            Turn(-a.Lean,566,1050);
            Brace(true);Brace(false);
            Move(429,908);BodyPiece(DancerLap);
            // Cover the original shirt hem under the new pivoted one.
            Path("M62 138 H212 L174 178 H103 Z",suit==null?Cuff:suit.Dark);
            Pop(2);
            Torso(); BodyPiece(DancerTop);Pop(2);
        }

        void Rhythm(){
            double v=f.Beat, q=Fx.Tau*u,n=side;
            bool cheer=pose==Pose.Cheer;
            double e=.55+.45*Fx.Unit(f.Energy);
            double left=.5-.5*C(v+.17*S(2*v)),right=1-left;
            double down=.5+.5*C(2*v);
            double sway=e*S(v-.21),follow=e*S(v-.85);
            double kick=Fx.Unit(.63*Math.Pow(down,4)+.37*f.BeatHit);
            a.Lean=3.0*sway;a.Roll=5.1*e*S(v+.09)+f.X*2;
            a.X=4.3*sway;a.Y=e*(5.1*C(2*v-.2)-1.3);
            a.Stretch=e*(.019-.053*down);
            a.GazeX=4*follow+f.X*4;a.GazeY=1+3.1*down+2*f.Y;
            a.Fan=(4+6.8*(.5+.5*C(2*v-.7)))*e;
            a.Drift=5.4*follow+2*f.Hair;
            a.Fringe=-1.29*sway+.81*S(2*v-.79);
            a.Speak=e*(.35*S(2*v+.34)+.12);a.Blush=.48+e*.31;
            a.DrumHit=kick;
            a.MalletL=(.69+.36*e)*Math.Pow(left,.69);
            a.MalletR=(.69+.36*e)*Math.Pow(right,.69);
            if(cheer){
                double flourish=Ramp(f.Party,1.95,2.41)*(1-Ramp(f.Party,2.95,3.5));
                a.Smile=1;a.Speak+=.19;a.Accent=flourish;
                a.Fan+=5+4*flourish;
                a.Lift+=11+13*flourish;
            }
            if(w>0){
                switch(f.Cue){
                    case Cue.Solo:case Cue.Play:
                        double fast=.5-.5*C(2*v-.48);
                        double target=f.Cue==Cue.Play?fast:1-fast;
                        a.MalletL=Mix(a.MalletL,fast,w);
                        a.MalletR=Mix(a.MalletR,target,w);
                        a.DrumHit=Mix(kick,Math.Pow(.5+.5*C((f.Cue==Cue.Play?2:4)*v-.75),3),w);
                        a.Smile+=w;a.Y+=4*k*C(4*v-.35);
                        a.Drift+=k*4*S(2*v+.2);a.Fan+=3*k;break;
                    case Cue.Hop:case Cue.Encore:
                        double jump=Arc(u,.125,.62)+.64*Arc(u,.63,.91);
                        a.Lift+=58*k*jump;
                        a.Stretch+=k*(.065*jump-.053*f.Ease(.02,.12,.25));
                        a.Smile+=w;a.Fan+=8*k*jump;
                        a.Accent+=k*jump*(f.Cue==Cue.Encore?1:.48);break;
                    case Cue.Sway:case Cue.Spin:
                        double motion=n*k*S(q*(f.Cue==Cue.Spin?2:1.1));
                        a.Lean+=5*motion;a.Roll+=6*motion;
                        a.X+=12*motion;a.GazeX+=7*motion;
                        a.Drift+=5*k*S(q*1.5-.55);a.Smile+=w;
                        if(f.Cue==Cue.Spin)a.Accent+=w*.54;
                        break;
                    case Cue.Wave:case Cue.Salute:
                        double raise=k*(f.Cue==Cue.Salute?1.31:1.18+.21*S(q*2.4));
                        if(n<0)a.MalletL+=raise;else a.MalletR+=raise;
                        Wink(n,w);LeanTo(-n*k*8);
                        Reach(n,0,9*k);break;
                    case Cue.Shine:
                        a.Smile+=w;a.Accent+=w;
                        a.Fan+=8*k;a.Stretch+=.056*k;a.Speak+=.22*k;
                        break;
                }
            }
            a.Accent=Fx.Unit(a.Accent);
            a.MalletL=Mix(a.MalletL,2.42,a.Accent);
            a.MalletR=Mix(a.MalletR,2.42,a.Accent);
            a.ArmL=4+21*a.MalletL;a.ArmR=4+21*a.MalletR;
        }
        // Rendering. The native, uncut layer is used directly for the menu icon.
        // The animated version pivots copies clipped along the original sleeve ink.
        static readonly Geometry Shirt=Shape("M78 -5 H195 L185 32 L188 42 Q200 84 206 109 L221 137 L222 140 Q242 140 255 153 L270 164 V209 H4 V165 L17 159 Q26 146 43 142 L59 136 L70 113 L77 87 L89.5 42 L89 31 Z");
        static readonly Geometry SleeveL=Shape("M-4 14 H86 L95 41 L82 83 L75 107 L46 139 Q32 144 20 156 L-4 160 Z");
        static readonly Geometry SleeveR=Shape("M185 15 H280 V157 L256 154 Q244 146 232 144 L203 106 L192 63 L183 40 Z");
        static readonly Geometry PalmL=Shape("M-4 110 L38 143 Q27 149 20 157 L-4 166 Z");
        static readonly Geometry PalmR=Shape("M234 144 L280 108 V164 L254 156 Q244 146 234 144 Z");
        const double LeftX=90,RightX=185,ShoulderY=43;
        void BodyPiece(Geometry clip){
            d.PushClip(clip);
            if(suit==null)Sprite(12018,0,0,274,202);
            else Layer(PlushLayer.Outfit);
            Pop();
        }
        void Arm(bool left,bool palm){
            double angle=left?a.ArmL:-a.ArmR;
            Turn(angle,left?LeftX:RightX,ShoulderY);
            if(palm){
                BodyPiece(left?PalmL:PalmR);
            }else{
                BodyPiece(left?SleeveL:SleeveR);
            }
            Pop();
        }
        // A palm can stay on a moving cup or pencil when the sleeve folds at
        // its elbow. Both lengths are measured on layer 18, in shirt space.
        static readonly Geometry UpperL=Shape("M-4 14 H86 L95 41 L82 83 L74 106 L67 113 L26 81 Z");
        static readonly Geometry UpperR=Shape("M185 15 H280 V77 L248 81 L208 112 L204 106 L192 63 L183 40 Z");
        static readonly Geometry LowerL=Shape("M26 80 L67 112 L45 139 Q32 142 19 155 L-4 160 L-4 90 Z");
        static readonly Geometry LowerR=Shape("M208 111 L248 80 L280 89 V157 L256 154 Q244 143 230 140 Z");
        static readonly Brush Cuff=ColorBrush("#3A3E46");
        struct Sleeve {
            public double elbowX,elbowY,upper,lower;
        }
        Sleeve leftPose,rightPose;
        Sleeve Solve(bool left){
            Point aim=left?a.PawL:a.PawR;
            double n=left?1:-1,sx=left?LeftX:RightX;
            // Reach from the current idle pose, including its slight arm swing.
            double rest=Rad*(left?a.ArmL:-a.ArmR);
            double dx=Mix(-70*n*C(rest)-95*S(rest),aim.X-sx,a.Grip);
            double dy=Mix(-70*n*S(rest)+95*C(rest),aim.Y-ShoulderY,a.Grip);
            double l1=Math.Sqrt(42*42+55*55),l2=Math.Sqrt(28*28+40*40);
            double range=Fx.Clamp(Math.Sqrt(dx*dx+dy*dy),l1-l2+.01,l1+l2-.01);
            double shoulder=Math.Atan2(dy,dx)+n*Math.Acos(Fx.Clamp((range*range+l1*l1-l2*l2)/(2*range*l1),-1,1));
            double x=l1*C(shoulder),y=l1*S(shoulder);
            return new Sleeve{elbowX=sx+x,elbowY=ShoulderY+y,
                upper=(shoulder-Math.Atan2(55,-42*n))/Rad,
                lower=(Math.Atan2(dy-y,dx-x)-Math.Atan2(40,-28*n))/Rad};
        }
        void Upper(bool left,Sleeve pose){
            Dot(pose.elbowX,pose.elbowY,20,SleeveInk,suit==null?Brushes.Black:suit.InkColor,4.4);
            Turn(pose.upper,left?LeftX:RightX,ShoulderY);
            BodyPiece(left?UpperL:UpperR);Pop();
        }
        void Lower(bool left,Sleeve pose){
            double ex=left?LeftX-42:RightX+42;
            if(a.Grip<.17)Alpha(Ramp(a.Grip,.004,.17));
            Dot(pose.elbowX,pose.elbowY,20,SleeveInk,suit==null?Brushes.Black:suit.InkColor,4.4);
            if(a.Grip<.17)Pop();
            Move(pose.elbowX-ex,pose.elbowY-98);
            Turn(pose.lower,ex,98);
            BodyPiece(left?LowerL:LowerR);Pop(2);
        }
        void Torso(){
            Scale(1-.20*a.Stretch,1+a.Stretch,BodyBaseX,BodyBaseY);
            Move(429,908);
        }
        void Body(){
            if(f.Plain){
                if(suit==null)Part(12018);
                else {Move(429,908);Layer(PlushLayer.Outfit);Pop();}
                return;
            }
            if(pose==Pose.Dance){RockBody();return;}
            Torso();
            if(a.Grip>.001){
                leftPose=Solve(true);rightPose=Solve(false);
                Upper(true,leftPose);Upper(false,rightPose);
            }else{Arm(true,false);Arm(false,false);}
            BodyPiece(Shirt);
            if(pose==Pose.Focus){
                Book();
                Arm(true,true);Arm(false,true);
            }
            if(rhythm){
                Drum();
                Mallet(true);Mallet(false);
                Arm(true,true);Arm(false,true);
            }
            Pop(2);
        }

        void Head(){
            Move(-.20*a.Stretch*(NeckX-BodyBaseX),a.Stretch*(NeckY-BodyBaseY));
            Turn(a.Roll,NeckX,NeckY);
            Scale(1+a.Zoom,1+a.Zoom,NeckX,NeckY);
        }
        void DrawPieces(){
            Head();
            Tail(true,0);Tail(false,0);
            if(performance!=null){Tail(true,1);Tail(false,1);}
            RearHair();Pop(3);
            Body();
            if(performance==null){
                Head();
                Tail(true,1);Tail(false,1);
                Pop(3);
            }
            if(a.Bun>.001)Sweet();
            Head();
            EmbroideredHead();
            Tail(true,2);Tail(false,2);
            if(pose==Pose.Sleep&&f.Hat&&suit==null){
                Turn(-8+1.44*S(1.47*t-.78),599,744);
                Sprite(25035,548,602,141,166);Pop();
            }
            if(a.Snore>.02)Bubble();
            Pop(3);
            if(performance!=null){
                Torso();
                performance.Props();
                if(a.Grip>.001){Lower(true,leftPose);Lower(false,rightPose);}
                Pop(2);
            }
        }

        // Each lock hinges through the 100-pixel-wide section. Connect the
        // exposed edges along their original tangents, trimming the overlap on
        // the inside of the bend so that its black line does not end mid-lock.
        static readonly Geometry RootClipL=Shape("M280 685 H850 V921 H373 V906 H280 Z");
        static readonly Geometry RootClipR=Shape("M280 685 H850 V906 H755 V921 H280 Z");
        static readonly Brush HairFill=ColorBrush("#37C8D4");
        static Geometry FoldClip(bool left,double radians){
            double overlap=Math.Max(0,(left?37:34)*Math.Tan(.50*Math.Abs(radians))-3);
            double edge=left?421:707,outer=left?280:850,inner=left?465:665;
            double cut=left?373:755;
            var shape=new StreamGeometry();
            using(var g=shape.Open()){
                g.BeginFigure(new Point(outer,934),true,true);
                g.LineTo(new Point(cut,934),false,false);
                g.LineTo(new Point(cut,919),false,false);
                g.LineTo(new Point(edge,919),false,false);
                g.LineTo(new Point(edge,919+overlap),false,false);
                g.LineTo(new Point(inner,919+overlap),false,false);
                g.LineTo(new Point(inner,1110),false,false);
                g.LineTo(new Point(outer,1110),false,false);
            }
            shape.Freeze();return shape;
        }
        void Bridge(bool left,double hx,double hy,double radians){
            double edge=left?-48:48.4,slope=left?-.34:.36;
            double h=10+64*Math.Tan(.25*Math.Abs(radians));
            double c=C(radians),s=S(radians);
            double p=edge-15*slope,q=edge+15*slope;
            Dot(hx,hy,43.5,FoldColor);
            var bridge=new StreamGeometry();
            using(var g=bridge.Open()){
                g.BeginFigure(new Point(hx,hy),true,true);
                g.LineTo(new Point(hx+p*.63,hy-20),false,false);
                g.LineTo(new Point(hx+p,hy-15),false,false);
                g.BezierTo(new Point(hx+p+slope*h,hy-15+h),
                    new Point(hx+c*(q-slope*h)-s*(15-h),hy+s*(q-slope*h)+c*(15-h)),
                    new Point(hx+c*q-s*15,hy+s*q+c*15),true,false);
                g.LineTo(new Point(hx+c*q*.63-s*20,hy+s*q*.63+c*20),false,false);
                g.LineTo(new Point(hx,hy),false,false);
            }
            bridge.Freeze();d.DrawGeometry(FoldColor,Stroke(suit==null?Brushes.Black:suit.InkColor,4.8),bridge);
        }
        void Tail(bool left,int layer){
            double fold=left?a.FoldL:a.FoldR;
            double hide=left?a.CurtainL:a.CurtainR;
            double engage=Math.Max(fold,hide);
            int target=hide>fold?2:1;
            bool folded=engage>.145;
            if(layer!=0&&(!folded||layer!=target))return;
            double x=left?443:692,y=left?773:780;
            double hx=left?400:728,hy=920,sign=left?1:-1;
            double anticipation=S(Math.PI*Fx.Unit(engage/.4));
            double weight=Ramp(engage,.145,1);
            double fan=a.Fan+(left?a.TailL:a.TailR);
            double open=fan+7*anticipation;
            double close=target==2?116:72+2.5*a.Gather;
            double steering=a.Drift-.85*a.Roll-.41*a.Lean;
            double angle=Mix(sign*open+steering,sign*(target==2?9:2)-.61*(a.Roll+a.Lean),weight);
            double limitComp=a.Roll+a.Lean;
            double limit=17;
            if(pose!=Pose.Drag){
                double yaw=Rad*limitComp;
                double spine=(155+162*a.Stretch)*S(a.Lean*Rad)+a.Push-1;
                double root=spine+((x-NeckX)*C(yaw)-(y-NeckY)*S(yaw))*(1+a.Zoom);
                double runway=(366+sign*root)/(1+a.Zoom);
                limit=Math.Min(25,Math.Asin(Fx.Clamp(runway/331,.22,.99))/Rad-21.8);
            }
            if(left)angle=Math.Min(angle,limit-limitComp);
            else angle=Math.Max(angle,-limit-limitComp);
            double reach=(x-NeckX)*S(limitComp*Rad)-162*a.Stretch+a.Zoom*146;
            double length=1-Fx.Clamp((reach-11)/297,0,.21)*(1-.34*weight);
            int key=left?12010:12006;
            double radians=-sign*weight*close*Rad;
            Turn(angle,x,y);
            Scale(1,length,x,y);
            if(!folded)HairCell(key);
            else if(layer==0){
                Bridge(left,hx,hy,radians);
                d.PushClip(left?RootClipL:RootClipR);HairCell(key);Pop();
            }else{
                Turn(-sign*weight*close,hx,hy);
                d.PushClip(FoldClip(left,radians));HairCell(key);Pop(2);
            }
            Pop(2);
        }

        void Face(){
            Move(a.GazeX,a.GazeY);
            double blush=Fx.Clamp(a.Blush,0,1.4);
            Offset(12201,0,a.BrowL-3*Fx.Unit(a.Smile));
            Offset(12202,0,a.BrowR-3*Fx.Unit(a.Smile));
            Stretch(12205,0,blush,1+.42*blush,1+.23*blush);
            Stretch(12206,0,blush,1+.42*blush,1+.23*blush);
            Eye(true);Eye(false);
            Mouth();Pop();
        }
        // The two tiny embroidered eyes on #12 sit at (514,879) and (620,880).
        // Close each eye around its own centre. Only one silhouette is drawn,
        // even while a blink is crossing a smile or a wink.
        static readonly Pen LidThread=Stroke(Brushes.Black,5.45);
        void Eye(bool left){
            double smile=Fx.Unit(Math.Max(a.Smile,left?a.LidL:a.LidR));
            double nap=Fx.Unit(a.Sleep);
            double blink=f.Plain?0:Fx.Unit(f.Blink);
            double shut=Math.Max(blink,Ramp(Math.Max(nap,smile),0,.575));
            double size=a.EyeSize*(1-shut),dx=a.GazeX*.13,dy=3*shut;
            if(shut<.982){
                Stretch(left?12203:12204,dx,dy,1+.135*shut+size,
                    (1-.866*shut)*(1+.49*size));
                return;
            }
            double up=Ramp(smile,.535,.91),down=Ramp(nap,.535,.91);
            // Blends between sleepy and smiling poses must not add their widths.
            double mix=Math.Max(1,up+down);up/=mix;down/=mix;
            double bend=5.25*up-3.75*down;
            double span=6.1+3.5*up+2.65*down;
            double x=(left?514:620)+dx,y=(left?879:880)+dy-3.25*up-1.2*down;
            var lid=new StreamGeometry();
            using(var g=lid.Open()){
                g.BeginFigure(new Point(x-span,y+.5*bend),false,false);
                g.QuadraticBezierTo(new Point(x,y-1.5*bend),new Point(x+span,y+.5*bend),true,true);
            }
            lid.Freeze();
            d.DrawGeometry(null,LidThread,lid);
        }
        void Mouth(){
            // Swap the source cel at its narrowest point. A long opacity blend
            // gives a double outline, especially in an expressive close-up.
            double line=Ramp(a.Hush,.09,.84),round=Ramp(a.Round,.09,.84);
            double y=922.5-2.7*Fx.Unit(a.Smile);
            double mouth=Fx.Clamp(1+a.Speak,.39,2.05);
            if(line>=.50){
                double height=Mix(6.9,9.5,Ramp(line,.50,1));
                Sprite(1067,551,920.8-height/2,33,height);
            }else if(round>=.50){
                double lift=Ramp(round,.50,1)*(1-Ramp(line,0,.50));
                double width=Mix(26,(22+9*(mouth-1))*(1+a.Wide),lift),height=Mix(8.1,20*mouth,lift);
                Sprite(1065,567-width/2,Math.Min(y-height/2,939-height-a.GazeY),width,height);
            }else{
                double squash=Ramp(Math.Max(line,round),.01,.50);
                double width=Mix(1+a.Wide,(line>=round?.69:.55),squash);
                double height=Mix(.38+.62*mouth,.286,squash);
                Stretch(12207,0,y-922.5-squash,width,height);
            }
        }
        static readonly Geometry MetalLoop=Shape("M428 493 H602 V664 H428 Z");
        static readonly Geometry Links=Shape("M508 662 H528 V680 L524 768 H486 L508 680 Z");
        void DrawLoop(){
            if(suit!=null){StyledRing();return;}
            detail=sampling*LoopScale;
            Move(0,-192.78);Size(LoopScale);Move(-515,-581);
            d.PushClip(MetalLoop);Part(20003);Pop();
            Turn(f.Swing,515,661);
            d.PushClip(Links);Part(20003);
            Pop(5);
        }

        static readonly Brush InkLine=ColorBrush("#081015"),Charcoal=ColorBrush("#353E49"),
            Cyan=ColorBrush("#39C7D0"), Sea=ColorBrush("#208997"), Foam=ColorBrush("#96EEE5"),
            Ivory=ColorBrush("#FFF8EB"), Shade=ColorBrush("#E1E9E9"), Rose=ColorBrush("#EA5370"),
            Peach=ColorBrush("#FFB1AC"), Gold=ColorBrush("#FFD478"), Leaf=ColorBrush("#6BD7AC"),
            BubbleTint=ColorBrush("#67BFEEE9"), BubbleRim=ColorBrush("#B451A5B3");
        void Microphone(){
            // Compensate stage bounce so that the weighted stand stays planted.
            Move(0,f.Lift-8);
            Scale((f.SceneSide<0?-1:1)*ScaleAtRest,ScaleAtRest);
            Move(101,0);
            Scale(.78+.22*a.Mic,a.Mic);
            Line(0,-9,0,-123,InkLine,14);
            Line(0,-9,0,-123,Quiet,6);
            d.DrawEllipse(Charcoal,Stroke(InkLine,4.5),new Point(0,-4),42,9);
            Line(-26,-128,0,-117,InkLine,12);
            Dot(0,-117,9,Cyan,InkLine,4.4);
            Move(-41,-131);Turn(-31);
            Box(-20,-30,40,61,19,Charcoal,InkLine,4.7);
            Box(-11,-15,22,5,2.5,Foam);Box(-11,-3,22,5,2.5,Foam);
            Line(-16,13,16,13,Rose,5);
            Pop(6);
        }
        void Bubble(){
            double b=a.Snore,r=12+25*b;
            double x=553-.81*r,y=915-.53*r;
            Alpha(Fx.Unit(2.1*b));
            Dot(x,y,r,BubbleTint,BubbleRim,3.4);
            Dot(x-.33*r,y-.36*r,3+.083*r,Paper);
            Pop();
        }
        void Sweet(){
            double s=Ramp(a.Bun,0,.74),fly=a.Toss;
            double dx=194*fly*a.TossSide;
            Move(567+dx,1014+28*(1-s)-132*fly-4*S(2.2*t));
            Turn(4*S(2.5*t)+a.TossSide*27*fly);
            Size(.36+.64*s);
            if(s<1)Alpha(s);
            Path("M-58 25 C-65 1 -48 -34 -19 -39 C-4 -43 7 -43 21 -38 C50 -31 65 -3 58 24 Q54 43 0 43 Q-52 43 -58 25Z",Ivory,InkLine,5);
            Path("M-7 -35 Q-5 -65 28 -61 Q31 -35 -7 -35 Z",Leaf,InkLine,4);
            Oval(-34,16,8,4,Peach);Oval(34,16,8,4,Peach);
            Oval(-23,6,4.3,6,InkLine);Oval(23,6,4.3,6,InkLine);
            Sprite(1067,-9,13,19,6);
            if(s<1)Pop();
            Pop(3);
        }
        void Book(){
            Move(139,116+a.BookY);
            Turn(a.BookTilt);
            if(f.Paused){
                Box(-86,-32,172,72,14,Sea,InkLine,5);
                Box(-79,-29,156,57,9,Ivory,InkLine,3.5);
                Box(-86,-39,172,58,12,Cyan,InkLine,5);
                Path("M37 16 H56 V45 L46 38 L37 45 Z",Rose,InkLine,3.5);
                Box(-14,-24,9,27,3,InkLine);Box(5,-24,9,27,3,InkLine);
            }else{
                Path("M-106 -44 Q-66 -52 -2 -34 Q60 -52 106 -44 L100 47 Q59 43 0 58 Q-62 43 -100 47 Z",Cyan,InkLine,5);
                Path("M-97 -55 Q-44 -57 0 -39 Q37 -57 96 -55 L90 36 Q43 33 0 49 Q-52 35 -91 36 Z",Ivory,InkLine,4.4);
                Path("M0 -39 Q36 -39 91 -51 L88 33 Q50 33 0 49 Z",Paper);
                Line(0,-37,0,47,InkLine,3.7);
                Path("M-67 -13 L-34 -9 L-34 14 M-67 -11 V10",Clear,Charcoal,5);
                Line(-67,-7,-34,-3,Charcoal,4);
                Oval(-73,10,9.5,7,Charcoal);Oval(-40,14,9.5,7,Charcoal);
                Line(22,-15,73,-22,Charcoal,5);
                Line(22,1,71,-6,Charcoal,5);
                Line(22,17,44,14,Charcoal,5);
                Line(22,17,32+36*a.Scan,16-4.9*a.Scan,Sea,5);
                Path("M46 -50 L63 -52 V-27 L55 -33 L46 -26 Z",Rose,InkLine,2.4);
                if(a.Page>.001&&a.Page<.999){
                    double v=Math.PI*a.Page;
                    double width=C(v),bend=-.54*S(v);
                    Alpha(Frame.Arch(a.Page,0,.12,.84,1));
                    d.PushTransform(new MatrixTransform(new Matrix(width,bend,0,1,0,0)));
                    Path("M1 -38 Q43 -55 92 -53 L87 34 Q50 34 1 48Z",width>0?Ivory:Shade,InkLine,3.1);
                    Line(18,-15,70,-22,Quiet,4);Line(18,1,70,-6,Quiet,4);
                    Pop(2);
                }
            }
            Pop(2);
        }
        void Drum(){
            Move(139,111+4.5*a.DrumHit);
            Scale(1+.014*a.DrumHit,1-.042*a.DrumHit,0,77);
            Path("M-75 1 L-66 66 C-62 87 62 87 66 66 L75 1 Z",Sea,InkLine,5);
            Path("M-74 0 L-69 50 C-43 75 44 75 69 50 L74 0 Z",Cyan,InkLine,4.5);
            Path("M-59 18 L-34 60 L0 29 L34 60 L59 18",Clear,Charcoal,5);
            Dot(-34,59,5,Gold,InkLine,2.8);Dot(34,59,5,Gold,InkLine,2.8);
            d.DrawEllipse(Rose,Stroke(InkLine,5),new Point(0,3),75,26);
            d.DrawEllipse(Ivory,Stroke(InkLine,4),new Point(0,-7),75,24);
            Pop(2);
        }
        void Mallet(bool left){
            double sign=left?1:-1;
            double arm=sign*(left?a.ArmL:a.ArmR)*Rad;
            double dx=left?-70:70,dy=95;
            double x=(left?LeftX:RightX)+dx*C(arm)-dy*S(arm);
            double y=ShoulderY+dy*C(arm)+dx*S(arm);
            double height=left?a.MalletL:a.MalletR;
            Move(x,y);
            Scale(sign,1);
            Turn(-20-54*Math.Min(1,height)-20*Math.Max(0,height-1));
            Line(-9,0,91,0,InkLine,13);
            Line(-9,0,91,0,Ivory,5.5);
            Dot(94,0,13.5,Gold,InkLine,4.7);
            if(a.DrumHit>.22&&height<.3){
                Alpha(a.DrumHit*Fx.Smooth(1-height/.3));
                Line(88,-23,85,-36,Ivory,5);
                Line(108,-20,116,-30,Gold,5);
                Pop();
            }
            Pop(3);
        }
    }
}
