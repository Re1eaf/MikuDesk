using System;
using System.Windows;
using System.Windows.Media;
namespace MikuDesk
{
    internal sealed partial class World:Reactions
    {
        static readonly Brush Celadon=ColorBrush("#B2F2E7"),Foam=ColorBrush("#EFFDFB"),Melon=ColorBrush("#FFAEBA"),
            Screen=ColorBrush("#2A505D"),Storm=ColorBrush("#748CA8"),Rain=ColorBrush("#69BFD7"),
            Lens=ColorBrush("#12313C"),DropShine=ColorBrush("#DEF8FE"),Gleam=ColorBrush("#C9FFEF"),
            Shade=ColorBrush("#45213B42"),Trace=ColorBrush("#DA4F6F");
        void Camera(Frame f){
            double t=f.SceneT,u=f.SceneU,side=f.SceneSide,at=f.LightAt,phase=u-at;
            double flash=Fx.Pulse(phase,.012,.066);
            double appear=Frame.Arch(u,.014,.133,.87,.985);
            double lifted=Fx.Smooth((phase-.022)/.211);
            double x=99*side,y=-33-9*appear+1.61*Sin(t*2.4);
            double squeeze=Fx.Pulse(phase+.041,.035,.107);
            Move(x,y);
            if(lifted>.005){
                Alpha(lifted);Move(2*side,-11-82*lifted);
                double wobble=5.3*Sin(t*3.5)*Math.Exp(-Math.Max(0,phase)*2);
                Turn(side*9*lifted+wobble);
                Size(.42+.58*lifted);
                // Give the ears and hats a taller sheet of instant film.
                // Keeping the original lens scale also preserves both tiny eyes.
                double edge=f.Look==0&&f.PlushSkin>0?6:0;
                var photoFrame=new Rect(-34.5-edge,-42-2*edge,69+2*edge,76+2*edge);
                Box(-38-edge,-45.25-2*edge,81+2*edge,97+2*edge,3,Shade);
                Box(-40-edge,-48-2*edge,80+2*edge,96+2*edge,2.1,Paper,InkBlue,1.8);
                Box(photoFrame.X,photoFrame.Y,photoFrame.Width,photoFrame.Height,0,f.SceneVariant%2==1?Celadon:Melon);
                d.PushClip(new RectangleGeometry(photoFrame));
                if(f.Look==2&&f.Skin>0){
                    // Keep the selected outfit in the printed portrait. These are
                    // the same articulated layers as the pet, with a fixed expression.
                    var still=new Frame{Look=2,Skin=f.Skin,Flow=1.18,Side=-side,Variation=1,Power=.86,
                        W=.95,U=.48,Cue=f.SceneVariant%3==0?Cue.Wink:f.SceneVariant%3==1?Cue.Wave:Cue.Giggle};
                    int hat=Costumes.PartId(f.Skin,"hat");
                    double crown=Art.Get(Costumes.PartId(f.Skin,"fringe")).Box.Top;
                    if(hat>0)crown=Math.Min(crown,Art.Get(hat).Box.Top);
                    double size=.685;
                    Move(0,(1479-crown)*.221*size-36);Size(size);
                    new ClassicRig(d,sampling*size).Draw(Pose.Classic,still);Pop(2);
                }else if(f.Look==2){
                    detail=sampling;Sprite(13000+(f.SceneVariant%3)*1000,-34.5,-42.25,69,76.66);
                }else{
                    var photo=new Frame{Look=f.Look,PlushSkin=f.PlushSkin,Flow=1.24,Time=1.34,Power=.94,Side=-side,Variation=f.SceneVariant,
                        Blink=0,X=side*.24,Y=.1,Pat=91,W=1,U=.39,Cue=f.SceneVariant%3==0?Cue.Wink:f.SceneVariant%3==1?Cue.Greet:Cue.Giggle};
                    Move(0,47);Size(.55);
                    new PlushRig(d,sampling*.57).Draw(Pose.Seat,photo);
                    Pop(2);
                }
                Pop();
                Box(photoFrame.X,photoFrame.Y,photoFrame.Width,photoFrame.Height,0,null,InkBlue,1.12);
                Line(-26,41,-9,41,Ocean,1.48);
                Line(-5,41,9,41,Ocean,1.48);
                Text("39",25.5,40.4,11,Trace,Display);
                Pop(4);
                for(int i=0;i<4;i++){
                    double a=(t*.86+.25*i)%1;
                    Spark((i%2==0?1:-1)*(43+5*i),-57-lifted*61-37*a,6.4*Frame.Arch(a,0,.18,.53,1),i%2==0?Apricot:Soft);
                }
            }
            Turn(side*(4.1*Sin(2*t)+f.PlayImpulse*5));
            Scale(.74+.26*appear+.04*squeeze,.74+.26*appear-.065*squeeze,0,19);
            Box(-19,-23+4*squeeze,12,8,3,Rose,InkBlue,1.75);
            Box(-3,-24,23,10,3,InkBlue);
            Box(-30,-17,60,40,7,Aqua,InkBlue,2.19);
            Box(-30,-9,60,20,3,Screen,InkBlue,1.43);
            Dot(-4,1,16,Paper,InkBlue,1.75);
            Dot(-4,1,11,Lens,InkBlue,1.62);
            Dot(-5,1,7.2,Ocean);Dot(-4,1,5.6,InkBlue);
            Dot(-8,-2,2.45,Paper);Dot(-1.7,4,1.28,Celadon);
            Box(15,-5,10,6.5,1.65,GoldLight,InkBlue,1.32);
            Dot(21,6,2,Melon);
            Box(-15,17,32,2.4,1,InkBlue);
            Pop(2);
            // Only the tiny lens glints. The rest of the surface stays transparent.
            if(flash>.001){
                Alpha(flash);Dot(-4,0,48,WarmAura);Spark(-4,0,28,Paper);Pop();
            }else if(u<at){
                double r=(u/at*3)%1;
                Spark(20,-22,5*Sin(r*Math.PI),Gold);
            }
            Pop();
        }
        void Weather(Frame f){
            double u=f.SceneU,t=f.SceneT,h=Scenes.Stature(f.Look),r=f.SceneSide;
            double wet=Frame.Arch(u,.014,.19,.535,.673);
            double high=Fx.Smooth((u-.41)/.30);
            double x=r*(32+21*Sin(t*1.12+f.SceneVariant*.92)),y=-h-22+5.4*Cos(t*1.83);
            if(high>.02) {
                double show=Frame.Arch(u,.41,.63,.83,.975);
                Move(-r*6,-h*.66+4);
                Alpha(show*.79);
                const string arc="M-109 3 C-109 -113 110 -113 110 3";
                Scale(.81+.18*high,.84+.47*high);
                Brush[] colors={Melon,GoldLight,Aqua};
                for(int i=0;i<3;i++){Path(arc,null,colors[i],5.5);Scale(.945,.945);}
                Pop(6);
                Alpha(high);Move(-r*87,-h+12.7*Sin(t*1.67));Turn(13*t);
                for(int i=0;i<9;i++){
                    Turn(40*i);Line(0,-21,0,-26,Gold,3.5);Pop();
                }
                Dot(0,0,17,Gold,InkBlue,1.62);Pop();
                Dot(-5,0,1.3,InkBlue);Dot(5,0,1.3,InkBlue);
                Path("M-2 2Q0 4.5 2 2",null,InkBlue,1.3);
                Pop(2);
            }
            if(high<.99||wet>.01){
                Alpha(.92*(1-.83*high));
                for(int i=0;i<27;i++){
                    double dz=.84+(i%5)*.18;
                    double v=(t*dz+.748*i)%1;
                    double dx=x+(i*47%151)-79-11*v;
                    double dy=y+v*(-y-9);
                    Alpha(wet*Frame.Arch(v,0,.13,.85,1));
                    Line(dx,dy,dx-2.3,dy+7.3,Rain,1.9);
                    Pop();
                }
                Cloud(x,y,.45+.16*wet,t*2.26,true);
                Pop();
            }
            Alpha(Math.Max(wet,.75*(1-high)));
            Oval(0,-2,98,6.2,CyanLight);Oval(0,-3,79,4.3,CloudLight);
            Pop();
        }
        void Drips(Frame f){
            double u=f.SceneU,t=f.SceneT,side=f.SceneSide,wet=Frame.Arch(u,.04,.21,.545,.69);
            double h=Scenes.Stature(f.Look);
            for(int i=0;i<6;i++){
                double v=(t*1.27+.157*i)%1;
                double x=(i%2==0?-1:1)*(91+7*(i%3)+3*Cos(t*2.32));
                double y=-h*.91+v*(h*.91-8);
                if(wet>.01&&v<.82){
                    Alpha(wet*Frame.Arch(v,.05,.22,.67,.82));
                    Move(x,y);Turn(11);
                    Path("M0 -7C4 -1 6 5 0 5C-6 5 -3 -2 0 -7Z",Rain,Rim,1.02);
                    Dot(-1.3,.5,1.1,DropShine);Pop(3);
                }
                if(wet>.01&&v>.67){
                    double k=(v-.67)/.33;
                    Alpha(wet*Sin(k*Math.PI));
                    Move(x,-6-8*(.5-.5*Cos(2*k*Math.PI)));
                    Scale(.72+.78*k,.72+.78*k);Path("M-8 -2 Q-4 5 0 0 Q4 4 7 -3 M-3 -5L-6 -9 M6 -6L9 -9",null,Ocean,1.65);
                    Pop(3);
                }
            }
            double fade=Frame.Arch(u,.54,.68,.87,.99);
            for(int i=0;i<6;i++){
                double v=(t*.56+.242*i)%1;
                double x=(i%2==0?side:-side)*(89+18*Cos(4*v+i*.97));
                if(fade>.01)Flower(x,-16-v*(h-27),fade*(5.2+1.5*(i%3))*Sin(v*Math.PI),v*168+i*24,i%2==0?Melon:CloudLight);
            }
        }
    }
}
