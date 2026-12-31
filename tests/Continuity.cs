using System;
using System.Windows;
using System.Windows.Media;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;

namespace MikuDesk
{
    internal sealed class JointReport{
        public Point Head,Torso,Crown;
        public int Look,heads,bodies;
        public double angle;
        static double Angle(Matrix m){return Math.Atan2(m.M12,m.M11)*180/Math.PI;}
        public void Walk(Drawing item,Matrix enclosing){
            var group=item as DrawingGroup;
            if(group!=null){
                var local=group.Transform==null?Matrix.Identity:group.Transform.Value;
                local.Append(enclosing);
                foreach(Drawing child in group.Children)Walk(child,local);
                return;
            }
            var im=item as ImageDrawing;
            if(im==null)return;
            Rect r=im.Rect;
            if(Look==0){
                if(r.X==429&&r.Y==908&&r.Width==274){bodies++;Torso=enclosing.Transform(new Point(567,943));}
                if(r.X==0&&r.Width==274&&r.Height==202&&++bodies==3)Torso=enclosing.Transform(new Point(138,35));
                if(r.X==455&&r.Y==743&&r.Width==225){heads++;Head=enclosing.Transform(new Point(567,943));Crown=enclosing.Transform(new Point(567,701));angle=Angle(enclosing);}
            }else{
                if(r.X==475&&r.Y==767&&r.Width==200){bodies++;Torso=enclosing.Transform(new Point(570,795));}
                if(r.X==467&&r.Y==577&&r.Width==206){heads++;Head=enclosing.Transform(new Point(570,795));Crown=enclosing.Transform(new Point(570,520));angle=Angle(enclosing);}
            }
        }
        public static JointReport Measure(Pose p,Frame f){
            var g=new DrawingGroup();
            using(var dc=g.Open())new Actor(dc,1).Paint(p,f);
            var j=new JointReport{Look=(int)p};j.Walk(g,Matrix.Identity);
            if(j.heads!=1||j.bodies==0)throw new Exception("Lost reference art pose="+p+" head="+j.heads+" body="+j.bodies);
            return j;
        }

        static double Q(List<double> sorted,double pc){return sorted[(int)Math.Floor((sorted.Count-1)*pc)];}
        public static void Evaluate(string label,int passes){
            var info=new List<string>();
            var flags=new List<string>();
            bool failed=false;
            foreach(int index in new[]{0,2}){
                var gaps=new List<double>();var velocities=new List<double>(); var ang=new List<double>();var acceleration=new List<double>();
                double peak=0;string detail="";
                for(int n=0;n<passes;n++){
                    var pref=new Preferences{Look=index,IdleNap=false};

                    var c=new Companion(pref,28345+index*3021+n);

                    JointReport old=null;Vector velocity=new Vector();
                    int[] presses=n%3==0?new[]{61,102,119,138,155,225,293,298,305,396}:n%3==1?new[]{43,154,244,432}:new[]{70,147,227,296,391,465};
                    for(int k=0;k<510;k++){
                        double now=(k+1)/60.0;double x=.72*Math.Sin(now*2.5+n),y=.6*Math.Cos(now*1.8+n*.3);
                        if(Array.IndexOf(presses,k)>=0){
                            double side=(k+n)%2==0?-1:1;

                            Zone region=(Zone)((k+n)%6);
                            c.Tap(47*side,-127,region);

                        }

                        if(c.F.LongPress&&k%29==0)c.Life.EndHold(c.Now);

                        c.Tick(now,1.0/60,x,y,0,0,true);
                        if(k<24)continue;
                        var mr=Measure(c.Pose,c.F);
                        double dist=(mr.Head-mr.Torso).Length;
                        gaps.Add(dist);
                        if(old!=null){
                            var change=mr.Crown-old.Crown;
                            double delta=change.Length;
                            velocities.Add(delta);ang.Add(Math.Abs(mr.angle-old.angle));
                            acceleration.Add((change-velocity).Length);
                            if(delta>peak){
                                peak=delta;detail=n+" / "+k;

                                detail+="  "+c.F.Cue+" u="+c.F.U.ToString("0.000")+" w="+c.F.W.ToString("0.00")+" release="+c.Life.Waiting;

                            }

                            if(delta>8||dist>.0001){
                                if(flags.Count<200)flags.Add(String.Format("look {0} trial {1} frame {2} gap {3} speed {4:0.00} cue {5} U{6:0.00} W{7:0.00} wait {8}",index,n,k,dist,delta,c.F.Cue,c.F.U,c.F.W,c.Life.Waiting));
                                if(dist>.0001)failed=true;
                            }

                            velocity=change;
                        }
                        old=mr;
                    }
                }
                gaps.Sort();velocities.Sort();acceleration.Sort();ang.Sort();
                info.Add(String.Format("look={0} frames={1} collarError(mean/max)={2:0.00000000}/{3:0.00000000} mid/hard99/extreme px per tick={4:0.00}/{5:0.00}/{6:0.00} deltaAngle99/max={7:0.0}/{8:0.0} accel99/max={9:0.0}/{10:0.0} peakTrial={11}",
                    index,gaps.Count,gaps.Average(),gaps.Last(),Q(velocities,.5),Q(velocities,.99),velocities.Last(),Q(ang,.99),ang.Last(),Q(acceleration,.99),acceleration.Last(),detail));
            }
            string report=String.Join("\n",info.ToArray());
            Console.WriteLine(report);File.WriteAllText("checks/continuity-"+label+".txt",report+"\n"+String.Join("\n",flags.ToArray()));
            if(failed)Environment.ExitCode=1;
        }
    }
}
