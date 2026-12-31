using System;
using System.Windows;
using System.Windows.Media;

namespace MikuDesk
{
    // Solve in the original layer's coordinate system.  Keep the sleeve width
    // independent of its projected length when the arm bends towards the viewer.
    internal struct DeskSleeve
    {
        internal readonly Matrix Upper, Lower;
        internal readonly Point Joint;
        static Matrix Segment(Point from,Point to,Point start,Point end,double width=1){
            Vector axis=to-from,reach=end-start;
            double k=reach.Length/axis.Length-width;
            axis.Normalize();
            Matrix m=new Matrix(width+k*axis.X*axis.X,k*axis.X*axis.Y,
                k*axis.X*axis.Y,width+k*axis.Y*axis.Y,0,0);
            m.Rotate(Vector.AngleBetween(axis,reach));
            Point p=m.Transform(from);
            m.Translate(start.X-p.X,start.Y-p.Y);
            return m;
        }
        internal DeskSleeve(bool left,Matrix inverse,Point contact,Point shoulder,Point elbow,Point palm){
            Point tip=inverse.Transform(contact);
            Vector v=tip-shoulder;
            double span=v.Length,arm=(elbow-shoulder).Length,sleeve=(palm-elbow).Length;
            Vector axis=span>.001?v/span:new Vector(0,1);
            // Approach full extension smoothly, leaving a little bend even at
            // the outside edge of the mouse mat. Both segments share one joint.
            double excess=span-(arm+sleeve-2);
            double range=Math.Max(Math.Abs(arm-sleeve)+2,span-.5*(excess+Math.Sqrt(excess*excess+25)));
            double projection=(range*range+arm*arm-sleeve*sleeve)/(2*range);
            double bend=Math.Sqrt(Math.Max(0,arm*arm-projection*projection));
            Vector outside=new Vector(-axis.Y,axis.X)*(left?1:-1);
            Vector planar=axis*(projection*span/range)+outside*bend;
            // The hand travels towards us as it leaves the keys.  Let the
            // forearm turn in depth instead of flinging the elbow above the ear.
            double across=Fx.Smooth(((left?-v.X:v.X)-2)/arm);
            double flare=Fx.Smooth((sleeve-arm+8)/30);
            double y0=v.Y*((.47-.14*flare)-(.38-.11*flare)*across);
            double delta=planar.Y-y0;
            double y=Fx.Clamp(y0+.19*(delta+Math.Sqrt(delta*delta+36)),4,.72*arm);
            double x=Math.Sqrt(arm*arm-y*y)*(.82+.115*flare+(.14-.105*flare)*across);
            Joint=shoulder+new Vector(left?-x:x,y);
            Upper=Segment(shoulder,elbow,shoulder,Joint);
            double cuff=1-.12*flare*Fx.Smooth((1-(tip-Joint).Length/sleeve)/.63);
            Lower=Segment(elbow,palm,Joint,tip,cuff);
        }
    }

    // The seated doll scans the display, checks the keys and looks up again.
    internal struct SmallOfficeMood
    {
        internal double Turn,Lean,Dip,LookX,LookY,CloseL,CloseR,Smile,Round,Blush,Brow,Soft,Open,Wide,Rest;
        internal SmallOfficeMood(Frame f) : this() {
            var key=f.Work;
            double t=f.Flow,rest=key.Rest,glance=key.Glance,mouse=key.Mouse,typing=key.Typing;
            double side=f.Side<0?-1:1;
            double scan=Math.Sin(1.45*t+.45*Math.Sin(.66*t));
            double breath=Math.Sin(2.17*t+.32*Math.Sin(t*.8));
            double pause=glance*(key.Expression%2==0?1:-1);
            double drop=key.Nod-.48*key.Trail;
            Lean=-1.14+.48*breath-.58*typing+1.55*mouse+.84*key.Sweep+.86*pause;
            Turn=-1.65+.82*scan+1.7*rest*Math.Sin(.97*t)+4*pause+1.35*mouse*key.MouseX-.78*key.Sweep;
            Dip=1.55*typing+4.3*drop-.95*breath+1.8*rest-3.65*glance;
            LookX=-.87+.11*scan+.25*mouse*key.MouseX+.28*key.Trail;
            LookY=.36+.12*breath+.18*mouse*key.MouseY+.19*typing;
            Rest=.12*rest;
            Brow=.67*typing-1.44*glance;
            Blush=.39*glance;
            Soft=.85-.8*glance;
            Open=.65+.43*glance;
            if(key.Expression==1){CloseR=glance;Smile=.3*glance;}
            if(key.Expression==2)Smile=glance;
            if(key.Expression==3)Round=glance;
            double u=Fx.Unit(f.U),w=Fx.Unit(f.W);
            // Let an idle expression ease away as work resumes. A direct touch still wins.
            if(!f.Touch)w*=1-.90*Fx.Smooth((Math.Max(typing,mouse)-.04)/.78);
            double reply=glance;
            switch(f.Cue){
                case Cue.Think:
                    Turn+=4.3*side*w;Dip-=1.6*w;Brow-=2.5*w;
                    LookY=Fx.Mix(LookY,-.77,w);LookX=Fx.Mix(LookX,.63*side,w);
                    break;
                case Cue.Listen:
                    Turn+=5.4*side*w;Lean+=1.35*side*w;Brow-=1.64*w;
                    reply=Math.Max(reply,w);break;
                case Cue.Hum:
                    Turn+=4.3*w*Math.Sin(12.6*u);Dip+=2.6*w*Math.Sin(25.2*u);
                    Open+=w*(.32+.29*Math.Sin(26*u));Soft*=1-w;
                    Smile=w*.83;Blush+=.38*w;break;
                case Cue.Wink:
                    if(side<0)CloseL=w;else CloseR=w;
                    Turn+=5.2*side*w;Smile=.34*w;Open+=.48*w;Blush+=.73*w;
                    reply=Math.Max(reply,w);break;
                case Cue.Greet:
                    Dip+=w*(3.9*Math.Sin(12.6*u)-.45);Turn+=3.8*side*w;
                    Blush+=.58*w;Brow-=1.85*w;Open+=.53*w;
                    reply=Math.Max(reply,w);break;
                case Cue.Nuzzle:
                    Turn+=side*(4.2+1.28*Math.Sin(9*u))*w;Lean+=1.2*side*w;
                    Smile=w;Dip+=3.5*w;Blush+=.85*w;Open+=.38*w;
                    reply=Math.Max(reply,w);break;
                case Cue.Boop:
                    double surprise=f.Ease(0,.17,.57);
                    Turn-=3.8*side*w;Dip-=3.35*surprise;Brow-=3.64*surprise;
                    Wide=surprise;Round=surprise;Blush+=.6*w;Open+=.45*w;
                    Smile=f.Ease(.31,.58,.9);reply=Math.Max(reply,w);break;
                case Cue.Look:
                    LookX=Fx.Mix(LookX,f.X,w);LookY=Fx.Mix(LookY,f.Y,w);
                    Turn+=3.45*f.X*w;break;
                case Cue.Yawn:
                    Dip+=4.28*w*Math.Sin(6.28*u-2.15);Turn-=3.15*side*w;
                    Round=w;Rest=w;Open+=.71*w;Soft*=1-w;break;
            }
            LookX=Fx.Mix(LookX,Fx.Clamp(f.X*.76,-.93,.93),reply);
            LookY=Fx.Mix(LookY,Fx.Clamp(f.Y*.56-.24,-.9,.64),reply);
            Soft*=1-reply;

        }
    }

