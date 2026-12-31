using System;
using System.Windows;
using System.Windows.Media;

namespace MikuDesk
{
    internal class Reactions : Ink
    {
        static readonly Effect[] forHead={Effect.Heart,Effect.Flower,Effect.Glint,Effect.Notes,Effect.Bubble,Effect.Pop};
        static readonly Effect[] forFace={Effect.Pop,Effect.Star,Effect.Question,Effect.Heart,Effect.Notes};
        static readonly Effect[] forTail={Effect.Wind,Effect.Whirl,Effect.Glint,Effect.Flower,Effect.Star};
        static readonly Effect[] forFoot={Effect.Puff,Effect.Notes,Effect.Glint,Effect.Whirl};
        static readonly Effect[] fond={Effect.Heart,Effect.Flower,Effect.Notes,Effect.Glint};
        static readonly Effect[] dance={Effect.Notes,Effect.Star,Effect.Trail,Effect.Pop,Effect.Heart};
        internal static Effect Select(Repertoire rx,Zone region,int look,Pose pose,Cue act,int chain) {
            if(region==Zone.Shake)return Effect.Whirl;
            if(chain==5||chain==12)return Effect.Leek;
            if(region==Zone.Hold)return Effect.Heart;
            if(pose==Pose.Dance||pose==Pose.Cheer)return rx.NextEffect(72+look,dance);
            var choices=region==Zone.Rub?fond:region==Zone.Head?forHead:region==Zone.Face?forFace:
                region==Zone.Foot?forFoot:forTail;
            return rx.NextEffect((int)region+look*100,choices);
        }
        internal Reactions(DrawingContext dc):base(dc){}
        static double S(double v){return Math.Sin(v);}
        static double C(double v){return Math.Cos(v);}
        internal static readonly Brush InkBlue=ColorBrush("#153441"),Ocean=ColorBrush("#25B9C3"),Aqua=ColorBrush("#52DED1"),
            Soft=ColorBrush("#B4F9EC"),Apricot=ColorBrush("#FFBE6B"),Gold=ColorBrush("#FFE373"),
            Rose=ColorBrush("#F45776"),Candy=ColorBrush("#FF95AA"),Cerulean=ColorBrush("#75CEE9"),
            Leaf=ColorBrush("#3FC28D"),Stem=ColorBrush("#ECFFCD"),Pond=ColorBrush("#298F7F"),
            EdgeDark=ColorBrush("#153543"),SoftWhite=ColorBrush("#DCFFFFFF"),SeaLine=ColorBrush("#168790"),
            GreyBlue=ColorBrush("#365D70");
        static readonly Brush[] colors={Ocean,Rose,Aqua,Gold,Candy,Cerulean};
        static readonly Brush[] dream={Soft,Gold,Cerulean,Candy};
        static readonly Brush Float=ColorBrush("#44BCF8F8");
        static readonly int[] paperBits={8085,8098,8113,8086,8102,8114,8088,8104,8117,8120};
        internal void Heart(double x,double y,double px,int variant,double angle,double quality){
            double save=detail;detail=quality;
            Move(x,y);Turn(angle);
            int id=21109;
            if(variant%3==1){
                PathHeart(px,Candy);
            }else if(variant%3==2){
                PathHeart(px,Aqua);
            }else Sprite(id,-px*.5,-px*.45,px,px*.9);
            Pop(2);detail=save;
        }
        void PathHeart(double px,Brush b){
            Size(px/22);
            Path("M0,-4 C4,-12 13,-8 10,-1 Q9,4 0,10 Q-9,4 -10,-1 C-13,-8 -4,-12 0,-4Z",b,InkBlue,1.7);
            Path("M-7,-2 Q-7,-5 -4,-5.5",null,Paper,1.6);Pop();
        }
        internal void Note(double x,double y,double s,double angle,Brush b){
            Move(x,y);Turn(angle);Size(s);
            Path("M-1.5 -6 Q-1.5 -7.6 .2 -7.8 L6.5 -9.8 6.5 -6.2 1.4 -4.7 1.4 3.6 C1.3 9 -8 10 -8 5.6 C-8 3 -5.4 1 -1.5 1.2 Z",b,SoftWhite,.85);
            Pop(3);
        }
        internal void Star(double x,double y,double radius,double deg,Brush b){
            Move(x,y);Turn(deg);Size(radius/11);
            Path("M0 -11 Q1 -11 4 -4 L10 -3 Q11 -2 10 -1 L5.7 3 L7 9 Q7 10 5.6 9.5 L0 6.6 -5.6 9.5 Q-7 10 -7 9 L-5.7 3 -10 -1 Q-11 -2 -10 -3 L-3.6 -4 Q-1 -11 0 -11Z",b,InkBlue,1.32);
            Path("M-5 -1 L-2 -1 -1 -4",null,Paper,1.56);Pop(3);
        }
        internal void Flower(double x,double y,double r,double angle,Brush b){
            Move(x,y);Turn(angle);Size(r/10);
            for(int i=0;i<5;i++){Turn(i*72);Oval(0,-5.6,3.67,4.35,b);Pop();}
            Dot(0,0,2.6,Gold);Pop(3);
        }
        internal void Soap(double x,double y,double r,double phase){
            Move(x,y);Turn(S(phase)*8);Size(r/15);
            Dot(0,0,14.1,Float,SoftWhite,1.16);
            Path("M-12 -3 Q-10 -10 -3 -12",null,Paper,2.05);
            Path("M-12 6 Q-9 12 -2 13",null,Soft,1.5);
            Path("M6 11 Q11.8 8 12 3",null,Candy,1.34);
            Dot(2,-12,1.31,Paper);Dot(8,6,1.4,Paper);Pop(3);
        }
        internal void Leek(double x,double y,double z,double deg,double wave){
            Move(x,y);Turn(deg);Size(z);
            // The stalk follows the hand; the two green tips recover at slightly different times.
            Turn(-9+wave*5,0,-6);
            Path("M-4 1 L-7 -9 Q-14 -24 -11 -30 L-4 -31 Q-5 -23 3 -13 L4 -1Z",Leaf,InkBlue,1.9);
            Line(-8,-27,-6,-20,Soft,1.5);Pop();
            Turn(10+wave*9,0,-5);
            Path("M-4 -5 Q-2 -14 0 -17 L4 -37 L12 -36 Q11 -18 5 -7 L4 -1Z",Pond,InkBlue,1.9);
            Path("M6 -33 Q6 -26 2 -15",null,Aqua,1.9);Pop();
            Path("M-5 -9 L4 -9 L5.5 23 Q5.5 30 0 30 Q-5.5 30 -5.5 24 Z",Stem,InkBlue,1.9);
            Path("M-4 -11 L3 -11 3.4 -4 -3.8 0 Z",Leaf);
            Line(-2,3,-2,22,Paper,2.6);
            Path("M-2 30 L-3 33 M0 30 L.5 34 M2 30 L4 32",null,Apricot,1.15);
            Pop(3);
        }
        void Spiral(double x,double y,double s,double angle,Brush b){
            Move(x,y);Turn(angle);Size(s);
            Path("M1 -1 C3 3 -3 3 -3 0 C-3 -5 4 -6 6 -1 C8 4 2 10 -6 6",null,b,2.2);Pop(3);
        }
        void Curiosity(double x,double y,double s,double a){
            Move(x,y);Size(s);Turn(a);
            const string q="M-5 -6 C-5 -13 5 -13 5 -7 Q5 -3 .8 -1.4 Q-.5 -.5 -.5 2";
            Path(q,null,Paper,5.5);Path(q,null,Ocean,3.3);Dot(-.52,8,2.13,Ocean,Paper,1.1);Pop(3);
        }
        void ArcWind(double x,double y,double z,double a,int sign){
            Move(x,y);Scale(z*sign,z);Turn(a);
            Path("M-10 4 Q5 5 9 -4",null,SoftWhite,3);
            Path("M-10 4 Q5 5 9 -4 M-3 9 Q7 8 10 4",null,Ocean,1.65);Pop(3);
        }
        internal void Burst(Burst b,Frame f,double h,double sampling){
            if(!b.Active||b.Age<0)return;
            int count=b.Count;
            double height=h,dir=b.Side;
            double main=b.Age/b.Length;
            double mult=f.ActivityLevel==0?.82:1;
            if(b.Effect==Effect.Puff||b.Effect==Effect.Wind||b.Effect==Effect.Whirl){
                for(int j=0;j<2;j++){
                    double u=Fx.Unit((main-.061*j)*1.42);
                    if(u<=0||u>=1)continue;
                    double opacity=Frame.Arch(u,0,.16,.52,1);
                    double sign=j*2-1;
                    double extent=(f.Look==2?41:62)+u*37;
                    Alpha(opacity*.93);
                    if(b.Effect==Effect.Puff){
                        for(int i=0;i<3;i++){
                            double r=(8-i*1.65)*opacity;
                            Dot(sign*(extent+8*i),-2-21*u-3*S(2*i),r,SoftWhite,Cerulean,.81);
                        }
                    }else if(b.Effect==Effect.Whirl){
                        Spiral(sign*(extent+9*C(u*5)),-height-4-15*u,1.17*opacity,sign*(u*168+22),j==0?Teal:Candy);
                    }else ArcWind(sign*(extent+4),-h*(.32+.19*u),opacity*1.4,-22+u*39,(int)sign);
                    Pop();
                }return;
            }
            if(b.Effect==Effect.Question||b.Effect==Effect.Leek){
                double a=Frame.Arch(main,0,.19,.61,1);
                double x=dir*(f.Look==2?57:78),y=-h+7-21*main;
                Alpha(a);
                if(b.Effect==Effect.Question)Curiosity(x,y,a*1.06,dir*13+S(main*9)*8);
                else Leek(x,y,a*.65,-20+48*S(main*9),C(15*main));
                Pop();return;
            }
            count=f.ActivityLevel==0?Math.Min(count,3):count;
            for(int i=0;i<count;i++){
                double delay=.058*i;
                double u=Fx.Unit((main-delay)/(1-delay));
                if(u<=0||u>=1)continue;
                double a=Frame.Arch(u,0,.139,.61,1);
                double s=(i%2==0?dir:-dir);
                double w=f.Look==2?38:53;
                double x=s*(w+4+(i%3)*8+u*32)+b.X*9+S(7*u+i)*8;
                double y=-(height*(.58+.13*i/count)+u*(78+14*(i%3))+9*i);
                if(b.Effect==Effect.Dream)y+=8;
                double angle=s*(b.Rotation*36+17*S(6*u+i));
                double z=(i==0?1.06:.73+i*.038)*mult*b.Intensity;
                if(y< -282)a*=Fx.Smooth((y+308)/26);
                if(a<.01)continue;
                Alpha(a*(i==0?1:.89));
                Brush color=colors[(i+b.Flavor*2)%colors.Length];
                int v=(i+b.Flavor)%3;
                switch(b.Effect){
                    case Effect.Heart:
                        if(i==0||i==3)Heart(x,y,17*z*a,v,angle,sampling);else Spark(x,y,6.1*z*a,color);
                        break;
                    case Effect.Flower:
                        if(i%2==0)Flower(x,y,8*z*a,angle+S(6*u)*32,i==0?Rose:Candy);else Dot(x,y,3.1*z*a,Paper);
                        break;
                    case Effect.Notes:case Effect.Trail:
                        if(i<3)Note(x,y,z*a,angle+16,color);else Spark(x,y,6.7*z*a,Gold);break;
                    case Effect.Bubble:Soap(x,y,(6+1.42*i)*a*z,u*4);break;
                    case Effect.Glint:case Effect.Star:
                        if(i==0&&b.Effect==Effect.Star)Star(x,y,10*z*a,angle,Gold);
                        else {Spark(x,y,8.9*z*a,Paper);Spark(x,y,6.4*z*a,i==0?Ocean:Apricot);}break;
                    case Effect.Dream:
                        if(i==0)Star(x,y,7.7*a*z,angle+u*39,dream[b.Flavor]);else Spark(x,y,4*a*z,Ocean);
                        break;
                    default:
                        if(i==0||i==2)Heart(x,y,13.2*z*a,1,angle,sampling);
                        else Dot(x,y,3.25*z*a,color,SoftWhite,.86);
                        break;
                }
                Pop();
            }
        }

