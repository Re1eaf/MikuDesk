using System;
using System.Windows;
using System.Windows.Media;

namespace MikuDesk
{
    internal sealed partial class PlushRig
    {
        PlushSuit suit;
        Brush SleeveInk {get{return suit==null?Cuff:suit.Second;}}
        Brush FoldColor {get{return suit==null?HairFill:suit.Hair;}}

        void Layer(PlushLayer key){
            DrawingGroup piece=suit.Piece(key);
            if(piece!=null)d.DrawDrawing(piece);
        }
        void HairCell(int key){
            if(suit==null)Part(key);
            else Layer(key==12010?PlushLayer.TailL:PlushLayer.TailR);
        }
        void RearHair(){
            if(suit==null)Part(12014);
            else Layer(PlushLayer.Back);
        }
        void HeadPiece(PlushLayer key,double x,double y,double angle){
            DrawingGroup part=suit.Piece(key);
            if(part==null)return;
            Turn(angle,x,y);d.DrawDrawing(part);Pop();
        }
        double Flop(){
            if(f.Plain)return 0;
            // Secondary response is local to the stitch point. Swing and lag
            // already come from the damped pendulum, so a parked doll settles.
            double hang=pose==Pose.Drag?Fx.Clamp(f.Lag-f.Swing,-22,22):0;
            double idle=.56*S(2.32*t-.24)+.24*S(3.81*t+.6);
            double motion=.54*a.Fringe-.16*a.Roll+.24*hang+.08*a.Drift;
            if(pose==Pose.Sleep)idle*=.35;
            return Fx.Clamp(motion+idle,-6.7,6.7);
        }
        void EmbroideredHead(){
            if(suit==null){
                Part(12022);Part(12026);Part(12030);Face();
                Pivot(12038,565,751,a.Fringe);return;
            }
            int n=suit.Id;
            double sway=Flop(),ear=n==1?1.42:n==2||n==5||n==14?1:.50;
            double press=f.Plain?0:f.Excited;
            double lift=ear*((n==1?6.7:4.3)*press+.4*a.Smile);
            Move(567,690);
            Ear(true,ear*sway+lift);
            Ear(false,.8*ear*sway-lift);
            Pop();
            Part(12030);Face();
            Move(567,690);
            HeadPiece(PlushLayer.Fringe,-2,61,a.Fringe);
            Turn((n==12||n==14?.57:.36)*sway,0,48);
            Layer(PlushLayer.Hat);Ornament(sway);Pop();
            HeadPins(sway);
            Pop();
        }
        void StyledRing(){
            // Keep the PSD drag pivot at +25.2 from the pointer, even on the
            // tallest hats. Only the split ring changes diameter, never the doll.
            double ring=suit.Extra>21?.214:.266;
            Move(0,-Actor.RingOffset);
            detail=sampling*ring;
            Size(ring);Move(-515,-581);
            d.PushClip(MetalLoop);Part(20003);Pop(3);
            double start=ring*80;
            Line(0,start,0,25.2,suit.InkColor,2);
            Dot(0,start,1.92,Shade,suit.InkColor,1.08);
            if(start<20)Dot(0,(start+25.2)*.5,1.75,suit.Bead,suit.InkColor,1);
            Pop();
        }
        void DrawClasp(){
            if(suit==null)return;
            Line(0,0,-4.4,31,suit.InkColor,2);
            for(int j=0;j<7;j++)
                Dot(-.63*j,4.38*j,1.92,j==1||j==4?suit.Ribbon:Shade,suit.InkColor,1.05);
        }
    }
}