    internal sealed partial class PlushRig
    {
        void OfficePlush(Frame frame){
            const double unit=.344;
            f=frame;pose=Pose.Office;rhythm=false;t=f.Flow;
            var desk=new OfficeDesk(d,f);
            var m=new SmallOfficeMood(f);
            var key=f.Work;
            a=new Motion{
                Lean=m.Lean,Roll=m.Turn,Stretch=-m.Dip/162,
                Fringe=.76*S(2.23*t-.62)-m.Turn*.15+1.94*(key.Nod-key.Trail),
                GazeX=m.LookX*6.4,GazeY=m.LookY*5.5,
                BrowL=m.Brow-.17*m.Turn,BrowR=m.Brow+.17*m.Turn,
                LidL=m.CloseL,LidR=m.CloseR,Sleep=m.Rest,Blush=m.Blush,
                Smile=Fx.Smooth((m.Smile-.32)/.68),Round=m.Round,EyeSize=.1*m.Wide,Hush=m.Soft,Speak=m.Open-1,
                Drift=1.4*S(t*1.53-.55)+1.9*key.Sweep,
                Fan=1.8+1.4*key.Trail-.25*m.Dip,TailL=.85*S(2.12*t),TailR=.97*S(2.03*t-.54)
            };
            detail=unit*sampling;
            Matrix body=Matrix.Identity;
            body.RotateAt(a.Lean,BodyBaseX,BodyBaseY);
            body.Translate(-OriginX,-FloorY);body.Scale(unit,unit);body.Translate(desk.Center,-7);
            Matrix shirt=Matrix.Identity;
            shirt.Translate(429,908);
            shirt.ScaleAt(1-.20*a.Stretch,1+a.Stretch,BodyBaseX,BodyBaseY);
            shirt.Append(body);
            Matrix inverse=shirt;inverse.Invert();
            var l=new DeskSleeve(true,inverse,desk.Left,new Point(LeftX,ShoulderY),new Point(48,98),new Point(14,144));
            var r=new DeskSleeve(false,inverse,desk.Right,new Point(RightX,ShoulderY),new Point(227,98),new Point(261,144));

            desk.Seat();
            d.PushTransform(new MatrixTransform(body));Head();
            Tail(true,0);Tail(false,0);RearHair();Pop(4);
            d.PushTransform(new MatrixTransform(shirt));
            DeskPaw(l,UpperL,true);DeskPaw(r,UpperR,true);BodyPiece(Shirt);Pop();
            d.PushTransform(new MatrixTransform(body));Head();
            EmbroideredHead();Pop(4);
            desk.Table();
            d.PushTransform(new MatrixTransform(shirt));
            DeskPaw(l,LowerL,false);DeskPaw(r,LowerR,false);Pop();
            desk.Front();
        }
        void DeskPaw(DeskSleeve sleeve,Geometry clip,bool upper){
            Dot(sleeve.Joint.X,sleeve.Joint.Y,20,SleeveInk,suit==null?Brushes.Black:suit.InkColor,4.4);
            d.PushTransform(new MatrixTransform(upper?sleeve.Upper:sleeve.Lower));
            BodyPiece(clip);
            // These short outlines originally belonged to the feet where the
            // plush doll's palms rested.  Carry them along with each hand.
            if(!upper)Path(clip==LowerL?"M19 154 Q29 144 37 142":"M237 142 Q245 144 256 153",null,Brushes.Black,3.6);
            Pop();
        }
    }
}
