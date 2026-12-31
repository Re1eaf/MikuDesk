using System;
using System.Windows;
using System.Windows.Media;

namespace MikuDesk
{
    // The seated singer (01), her desk (04), the stage (08) and her nap (25).
    // All landmarks below are in the coordinates of the original layered artwork.
    internal sealed partial class ClassicRig : PetRig
    {
        internal ClassicRig(DrawingContext dc, double px) : base(dc, px) {}
        const double Rad = Math.PI / 180.0;
        // Lowest ink on the chin in each source PSD. A single shared joint fixes that
        // point to the collar. Lifts, compressions and breaths travel through the chest.
        static readonly Point SeatJoint=new Point(570,795), DeskJoint=new Point(590,1081), StageJoint=new Point(568,803);
        const double SeatScale = .221, DeskScale = .258, StageScale = .158, NapScale = .268;
        static readonly Brush DisplayGlass=ColorBrush("#153744"), DisplayInk=ColorBrush("#3A646D"),
                              BoardInk=ColorBrush("#C2D4D8"), Piping=ColorBrush("#3A3E46");

        internal override void Draw(Pose pose, Frame f)
        {
            switch (pose) {
                case Pose.Office: OfficePose(f);break;
                case Pose.Focus: Desk(f); break;
                case Pose.Sleep: Nap(f); break;
                case Pose.Dance: if(f.Plain)Stage(f,false);else BehindBack(f);break;
                case Pose.Cheer: Stage(f,true);break;
                default: Seated(f); break;
            }
        }

        static double Weight(Frame f) { return f.Plain || f.Cue==Cue.None ? 0 : Fx.Unit(f.W); }
        static bool Props(Frame f) { return f.Scene==Scene.None || f.Scene==Scene.Stage; }
        static double Tracking(Frame f) { return f.Plain || f.Scene==Scene.None ? 0 : Math.Max(f.SceneGain,f.W); }
        static int Side(Frame f) { return f.Side<0?-1:1; }
        static double Arch(double x) { return .5-.5*C(x); }
        static Point Around(double x,double y,double angle,Point pivot) { return Rotated(x,y,angle,pivot.X,pivot.Y); }
        static Point Rotated(double x,double y,double angle,double cx,double cy)
        {
            double sn=S(angle*Rad),cs=C(angle*Rad);
            return new Point(cx+(x-cx)*cs-(y-cy)*sn,cy+(x-cx)*sn+(y-cy)*cs);
        }
        void Canvas(double scale, double x, double y)
        {
            detail=sampling*scale; Size(scale); Move(-x,-y);
        }

        // Fit a rigid cutout between two joints; a negative transverse scale mirrors the other arm.
        void Bone(int key,double ax,double ay,double bx,double by,Point a,Point b,double transverse)
        {
            double sx=bx-ax,sy=by-ay,dx=b.X-a.X,dy=b.Y-a.Y;
            double ss=sx*sx+sy*sy, dd=dx*dx+dy*dy;
            if(dd<.01) return;
            double k=transverse/Math.Sqrt(ss*dd);
            double m11=sx*dx/ss+sy*dy*k, m12=sx*dy/ss-sy*dx*k;
            double m21=sy*dx/ss-sx*dy*k, m22=sy*dy/ss+sx*dx*k;
            d.PushTransform(new MatrixTransform(m11,m12,m21,m22,a.X-ax*m11-ay*m21,a.Y-ax*m12-ay*m22));
            Part(key); Pop();
        }

        // Angles are measured outward from straight down. A touch target travels with the head.
        struct Reach
        {
            internal double Upper, Lower, Length, X, Y;
            internal bool Target, Fist;
            internal Reach(double upper,double lower,bool fist=false)
            {
                Upper=upper; Lower=lower; Length=0; X=Y=0; Target=false; Fist=fist;
            }
            internal static Reach To(double upper,double length,double x,double y,bool fist=false)
            {
                return new Reach { Upper=upper,Length=length,X=x,Y=y,Target=true,Fist=fist };
            }
        }
        struct Arm
        {
            internal int Side;
            internal Point Shoulder,Elbow,Hand;
            internal bool Front,Fist,Cheer,Stage;
            internal double RestAngle,Blend,Amount;
        }
        static Arm Sleeve(int side, bool stage, Point shoulder, Reach reach, double weight, double drift,
                          Point joint, double roll, double cheer=0)
        {
            double neutral=stage?16+98*cheer:12;
            // The director already eases the envelope. The shoulder gets a head
            // start and the wrist follows, passing beside rather than through the waist.
            double arc=weight*(1-weight), shoulderPhase=weight+.27*arc, wristPhase=weight-.27*arc;
            double upper=Mix(neutral+drift,reach.Upper,shoulderPhase);

            // To come forward from behind the skirt, the elbow first clears the torso.
            bool sweep=stage && cheer==0 && reach.Target;
            if(sweep)upper+=32*E(weight,.01,.36,.79);
            if(!stage&&reach.Target)upper+=Math.Min(78,1.43*(86-reach.Upper))*arc;
            double upperLen=stage?198:186, lowerLen=stage?175:174;
            if(reach.Length>0) upperLen=Mix(upperLen,reach.Length,weight);
            var elbow=new Point(shoulder.X+side*upperLen*S(upper*Rad),shoulder.Y+upperLen*C(upper*Rad));
            double aim=reach.Lower, rest=stage?-43+drift+189*cheer:20+drift;
            if(reach.Target) {
                var target=Around(joint.X+side*reach.X,reach.Y,roll,joint);
                double ix=target.X-elbow.X,iy=target.Y-elbow.Y;
                aim=Math.Atan2(side*ix,iy)/Rad;
                if(aim>0) aim-=360;
                if(cheer>0) aim+=360;
                lowerLen=Mix(lowerLen,Fx.Clamp(Math.Sqrt(ix*ix+iy*iy),100,261),weight);
            }

            double angle=Mix(rest,aim,wristPhase);
            if(sweep)angle=Mix(Mix(rest,-22,Fx.Smooth(weight/.3)),aim,Fx.Smooth((weight-.22)/.78));
            if(reach.Target&&!stage){
                double inward=-S(angle*Rad);
                lowerLen*=1-.64*arc;
                if(inward>.15){
                    double gap=Math.Min(29,reach.X*.39)*Fx.Smooth((1-weight)/.18);
                    lowerLen=Math.Min(lowerLen,(side*(elbow.X-joint.X)-gap)/inward);
                }
            }
            return new Arm { Side=side,Shoulder=shoulder,Elbow=elbow,
                Hand=new Point(elbow.X+side*lowerLen*S(angle*Rad),elbow.Y+lowerLen*C(angle*Rad)),
                Front=reach.Target && weight>(sweep?.35:0),Fist=reach.Fist,Cheer=cheer>0,Stage=stage,
                RestAngle=-side*(upper-neutral), Amount=weight, Blend=Fx.Smooth((weight-.008)/.019) };
        }
        void Upper(Arm arm)
        {
            // Blend only as the new shoulder aligns with the original sleeve. Keep the
            // opaque interior solid and switch depth while the hand is clear of the body.
            double b=arm.Cheer?1:arm.Blend;
            if(b<1) {
                if(b>.5) Alpha(2-2*b);
                if(arm.Stage) Pivot(arm.Side<0?8023:8019,arm.Shoulder.X,arm.Shoulder.Y,arm.RestAngle);
                else Pivot(arm.Side<0?1021:1025,arm.Shoulder.X,arm.Shoulder.Y,arm.RestAngle);
                if(b>.5)Pop();
                if(b<=0)return;
            }
            if(b<.5)Alpha(2*b);
            Bone(21031,324,1170,234,1305,arm.Shoulder,arm.Elbow,-arm.Side*(arm.Stage?.88:.82));
            if(b<.5)Pop();
            if(!arm.Front) Lower(arm);
        }
        void Lower(Arm arm)
        {
            double width=arm.Stage?.84:.78,b=arm.Blend;
            if(arm.Cheer&&arm.Fist&&b<1) {
                if(b>.5)Alpha(2-2*b);
                Bone(4064,502,1246,495,1028,arm.Elbow,arm.Hand,-arm.Side*width);
                if(b>.5)Pop();
            }
            if(arm.Cheer&&!arm.Fist)b=1;
            if(b<.5)Alpha(2*b);
            if(arm.Fist) Bone(21072,246,1294,423,1268,arm.Elbow,arm.Hand,arm.Side*width);
            else Bone(4064,502,1246,495,1028,arm.Elbow,arm.Hand,-arm.Side*width);
            if(b<.5)Pop();
        }
        // Separate lids allow one eye to close independently without duplicating the other eye.
        void EyePair(int open,double x,double y,double angle,double width,double height,
                     double blink,double wink,int side,bool smiling)
        {
            Move(x,y); Turn(angle);
            if(wink>blink+.01) {
                for(int i=-1;i<=1;i+=2) {
                    d.PushClip(i<0?EyeLeft:EyeRight);
                    Lids(open,width,height,i==side?wink:blink,i==side||smiling);
                    Pop();
                }
            } else Lids(open,width,height,blink,smiling);
            Pop(2);
        }
        static readonly Geometry EyeLeft=Shape("M -152,-120 H0 V120 H-152 Z");
        static readonly Geometry EyeRight=Shape("M 0,-120 H152 V120 H0 Z");
        void Lids(int key,double w,double h,double blink,bool smile)
        {
            if(blink>.75) {
                if(smile) {
                    Turn(8.6); Sprite(8074,-w*.5,-16,w,40); Pop();
                } else Sprite(1071,-w*.48,0,w*.96,22);
            } else {
                double hh=h*(1-.92*blink*blink);
                Sprite(key,-w*.5,blink*14-hh*.5,w,hh);
            }
        }
        void Rouge(double x,double y,double gap,double alpha)
        {
            if(alpha<=.01)return;
            Alpha(alpha);
            Sprite(12205,x-gap-15,y-8,30,16); Sprite(12206,x+gap-15,y-8,30,16);
            Pop();
        }
        void Lips(double x,double y,double voice,double round,double smile,bool desk)
        {
            if(round>.22 && round>voice) {
                double size=16+12*round;
                Sprite(desk?4042:1065,x-size*.5,y-size*.42,size,size*.88);
            } else if(voice>.14) {
                double height=12+21*Fx.Unit(voice);
                Sprite(desk?4045:8071,x-17,y-height*.54,34,height);
            } else if(smile>.16 || desk) {
                int id=desk?(smile>.5?4043:4044):(smile>.66?1066:4044);
                double w=desk?44:36;
                Sprite(id,x-w*.5,y-8,w,17);
            } else Sprite(1067,x-18,y-5,36,10);
        }

