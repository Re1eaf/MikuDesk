using System;
using System.Windows;
using System.Windows.Media;

namespace MikuDesk
{
    internal sealed partial class ClassicRig
    {
        // A carry is always drawn from the active outfit. In the first pose
        // a fabric loop holds the shoulder. In the second the hands share a
        // two-strand sling. The cursor is the fixed end of both attachments.
        static readonly Brush CarryInk=ColorBrush("#173C48"), CarryIce=ColorBrush("#D3FFFA"),
            CarrySea=ColorBrush("#2FCFC6"),CarryPink=ColorBrush("#FC6088");

        // The handholds stay on their cords while the shoulders roll beneath
        // them. Solve each elbow in the same space as the original sleeve.
        static Arm SuspendedArm(int id,int side,Point hand){
            Point p=Costumes.Pivot(id,side<0?"armL":"armR");
            Vector to=hand-p;double span=to.Length;
            Vector axis=to/span;
            double along=(span*span+186*186-174*174)/(2*span);
            double cross=Math.Sqrt(Math.Max(1,186*186-along*along));
            var e=p+axis*along+new Vector(-axis.Y,axis.X)*(side*cross);
            return new Arm{Side=side,Shoulder=p,Elbow=e,Hand=hand,Amount=1,Blend=1};
        }
        static Point SlingLocal(Point p,double dx,double dy,double lean){
            return Rotated(p.X-dx,p.Y-dy,-lean,575,644);
        }
        void Strand(Point grip){
            Line(575,340,grip.X,grip.Y,CarryInk,10);
            Line(575,340,grip.X,grip.Y,CarryIce,4.5);
            Dot(grip.X,grip.Y,18,CarrySea,CarryInk,6);
        }