        internal void Snooze(Frame f,double h){
            double cycle=(f.Flow*.389+f.Look*.25)%1;
            bool dreaming=f.Cue==Cue.Dream||f.Cue==Cue.Float;
            int n=f.Cue==Cue.Snore?3:2;
            double amp=f.Cue==Cue.Snore?1.23:.94;
            for(int j=0;j<n;j++){
                double u=(cycle+j/(double)n)%1;
                double x=49+u*24+S(u*6+f.Look)*6;
                double y=-(h*(f.Look==0?.9:.78)+59*u);
                if(f.Look==0&&f.PlushSkin>0){x+=12;y-=12;}
                double s=(10+9*u)*amp;
                Alpha(Frame.Arch(u,0,.18,.64,1)*.94);
                Move(x,y);Turn(-10+7*S(5*u));
                if(dreaming&&j==0){Star(0,0,s*.44,12,Gold);}
                else{
                    Text("z",0,0,s+3,Paper,Black);
                    Text("z",0,0,s,SeaLine,Black);
                }
                Pop(3);
            }
        }
        internal void Music(Frame f,double h){
            double t=f.Flow;
            int n=f.ActivityLevel==0?2:f.Energy>.61?5:3;
            for(int i=0;i<5;i++){
                double u=(t*.58+i*.20)%1;
                double dir=i%2==0?1:-1,x=dir*((f.Look==2?100:92)+18*u+S(7*u+i)*9);
                double y=-h*.34-u*(h*.76+28);
                double accent=i<3?1:(i==3?Fx.Smooth((f.Energy-.29)*3.9):Fx.Smooth((f.Energy-.53)*3.2));
                if(n==2&&i>=2||accent<.02)continue;
                Alpha(Frame.Arch(u,0,.20,.69,1)*accent);
                if(i<2||i==4)Note(x,y,.69+.28*f.Energy+.16*f.BeatHit,dir*16+S(u*7)*18,i==0?Teal:i==1?Coral:Ocean);
                else Spark(x,y,5+2*f.Energy,i==3?Mint:Gold);
                Pop();
            }
        }
        internal void Confetti(Frame f,double quality){
            detail=quality;
            double now=f.Party;int n=f.ActivityLevel==0?14:33;
            for(int i=0;i<n;i++){
                double u=(now-((i*17)%35)*.024)/2.45;
                if(u<0||u>=1)continue;
                double x=(((i*71)%37)/37.0-.5)*247+Math.Sin(u*9+i)*15,y=-250+226*u+S(i*7)*25;
                double s=5+3*(i%3);
                Move(x,y);Turn((i%2==0?-1:1)*u*416+i*9);Alpha(Frame.Arch(u,0,.09,.65,1));
                if(f.Look==0&&i%3==0)Heart(0,0,1.28*s,i%3,16,quality);
                else Sprite(paperBits[i%paperBits.Length],-s/2,-s/2,s,s*(.3+.7*Math.Abs(S(9*u+i))));
                Pop(3);
            }
        }
    }
}
