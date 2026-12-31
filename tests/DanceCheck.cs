using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace MikuDesk {
    // Inspect the actual transforms emitted by Actor, including its outermost
    // landing/squash transforms. This catches global jumps as well as rig drift.
    internal sealed class DanceCheck {
        static readonly int[] stamps={8031,8063,8023,8019,8043,8051,8011,8003,12030};
        static readonly Dictionary<Rect,int> ids=BuildIndex();
        static Dictionary<Rect,int> BuildIndex(){
            var found=new Dictionary<Rect,int>();
            foreach(int k in stamps)found.Add(Art.Get(k).Box,k);
            return found;
        }
        readonly Dictionary<int,Matrix> images=new Dictionary<int,Matrix>();
        readonly List<Matrix> seat=new List<Matrix>();
        void Read(Drawing d,Matrix world){
            var group=d as DrawingGroup;
            if(group!=null){
                var mat=group.Transform==null?Matrix.Identity:group.Transform.Value;
                mat.Append(world);
                foreach(var part in group.Children)Read(part,mat);
            }
            var im=d as ImageDrawing;
            if(im==null)return;
            if(im.Rect==new Rect(0,0,274,202))seat.Add(world);
            int id;if(ids.TryGetValue(im.Rect,out id))images[id]=world;
        }
        static Point P(Matrix mat,double x,double y){return mat.Transform(new Point(x,y));}
        static double Error(Matrix a,Matrix b,double x,double y){return (P(a,x,y)-P(b,x,y)).Length;}
        public void Evaluate(){
            foreach(int i in new[]{0,2}){
                var c=new Companion(new Preferences{Look=i,IdleNap=false,Life=2},9582+i);
                c.Rhythm();
                double joint=0,ground=0,root=0,low=180,high=-180,angleGap=0,prev=0;
                int samples=0;
                for(int k=0;k<3630;k++){
                    double t=(k+1)/60.0;
                    if(k%123==46)c.Tap(11,-110,Zone.Face);
                    double level=k<980?0:k<1850?.77*Math.Pow(Math.Max(0,Math.Cos(t*12)),6):k<2420?.80:.18+.14*Math.Cos(t*17);
                    c.Tick(t,1d/60,Math.Sin(t*4),Math.Cos(t*1.3),level,0,true);
                    if(k<30)continue;
                    if(c.Pose!=Pose.Dance||c.F.Previous!=null)throw new Exception("Rhythm interrupted");
                    var g=new DrawingGroup();images.Clear();seat.Clear();
                    using(var dc=g.Open())new Actor(dc).Paint(c.Pose,c.F);
                    Read(g,Matrix.Identity);
                    Matrix head;
                    if(i==0){
                        head=images[12030];
                        joint=Math.Max(joint,(P(head,567,943)-P(seat[3],138,35)).Length);
                        ground=Math.Max(ground,(P(seat[2],137,202)-new Point(-.684,0)).Length);
                        root=Math.Max(root,Math.Max(Error(seat[0],seat[3],90,43),Error(seat[1],seat[3],185,43)));
                    }else{
                        head=images[8063];
                        joint=Math.Max(joint,Error(head,images[8031],568,803));
                        root=Math.Max(root,Math.Max(Error(head,images[8043],420,616),Error(head,images[8051],655,593)));
                        root=Math.Max(root,Math.Max(Error(images[8031],images[8023],509,851),Error(images[8031],images[8019],629,851)));
                        ground=Math.Max(ground,Math.Max((P(images[8011],420,1757)-new Point(-88*.164,-9*.164)).Length,
                            (P(images[8003],592,1757)-new Point(88*.164,-9*.164)).Length));
                    }
                    double a=Math.Atan2(head.M12,head.M11)*180/Math.PI;
                    if(samples>0)angleGap=Math.Max(angleGap,Math.Abs(prev-a));
                    prev=a;low=Math.Min(low,a);high=Math.Max(high,a);samples++;
                }
                Console.WriteLine("dance look={0} samples={1} neck={2:G3} support={3:G3} attachment={4:G3} swing={5:F1} maxStep={6:F2}",i,samples,joint,ground,root,high-low,angleGap);
                if(!(joint<.000001&&ground<.000001&&root<.000001&&high-low>18&&angleGap<8))throw new Exception("Dance continuity failure, look "+i);
            }
        }
    }
}