        void Seated(Frame f)
        {
            int side=Side(f),v=f.Variation;
            double t=f.Flow,u=f.U,w=Weight(f),a=w*f.Power;
            double sway=S(1.32*t)+.43*S(2.24*t+.27), breathe=f.Breath;
            double hit=E(u,.03,.24,.53), after=E(u,.32,.58,.89);

            double phrase=v==0?17.4:v==1?21.7:v==2?14.8:18.9;
            double flutter=S(u*phrase-.7), beats=S(u*(12.7+.37*v)+.4);
            double quiet=1-.38*u, warmth=f.Warmth, response=f.Touch?1:.66;
            bool mic=false,heart=false;
            double lean=0,tilt=0,nod=0,fan=0,trail=0,lift=0,wind=0,legs=0,open=0,kick=0;
            double voice=0,round=0,smile=0,shut=0,wink=0,blush=0,brow=0,lookX=0,lookY=0;
            bool bright=false;
            Reach leading=new Reach(),other=new Reach();
            switch(f.Cue) {
                case Cue.Look:
                    lean=3.2*side; tilt=4.5*side; lookX=side*6; lookY=v%2==0?-4:2;
                    trail=side*3*beats; legs=-side*4; brow=4;
                    break;
                case Cue.Listen:
                    leading=Reach.To(68,154,121,690);
                    lean=3.1*side; tilt=(8.7+1.5*beats)*side; nod=2*beats;
                    lookX=-side*4; lookY=-4; smile=.25; brow=3; legs=side*5;
                    if(v==1) {other=Reach.To(61,151,124,704);shut=1;bright=true;}
                    if(v==3) {leading=Reach.To(59+5*beats,148,111,700);legs+=3*beats;}
                    break;
                case Cue.Hum:
                    leading=Reach.To(32,154,11,895,true);
                    lean=3.4*beats; tilt=5.4*S(12*u-.5); nod=-6+5*S(26*u);
                    voice=.28+.72*Arch(26.5*u); shut=.92; bright=v%2==1;
                    legs=8*S(12.3*u-.8); kick=3.5; trail=5*S(12*u-.75);
                    if(Props(f) && (v==1 || v==3&&(f.Touch||f.Scene==Scene.Stage))) {
                        mic=true;leading=Reach.To(47,145,54,828,true);
                        other=new Reach(39+9*beats,59+12*beats); voice+=.09*warmth;
                    } else if(v==2) {other=Reach.To(61,152,123,695);brow=4;}
                    break;
                case Cue.Stretch:
                    leading=new Reach(142+8*hit,163+6*after); other=new Reach(134+10*after,159-7*hit);
                    lean=4.8*side*beats; tilt=-4*side; nod=-8; fan=7.6; legs=3.2*side;
                    open=3; shut=1; smile=.88; bright=true; lift=3.4*hit;
                    if(v==2)other=Reach.To(32,139,23,891,true);
                    if(v==3) {other=new Reach(95+8*beats,110);tilt=-8*side;}
                    break;
                case Cue.Bashful:
                    leading=Reach.To(32,127,12,783);
                    other=Reach.To(19,157,10,926,true);
                    lean=-4*side; tilt=-8*side; nod=13+4*beats;
                    blush=1; lookX=side*5; lookY=4; smile=.8; legs=9*side;
                    shut=.94*after; bright=true; brow=-2;
                    if(v==2) {shut=1;other=new Reach();}
                    break;
                case Cue.Wink:
                    leading=Reach.To(59,157,117,740);
                    lean=3.3*side; tilt=(8+2*hit)*side; wink=1; smile=.9; blush=.92;
                    fan=5*hit; legs=4*side; kick=8*hit; lift=3.4*hit;
                    if(v==0)leading=new Reach();
                    else if(v==3)leading=new Reach(67+9*after,156+14*beats);
                    break;
                case Cue.Ponder:
                    leading=Reach.To(27,141,7,809,true);
                    lean=-1.6*side; tilt=8*side; lookX=-6*side; lookY=-6; brow=5; round=.3;
                    legs=-6*side; nod=3.5*(hit-after);
                    break;
                case Cue.Wave:
                    leading=new Reach(69+5*beats,153+19*flutter);
                    lean=3.4*side; tilt=-7.6*side; smile=1; bright=true; shut=after; brow=3;
                    legs=side*5.5; kick=3*Arch(14*u); trail=side*3*flutter; fan=3;
                    if(v==0)leading=new Reach(105+7*beats,141+21*flutter);
                    if(v==2)other=Reach.To(26,149,12,913,true);
                    if(v==3) {other=new Reach(61-5*beats,153-17*flutter);blush=.62;}
                    break;
                case Cue.Yawn:
                    leading=Reach.To(26,126,8,781);
                    other=new Reach(42+8*after,51);
                    lean=-4*side; tilt=-4*side; nod=-6+8*after;
                    shut=1; round=.6+.4*hit; legs=-5*side; brow=-3;
                    if(v==1)other=new Reach();
                    if(v==2)other=new Reach(128+8*after,139+6*beats);
                    break;
                case Cue.Balance:
                    leading=new Reach(87+8*beats,102+6*beats);
                    other=new Reach(86-7*beats,88-7*beats);
                    lean=8.5*beats; tilt=-3*beats; legs=14*beats; kick=5; fan=7;
                    trail=5*S(13*u-.8); lookY=3; round=.7; brow=5;
                    break;
                case Cue.Giggle:
                    leading=Reach.To(36,125,7,762);
                    lean=(2+1.1*flutter)*side; tilt=6*side; nod=7+6*flutter;
                    smile=.94; bright=true; shut=1; blush=.95; legs=8*side;
                    fan=2*Arch(22*u); kick=3.2*flutter;
                    break;
                case Cue.Curious:
                    lean=5.8*side; tilt=(11-3*after)*side; lookX=side*4; lookY=2;
                    round=.58; brow=8; trail=-side*4; legs=-side*6; nod=-4*hit;
                    if(v==2)other=Reach.To(41,154,37,811,true);
                    break;
                case Cue.Doze:
                    lean=2*side; tilt=(7+6*after)*side; nod=12+6*after;
                    shut=1; round=.5*after; brow=-2; legs=2.8*side;
                    if(v==1)leading=Reach.To(41,153,71,781,true);
                    break;
                case Cue.Surprise:
                    leading=Reach.To(58,146,115,763);
                    other=Reach.To(58,146,115,763);
                    lift=10*E(u,.025,.27,.54)+2.5*after; nod=-7+4*after; fan=10*hit; trail=3.5*side*after;
                    open=8*hit; round=1; brow=10; lookY=-3; blush=.5;
                    break;
                case Cue.Play:
                    leading=new Reach(94+30*beats,127+35*beats,true);
                    other=new Reach(92-29*beats,124-34*beats,true);
                    lean=5*beats; tilt=-6*S(13*u-.5); lift=5*Arch(24*u);
                    legs=12*S(13*u-.7); fan=6; kick=6; shut=1; bright=true;
                    voice=.5+.42*S(24*u); smile=1; blush=.72;
                    if(v==2&&Props(f)) {
                        heart=true;leading=Reach.To(52,140,24,908);
                        other=Reach.To(52,140,24,908);lift=1.4*hit;wink=1;shut=0;
                    }
                    break;
                case Cue.Greet:
                    leading=new Reach(51+7*hit,161+14*flutter);
                    lean=-4*side; tilt=6.8*side; nod=7*hit-5*after;
                    voice=.65*hit; smile=.95; wink=after; legs=-5*side; fan=2*after;
                    if(v==0) {leading=new Reach(82+8*after,148+20*flutter);shut=after;bright=true;}
                    if(v==3) {leading=Reach.To(33,149,19,895,true);nod+=9*hit;shut=hit;bright=true;}
                    break;
                case Cue.Nuzzle:
                    leading=Reach.To(45,135,61,748);
                    other=Reach.To(41,127,61,757);
                    lean=3.7*side; tilt=side*(7.5+3*beats); nod=7+4*S(13*u-.8);
                    legs=side*7; smile=.66; shut=1; bright=true; blush=1;
                    break;
                case Cue.Boop:
                    lean=-3.2*side; tilt=-8*side*hit+4*side*after; nod=-6*hit+5*after;
                    fan=6*hit; trail=-side*4*hit; open=3*hit; lift=5*hit;
                    round=.8*hit; wink=1; smile=after; blush=.86; brow=4;
                    break;
                case Cue.Tug:
                    leading=Reach.To(66,167,192,763,true);
                    lean=-5*side; tilt=(10-4*after)*side; round=.83; lookX=5*side;
                    wind=8*side*hit; trail=5*side*S(18*u); legs=-9*side; brow=5;
                    if(v==2)other=Reach.To(63,164,181,766,true);
                    break;
                case Cue.Bounce:
                    leading=new Reach(53+11*hit,77); other=new Reach(48+16*after,74);
                    lift=11.8*E(u,.025,.27,.55)+5.2*E(u,.49,.66,.91); open=6; legs=6*side*beats; nod=-4*hit;
                    fan=10*hit+5*after; tilt=-4*side; shut=1; bright=true; voice=.75;
                    break;
                case Cue.Tickle:
                    leading=Reach.To(51,135,68,760,true);
                    other=Reach.To(44,133,64,767,true);
                    lean=3*flutter; tilt=6*beats; nod=10+5*flutter; lift=3*Arch(24*u);
                    fan=5; trail=5*beats; kick=8*flutter; open=4;
                    shut=1; bright=true; voice=.52+.4*flutter; smile=1; blush=.96;
                    break;
                case Cue.Encore:
                    leading=new Reach(125+8*beats,153+9*beats,true);
                    other=new Reach(114-7*beats,149-11*beats,true);
                    fan=8; tilt=-6*side; lift=5*Arch(24*u); kick=6; open=4;
                    bright=true; shut=1; voice=.56+.4*flutter;
                    break;
                case Cue.Wake:
                    leading=Reach.To(54,129,66,728,true);
                    lean=2*side; tilt=9*side; nod=10*hit-7*after;
                    shut=hit; wink=.96; round=.46+after*.35; fan=5*after; legs=5*side;
                    break;
                case Cue.Dizzy:
                    leading=new Reach(53+7*flutter,64);
                    other=new Reach(56-8*flutter,62);
                    lean=4.6*beats; tilt=7.1*flutter*quiet; trail=-4.5*beats; legs=-8.5*beats;
                    shut=.87; brow=-4; round=.75; fan=3; nod=8*hit;
                    break;
                case Cue.Land:
                    nod=8*hit-7*after; tilt=5*side*beats; fan=10*hit;
                    legs=8*side*after; open=4; wink=hit; smile=after;
                    break;
                case Cue.Catch:
                    leading=new Reach(96+27*hit,133+22*hit);
                    other=Reach.To(18,155,6,913,true);
                    lean=5.2*side; tilt=-8*side; fan=6; lookX=6*side; lookY=-5;
                    round=.7*hit; smile=after; legs=-8*side; kick=3;
                    break;
                case Cue.Shake:
                    lean=3*beats; tilt=5.9*flutter*quiet; trail=6*S(17*u-.8); fan=5*hit;
                    legs=4*beats; lookX=5*flutter; shut=1; bright=true; smile=.84;
                    break;
                case Cue.Peek:
                    leading=Reach.To(51,140,67,737);
                    other=Reach.To(38,134,82,805);
                    lean=-5*side; tilt=7.5*side; nod=7; wink=1; smile=.7;
                    blush=.83; lookX=-5*side; legs=7.5*side;
                    break;
            }
            // The director already follows the current prop. Never let an autonomous
            // glance pull the gaze away from it or close both eyes for an entire act.
            double track=Tracking(f);
            if(f.Scene!=Scene.None) {
                lookX=lookY=0;
                double direct=track*(f.Scene==Scene.Stage?.45:1);
                tilt*=1-.71*direct;lean*=1-.46*direct;
                if(f.Scene!=Scene.Stage) {
                    shut*=f.Cue==Cue.Yawn||f.Cue==Cue.Giggle?hit:0;
                    wink*=f.Cue==Cue.Wink?1:after;
                }
            }
            if(f.Plain) {sway=breathe=0;}
            // A second, softer accent follows a direct touch.
            if(f.Touch) { fan+=1.2*after; blush=Fx.Unit(blush+.19*warmth); }
            nod+=response*1.7*(hit-after);
            double follow=.3*(1-2*u)*w*(1-w)*f.Power;
            double chestIntent=1.08*sway+(1.22+1.95*track)*f.X+(a+follow)*(lean+.22*tilt);
            double headIntent=1.78*S(t*1.27-.08)+(2.4+3.15*track)*f.X+.74*(a-follow)*tilt;
            double body=f.Plain?0:6.45*Math.Tanh(chestIntent/6.45);
            double roll=f.Plain?0:7.6*Math.Tanh(headIntent/7.6);
            double settle=f.Plain?0:-3.75*breathe+(1.7+2.25*track)*f.Y+.34*w*nod;
            double spread=f.Plain?0:2+1.7*S(1.98*t-.6)+a*fan;
            double inertia=f.Plain?0:2.3*S(t*1.27-.96)+f.Hair*4.5+a*trail-.92*follow*(lean+tilt);
            double hairTurn=-.88*(body+roll)+inertia;
            // The roots follow the ear pieces, but the long ends stay visible beside the knees.
            Point pl=Around(449,572,roll,SeatJoint),pr=Around(696,562,roll,SeatJoint);
            double lx=Rotated(pl.X,pl.Y+settle,body,575,1113).X;
            double rx=Rotated(pr.X,pr.Y+settle,body,575,1113).X;
            double minL=Math.Max(-7,(lx-491)/790/Rad),maxR=Math.Min(7,(rx-644)/790/Rad);
            int skin=Costumes.Valid(f.Skin)?f.Skin:0;
            double leftTurn=Fx.Clamp(hairTurn+spread+(side<0?w*wind:0),minL-body-roll,18-body-roll);
            double rightTurn=Fx.Clamp(hairTurn-spread+(side>0?w*wind:0),-18-body-roll,maxR-body-roll);
            if(skin!=0) {
                leftTurn*=TailFreedom(skin,"tailL");
                rightTurn*=TailFreedom(skin,"tailR");
            }
            if(f.Cue==Cue.Tug) {
                Point lockL=Rotated(428,766,leftTurn,449,572),lockR=Rotated(721,766,rightTurn,696,562);
                Point own=side<0?lockL:lockR,far=side<0?lockR:lockL;
                leading.X=side*(own.X-SeatJoint.X); leading.Y=own.Y;
                other.X=-side*(far.X-SeatJoint.X); other.Y=far.Y;
            }
            double pendulum=f.Plain?0:(2.2*S(2.23*t+.33)+1.35*S(1.41*t-1.3))+a*legs;
            double ankles=f.Plain?0:1.2+.68*S(t*1.74-.41)+a*open;
            double leftFoot=pendulum+ankles+(side<0?kick:0)*a;
            double rightFoot=pendulum-ankles-(side>0?kick:0)*a;
            double motion=f.Plain?0:1.1*breathe+.75*S(2.07*t-.84)+.5;
            Reach l=side<0?leading:other, r=side>0?leading:other;
            Arm left=Sleeve(-1,false,new Point(522,841),l,l.Upper!=0?w:0,motion-.35*body,SeatJoint,roll);
            Arm right=Sleeve(1,false,new Point(629,841),r,r.Upper!=0?w:0,motion+.35*body,SeatJoint,roll);
            Canvas(SeatScale,576,1479);
            Move(0,-lift*a/SeatScale);
            // Hair is behind the legs even during a deep tilt; its roots stay on the headphones.
            Turn(body,575,1113); Move(0,settle); Turn(roll,SeatJoint.X,SeatJoint.Y);
            if(skin==0){
                Pivot(1009,449,572,leftTurn); Pivot(1013,696,562,rightTurn); Part(1017); Pop(3);
                Part(1029);
                Pivot(1033,529,1137,leftFoot); Pivot(1037,620,1137,rightFoot);
            }else{
                DressPivot(skin,"tailL",leftTurn);DressPivot(skin,"tailR",rightTurn);
                DressPart(skin,"nape");
                if(skin==37)DressPart(skin,"back"); // head veil
                Pop();
                if(skin!=37)DressPart(skin,"back");
                Pop(2);
                DressPart(skin,"legs");
            }
            Turn(body,575,1113); Move(0,settle);
            if(skin==0){Upper(left);Upper(right);Part(1041);}
            else{
                DressArm(skin,left,false);DressArm(skin,right,false);
                DressPart(skin,"neck");DressPart(skin,"top");
                // The bent knees sit forward of the foreshortened hem.  Their
                // pivots belong to the stationary lap, not to the leaning chest.
                Pop(2);DressLegs(skin,leftFoot,rightFoot);
                Turn(body,575,1113);Move(0,settle);DressPart(skin,"extra");
            }
            Turn(roll,SeatJoint.X,SeatJoint.Y);
            if(skin==0){Part(1045);Part(1049);}
            Part(1053);
            double gx=Fx.Clamp(f.X*(4.1+2.7*track)+w*lookX,-6.8,6.8),gy=Fx.Clamp(f.Y*(3.5+2.8*track)+w*lookY,-6.3,6.3);
            double fringe=f.Plain?0:-roll*.067+.45*S(t*2.42-.7);
            if(skin==0)Pivot(1057,566,561,fringe);
            Rouge(574,752,49,w*blush);
            EyePair(1072,572+gx,715+gy,0,180,72,Math.Max(w*shut,f.Blink),w*wink,side,bright);
            Lips(575+gx*.45,772+gy*.3,w*voice,w*round,w*smile,false);
            Offset(1061,gx*.60,gy*.43-.84*w*brow);
            if(skin!=0){
                DressPivot(skin,"lockL",leftTurn*.14+fringe);
                DressPivot(skin,"lockR",rightTurn*.14+fringe);
                DressPivot(skin,"fringe",fringe);DressPivot(skin,"sheen",fringe);
                DressPart(skin,"hat");
            }
            Pop();
            if(mic&&w>.15) {
                Point m=Around(575,772,roll,SeatJoint);
                Microphone(side<0?left:right,m,Fx.Smooth((w-.15)/.52));
            }
            if(heart)HoldHeart(left,right,w,Arch(19*u),beats);
            if(left.Front){if(skin==0)Lower(left);else DressArm(skin,left,true);}
            if(right.Front){if(skin==0)Lower(right);else DressArm(skin,right,true);}
            Pop(5);
        }
        void DeskDisplay(Frame f,bool paused,double busy,double drift)
        {
            Part(4003);
            Path("M194,869 L540,865 561,1152 213,1172 Z",DisplayGlass);
            Move(219,956); Turn(-2);
            if(paused) {
                Box(17,17,11,38,4.5,Coral); Box(38,17,11,38,4.5,Coral);
            } else {
                for(int i=0;i<5;i++) {
                    double motion=.5+.37*S(3.8*f.Flow+1.82*i)+.13*S(6.1*f.Flow-.6*i);
                    double h=10+motion*(i==2?44:30)+busy*7*Arch(21*f.Flow+i*.5)+4*drift;
                    Box(14*i,36-h*.5,8,h,4,Mint);
                }
            }
            Box(0,85,76,6,3,DisplayInk);
            if(f.Progress>.025)Box(0,85,Math.Max(6,76*f.Progress),6,3,paused?Coral:Mint);
            Box(0,103,27,5,2.5,DisplayInk); Box(34,103,14,5,2.5,DisplayInk);
            Box(55,103,8,5,2.5,paused?DisplayInk:Coral); Pop(2);
        }
        void DeskKeys(double pulse,double u)
        {
            Part(4068); Part(4072);
            Move(510,1282); Turn(-7.2);
            Box(0,0,239,4,2,BoardInk); Box(32,10,120,4,2,BoardInk); Box(164,10,98,4,2,BoardInk);
            if(pulse>.015) {
                Alpha(pulse);
                Box(12+42*((int)(u*13)%5),-2,28,7,3,Mint);
                Box(83+37*((int)(u*17)%4),8,26,7,3,Mint);
                Pop();
            }
            Pop(2);
        }
        void Desk(Frame f)
        {
            int side=Side(f);
            double t=f.Flow,u=f.U,w=Weight(f),a=w*f.Power;
            double fast=S(31*u+.42),wave=S(16*u),hit=E(u,.02,.25,.57),echo=E(u,.32,.58,.88);
            bool pause=f.Paused||f.Cue==Cue.Pause&&w>.5;
            double relax=f.Paused?1:f.Cue==Cue.Pause?w:0;
            double tilt=0,dx=0,dy=0,lookX=0,lookY=0,hair=0;
            double voice=0,smile=0,round=0,wink=0,shut=0,blush=0,brow=0,alert=0;
            bool bright=false;
            double leftX=491,leftY=1027,rightX=0,rightY=0,elbowX=681,elbowY=1212;
            double busy=0;
            switch(f.Cue) {
                case Cue.Pause:
                    dx=-4*side;dy=6*echo-7*hit;tilt=-4.5*side;brow=-3;hair=2.6*wave;
                    leftX=508;leftY=1032;round=.59*echo;break;
                case Cue.Busy:
                    dx=4*wave; dy=4*fast+4; tilt=2.7*wave; lookX=5*wave; lookY=5;
                    busy=1; brow=-3; hair=3*wave; break;
                case Cue.Think:
                    leftX=558; leftY=1061; tilt=-6*side; dy=-7; dx=4*side;
                    lookY=-8; lookX=-5*side; brow=8; round=.47; hair=3*wave; break;
                case Cue.Hum:
                    tilt=5*wave; dy=-5+3*fast; voice=.6+.38*S(23*u); shut=1;
                    hair=3*S(16*u-1.2); bright=true; break;
                case Cue.Yawn:
                    leftX=579;leftY=1048; tilt=-3*side; dy=-12*hit+8*echo;
                    shut=1; round=.7+.3*hit; brow=-3; break;
                case Cue.Listen:
                    elbowX=778;elbowY=1114;rightX=683;rightY=929;
                    tilt=5.8+1.4*wave; dy=-6; hair=4*wave; brow=5; lookX=6;
                    alert=.85; break;
                case Cue.Stretch:
                    elbowX=800; elbowY=1000; rightX=886;rightY=802+12*wave;
                    tilt=-6+2.5*wave; dy=-12; dx=-8; shut=1; bright=true;
                    smile=1; hair=6*hit; break;
                case Cue.Wink:
                    tilt=6*side;dy=-8;wink=1;smile=1;alert=1;blush=.8;hair=-5*side*hit;break;
                case Cue.Boop:
                    tilt=-5*side*hit+3*side*echo;dy=-17*hit+4*echo;dx=-6*side;
                    round=hit; smile=echo; brow=8*hit; alert=1; blush=.65; hair=6*wave;break;
                case Cue.Nuzzle:
                    elbowX=744;elbowY=1197;rightX=652;rightY=1023;
                    leftX=520;leftY=1019;tilt=3.1*wave;dy=7+3*S(16*u-.6);
                    bright=true;shut=1;blush=1;smile=.8;break;
                case Cue.Greet: case Cue.Wave:
                    elbowX=785;elbowY=1121; rightX=849+47*S(19*u-.6);rightY=949+12*S(19*u);
                    dx=5; dy=-10+5*hit; tilt=-4+1.4*wave; hair=4*echo;
                    wink=echo;smile=1;voice=.7*hit;blush=.65;alert=1;break;
            }
            if(f.Scene!=Scene.None) {lookX=lookY=0;shut*=hit;}
            double breath=f.Plain?0:f.Breath;
            double chestX=f.Plain?0:.7*f.X+.6*S(1.72*t)+.27*a*dx;
            double chestY=f.Plain?0:-3.8*breath+1.5*f.Y+3*relax+.31*a*dy;
            double shoulder=f.Plain?0:.45*S(t*1.3)+.33*f.X-.8*relax+.23*a*tilt;
            double roll=f.Plain?0:shoulder+5.1*Math.Tanh((1.25*S(1.4*t+.1)+1.2*f.X-2.25*relax+.68*a*tilt)/5.1);
            double leftTail=f.Plain?0:-.82*roll+2.25*S(t*1.82-.72)+a*hair+f.Hair*2.8;
            double typing=w*busy*(1-relax), lift=w*(rightY==0?0:1);
            Canvas(DeskScale,561,1320);
            DeskDisplay(f,pause,typing,f.Energy);
            double reachArc=lift*(1-lift);
            Point elbow=new Point(Mix(681,elbowX,lift)+typing*18+(rightX>790?192:112)*reachArc,
                                  Mix(1212,elbowY,lift)-typing*(11+5*fast));
            Point tip=Around(leftX,leftY,roll,DeskJoint);
            tip.X+=chestX; tip.Y+=chestY;
            Point held=Around(491,1027,roll,DeskJoint);
            held.X+=chestX;held.Y+=chestY;
            Point leftHand=new Point(Mix(held.X,tip.X,w),Mix(held.Y,tip.Y,w));
            Point leftElbow=new Point(502+w*(leftX-491)*.2,1246);
            double change=Fx.Smooth((lift-.008)/.019);
            Point rightShoulder=Around(604,1040,shoulder,DeskJoint),leftShoulder=Around(435,1002,shoulder,DeskJoint);
            rightShoulder.Offset(chestX,chestY); leftShoulder.Offset(chestX,chestY);
            Bone(4006,604,1040,681+8*lift,1212+20*lift,rightShoulder,elbow,1);
            if(change<1) {
                if(change>.5)Alpha(2-2*change);
                Point palm=new Point(543+typing*(48+13*wave),1254+typing*(6+8*fast));
                Bone(4010,681,1212,543,1254,elbow,palm,1);
                if(change>.5)Pop();
            }
            Move(chestX,chestY);Pivot(4014,DeskJoint.X,DeskJoint.Y,shoulder);Pop();
            Bone(4018,435,1002,501,1235,leftShoulder,new Point(leftElbow.X-1,1235),1);
            Move(chestX,chestY); Turn(roll,DeskJoint.X,DeskJoint.Y);
            Part(4022); Pivot(4026,659,835,-.18*roll); Part(4030); Part(4034);
            Pivot(4038,546,808,-.08*roll+.34*S(t*1.84));
            double gx=Fx.Clamp(f.X*4.7+w*lookX,-7.5,7.5),gy=Fx.Clamp(f.Y*3.9+w*lookY,-7,7);
            double close=Math.Max(f.Blink,Math.Max(relax*(1-w*alert),w*shut));
            Rouge(588,1026,60,w*blush);
            bool wide=alert*w>.71;
            EyePair(wide?1072:4048,587+gx,990+gy,0,wide?191:208,wide?65:53,close,w*wink,side,bright);
            Offset(4052,.7*gx,-w*brow-4*relax+.52*gy);
            if(relax>.6&&w*alert<.5&&voice*w<.2&&round*w<.22) Sprite(1067,578,1053,33,10);
            else Lips(593+gx*.37,1058+gy*.35,voice*w,round*w,smile*w,true);
            Part(4056);Pivot(4060,433,824,leftTail);
            Pop(2);
            Bone(4064,502,1246,491,1027,leftElbow,leftHand,1);
            if(change>0) {
                if(change<.5)Alpha(2*change);
                Point tipR=Around(rightX,rightY,roll,DeskJoint);
                double vx=tipR.X+chestX-elbow.X,vy=tipR.Y+chestY-elbow.Y;
                double angle=Math.Atan2(vx,vy)/Rad;
                if(angle>0) angle-=360;
                double sweep=Mix(-73,angle,lift)*Rad;
                double len=Mix(147,Fx.Clamp(Math.Sqrt(vx*vx+vy*vy),163,254),lift)-84*reachArc;
                Point hand=new Point(elbow.X+S(sweep)*len,elbow.Y+C(sweep)*len);
                Bone(4064,502,1246,495,1028,elbow,hand,-.94);
                if(change<.5)Pop();
            }
            DeskKeys(typing*(.63+.36*fast),u);
            Pop(2);
        }