        internal void DressCarry(Frame f){
            int id=f.Skin,side=Side(f);
            bool sling=f.DragKind==2;
            double t=f.Enter,angle=Fx.Clamp(f.Swing,-31,31),speed=Fx.Unit(f.DragSpeed);
            double trail=Fx.Clamp(f.Lag-angle,-32,32),w=Weight(f),u=f.U;
            double shake=f.Cue==Cue.Shake?w:0,dizzy=f.Cue==Cue.Dizzy?w:0;
            double loose=f.Cue==Cue.Float?w:0,flick=f.Cue==Cue.Flick?w:0;
            double reach=f.Cue==Cue.Balance?w:0,wake=f.Cue==Cue.Surprise?w:0;
            double beat=S(4.12*t+.24*S(1.94*t)),kick=S(8.2*t-.24+.43*S(3.6*t));
            double wave=S(u*15.2-.64),start=Fx.Pulse(t,.095,.64);
            double effort=Fx.Unit(speed+.57*shake+.33*flick+.22*wake);
            double floatX=side*(4.7*reach+2.65*flick*wave)+4.1*shake*wave;
            double turn=(sling?.77:.52)*angle+2.3*S(t*2.86-.8)+floatX;
            double lean=sling?2.6*S(t*3.25+.6)+.09*trail+1.9*dizzy*wave:
                -63+3.2*beat+.15*trail+3*start+3.4*reach*side;
            double absolute=turn+lean;
            double nod=2.7*S(t*2.77+.14)+2.1*f.X+.21*trail+4.4*dizzy*S(12*u-.5)
                     +2.8*shake*wave+2.9*flick*side-4*loose;
            double roll=(sling?0:-4)+9*Math.Tanh(nod/9);
            double tailLag=.41*trail+1.75*S(3.13*t-.97)+2.2*f.Hair+2.8*shake*S(15*u-1);
            double gravity=(sling?-.60:-.81)*(absolute+roll)+tailLag;
            double flare=3+4.9*effort+2*loose+1.7*S(3.5*t-.45);
            double leftTurn=Fx.Clamp(gravity+flare,-24,81)*TailFreedom(id,"tailL");
            double rightTurn=Fx.Clamp(gravity-flare,-31,79)*TailFreedom(id,"tailR");
            double step=6.7*beat+(10.2*effort+4.4*flick)*kick;
            double hang=.32*trail-.42*turn+2.6*S(2.26*t-.62);
            double lift=7.3+7.8*effort+3.8*start+4.7*reach;
            double shinL=sling?hang+lift+step:30+hang*.66+step*.74;
            double shinR=sling?hang-lift+.60*step-5.4*beat:8+hang*.52-5.4*beat-4.1*effort*kick;
            Arm l,r;
            Move(0,-Actor.RingOffset);Turn(turn);
            if(sling){
                Canvas(.166,575,340);
                var a=new Point(272,645);var b=new Point(878,645);
                Strand(a);Strand(b);
                double dx=6.2*S(t*3.07-.69)+.30*trail;
                double dy=7.8*S(t*4.03)+6.7*effort*kick+9*start;
                Move(dx,dy);Turn(lean,575,644);
                l=SuspendedArm(id,-1,SlingLocal(a,dx,dy,lean));
                r=SuspendedArm(id,1,SlingLocal(b,dx,dy,lean));
            }else{
                // The seam is a constant distance from the clasp. Tilting the
                // chest changes the angle of the raised hem, never that distance.
                Line(0,2,0,23,CarryInk,6.3);
                Line(0,2,0,23,CarrySea,3.8);
                Line(-.62,3,-.62,16,CarryIce,.85);
                Move(0,18);Turn(lean);Canvas(.184,659,858);
                double armLag=.27*trail+4.6*S(3.33*t-.87)+6.7*effort*S(t*6.7-.5);
                l=Sleeve(-1,false,new Point(522,841),new Reach(15-absolute+armLag,
                         4-absolute+.42*armLag+3.1*beat),1,0,SeatJoint,roll);
                r=Sleeve(1,false,new Point(629,841),new Reach(absolute+19-.55*armLag,
                         absolute+4-armLag+3*beat),1,0,SeatJoint,roll);
            }

            Turn(roll,SeatJoint.X,SeatJoint.Y);
            // These side pieces start below the earpiece. Their full droop on
            // the clip pose needs a pivot inside the illustrated root.
            if(!sling&&(id==26||id==32))Pivot(Costumes.PartId(id,"tailL"),465,602,leftTurn);
            else if(!sling&&(id==13||id==17))Pivot(Costumes.PartId(id,"tailL"),457,588,leftTurn);
            else DressPivot(id,"tailL",leftTurn);
            DressPivot(id,"tailR",rightTurn);
            DressPart(id,"nape");
            if(id==37)DressPart(id,"back");
            Pop();
            if(id!=37)DressPart(id,"back");
            DressPart(id,"legs");
            DressArm(id,l,false);DressArm(id,r,false);
            DressPart(id,"neck");DressPart(id,"top");
            DressLegs(id,shinL,shinR);
            // Let the long, loose ties follow gravity. Embroidered panels and
            // the broad waist ribbons remain sewn to the shirt.
            if(id==1||id==2||id==3||id==4||id==30||id==31||id==39)
                Pivot(Costumes.PartId(id,"extra"),575,817,-.29*absolute+.19*trail+2.3*beat);
            else DressPart(id,"extra");

            // The face, ear pieces and headwear all turn around the chin.
            Turn(roll,SeatJoint.X,SeatJoint.Y);
            Part(1053);
            double gx=Fx.Clamp(5*f.X-.092*angle+1.7*reach*side,-7,7);
            double gy=Fx.Clamp(3*f.Y+(sling?-2:1)+1.5*beat,-5,5);
            double close=Fx.Unit(Math.Max(f.Blink,Math.Max(.84*shake,.94*loose)));
            double fringe=-.085*roll+.055*trail+.53*S(t*3.38-.38);
            Rouge(574,752,49,.22+.36*effort+.29*dizzy+.28*loose);
            if(dizzy>.48&&f.Blink<.76)
                Sprite(6062,490+gx*.5,677+gy*.5,164,80);
            else EyePair(1072,572+gx,715+gy,0,180,72,close,flick,side,loose>.4||flick>.48);
            double o=Fx.Unit(.97*start+.86*wake+.82*dizzy+.71*effort);
            Lips(575+.42*gx,772+.34*gy,Math.Max(.55*flick,.28*reach),o,.58+.25*loose,false);
            Offset(1061,gx*.57,gy*.4-3.4*wake-2.8*start);
            DressPivot(id,"lockL",.075*leftTurn+fringe);
            DressPivot(id,"lockR",.075*rightTurn+fringe);
            DressPivot(id,"fringe",fringe);DressPivot(id,"sheen",fringe);
            DressPart(id,"hat");
            Pop(6);
            detail=sampling;
            if(sling){
                Dot(0,0,5.1,CarrySea,CarryInk,1.25);Dot(-1,-1,1.48,CarryIce);
            }else{
                Box(-5.9,-5.2,11.8,11.4,4.8,CarrySea,CarryInk,1.35);
                Line(-3.1,3.1,-1.3,10.5,CarryInk,3.3);
                Line(3.1,3.1,1.3,10.5,CarryInk,3.3);
                Line(-3.1,3.1,-1.3,10.5,CarrySea,1.45);
                Line(3.1,3.1,1.3,10.5,CarrySea,1.45);
                Dot(0,0,2.65,CarryIce,CarryInk,1.05);
                Dot(0,0,1.2,CarryPink);
            }
            Pop();
        }
    }
}
