using System;
using System.Windows.Media;
namespace MikuDesk
{
    internal sealed partial class PlushPattern
    {
        // The last layer has its own hinge. It follows the hat's motion, but
        // e.g. the cherry and the hat never rotate around the same point.
        void Trinket(){
            switch(id){
                case 7:
                    P("M-5 -15 C-8 -53 -62 -30 -58 -61 C-56 -78 -17 -85 3 -47 C22 -80 65 -80 61 -55 C60 -31 14 -49 9 -15 Q3 -10 -5 -15Z",Pool,4.2);
                    Dot(-82,-40,8,H,I,3.3);Dot(80,-40,6.5,Pool,I,3);
                    break;
                case 8: BerryPin(10,-31,1.27,14);break;
                case 9:
                    Dot(92,77,15,Pool,I,3);Dot(88,72,5,Milk);Dot(119,55,9,Milk,I,3);break;
                case 10:
                    Path("M34 -43 Q38 -76 61 -83",null,I,5.7);
                    O(35,-43,20,20,R,4.5);Oval(27,-50,6,4,Milk);break;
                case 11:
                    P("M-103 22 C-98 -14 -46 -33 -24 -6 C4 31 -35 59 -80 47 Q-105 43 -103 22Z",Milk,3.9);
                    Path("M-65 19 C-55 7 -37 15 -49 26 C-67 42 -101 23 -71 5 Q-38 -16 -23 17",null,D,7.5);
                    break;
                case 12:
                    P("M137 46 Q142 27 159 38 Q178 33 177 51 Q192 63 175 73 Q172 89 155 81 Q140 91 135 74 Q113 72 125 56 Q124 45 137 46Z",G,4.6);
                    Oval(151,60,14,10,Milk);break;
                case 14:
                    Path("M-137 67 Q-145 84 -140 102",null,I,4);Star(-140,105,18,G,0,3.5);break;
            }
        }
    }

    internal sealed partial class PlushRig
    {
        double Liveliness {
            get{
                if(f.Plain||pose==Pose.Sleep)return 0;
                double work=pose==Pose.Office?Math.Max(f.Work.Click,f.Work.Nod):0;
                double pulse=pose==Pose.Dance||pose==Pose.Cheer?f.BeatHit:0;
                return Fx.Unit(Math.Max(Math.Max(f.Excited,work),Math.Max(pulse,f.DragSpeed)));
            }
        }
        void Ornament(double sway){
            int n=suit.Id;
            if(n<7)return;
            double e=Liveliness,settle=pose==Pose.Sleep?.25:1;
            double movement=f.Plain?0:settle*(.38*S(2.6*t-.2)+.25*S(1.67*t+1));
            double wobble=f.Plain?0:Fx.Clamp(1.7*sway+2.9*movement-.35*a.Roll,-14,14);
            switch(n){
                case 7:
                    Scale(1-.06*e,1+.083*movement+.12*e,0,-15);
                    HeadPiece(PlushLayer.Trinket,0,-15,wobble);Pop();break;
                case 8:
                    HeadPiece(PlushLayer.Trinket,8,-5,.57*wobble+4*e);break;
                case 9:
                    Move(1.2*movement,-6*movement-8*e);
                    Layer(PlushLayer.Trinket);Pop();break;
                case 10:
                    HeadPiece(PlushLayer.Trinket,24,-31,wobble*1.36+4*e);break;
                case 11:
                    HeadPiece(PlushLayer.Trinket,-64,14,1.15*wobble+7*e);break;
                case 12:
                    Move(movement*2+e*2,3*movement-.42*wobble);
                    HeadPiece(PlushLayer.Trinket,133,40,.73*wobble);Pop();break;
                case 13:
                    if(!f.Plain){
                        double q=(t*1.7)%8.6;
                        double glint=Math.Max(e,Frame.Arch(q,0,.24,.34,.97));
                        if(glint>.012){Alpha(glint);Spark(-6,14,15*glint,Paper);Spark(15,32,8*glint,Paper);Pop();}
                    }
                    break;
                case 14:
                    HeadPiece(PlushLayer.Trinket,-137,67,1.35*wobble+6*e);break;
                case 15:
                    double p=f.Plain?0:f.Beat;
                    for(int i=0;i<3;i++){
                        double g=f.Plain?0:Fx.Unit(.21+.17*S(t*3.7+i*2)+e*.64+
                            (pose==Pose.Dance?.31*f.Energy*S(2*p+i*1.4):0));
                        double h=4+g*14;
                        Box(-83-i*8,14-h,5.2,h,1.7,i==1?suit.Bead:suit.Ribbon);
                        Box(79+i*8,14-h,5.2,h,1.7,i==1?suit.Ribbon:suit.Bead);
                    }
                    break;
            }
        }
        void Ear(bool left,double angle){
            int n=suit.Id;
            var flap=suit.Piece(left?PlushLayer.EarL:PlushLayer.EarR);
            if(flap==null)return;
            double sign=left?-1:1;
            if(!f.Plain&&(n==1||n==2||n==4||n==5)){
                double q=(t+(left?0:.116)+2*n)%9.83;
                double awake=pose==Pose.Sleep?.12:1;
                double twitch=awake*(Fx.Pulse(q,.10,.29)-.65*Fx.Pulse(q-.22,.085,.32));
                double press=(f.PatX*sign>0?1:.38)*(Fx.Pulse(f.Pat,.092,.32)-.55*Fx.Pulse(f.Pat-.20,.14,.39));
                angle+=sign*(n==1?6.5:n==4?2.8:4.8)*(twitch-press);
            }
            Turn(angle,81*sign,47);d.DrawDrawing(flap);
            if(n==6){
                double close=Math.Max(f.Plain?0:f.Blink,Math.Max(left?a.LidL:a.LidR,a.Sleep));
                double open=1-Ramp(close,.13,.93);
                if(open<.12)Line(sign*92-10,-5,sign*92+10,-5,suit.InkColor,5);
                else{
                    Oval(sign*92,-6,11,17*open,suit.InkColor);
                    if(open>.45)Dot(sign*92+(left?-3:3),-6-6*open,4*open,Paper);
                }
            }
            Pop();
        }
        void HeadPins(double sway){
            double left=.88*a.Fringe+.43*sway,right=.88*a.Fringe+.34*sway;
            int n=suit.Id;
            if(!f.Plain&&n==3){
                double fly=pose==Pose.Sleep?0:Fx.Unit(.7*f.Happy+.62*Liveliness+.56*Frame.Arch(t%13.1,0,.9,1.7,2.5));
                Move(-22*fly,(S(t*12)*4-25)*fly);
                HeadPiece(PlushLayer.ClipL,-102,74,left-20*fly);Pop();
            }else HeadPiece(PlushLayer.ClipL,-102,74,left);
            HeadPiece(PlushLayer.ClipR,102,74,right);
        }
    }
}
