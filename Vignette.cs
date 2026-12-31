using System;
using System.Windows;
using System.Windows.Media;

namespace MikuDesk
{
    // Short performances reconstructed directly from the supplied cutout sets.
    // Every rotation below uses the joint's position on the original 1080 x 1920 canvas.
    internal sealed class Vignette : Reactions
    {
        readonly double scale;
        static readonly Brush Tab=ColorBrush("#674830"),TabLight=ColorBrush("#FFF6D9"),NoteLight=ColorBrush("#FFFCE9");
        double t,u,w,side,variation;
        Frame f;
        static double S(double v){return Math.Sin(v);}
        static double C(double v){return Math.Cos(v);}
        internal Vignette(DrawingContext dc,double px):base(dc){scale=px;}
        void Use(double z,double x,double y){
            detail=scale*z;Size(z);Move(-x,-y);
        }
        void Attach(Frame a){
            f=a;t=f.SceneT;u=f.SceneU;side=f.SceneSide;variation=f.SceneVariant;
            w=Frame.Arch(u,.08,.22,.77,.95);
        }
        internal void Carry(Frame a){
            Attach(a);t=f.Enter;w=f.W;
            Move(0,-Actor.RingOffset);
            if(f.DragKind==2){
                Turn(f.Swing*.68);
                Use(.149,545,438);
                Cable(true);Pop(3);
                Dot(0,1,4.1,Aqua,InkBlue,1.5);Dot(-.8,.2,1.35,Paper);
            }else{
                Turn(f.Swing*.85);
                Use(.282,597,672);
                Lifted(true);Pop(3);
            }
            Pop();
        }
        internal void Act(Frame a){
            Attach(a);
            switch(f.Scene){
                case Scene.Folder:Folder();break;
                case Scene.Cable:
                    double ang=14*S(t*2.8+.22)*(.59+.41*w)+f.PlayImpulse*9;
                    Dot(0,-244,5.5,Aqua,InkBlue,1.5);
                    Dot(-1.5,-245.5,1.35,Paper);
                    Move(0,-244);Turn(ang);Use(.181,545,393);
                    Cable(false);Pop(4);
                    break;
                case Scene.Teeter:Teeter();break;
                case Scene.Figurine:Figurine();break;
                case Scene.Valentines:Valentines();break;
                case Scene.Hammock:Hammock();break;
            }
        }
        void Lifted(bool drag){
            double movement=drag?f.DragSpeed:.5-.5*C(5*t);
            double sway=drag?f.Swing:S(t*3.3-.43)*7.8;
            double lag=drag?f.Lag:9.1*S(t*3.3-1.16);
            double speed=drag?f.DragSpeed:Math.Max(0,S(t*5));
            double bob=1.3*S(t*4.1);
            double squint=drag?f.DragSpeed:Frame.Arch(u,.14,.27,.33,.46);
            double excited=drag?Math.Max(f.DragSpeed,f.Cue==Cue.Shake?f.W:.08):Math.Max(.09,w);
            double flutter=15*speed*S(t*14),fall=9.8*S(t*4.17);
            // The rear heel and nearer shin trail the waist independently.
            Pivot(6017,546,705,7.9+fall+flutter+sway*.57);
            Pivot(6021,605,690,-sway*.25-fall*.7-flutter*.65);
            Part(6025);Part(6029);
            Pivot(6009,240,604,lag*.43+S(t*3.7-.31)*3.5);
            Part(6013);
            Pivot(6033,365,774,sway*.3+S(3.7*t-.46)*5.3+excited*4.7);
            Pivot(6037,413,755,lag*.8+S(t*5.6-1.6)*5.8);
            Pivot(6041,458,672,sway*.41+S(t*5.23)*6-6.1*excited);
            Turn(bob+f.X*2.16+speed*2*S(t*8),380,679);
            Part(6045);Part(6049);Part(6053);
            Move(f.X*4,f.Y*3);
            if((drag&&f.Cue==Cue.Dizzy&&f.W>.48)||(speed>.74&&t>.58))
                Part(6062);
            else if(squint>.54||f.Blink>.66||(f.Cue==Cue.Shake&&f.W>.48))
                Part(6063);
            else Part(6061);
            Offset(6067,0,-6*movement);
            Part(squint>.18||t<1.07||C(t*3.3)>.08?6058:6057);
            Pop();
            Part(6071);
            Pivot(6075,445,596,lag*.5+S(3.5*t-.58)*3.6-bob-1.3);
            Pop();
        }
        void Folder(){
            double reveal=Frame.Arch(u,.065,.284,.694,.939)*(1-.64*Fx.Pulse(f.EncoreAge,.24,.91));
            double squeak=Frame.Arch(u,.24,.31,.35,.44);
            double y=-11*reveal+1.9*S(t*5.35)*w;
            Move(0,y);
            Use(.281,539,1152);
            // Both halves of the folder breathe. The rim remains in front of the hands.
            double hinge=Frame.Arch(u,.164,.403,.641,.887);
            Move(-85*hinge,13*hinge);Turn(-7.5*hinge,410,1127);Part(6005);Pop(2);
            double lift=(1-reveal)*199-36*squeak;
            d.PushClip(new RectangleGeometry(new Rect(95,134,898,1015)));
            Move(0,lift);
            Scale(.74+.26*reveal,.67+.33*reveal,539,903);
            Turn(3.45*S(t*3.2),524,899);
            Alpha(Fx.Smooth((reveal-.05)/.54));Lifted(false);Pop(5);
            if(reveal<.68){
                Alpha(1-Fx.Smooth((reveal-.05)/.58));Move(0,43*(1-reveal)-65*reveal);
                Part(6079);Part(6083);Pop(2);
            }
            Move(128*hinge,7*hinge);Turn(9.5*hinge,569,1106);
            Turn(1.7*S(t*8)*reveal,519,1141);Part(6087);
            Move(554,1018);Turn(-6.8);
            Box(-47,-28,94,56,11,TabLight,Tab,3.35);
            Text("01",1,1,42,Tab,Display);Pop(5);
            Pop(3);
            if(reveal>.1){
                Alpha(reveal);
                Spark(-77,-167+y,6.6+S(9*t)*1.4,Gold);
                Spark(68,-138+y,4+S(8*t),Paper);
                Pop();
            }
        }
        void Cable(bool drag) {
            double roll=drag?f.Swing:.88*16.5*S(t*2.8+.22);
            double lag=drag?f.Lag:14*S(t*2.8-.47);
            double breath=2.2*S(t*2.5);
            double kick=drag?f.DragSpeed*9+3:3+5*w;
            double head=1.78*S(3.45*t)+f.X*2.4;
            Pivot(22003,569,1186,lag*.74+S(t*3.68-.609)*6);
            Pivot(22007,558,691,lag*.53+S(t*3.33)*3);
            Part(22011);Part(22015);Part(22019);
            Part(22023);
            Turn(head,663,823);
            Part(22027);Part(22031);Part(22035);
            Offset(f.Blink>.58 || f.Cue==Cue.Dizzy&&f.W>.28||(!drag&&C(t*3.6)<-.14)?22040:22039,f.X*3,f.Y*2);
            Pop();
            Part(22044);
            d.PushClip(new RectangleGeometry(new Rect(506,drag?438:393,96,773)));Part(22048);Pop();
            Part(22052);Part(22056);
            Part(22060);
            Pivot(22064,522,1060,-kick*S(5.15*t)+.22*roll);
            Pivot(22068,475,1024,kick*S(5.15*t-.64)+.13*roll);
            Part(22072);
            Pivot(22076,814,742,lag*.39+breath+1.8*S(4.4*t-1.41));
        }
        void Teeter(){
            double yaw=S(t*4.15)*w;
            double spread=w*S(t*5.38);
            double angle=-9+10.5*yaw-4.9*f.PlayImpulse;
            Move(0,-4);
            // Balance on the foot as if standing on a tiny rotating record.
            Oval(0,0,43,5,InkBlue);Oval(0,-1.4,40,3.2,Pond);Oval(0,-1.8,29,2.65,InkBlue);
            Dot(35*S(t*4.2),-1.9+2.8*C(t*4.2),1.51,Gold);
            Use(.217,665,1680);
            Turn(angle,665,1675);
            Part(9019);
            Pivot(9015,603,1247,11.6*spread);
            Part(9023);
            Turn(yaw*5.3,673,1195);
            Part(9003);
            double toss=6*S(4.1*t-1.73)+3.8*spread;
            Pivot(9007,776,815,toss-angle*.53);
            Pivot(9011,892,899,toss-angle*.42);
            Pivot(9027,696,1015,16*yaw-9.8*spread);
            Pivot(9031,783,1064,-18*yaw+20.8*spread-10.5);
            Part(9035);Pivot(9039,745,1027,-yaw*7+5.1*S(4.3*t-1));Part(9043);
            Turn(-5.1*yaw,809,952);Part(9047);Part(9051);Part(9055);Part(9059);
            Pop(6);
            double h=18*C(t*4.1);
            Star(-93+h*.35,-119+h,7,180*u,Gold);
            Spark(93-h,-139-h,5.6,Ocean);
        }
        void Figurine(){
            // Two animated rods support the original figure. The support remains attached to the turntable.
            double hi=Frame.Arch(u,.14,.315,.64,.81);
            double tilt=4.2*S(t*3.3)+2.7*f.PlayImpulse;
            double fan=6+S(t*5.5-.3)*4;
            double spin=1-.20*Math.Pow(S(t*1.37),4);
            Move(0,-2);Scale(spin,1);
            Use(.325,540,1346);
            Part(16003);Part(16007);Part(16011);Part(16015);
            Turn(tilt,535,1304);
            Part(16019);
            Pivot(16023,586,744,-fan+2*tilt);
            Pivot(16027,483,740,fan+tilt*1.15);
            Part(16031);Part(16035);Part(16039);Part(16043);
            Pivot(16047,580,1090,hi*(-12.8+7.4*S(t*5.4)));
            Part(16051);Part(16055);Part(16059);
            Turn(-tilt*1.6,547,790);
            Part(16063);Part(16067);Stretch(16071,0,0,1,1-.82*f.Blink);Part(16075);Pop();
            Turn(hi*18+S(t*3.1)*10,517,838);Part(16079);
            Pivot(16083,467,889,-S(t*4.1)*24);Pop();
            Pivot(16087,624,855,tilt+hi*3.7);
            Pop(5);
            if(hi>.01) {
                Alpha(hi);
                for(int i=0;i<3;i++){
                    double v=(t*.56+i/3.0)%1;
                    Note(55+13*v,-168-v*66,Math.Max(.02,Math.Sin(v*Math.PI)*.76),14+3*S(t*3+i),i==1?Rose:Ocean);
                }
                Pop();
            }
        }
        void Valentines(){
            double inhale=.5-.5*C(t*2.6),open=Frame.Arch(u,.156,.39,.67,.86);
            double roll=6*S(t*2.31)*w+4.1*f.PlayImpulse;
            // Restore support behind the knees. The original compositing masks over
            // this part of the drawing were designed for a full-screen red background.
            Move(-13,-39+1.92*S(t*2.31));Turn(roll*.36);
            Path("M-73 -28 C-75 -61 -40 -62 -9 -43 C18 -64 68 -66 64 -24 C61 3 32 15 0 24 C-32 19 -71 5 -73 -28Z",Candy,InkBlue,1.85);
            Path("M-68 -17 Q-52 6 -4 13 Q35 6 61 -17 C56 5 25 16 0 22 C-35 18 -64 3 -68 -17Z",Rose);
            Path("M-65 -37 Q-64 -46 -55 -48 M-59 -22 L-56 -19 M-50 -14 L-46 -11 M-39 -8 L-35 -6 M-27 -3L-23 -2",null,Paper,1.85);
            Pop(2);
            Use(.241,513,1686);
            Move(0,-6*inhale);
            Turn(roll*.28,457,1284);
            Path("M294 1260Q315 1398 430 1383L579 1362 607 1480 Q441 1583 259 1460 L288 1360Z",InkBlue,InkBlue,6.5);
            Path("M268 1428 Q359 1475 479 1468 L473 1484 Q343 1488 266 1441Z",Aqua);
            Pivot(21011,479,895,-roll*.24);
            Part(21015);Part(21019);Part(21023);Part(21027);Part(21031);
            Turn(roll,409,977);
            Part(21035);Part(21039);Part(21043);
            Offset(f.Blink>.53||open>.5&&C(t*3.56)<-.04?21047:21048,3*S(t*2),-1.3*inhale);
            Offset(21052,0,-4*inhale);
            Part(21060);
            Pivot(21064,218,948,-roll*.61);
            Pop();
            Pivot(21068,556,1244,15*open);
            Pivot(21072,248,1296,-14*open);
            Pop(2);
            Part(21076);Part(21080);
            Pivot(21096,622,1241,-2.27*S(t*2.31));Pivot(21100,558,1247,-2.7*S(t*2.31-.65));
            Pop(2);
            // Hands gather a little heart, then release it into the shower.
            double tx=-17-21*open,ty=-94-9*open;
            Heart(tx,ty,14+19*open+1.8*S(t*6),0,3*S(t*4),scale);
            for(int i=0;i<16;i++){
                double v=(u*1.18+i*.17305)%1;
                double x=-99+(i*31)%197+17*S(5*v+i*.91);
                double y=-237+205*v;
                if(Math.Abs(x+24)<29&&y< -109&&y> -189)continue;
                double z=Frame.Arch(v,0,.16,.77,1)*w;
                if(z>.01)Heart(x,y,z*(9.4+i%3*3.1),i%2,22*S(v*5.3+i*3.1),scale);
            }
        }
        void Hammock(){
            double angle=10.3*S(3.14*t)-2.8+7*f.PlayImpulse;
            double kick=7.5*S(t*5.2);
            double b=(1-C(t*2.1))*.5;
            double lift=(.5+.5*C(t*3.14))*12;
            Move(0,-10-lift);
            Use(.246,500,1204);
            Turn(angle,500,944);
            Part(23003);Part(23007);
            Pivot(23011,535,720,kick);Part(23015);Part(23019);
            Pivot(23023,697,758,-kick*.8);Part(23027);
            Turn(-angle*.24+2*b,356,703);
            Part(23031);Part(23035);Part(23039);
            Part(f.Blink>.63||b>.39?23043:23044);
            Part(23048);Pop();
            Part(23052);Part(23056);
            Pivot(23060,423,1034,-3.8*b);
            Pop(4);
            double amp=Fx.Smooth((b-.41)/.46);
            if(amp>.01){
                for(int i=0;i<2;i++){
                    double a=(t*.59+i*.5)%1;
                    Alpha(amp*Frame.Arch(a,0,.17,.67,1));
                    Text("z",-48-23*a,-220-31*a,12+7*a,Ocean,Black);Pop();
                }
            }
        }
    }
}
