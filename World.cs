using System;
using System.Windows;
using System.Windows.Media;

namespace MikuDesk
{
    // A small prop or a stage is present only while a short performance plays.
    internal sealed partial class World:Reactions
    {
        readonly double sampling;
        static readonly Brush Rim=ColorBrush("#297987"),Flying=ColorBrush("#D8FCF7"),CloudBlue=ColorBrush("#A4E2EC"),
            FlightLine=ColorBrush("#74B7B8"),CyanLight=ColorBrush("#8DECE6"),GoldLight=ColorBrush("#FFE8AD"),
            CloudLight=ColorBrush("#F4FEFF"),StageFloor=ColorBrush("#225866"),
            StageBlack=ColorBrush("#162E39"),Fire=ColorBrush("#FFEB8F");
        static readonly Brush[] lineColors={Soft,Ocean,Aqua,Cerulean,Ocean,Soft,Candy};
        static readonly Brush Aura=SoftDisk("#85B2FFED"),WarmAura=SoftDisk("#B4FFE597"),PinkAura=SoftDisk("#9FFFADCD");
        static readonly Brush Beam=BeamBrush(false),BeamA=BeamBrush(true);
        static Brush SoftDisk(string color){
            var c=(Color)ColorConverter.ConvertFromString(color);
            var b=new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B));
            b.GradientStops.Insert(1,new GradientStop(Color.FromArgb((byte)(c.A*.34),c.R,c.G,c.B),.43));
            b.Freeze();return b;
        }
        static Brush BeamBrush(bool pink){
            var b=new LinearGradientBrush();
            b.StartPoint=new Point(.5,0);b.EndPoint=new Point(.5,1);
            var c=pink?Color.FromRgb(255,126,162):Color.FromRgb(53,226,220);
            b.GradientStops.Add(new GradientStop(Color.FromArgb(0,c.R,c.G,c.B),0));
            b.GradientStops.Add(new GradientStop(Color.FromArgb(39,c.R,c.G,c.B),.68));
            b.GradientStops.Add(new GradientStop(Color.FromArgb(125,c.R,c.G,c.B),1));b.Freeze();return b;
        }
        static double Sin(double p){return Math.Sin(p);}
        static double Cos(double p){return Math.Cos(p);}
        static double Ring(double u,double a,double b,double c,double e){return Frame.Arch(u,a,b,c,e);}
        internal World(DrawingContext dc,double px):base(dc){sampling=px;}
        void Cloud(double x,double y,double z,double phase,bool face){
            Move(x,y);Size(z);
            const string shape="M-72 -3 C-85 -3 -88 -21 -75 -27 Q-68 -31 -59 -28 C-58 -46 -37 -52 -25 -43 C-14 -65 21 -60 26 -40 Q44 -49 52 -33 C66 -37 76 -31 75 -21 C91 -20 87 -4 73 -3 C49 5 -53 6 -72 -3Z";
            Path(shape,CloudBlue,InkBlue,1.85);Move(-.36,-3);Scale(.978,.957);
            Path(shape,CloudLight);Pop(2);
            Path("M-62 -21 Q-47 -15 -30 -20 M35 -19 Q43 -16 51 -21",null,CloudBlue,1.8);
            if(face){
                double blink=Math.Abs(Sin(phase))<.135?.75:2.12;
                Oval(-8,-11,1.45,blink,InkBlue);Oval(8,-11,1.45,blink,InkBlue);
                Path("M-2.5 -9 Q0 -6.4 2.5 -9",null,InkBlue,1.16);
                Oval(-13,-8.8,2.68,1.3,Candy);Oval(13,-8.8,2.68,1.3,Candy);
            }
            Pop(2);
        }
        void Plane(Point p,double angle,double z,int dir){
            Move(p.X,p.Y);Turn(angle);Scale(dir*z,z);
            Path("M-19 -11 L22 0 -14 13 -8 2Z",CloudLight,InkBlue,1.6);
            Path("M-9 2 L22 0 -5 8 -10 14Z",CyanLight,InkBlue,1.32);
            Path("M-9 2 L17 .2 M-10 14L-5 8",null,Rim,1.04);
            Path("M-13 -6L-4 -4",null,Rose,1.9);
            Pop(3);
        }
        void Bird(Point p,double t,double z,double flip,int phase){
            Move(p.X,p.Y);Turn(10*Sin(t*5));Scale(flip*z,z);
            double w=Sin(t*18)*.5+.5;
            for(int i=-1;i<=1;i+=2){
                Scale(i*(.33+w*.73),1);Turn(8*Cos(t*11));
                Path("M0 1 Q3 -9 11 -11 Q17 -11 15 -5 Q13 1 8 2 Q13 8 8 10 Q4 11 0 3 Z",
                    phase%2==0?Aqua:Candy,InkBlue,1.45);
                Path("M2 1 L11 -7 M2 2 L7 6",null,phase%2==0?Pond:Rose,1.5);
                Dot(12,-6,1.62,Paper);Pop(2);
            }
            Oval(0,0,1.8,5.3,InkBlue);
            Path("M0 -4 Q1 -8 4 -9 M0 -4 Q-1 -8 -4 -9",null,InkBlue,1);
            Pop(3);
        }
        void FlightTrail(Frame f,double u,int pieces,bool dots){
            for(int i=pieces;i>=1;i--){
                double k=1-i/(pieces+1d),p=u-i*.0095;
                if(p<=.005)continue;
                Point pt=Scenes.Pilot(f,p);
                Alpha(k*.78);
                if(dots)Dot(pt.X,pt.Y,1.06+k*.85,(i%2==0)?SoftWhite:FlightLine);
                else{
                    var to=Scenes.Pilot(f,p+.0099);
                    Line(pt.X,pt.Y,to.X,to.Y,Aqua,1.6+2*k);
                    Line(pt.X,pt.Y-4,to.X,to.Y-4,Gold,1.45*k+.5);
                }
                Pop();
            }
        }
        void SmallStage(Frame f){
            double a=f.SceneT*5.8,g=f.SceneGain;
            double x=Sin(a*.36)*15;
            Alpha(.8*g);
            for(int i=-1;i<=1;i+=2){
                Move(i*81,-6);Turn(-i*18+x);
                Path("M-6 0 L-38 -234 L45 -234 L6 0Z",i>0?BeamA:Beam);Pop(2);
            }
            Pop();
            for(int i=-9;i<=9;i++){
                double height=9+Math.Pow(.5+.5*Sin(a*1.7+i*1.21),1.65)*(.64+.36*Cos(.43*a-i))*(63+33*f.Energy);
                Alpha(.68*g);Box(i*11-3,-height-9,6,height,2.8,lineColors[(i+11)%lineColors.Length]);Pop();
            }
            Oval(0,-5,102,10,StageBlack);Oval(0,-8,101,9,Ocean);
            Oval(0,-9,98,8,StageFloor);Oval(0,-10,65,6,InkBlue);
            for(int i=-5;i<=5;i++)Dot(i*15,-5+3.5*Cos(i*.25),1.22,Cos(a+i)>-.3?Aqua:Candy);
        }
        internal void Behind(Frame f){
            if(f.SceneGain<.001)return;
            double u=f.SceneU,t=f.SceneT,g=f.SceneGain;
            Alpha(g);
            switch(f.Scene){
                case Scene.Drizzle:Weather(f);break;
                case Scene.Cloud:
                    Cloud(-86+7*Sin(t),-48-11*Sin(t*1.6),.275,t,false);
                    Cloud(94-16*Sin(t*.86),-90+9*Cos(t*.88),.237,t,false);
                    Cloud(0,-1,.67+.33*g,t*2.4,true);
                    for(int i=0;i<9;i++){
                        double v=(t*.35+.1432*i)%1;
                        double z=Frame.Arch(v,0,.24,.78,1);
                        Spark((i%2==0?1:-1)*(84+32*Sin(i*3.7)),-36-v*157,5.4*z,i%3==0?Soft:Gold);
                    }break;
                case Scene.Stage:SmallStage(f);break;
                case Scene.Comet:FlightTrail(f,u,13,false);break;
                case Scene.Plane:FlightTrail(f,u,8,true);break;
                case Scene.Bubbles:
                    for(int i=0;i<8;i++){
                        double v=(t*.221+.1357*i)%1;
                        double z=Ring(v,0,.23,.68,1);
                        double x=(i%2==0?-1:1)*(56+15*(i%4)+13*Cos(t*2.31+i));
                        Soap(x,-24-207*v,(8+12*(i%3))*z+.01,t+2*i);
                    }
                    double big=Ring(u,.095,Math.Min(.32,f.BubbleEnd-.03),f.BubbleEnd-.022,f.BubbleEnd+.056);
                    if(big>.013){
                        double r=f.Look==2?119:101;
                        Alpha(.63*big);
                        Soap(0,-r-5,r*big,f.Flow*.76);
                        Pop();
                    }
                    break;
                case Scene.Leek:
                    for(int j=0;j<5;j++){
                        double v=(u*2+.16*j)%1;
                        double z=Ring(v,0,.17,.72,1);
                        Spark((j%2==0?-1:1)*(61+11*j),-53-155*v,6.4*z,j%2==0?Gold:Soft);
                    }break;
                case Scene.Fireflies:
                    for(int i=1;i<=6;i++){
                        double a=t*1.31+i*1.05;
                        double x=103*Sin(a),y=-96+67*Cos(a)+21*Sin(2.51*a);
                        double b=.45+.55*Math.Abs(Sin(2.72*t+i*3.4));
                        Dot(x,y,15*b,i%2==0?WarmAura:Aura);
                        Spark(x,y,5.5*b,i%2==0?Gold:Ocean);
                    }
                    break;
            }
            Pop();
        }
        internal void Front(Frame f){
            double u=f.SceneU,t=f.SceneT;
            if(f.SceneGain<.001)return;
            double g=f.SceneGain,dir=f.SceneSide,vc=f.SceneVariant;
            Point pt=Scenes.Pilot(f,u);
            Alpha(g);
            switch(f.Scene){
                case Scene.Snapshot:Camera(f);break;
                case Scene.Drizzle:Drips(f);break;
                case Scene.Leek:
                    double tilt=dir*(Sin(t*8.5)*19-17+25*Sin(t*2.11));
                    if(u<.25)tilt+=dir*326*Fx.Smooth((.25-u)/.25);
                    if(u>.73)tilt+=dir*304*Fx.Smooth((u-.73)/.27);
                    Leek(pt.X,pt.Y,g*(.75+.12*Cos(t*4)),tilt,Sin(t*8-.4));
                    if(u>.23&&u<.78)Spark(pt.X-16*dir,pt.Y-29,5*Fx.Pulse((u-.23)%.275,.12,.275),Gold);
                    break;
                case Scene.Plane: {
                    Point b=Scenes.Pilot(f,Math.Min(1,u+.013));
                    int side=b.X>=pt.X?1:-1;
                    double a=Math.Atan2(b.Y-pt.Y,Math.Abs(b.X-pt.X))*(180/Math.PI);
                    double turn=Fx.Clamp(Math.Abs(b.X-pt.X)*.19,.12,1);
                    Plane(pt,a*side*.58,g*(.53+.42*turn),side);
                    break;
                }
                case Scene.PaperBird: Bird(pt,t,.82*g,dir,f.SceneVariant);break;
                case Scene.Comet:{
                    Dot(pt.X,pt.Y,24, WarmAura);
                    Star(pt.X,pt.Y,(12+2*Cos(t*7))*g,t*109,Gold);
                    double burst=Fx.Unit((u-.669)/.22);
                    if(burst>0&&burst<1){
                        for(int i=0;i<9;i++){
                            double rad=i*Fx.Tau/9+.51*vc,l=12+44*burst;
                            Point a=Scenes.Pilot(f,.678);
                            double x=a.X+l*Cos(rad),y=Math.Max(a.Y,f.ClockVisible?-217:-247)+l*Sin(rad);
                            Spark(x,y,7.2*Sin(burst*Math.PI),i%3==0?Gold:i%3==1?SoftWhite:Aqua);
                        }
                    }
                    break;
                }
                case Scene.Bubbles:{
                    double v=Fx.Unit((u-f.BubbleEnd)/.214);
                    if(v>0&&v<1){
                        for(int i=0;i<14;i++){
                            double a=(i+.34*vc)*Fx.Tau/14,l=75+46*v;
                            double x=l*Cos(a),y=Math.Min(-7,-112+l*Sin(a));
                            double z=Sin(v*Math.PI);
                            if(i%3==0)Soap(x,y,6.4*z+.01,t);
                            else Spark(x,y,8*z,i%2==0?Aqua:SoftWhite);
                        }
                    }
                    break;
                }
                case Scene.Cloud:
                    for(int i=0;i<3;i++){
                        double v=(t*.39+i/3d)%1;
                        double a=Ring(v,0,.23,.64,1);
                        Star(dir*(54+v*43),-138-69*v,7*a+.01,18-31*v,Gold);
                    }
                    break;
                case Scene.Stage:
                    for(int i=0;i<5;i++){
                        double v=(t*.51+i/5d)%1;
                        double scale=Ring(v,0,.16,.78,1);
                        if(i%2==0)Note((i==2?-1:1)*(87+27*v),-59-v*173,.96*scale+.01,13*Sin(i+t*4.1),i==0?Rose:Teal);
                        else Spark(i==1?-96:102,-49-v*169,scale*8.7,Gold);
                    }break;
                case Scene.Fireflies:
                    Dot(pt.X,pt.Y,19+6*Sin(6*t),vc%2==1?PinkAura:WarmAura);
                    Spark(pt.X,pt.Y,10,SoftWhite);Spark(pt.X,pt.Y,7+Sin(6*t),vc%2==1?Rose:Apricot);
                    for(int i=0;i<5;i++){
                        double v=(u*2.2+i/5d)%1;
                        Point earlier=Scenes.Pilot(f,Math.Max(.02,u-v*.16));
                        Dot(earlier.X,earlier.Y,2.3*(1-v),v<.51?SoftWhite:Gold);
                    }break;
            }
            Pop();
        }
    }
}