        static readonly Geometry NapEyes=Shape("M412,923 H691 V1089 H549 V1138 H412 Z");
        static readonly Geometry NapMouth=Shape("M552,1090 H610 V1143 H552 Z");
        static readonly Brush Bubble=ColorBrush("#A3D7FBFC"), BubbleEdge=ColorBrush("#94FCFFFF");
        void Nap(Frame f)
        {
            int side=Side(f);
            double t=f.Flow,u=f.U,w=Weight(f),a=w*f.Power;
            double inhale=Arch(1.37*t),breathe=f.Plain?0:.67*inhale+.33*f.Breath;
            double beat=S(12.4*u-.35), hit=E(u,.02,.25,.54), after=E(u,.29,.57,.88);
            double yaw=0,dx=0,dy=0,fan=0,ripple=0,blush=0,smile=0,puff=0;
            double gap=.78+.22*breathe,hat=0;
            switch(f.Cue) {
                case Cue.Dream:
                    yaw=side*(3.6+1.5*beat); dx=side*8; dy=3*beat; fan=2*beat;
                    blush=.9; smile=1; gap-=.57*w;hat=5.5*beat;break;
                case Cue.Snore:
                    dy=-13*hit+4*after; yaw=-2.5*hit; puff=hit+.56*after;
                    gap+=.26*hit; fan=3*after;hat=-4*hit+3*after; break;
                case Cue.Relax:
                    yaw=2*side;dx=6*side;dy=-8*hit+6*after;fan=3.2*after;
                    gap-=.48*after; break;
                case Cue.Doze:
                    yaw=2.6*side*beat; dx=4*beat;dy=6*hit-4*after;
                    gap-=.31*hit;hat=5*S(13*u-.8);break;
                case Cue.Float:
                    yaw=2.6*beat;dx=6*S(12*u-.8);dy=-13*Arch(12*u);
                    fan=-3*beat;hat=-7*beat;blush=.35;break;
                case Cue.Flick:
                    ripple=side*(7*hit-3*after+2*S(27*u));yaw=-1.6*ripple/5;
                    dy=-2*hit;hat=6*S(15*u-.7);blush=.5;break;
            }
            gap=Mix(.78+.22*breathe,gap,w);
            double nod=-10*breathe+dy*a,turn=(f.Plain?0:1.3*S(1.44*t-.65))+a*yaw;
            double swell=(f.Plain?0:1.27*S(1.49*t-.38))+a*fan;
            Canvas(NapScale,560,1184);
            Part(25003);
            Scale(1+.009*breathe,1+.021*breathe,560,1165);
            Pivot(25007,727,1146,-swell*.75+(side>0?ripple*.62*a:0));
            Pivot(25011,346,1144,swell+(side<0?ripple*.72*a:0));
            Pop();
            Move(a*dx,nod); Turn(turn,520,1120);
            Part(25015); Part(25019); Part(25023); Part(25027);
            d.PushClip(NapEyes); Part(25031); Pop();
            if(smile*w>.66) {
                Move(580,1115); Turn(-21);Sprite(1067,-17,-5,34,10);Pop(2);
            } else {
                Scale(1,Fx.Clamp(gap,.3,1.1),579,1114);
                d.PushClip(NapMouth);Part(25031);Pop(2);
            }
            if(w*blush>.01) {
                Alpha(w*blush); Sprite(12205,495,1104,30,15);Sprite(12206,603,1062,30,15);Pop();
            }
            if(f.Hat)Pivot(25035,565,882,(f.Plain?0:-2*S(t*1.48-.95))+a*hat);
            if(puff*w>.04 && Props(f)) {
                double r=5+18*puff*w;
                Alpha(Fx.Unit(puff*w*3)); Dot(596+r*.7,1106-r*.65,r,Bubble,BubbleEdge,2.5);
                Dot(596+r*.42,1106-r*1.04,r*.17,Paper);Pop();
            }
            Pop(2);
            Pivot(25039,682,1167,-swell*.76+(side>0?ripple*a:0));
            Pivot(25043,410,1167,swell*.68+(side<0?ripple*.62*a:0));
            Pop(2);
        }

