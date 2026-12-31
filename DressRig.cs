using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MikuDesk
{
    internal static partial class Costumes
    {
        internal static bool Valid(int id){return id>=0 && id<=Count;}
        // Small flattened previews are only used on the cards. Opening a sheet
        // never decodes eight full rigs at desktop resolution.
        static readonly DrawingGroup[] cards=new DrawingGroup[Count+1];
        internal static DrawingGroup Thumb(int id){
            if(!Valid(id))id=0;
            if(cards[id]!=null)return cards[id];
            var group=new DrawingGroup();
            using(var ctx=group.Open()){
                if(id==0)new ClassicRig(ctx,.53).Draw(Pose.Classic,new Frame{Plain=true,Look=2});
                else {
                    Piece p=Art.Get(PartId(id,"thumb"));
                    Rect r=p.Box;
                    const double unit=.221;
                    var box=new Rect((r.X-576)*unit,(r.Y-1479)*unit,r.Width*6*unit,r.Height*6*unit);
                    ctx.DrawImage(p.At(1),box);
                }
            }
            group.Freeze();cards[id]=group;
            return group;
        }
    }

    internal sealed partial class ClassicRig
    {
        static double TailFreedom(int skin,string slot){
            int id=Costumes.PartId(skin,slot);
            if(id==0)return 0;
            // Short bobs stay close to the ear. Long tails keep the original pendulum.
            return .26+.74*Fx.Smooth((Art.Get(id).Box.Height-235)/470);
        }
        void DressPart(int skin,string slot){
            int key=Costumes.PartId(skin,slot);
            if(key!=0)Part(key);
        }
        void DressPivot(int skin,string slot,double turn){
            int key=Costumes.PartId(skin,slot);
            if(key==0)return;
            Point root=Costumes.Pivot(skin,slot);
            Pivot(key,root.X,root.Y,turn);
        }
        static readonly Geometry LeftHalf=Shape("M0 0 H575 V1920 H0Z");
        static readonly Geometry RightHalf=Shape("M575 0 H1080 V1920 H575Z");
        // Each stocking and shoe is part of its own shin, including the knee
        // above a low sock.  One transform per leg keeps the cuff attached.
        void DressLegs(int skin,double leftFoot,double rightFoot){
            DressPivot(skin,"legL",leftFoot);DressPivot(skin,"legR",rightFoot);
        }
        // An outfit contains one continuous illustrated sleeve per side, plus
        // one layer with both hands. Rounded, overlapping caps articulate the
        // matching sleeve and hand without ever switching to the grey costume.
        sealed class Cuff {
            internal Brush Color;
            internal Geometry Upper,Lower;
            internal Point Elbow;
            internal double Radius;
        }
        static readonly Cuff[] cuffs=new Cuff[2*(Costumes.Count+1)];
        static readonly Brush Seam=ColorBrush("#11151C");
        static Geometry HalfArm(Point e,int side,bool upper){
            // A pair of planes perpendicular to the resting sleeve, with a
            // 4 px overlap to prevent the rasterizer leaving a hairline.
            var rect=new RectangleGeometry(new Rect(-110,upper?-435:-2,220,437));
            var m=Matrix.Identity;
            m.Rotate(-side*16);m.Translate(e.X,e.Y);
            rect.Transform=new MatrixTransform(m);rect.Freeze();
            return rect;
        }
        static Cuff Joint(int id,int side,int key){
            int index=id*2+(side>0?1:0);
            if(cuffs[index]!=null)return cuffs[index];
            // Five designs have uncovered elbows. The other widths are the
            // measured cross-sections of the sleeve at native y=992.
            bool bare=id==5||id==12||id==14||id==16||id==33;
            double width=bare?49:id==13?97:id==15?80:id==17?135:id==20?98:id==22?65:61;
            double offset=id==13?110:id==15?100:id==17?124:id==20?99:id==22?94:91;
            Point e=new Point(575+offset*side,992);
            Piece piece=Art.Get(bare?Costumes.PartId(id,"hands"):key);
            BitmapSource image=piece.At(.24);
            byte[] rgba=new byte[4];
            int x=(int)((e.X-piece.Box.Left)/piece.Box.Width*image.PixelWidth);
            int y=(int)((e.Y-piece.Box.Top)/piece.Box.Height*image.PixelHeight);
            image.CopyPixels(new Int32Rect(x,y,1,1),rgba,4,0);
            var fill=new SolidColorBrush(Color.FromRgb(rgba[2],rgba[1],rgba[0]));
            fill.Freeze();
            return cuffs[index]=new Cuff{Elbow=e,Color=fill,Radius=width*.477-2.1,
                Upper=HalfArm(e,side,true),Lower=HalfArm(e,side,false)};
        }
        void DressArm(int skin,Arm arm,bool fore){
            bool left=arm.Side<0;
            int sleeve=Costumes.PartId(skin,left?"armL":"armR");
            int hands=Costumes.PartId(skin,"hands");
            if(arm.Amount<=0){
                Turn(arm.RestAngle,arm.Shoulder.X,arm.Shoulder.Y);
                d.PushClip(left?LeftHalf:RightHalf);Part(hands);Part(sleeve);Pop(2);
                return;
            }
            // Exactly reproduce the resting art at weight zero. As the arm
            // reaches out, the illustrated elbow and palm converge on the same
            // targets that drive the microphone, heart and touch reactions.
            double fit=Fx.Smooth(arm.Amount/.68);
            Cuff cuff=Joint(skin,arm.Side,sleeve);
            Point e=cuff.Elbow;
            Point h=new Point(575+arm.Side*138,1150);
            Point rest=Around(e.X,e.Y,arm.RestAngle,arm.Shoulder);
            Point elbow=rest+(arm.Elbow-rest)*fit;
            Vector lower=arm.Hand-arm.Elbow;
            double angle=Math.Atan2(lower.X,lower.Y);
            double bias=Math.Atan2(h.X-e.X,h.Y-e.Y)-arm.Side*20*Rad;
            angle+=(1-fit)*bias;
            double len=Mix((h-e).Length,lower.Length,fit);
            // Furisode hems extend beyond the palm. Foreshorten the fabric
            // when raised to the cheek so the blossom border stays below the eyes.
            if(arm.Front && (skin==13||skin==17))len*=1-.415*fit;
            Point hand=elbow+new Vector(S(angle),C(angle))*len;
            if(!fore){
                Dot(elbow.X,elbow.Y,cuff.Radius,cuff.Color,Seam,4.5);
                DressSegment(hands,sleeve,cuff.Upper,arm.Shoulder,e,arm.Shoulder,elbow);
            }
            if(fore||!arm.Front)DressSegment(hands,sleeve,cuff.Lower,e,h,elbow,hand);
        }
        void DressSegment(int hands,int sleeve,Geometry cap,Point start,Point end,Point a,Point b){
            Vector src=end-start,dst=b-a;
            if(dst.LengthSquared<.1)return;
            double angle=Vector.AngleBetween(src,dst);
            // A bone stretches along its length only. Cuff widths stay fixed.
            Vector axis=src;axis.Normalize();
            double stretch=dst.Length/src.Length-1;
            var m=new Matrix(1+stretch*axis.X*axis.X,stretch*axis.X*axis.Y,
                             stretch*axis.X*axis.Y,1+stretch*axis.Y*axis.Y,0,0);
            m.Rotate(angle);
            Point origin=m.Transform(start);
            m.Translate(a.X-origin.X,a.Y-origin.Y);
            d.PushTransform(new MatrixTransform(m));
            d.PushClip(cap);
            d.PushClip((start.X<575)?LeftHalf:RightHalf);
            if(hands!=0)Part(hands);
            Part(sleeve);
            Pop(3);
        }
    }
}
