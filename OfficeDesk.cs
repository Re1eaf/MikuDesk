using System;
using System.Windows;
using System.Windows.Media;

namespace MikuDesk
{
    // Both rigs use the same desktop. The origin is the middle of the
    // key bed and all returned hand targets are in the pet's world coordinates.
    internal sealed class OfficeDesk : Ink
    {
        readonly double s,y,cx,mouseX,mouseY;
        readonly DeskMotion a;
        readonly Frame f;
        internal readonly double Center;
        internal readonly Point Left,Right;
        static readonly Brush LineInk=ColorBrush("#101B26"), Case=ColorBrush("#283644"), Low=ColorBrush("#415463"),
            EdgeLight=ColorBrush("#71909B"), Foam=ColorBrush("#F1FCFC"), Rim=ColorBrush("#BCD4DE"),
            ShadeUnder=ColorBrush("#87ACBA"),SeatTeal=ColorBrush("#2DC0C2"),DarkTeal=ColorBrush("#1A737F"),
            DeskWhite=ColorBrush("#E6F2F5"), ButtonKey=ColorBrush("#EFF9FB"), HotKey=ColorBrush("#6DFFF1"),
            Lit=ColorBrush("#49D9D3"), Glow=ColorBrush("#5343F5E9"), Dim=ColorBrush("#365767"),
            Pink=ColorBrush("#ED5677"), Cherry=ColorBrush("#FFB6C7"), Detail=ColorBrush("#617687"),
            Floor=ColorBrush("#2915212E"), Shadow=ColorBrush("#31143348");
        static readonly Brush Finish=Shade("#FCFFFF","#D7EAF1",77),
                              Shell=Shade("#3E5261","#243141",74), Back=Shade("#2B3949","#1C2735",92);
        static Brush Shade(string from,string to,double angle){
            var b=new LinearGradientBrush((Color)ColorConverter.ConvertFromString(from),(Color)ColorConverter.ConvertFromString(to),angle);
            b.Freeze();return b;
        }
        internal OfficeDesk(DrawingContext dc,Frame frame):base(dc){
            f=frame;a=f.Work;s=DeskMotion.ScaleFor(f.Look);y=DeskMotion.SurfaceFor(f.Look);
            cx=15;Center=cx*s;
            double ease=Fx.Smooth(a.Mouse);
            mouseX=69+5*a.MouseX*ease;mouseY=-1+2.7*a.MouseY*ease;
            double l=-1+a.LeftX,r=30+a.RightX;
            double idle=f.Plain?0:.58*Math.Sin(f.Flow*1.71);
            double ly=-5.9+7.4*a.L-1.85*a.LeftLift+1.6*a.Rest+idle;
            double ry=-6.2+7.7*a.R-1.87*a.RightLift+1.6*a.Rest-idle;
            Left=new Point(s*l,y+s*ly);
            Right=new Point(s*Fx.Mix(r,mouseX,ease),y+s*(Fx.Mix(ry,mouseY-2.8+4.9*a.Click-1.7*a.ClickReturn,ease)-47*ease*(1-ease)));
        }
        // Screen right is Miku's left hand. Keep the desk in viewer coordinates.
        void Begin(){Move(0,y);Size(s);}
        internal void Seat(){
            Begin();
            double floor=-y/s;
            double seat=Math.Min(floor-14,30);
            if(!f.Plain){
                Oval(0,floor-.8,108,3.2,Floor);
                Oval(cx,floor-1.2,44,3.3,Shadow);
            }
            // Soft headrest, upholstered edges and a small wheeled base.
            double half=f.Look==0?41:37;
            Box(cx-half,-53,2*half,seat+53,16,Case,LineInk,1.55);
            Box(cx-half+2.6,-50,2*half-5.2,seat+48,14,SeatTeal,LineInk,1.15);
            Box(cx-half+7,-48,2*half-14,seat+46,13,Back);
            Box(cx-17,-54,34,10,4.8,Low,LineInk,1.2);
            Box(cx-5,seat+1,10,Math.Max(3,floor-seat-6),3,Low,LineInk,1.35);
            Box(cx-24,floor-9.3,48,5.6,2.6,Low,LineInk,1.25);
            for(int i=-1;i<=1;i+=2){
                Box(cx+21*i-3.5,floor-6,7,6,2.4,LineInk);
                Line(cx+21*i-1,floor-4,cx+21*i+1,floor-4,Detail,1.25);
            }
            Box(cx-half-3,seat-6,half*2+6,12,5.75,Low,LineInk,1.46);
            Box(cx-half-2,seat-5,half*2+4,6,3.2,SeatTeal,LineInk,1.1);
            Pop(2);
        }
        internal void Table(){
            Begin();
            double floor=-y/s;
            for(int i=-1;i<=1;i+=2){
                double x=96*i;
                Box(x-6,10,12,floor-12,3.7,Rim,LineInk,1.5);
                Box(x-5,14,6,Math.Max(.5,floor-18),2.8,Foam);
                Box(x-5,15,10,6,1,ShadeUnder);
                Box(x-8,floor-5,16,5,2.4,Low,LineInk,1.2);
                Line(x-4,floor-3,x+3,floor-3,Lit,1);
            }
            // Chamfered plywood edge with a one-piece outline.
            Path("M-104 -13 Q-103 -15 -100 -15 H100 Q103 -15 104 -13 L114 8 V14 Q114 18 109 18 H-109 Q-114 18 -114 14 V8 Z",Rim,LineInk,1.67);
            Path("M-104 -13 Q-103 -15 -100 -15 H100 Q103 -15 104 -13 L114 8 Q114 11 110 11 H-110 Q-114 11 -114 8 Z",Finish,LineInk,1.39);
            Line(-108,12.8,108,12.8,Foam,1.35);
            Box(-106,14,27,2,1,Detail);
            Box(-106,14,7+17*a.Typing,2,1,SeatTeal);
            Box(91,13.6,8,2.6,1.3,Low);Dot(103,14.8,1.42,Pink);
            Keys();Mouse();
            // A small blue-green mug with a leek-shaped stirrer.
            Oval(93,1,11.4,2.9,Shadow);
            Path("M99 -12 C109 -14 108 -5 100 -5",null,LineInk,4.4);
            Path("M99 -12 C109 -14 108 -5 100 -5",null,Foam,2);
            Path("M85 -15 Q93 -18 101 -15 L100 -1 Q99 2 93 2 Q86 2 86 -1 Z",SeatTeal,LineInk,1.28);
            Oval(93,-14.5,7.5,1.95,LineInk);Oval(93,-14.7,6.1,1.18,Low);
            Line(93,-14.7,89,-25.4,LineInk,3.7);
            Line(93,-14.7,89,-25.4,Lit,1.95);
            Line(92,-18,93,-24.5,LineInk,2.8);
            Line(92,-18,93,-24.5,SeatTeal,1.37);
            Spark(93,-6.25,3.62,Paper);
            Pop(2);
        }
        void Keys(){
            Move(cx,.55);
            Box(-36,-6,72,14.6,3.25,ShadeUnder,LineInk,1.25);
            Box(-36,-7.4,72,13.6,2.8,Case,LineInk,1.14);
            int left=(int)Math.Round((14.8+a.LeftX)/5.23), right=(int)Math.Round((45.8+a.RightX)/5.23);
            for(int row=0;row<3;row++){
                for(int i=0;i<13;i++){
                    if(row==2&&i>3&&i<9)continue;
                    double x=-33.6+5.23*i+(row==1?.66:0),h=row==2&&i==3?30.9:4.28;
                    double press=i==left&&row==1?a.L:i==right&&row==1?a.R:0;
                    var color=i==12&&row==0?Pink:(i==0&&row==1||h>6)?Lit:ButtonKey;
                    if(press>.04){
                        Alpha(press*.72);Box(x-3.25,-7.4,11.4,13.4,3,HotKey);Pop();
                        color=HotKey;
                    }
                    Box(x,-5.8+3.96*(2-row)+.9*press,h,2.88,.63,color);
                }
            }
            if(a.L>.02||a.R>.02){
                Alpha(Math.Max(a.L,a.R));
                Line(-31,7.6,31,7.6,HotKey,1.75);Pop();
            }
            Pop();
        }
        Brush ClickColor {get{return a.Button==DeskButton.Right?Pink:a.Button==DeskButton.Middle?GoldClick:HotKey;}}
        static readonly Brush GoldClick=ColorBrush("#FFD16A");
        void Mouse(){
            Box(55,-9.2,30,17.2,5,Dim,LineInk,1.03);
            if(a.Click>.01){
                Alpha(a.Click);
                Box(55,-9.2,30,17.2,5,null,ClickColor,1.9);
                Pop();
            }
            Move(mouseX,mouseY);
            Oval(0,2.75,8,4.75,Shadow);
            Box(-6,-5+a.Click*.82,12,11.7,5.2,Foam,LineInk,1.42);
            Line(0,5,0,.3,LineInk,.86);
            Box(-1.4,.8,2.8,3.5,1.3,SeatTeal);
            if(a.Click>.02){Alpha(a.Click);Box(a.Button==DeskButton.Right?-4.25:a.Button==DeskButton.Middle?-1.55:1.1,1.45,3.1,3.3,1.5,ClickColor);Pop();}
            Pop();
        }
        void MouseFeedback(){
            // Draw the short glints above the cuff. This also works for wide
            // sleeves which completely obscure the button under the hand.
            double u=a.ClickWave;
            if(u<=0||u>=1)return;
            double alpha=Frame.Arch(u,0,.104,.32,1);
            double reach=Fx.Smooth(u),radius=9.4+6.4*reach;
            double len=1.5+4.2*(1-reach);
            Move(mouseX,mouseY);Alpha(alpha);
            for(int j=0;j<3;j++){
                double deg=(a.Button==DeskButton.Right?73:107)+j*39;
                Turn(deg);
                Line(radius,0,radius+len,0,LineInk,3.75);
                Line(radius,0,radius+len,0,ClickColor,2.1);
                Pop();
            }
            Pop(2);
        }
        internal void Front(){
            Begin();
            MouseFeedback();
            // Desktop projection: the front edge follows the monitor's bottom bezel.
            Move(-72,0);Turn(3.6);
            Oval(0,5.4,24,3.25,Shadow);
            Path("M-21 2 L-17 -4 Q-16 -5 -14 -5 H18 Q21 -5 21 -3 V-1 L17 5 Q16 7 13 7 H-18 Q-21 7 -21 5 Z",Low,LineInk,1.35);
            Path("M-20.7 2 L-17 -4 Q-16 -5 -14 -5 H18 Q22 -5 20 -2 L16.5 3 Q16 4.5 13 4.5 H-18 Q-22 4.5 -20.7 2 Z",Shell,LineInk,1.15);
            Oval(0,.35,9.1,2.1,Dim);
            Turn(-3.6);
            Path("M-6 -21 H6 L6.5 -1 Q6 1.5 0 1.5 Q-6 1.5 -6.5 -1 Z",Shell,LineInk,1.42);
            Line(-3.6,-14,-3.6,-2.3,Lit,1.17);
            Pop(3);
            // Rear of a monitor facing Miku. A small meter responds to the
            // fictional keys; it never displays any desktop or input content.
            Path("M-108 -69 L-31 -60 Q-27 -59 -27 -55 L-29 -12 Q-29 -8 -33 -8 L-111 -13 Q-115 -13 -115 -17 L-112 -65 Q-112 -69 -108 -69 Z",Low,LineInk,1.68);
            Path("M-108 -67 L-35 -59 Q-31 -58 -31 -54 L-33 -13 Q-33 -10 -36 -10 L-111 -14 Q-114 -15 -114 -18 L-111 -64 Q-111 -67 -108 -67Z",Back,LineInk,1.12);
            Move(-73,-38);Turn(4.6);
            Line(-34,-23,35,-21,EdgeLight,.86);
            Line(-34,-21,2,-20,Dim,.91);
            for(int i=0;i<7;i++)Line(15+i*3,-18,16+i*3,-15,LineInk,1.27);
            Move(-3,-1);
            Turn(6);
            Text("01",0,-.4,17.8,SeatTeal,Display);Pop(2);
            for(int i=0;i<5;i++){
                double v=1.75+(i==1?2.3:i==3?1.7:i==2?1.3:.35);
                double flash=Fx.Unit(a.L*(1-i*.23)+a.R*i*.24+a.Click*.87);
                double amount=a.Typing*(.52+.48*Math.Sin(f.Time*10+i*1.8));
                double full=v+amount*3.7+flash*5;
                Box(-11+i*3.9,13-full,2.55,full,1.2,flash>.18?HotKey:SeatTeal);
            }
            if(a.Typing>.02){Alpha(.9*a.Typing);Line(-32,18,30,17,Lit,1.41);Pop();}
            Box(26,12,5.4,2.4,1.2,Pink);
            if(a.ClickWave>.001){
                Alpha(Frame.Arch(a.ClickWave,0,.17,.46,1));
                Box(-20,16,36,2.4,1.2,ClickColor);Pop();
            }
            Pop(2);Pop(2);
        }
    }
}
