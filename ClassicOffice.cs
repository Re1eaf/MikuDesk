using System;
using System.Windows;
using System.Windows.Media;

namespace MikuDesk
{
    internal sealed partial class ClassicRig
    {
        // The frontal sitting rig can keep its whole wardrobe. The desk stays
        // in world space, while the torso rotates about the seated pelvis.
        void OfficePose(Frame f){
            int id=Costumes.Valid(f.Skin)?f.Skin:0;
            var desk=new OfficeDesk(d,f);
            var beat=f.Work;
            var mood=new SmallOfficeMood(f);
            double t=f.Flow;
            double follow=beat.Nod-beat.Trail;
            double lean=mood.Lean+.48*f.LeanImpact+.39*S(1.43*t);
            double roll=mood.Turn+.53*beat.Typing+.49*S(1.17*t);
            double chest=Fx.Clamp(1.2*mood.Dip+4.1*f.Compression-1.86*f.Breath,-10,11);
            double sway=2.6*beat.Sweep+2.8*beat.Mouse;
            double drift=-.86*(lean+roll)+1.67*S(1.35*t-.75)+f.Hair*1.75+2.5*beat.Sweep;
            double fan=1.54+1.24*S(1.81*t+.12)+3.14*follow;
            double left=drift+fan, right=drift-fan;
            double fringe=-.12*roll+.51*S(2.1*t-.53)+1.17*follow;
            if(id!=0){left*=TailFreedom(id,"tailL");right*=TailFreedom(id,"tailR");}
            double swing=S(t*2.76+.67*S(t*.94))*(1.6+1.8*beat.Typing)*(1-.59*beat.Rest);
            double point=1.45*beat.Sweep+2.2*beat.Glance;
            double lf=swing+point+3.4,rf=.82*swing-point-1.7;
            const double scale=.222;
            detail=sampling*scale;
            Matrix root=Matrix.Identity;root.Translate(-576,-1479);root.Scale(scale,scale);
            root.Translate(desk.Center,-4);
            Matrix body=Matrix.Identity;
            body.Translate(sway,chest);body.RotateAt(lean,575,1113);body.Append(root);
            Matrix inverse=body;inverse.Invert();
            Point lPalm=inverse.Transform(desk.Left),rPalm=inverse.Transform(desk.Right);
            // Keep the shoulder attached to the animated shirt. The elbows
            // open sideways before the right palm leaves for the mouse.
            Point le=new Point(432+4*S(1.71*t)-5*beat.L,975+9*beat.L+2*beat.Trail);
            Point re=new Point(712+76*beat.Mouse+5*beat.R,
                977+10*beat.R-35*beat.Mouse-39*beat.Mouse*(1-beat.Mouse)+3*beat.Trail);
            desk.Seat();
            d.PushTransform(new MatrixTransform(body));Turn(roll,SeatJoint.X,SeatJoint.Y);
            if(id==0){
                Pivot(1009,449,572,left);Pivot(1013,696,562,right);Part(1017);
            }else{
                DressPivot(id,"tailL",left);DressPivot(id,"tailR",right);
                DressPart(id,"nape");if(id==37)DressPart(id,"back");
            }
            Pop();if(id!=0&&id!=37)DressPart(id,"back");Pop();
            d.PushTransform(new MatrixTransform(root));
            Scale(1,.806,575,1137);
            if(id==0){Part(1029);Pivot(1033,529,1137,lf);Pivot(1037,620,1137,rf);}
            else DressPart(id,"legs");
            Pop(2);
            d.PushTransform(new MatrixTransform(body));
            OfficeArm(id,-1,le,lPalm,false);OfficeArm(id,1,re,rPalm,false);
            if(id==0)Part(1041);
            else{
                DressPart(id,"neck");DressPart(id,"top");Pop();
                d.PushTransform(new MatrixTransform(root));Scale(1,.806,575,1137);
                DressLegs(id,lf,rf);Pop(2);
                d.PushTransform(new MatrixTransform(body));DressPart(id,"extra");
            }
            Turn(roll,SeatJoint.X,SeatJoint.Y);
            if(id==0){Part(1045);Part(1049);}
            Part(1053);
            double gx=Fx.Clamp(6.8*mood.LookX+1.2*S(t*.74),-7,7);
            double gy=Fx.Clamp(5.6*mood.LookY+1.9*beat.Nod,-6,6);
            if(id==0)Pivot(1057,566,561,fringe);
            Rouge(574,752,49,mood.Blush);
            double blink=Math.Max(f.Blink,Math.Min(mood.CloseL,mood.CloseR));
            EyePair(1072,572+gx,715+gy,0,180,72,blink,
                Math.Max(mood.CloseL,mood.CloseR),mood.CloseL>mood.CloseR?-1:1,mood.Smile>.42);
            Lips(575+gx*.45,772+gy*.3,Fx.Unit(mood.Open-1),mood.Round,mood.Smile,false);
            Offset(1061,gx*.56,gy*.39+1.3*mood.Brow);
            if(id!=0){
                DressPivot(id,"lockL",left*.145+fringe);DressPivot(id,"lockR",right*.145+fringe);
                DressPivot(id,"fringe",fringe);DressPivot(id,"sheen",fringe);DressPart(id,"hat");
            }
            Pop(2);
            desk.Table();
            d.PushTransform(new MatrixTransform(body));
            OfficeArm(id,-1,le,lPalm,true);OfficeArm(id,1,re,rPalm,true);Pop();
            desk.Front();
        }
        static readonly Brush WorkSleeve=ColorBrush("#3A3F47");
        static readonly Cuff[] baseCuffs={
            BaseElbow(-1,486),BaseElbow(1,664)
        };
        static Cuff BaseElbow(int side,double x){
            var p=new Point(x,992);
            return new Cuff{Elbow=p,Radius=26.8,Color=WorkSleeve,Upper=HalfArm(p,side,true),Lower=HalfArm(p,side,false)};
        }
        void OfficeArm(int id,int side,Point elbow,Point palm,bool fore){
            bool left=side<0;
            int sleeve=id==0?(left?1021:1025):Costumes.PartId(id,left?"armL":"armR");
            int hand=id==0?0:Costumes.PartId(id,"hands");
            Cuff cuff=id==0?baseCuffs[left?0:1]:Joint(id,side,sleeve);
            if(!fore){
                Point shoulder=new Point(left?522:629,841);
                DressSegment(hand,sleeve,cuff.Upper,shoulder,cuff.Elbow,shoulder,elbow);
            }else if(id==0){
                // The desk scene in the supplied project has a separate bent
                // forearm with the fingertips exposed at the edge of the cuff.
                Dot(elbow.X,elbow.Y,28.6,cuff.Color,Seam,4.5);
                Bone(4010,671,1212,522,1264,elbow,palm,side*.68);
            }else{
                // Calibrate the point of contact to the illustrated cuff edge.
                // The two long kimono hems reach farther than the palm.
                Point end=id==13||id==17?new Point(575+side*167,1239):new Point(575+side*138,1154);
                Dot(elbow.X,elbow.Y,cuff.Radius,cuff.Color,Seam,4.5);
                DressSegment(hand,sleeve,cuff.Lower,cuff.Elbow,end,elbow,palm);
            }
        }
    }
}