        void StageLeg(int side, double shift,double sink,double pelvis, double footX,double footY,double bend)
        {
            bool left=side<0;
            double px=left?508:619,py=1224;
            Point hip=Rotated(px,py,pelvis,564,1211);
            hip.X+=shift; hip.Y+=sink;
            Point foot=new Point(footX,footY);
            Point knee=new Point(Mix(hip.X,foot.X,.507)+(left?4:11)+bend,Mix(hip.Y,foot.Y,.507));
            if(left) {
                Bone(8011,467,1495,420,1757,knee,foot,1);
                Bone(8015,508,1224,467,1495,hip,knee,1);
            } else {
                Bone(8003,616,1495,592,1757,knee,foot,1);
                Bone(8007,619,1224,616,1495,hip,knee,1);
            }
        }
        static readonly Brush MicInk=ColorBrush("#11151C");
        void Microphone(Arm arm,Point mouth,double growth)
        {
            if(growth<.01)return;
            double dx=mouth.X+31*arm.Side-arm.Hand.X,dy=mouth.Y+10-arm.Hand.Y;
            double length=Fx.Clamp(Math.Sqrt(dx*dx+dy*dy),52,85);
            Move(arm.Hand.X,arm.Hand.Y);Turn(Math.Atan2(dx,-dy)/Rad);Size(growth);
            Box(-10,-length,20,length+38,8,Piping,MicInk,4);
            Box(-10,-length+19,20,8,2,Mint);
            Dot(0,-length,23,Piping,MicInk,4.8);
            Line(-17,-length+2,17,-length+2,Mint,4);
            Line(-9,-length-9,-2,-length-12,Paper,3.7);
            Pop(3);
        }
        void HoldHeart(Arm left,Arm right,double w,double pulse,double turn)
        {
            if(w<=.48)return;
            double size=Fx.Smooth((w-.48)/.43)*(70+14*pulse);
            double cx=(left.Hand.X+right.Hand.X)*.5,cy=(left.Hand.Y+right.Hand.Y)*.5;
            Turn(-6+5*turn,cx,cy); Sprite(21109,cx-size*.5,cy-size*.70,size,size*.9);Pop();
        }
        // The half-beat is a transfer of weight, not a hop. The silhouettes in
        // the supplied 24 fps guide (15.00-16.63 s) span roughly 26 frames per
        // cycle. Sample the shoulder, head and skirt separately so the head can
        // lead the return while the tips of the tails are still travelling out.
        static readonly double[] ShoulderLine={
            1.8,5.4,7.8,9.6,11.0,12.1,12.9,13.4,13,12.1,10.5,7.6,3.5,
            -1.4,-5.2,-8.6,-10.7,-11.8,-12.6,-13,-13.4,-13.3,-12.1,-10.3,-7.6,-3.6};
        // Absolute angles of the original head art, which already inclines 8.6 degrees.
        static readonly double[] HeadLine={
             26,30,30.5,29.2,27.7,25.7,22.9,20.5,18.6,16.6,13.1,9,5,
             1,-2.4,-4.6,-5.7,-5.2,-4.1,-2.5,0,2,5.5,10,15.8,21.3};
        static readonly double[] HipTravel={
            -44,-52,-58,-60,-58,-54,-47,-35,-22,-6,12,31,45,
             56,62,64,63,61,57,52,43,32,18,2,-14,-31};
        static readonly double[] Downbeat={
             -5,-9,-11,-10,-5,1,9,16,21,23,21,17,11,
              4,-3,-7,-7,-4,3,11,17,22,23,21,16,9,2};
        static readonly double[] RibbonLine={
             8,14,19,22,23.5,24.5,25,24.4,22.5,19,14,8,2,
             -4,-10,-15,-19,-21,-22,-22,-21,-20,-18,-14,-10,-2};
        static double Loop(double[] curve,double t){
            int n=curve.Length;
            int i=(int)Math.Floor(t);
            double f=t-i,r=1-f;
            i=(i%n+n)%n;
            double b=curve[i],c=curve[(i+1)%n];
            return (curve[(i+n-1)%n]*r*r*r + b*(4-6*f*f+3*f*f*f)
                + c*(4-6*r*r+3*r*r*r)+curve[(i+2)%n]*f*f*f)/6;
        }
        void BehindBack(Frame f)
        {
            double beat=f.Beat;
            double w=Weight(f),u=f.U,side=Side(f);
            double pat=f.Touch?w:0;
            double power=.95+.055*Fx.Unit(f.Energy)+.033*S(.263*beat-.2);
            // A soft change of pace between phrases. Strong sound changes
            // the size of the nod, without snapping the supporting foot.
            double verse=S(.373*beat+.27);
            double p=(beat+.039*verse-.093)*26/Fx.Tau;
            double bend=pat*side*E(u,.12,.36,.90);
            double x=Loop(HipTravel,p+.30)*power-3.5;
            double y=Loop(Downbeat,p)+pat*4.1*S(u*9)+1.7*verse;
            double body=Loop(ShoulderLine,p-.14)*power+1.4*bend;
            double hip=.7*Loop(ShoulderLine,p-1.6);
            double accent=w*(f.Cue==Cue.Shine?1:f.Cue==Cue.Encore?.86:f.Cue==Cue.Hop?.76:.23);
            double head=8.6+(Loop(HeadLine,p)-8.6)*(power+.042*accent)+
                        1.4*S(.43*beat+.6)+2.5*bend+.62*f.X;
            double roll=head-body;
            double step=1.3*C(beat)+2.5*S(.33*beat);
            double sail=1.1*f.Hair+step*.57;
            // Keep the two locks out of phase. Both have their own rest
            // angle because the source pose already fans the right lock out.
            double leftTail=-4.9+Loop(RibbonLine,p-1.12)*(1.09+.036*verse)+sail;
            double rightTail=20.8+Loop(RibbonLine,p-.82)*(1.20-.036*verse)+sail;
            double tie=Loop(RibbonLine,p-.05)*power;
            Canvas(.164,564,1766);
            Move(x,y);Turn(body,564,1211);Turn(roll,StageJoint.X,StageJoint.Y);
            Pivot(8043,420,616,leftTail-head);
            Pivot(8051,655,593,rightTail-head);
            Part(8059);Pop(3);
            // Fixed foot contacts, knees and skirt moving through the same hips.
            double lead=5.8*C(beat-.7)-4.3*S(beat);
            StageLeg(-1,x,y,hip,476,1757,lead-3);
            StageLeg(1,x,y,hip,652,1757,lead-10);
            Move(x,y);
            Pivot(8027,564,1211,hip);
            Turn(body,564,1211);
            // PSD 08 has complete bent sleeves. Keep the turquoise cuffs hidden
            // behind the vest for the whole sway, including during touch reactions.
            Part(8023);Part(8019);
            Part(8031);
            Pivot(8035,572,841,tie-body);
            Part(8039);
            Turn(roll,StageJoint.X,StageJoint.Y);
            Part(8047);Part(8055);Part(8063);
            Pivot(8067,543,589,-.062*roll+.52*C(beat-.6));
            Rouge(566,758,52,.20+.17*accent+.59*pat);
            double open=pat*Frame.Arch(u,0,.17,.47,.75);
            if(open>.02){
                double wink=f.Cue==Cue.Play||f.Cue==Cue.Salute||f.Cue==Cue.Wave?open:0;
                EyePair(1072,564+f.X*4,726+f.Y*3,-8.6,179,68,Math.Max(f.Blink,1-open),wink,Side(f),true);
            }else Part(8074);
            Offset(8079,1.4*f.X,-2.4*accent-3*pat+.9*S(beat*2));
            double happy=.68+.17*C(beat*2+.41)+.09*verse+.07*f.Energy;
            double smile=Fx.Smooth((S(beat*.382-.6)-.64)/.33);
            double tall=Mix(17+22*happy,11,smile);
            Turn(-8,573,778);
            if(tall<14)Sprite(1066,555,770,36,17);
            else Sprite(8071,555,777-tall*.49,36,tall);
            Pop(6);
        }
        void Stage(Frame f,bool cheer)
        {
            bool still=f.Plain;
            int side=Side(f);
            double u=f.U,w=Weight(f),a=w*f.Power,v=f.Beat;
            double level=still?0:.53+.47*f.Energy;
            double sway=S(v)*level,follow=S(v-.7)*level,up=Arch(v*2)*level;
            double accent=f.BeatHit,hit=E(u,.035,.24,.54),echo=E(u,.32,.58,.90);
            double bias=S(u*Fx.Tau),travel=S(u*Fx.Tau-.72);
            double twist=0,shift=0,roll=0,lean=0,nod=0,jump=0,drive=0,flare=0;
            double step=0,knee=0,kick=0,spread=0,look=0,wink=0,blush=0;
            double voice=.31+.52*Arch(v*2+.6)+.24*accent;
            Reach leading=new Reach(),other=new Reach();
            switch(f.Cue) {
                case Cue.Solo:
                    leading=Reach.To(41,163,57,836,true);
                    other=new Reach(71+9*S(v-.6),106+14*S(v+.1));
                    shift=19*side; lean=2.5*side; roll=-4*side; nod=-6+4*C(2*v);
                    kick=32*up; step=51*up; flare=5; drive=3*C(v);
                    voice+=w*(.15+.16*S(4*v));blush=.46;break;
                case Cue.Hop:
                    leading=new Reach(84+29*up,113+28*up);
                    other=new Reach(78+33*up,113+22*up);
                    shift=-20*side; lean=-3.4*side; roll=5.1*side;
                    kick=60+78*up;step=134+67*up;knee=-73*up;
                    jump=8*up;flare=6+5*up;blush=.7;break;
                case Cue.Sway:
                    leading=new Reach(61+17*sway,102+22*sway);
                    other=new Reach(64-18*sway,104-23*sway);
                    shift=44*sway;lean=4.2*sway;roll=-5*follow;
                    drive=6*C(v-.7);flare=3;spread=44;look=.91;break;
                case Cue.Spin:
                    leading=new Reach(86+29*bias,108+34*bias);
                    other=Reach.To(46,179,3,947,true);
                    shift=56*side*bias;lean=side*7.2*travel;roll=-5*side*bias;
                    step=-201*hit+125*echo;kick=94*hit+62*echo;knee=-53*hit;
                    twist=-8.3*side*bias; drive=15*side*S(u*Fx.Tau+.4);flare=6.5;break;
                case Cue.Wave:
                    leading=new Reach(77+6*S(v),156+19*S(u*20.1+.3));
                    shift=17*side;roll=-6.3*side;look=1;wink=echo;
                    blush=.75;kick=41*up;step=65*up;flare=3;break;
                case Cue.Salute:
                    leading=Reach.To(74,160,99,674);
                    other=new Reach(72-10*follow,67-13*sway);
                    shift=25*side;lean=1.5*side;roll=(7+1.7*C(v))*side;look=1;wink=1;
                    nod=6*hit;step=108;kick=23;flare=6;blush=.9;break;
                case Cue.Shine:
                    leading=new Reach(123+11*up,147+5*follow);
                    other=new Reach(118+12*up,140-6*follow);
                    spread=85;roll=-5*side;flare=8+4*up;jump=4.8*up;
                    nod=-6;look=.85;blush=.82;break;
                case Cue.Play:
                    leading=Reach.To(61,155,25,927);
                    other=Reach.To(61,155,25,927);
                    shift=14*side; roll=4.2*side;nod=7*Arch(v*2);
                    kick=57*up; step=55*up; flare=6; blush=1;look=.9;wink=hit;break;
                case Cue.Encore:
                    leading=new Reach(112+21*sway,148+12*sway,true);
                    other=new Reach(111-21*sway,146-12*sway,true);
                    roll=4.9*follow;jump=5*up;flare=7;blush=.79;
                    spread=38;kick=33*up;step=44*up;break;
            }

            // Small changes to the exit, arm level and weight transfer give the next verse a different shape.
            switch(f.Cue) {
                case Cue.Solo:
                    if(f.Variation==2)other=Reach.To(65,175,122,708);
                    if(f.Variation==3) {look=.93;wink=echo;other=new Reach(109+13*sway,139+12*follow);}
                    break;
                case Cue.Hop:
                    if(f.Variation==1) {leading=new Reach(133+7*up,151,true);roll-=3*side;}
                    if(f.Variation==2) {kick*=.83;step*=.7;other=new Reach(52,74-9*follow);}
                    break;
                case Cue.Sway:
                    if(f.Variation==2) {leading=Reach.To(33,162,14,900,true);look=0;}
                    if(f.Variation==3) {shift*=.72;roll=4*follow;other=new Reach(82+13*follow,131);}
                    break;
                case Cue.Wave:
                    if(f.Variation==0)leading=new Reach(113+5*follow,148+20*S(18*u));
                    if(f.Variation==2)other=Reach.To(41,157,16,951,true);
                    if(f.Variation==3)other=new Reach(78-8*follow,158-18*S(20.1*u+.3));
                    break;
                case Cue.Salute:
                    if(f.Variation==3)other=new Reach();
                    if(f.Variation==2) {kick+=47*up; step*=1.4; nod-=7*hit;}
                    break;
                case Cue.Shine:
                    if(f.Variation==1)look=0;
                    if(f.Variation==2) {other=new Reach(83,105+8*sway);roll=6*side;}
                    break;
                case Cue.Play:
                    if(f.Variation==3) {look=0;lean=-4*side;roll=3*side;}
                    break;
                case Cue.Encore:
                    if(f.Variation==2) {look=.95; wink=echo;}
                    if(f.Variation==3) {step=96*up;kick+=37*up;flare+=2;}
                    break;
            }
            double x=32*sway+shift*a;
            double y=still?0:12+12*C(2*v+.21)*level+8*accent+.45*a*nod;
            double hip=2.65*follow+twist*a;
            double body=still?0:9.4*Math.Tanh((6.3*sway+lean*a+1.35*f.X+.17*a*roll)/9.4);
            double angle=still?0:7.7*Math.Tanh((4.4*S(v+.16)*level+1.9*f.X+.72*roll*a)/7.7);
            double leftL=Fx.Unit(sway),rightL=Fx.Unit(-sway);
            double lf=26*leftL*leftL,rf=26*rightL*rightL;
            double leftUp=lf+(side<0?kick*a:0),rightUp=rf+(side>0?kick*a:0);
            double lx=420-lf-a*(spread+(side<0?step:0));
            double rx=592+rf+a*(spread+(side>0?step:0));
            double bend=still?0:16*follow;
            double lBend=bend-10*leftL-(side<0?knee*a:0),rBend=bend+10*rightL+(side>0?knee*a:0);

            Reach l=side<0?leading:other,r=side>0?leading:other;
            double high=cheer&&!still?1:0;
            Arm left=Sleeve(-1,true,new Point(509,851),l,l.Upper!=0?w:0,1.8*follow,
                            StageJoint,angle,high*(1-.07*sway));
            Arm right=Sleeve(1,true,new Point(629,851),r,r.Upper!=0?w:0,-1.8*follow,
                             StageJoint,angle,high*(1+.07*sway));
            Canvas(StageScale,552,1766);
            Move(0,-a*jump/StageScale);
            // The tips trail the beat. Bound their world-space arcs rather than clipping the bitmap.
            Point leftRoot=Around(420,616,angle,StageJoint);
            Point rightRoot=Around(655,593,angle,StageJoint);
            leftRoot=Rotated(leftRoot.X,leftRoot.Y,body,564,1211);
            rightRoot=Rotated(rightRoot.X,rightRoot.Y,body,564,1211);
            double maxLeft=Math.Asin(Fx.Clamp((leftRoot.X+x+245)/892,.01,.99))/Rad-16.5;
            double minRight=31.8-Math.Asin(Fx.Clamp((1350-rightRoot.X-x)/881,.01,.99))/Rad;
            double wake=still?0:6.7+9.6*C(v-.68)*level+drive*a+f.Hair*2.8;
            double fan=still?0:4.6*Arch(2*v-.68)*level+flare*a;
            double trailL=Fx.Clamp(wake+fan,-10,maxLeft)-body-angle;
            double trailR=Fx.Clamp(wake-fan,minRight,23)-body-angle;
            Move(x,y);Turn(body,564,1211);Turn(angle,StageJoint.X,StageJoint.Y);
            Pivot(8043,420,616,trailL); Pivot(8051,655,593,trailR); Part(8059);Pop(3);
            if(side<0) {
                StageLeg(1,x,y,hip,rx,1757-rightUp,rBend);
                StageLeg(-1,x,y,hip,lx,1757-leftUp,lBend);
            } else {
                StageLeg(-1,x,y,hip,lx,1757-leftUp,lBend);
                StageLeg(1,x,y,hip,rx,1757-rightUp,rBend);
            }
            Move(x,y); Pivot(8027,564,1211,hip); Turn(body,564,1211);
            Upper(left);Upper(right);
            Part(8031);
            Pivot(8035,572,841,-4.7*follow+2.4*sway+.36*drive*a);
            Part(8039);
            Turn(angle,StageJoint.X,StageJoint.Y);
            Part(8047);Part(8055);Part(8063);
            Pivot(8067,543,589,-.08*angle+.4*follow);
            if(still) { Part(8071);Part(8074);Part(8079); }
            else {
                double gx=4.8*f.X+1.2*follow,gy=3.6*f.Y;
                double open=Math.Max(look*w,Tracking(f));
                Rouge(566,758,52,blush*w);
                EyePair(1072,564+gx,726+gy,-8.6,179,68,Math.Max(f.Blink,1-open),wink*w,side,true);
                Offset(8079,gx*.65,gy*.37-3.5*f.Energy);
                Turn(-8,573,778);Lips(573+gx*.5,778+gy*.34,Fx.Unit(voice),0,.79,false);Pop();
            }
            Pop();
            if(f.Cue==Cue.Solo&&w>.15&&Props(f)) {
                Point m=Around(573,778,angle,StageJoint);
                Microphone(side<0?left:right,m,Fx.Smooth((w-.15)/.52));
            }
            if(f.Cue==Cue.Play&&Props(f))HoldHeart(left,right,w,up,follow);
            if(left.Front)Lower(left);
            if(right.Front)Lower(right);
            Pop(5);
        }
    }
}
