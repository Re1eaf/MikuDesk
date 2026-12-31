using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
namespace MikuDesk {
    // Development-only check against landmarks on the supplied PSD artwork.
    internal static class OfficeJoints {
        static readonly Dictionary<ImageSource,List<Matrix>> maps=new Dictionary<ImageSource,List<Matrix>>();
        static readonly double[] units={.344,0,.222};
        static double unit,neck,grip,shoulder;
        static void Read(Drawing d,Matrix parent){
            var group=d as DrawingGroup;
            if(group!=null){
                var m=group.Transform==null?Matrix.Identity:group.Transform.Value;
                m.Append(parent);
                foreach(var child in group.Children)Read(child,m);return;
            }
            var p=d as ImageDrawing;if(p==null)return;
            if(!maps.ContainsKey(p.ImageSource))maps[p.ImageSource]=new List<Matrix>();
            maps[p.ImageSource].Add(parent);
        }
        static Point P(int id,double x,double y,int index=0){
            var image=Art.Get(id).At(unit);
            if(!maps.ContainsKey(image))throw new Exception("Missing artwork "+id);
            return maps[image][index].Transform(new Point(x,y));
        }
        static void Measure(Frame frame){
            unit=units[frame.Look];
            var g=new DrawingGroup();OfficeDesk desk;
            using(var dc=g.Open()){
                desk=new OfficeDesk(dc,frame);
                new Actor(dc,1).Paint(Pose.Office,frame);
            }
            maps.Clear();Read(g,Matrix.Identity);
            Point head,shirt,l,r,sl,sr,bl,br;
            if(frame.Look==0){
                head=P(12030,567,943);shirt=P(12018,138,35,2);
                l=P(12018,14,144,3);r=P(12018,261,144,4);
                sl=P(12018,90,43);sr=P(12018,185,43,1);
                bl=P(12018,90,43,2);br=P(12018,185,43,2);
            }else{
                int id=frame.Skin;
                int body=id==0?1041:Costumes.PartId(id,"neck");
                int left=id==0?1021:Costumes.PartId(id,"armL"),right=id==0?1025:Costumes.PartId(id,"armR");
                head=P(1053,570,795);shirt=P(body,570,795);
                bool longSleeve=id==13||id==17;
                double offset=longSleeve?167:138,sy=longSleeve?1239:1154;
                l=id==0?P(4010,522,1264):P(left,575-offset,sy,1);
                r=id==0?P(4010,522,1264,1):P(right,575+offset,sy,1);
                sl=P(left,522,841);sr=P(right,629,841);
                bl=P(body,522,841);br=P(body,629,841);
            }
            neck=Math.Max(neck,(head-shirt).Length);
            grip=Math.Max(grip,Math.Max((l-desk.Left).Length,(r-desk.Right).Length));
            shoulder=Math.Max(shoulder,Math.Max((sl-bl).Length,(sr-br).Length));
        }
        internal static void Evaluate(){
            foreach(int look in new[]{0,2}){
                neck=grip=shoulder=0;
                int used=0;
                for(int id=0;id<=(look==2?Costumes.Count:0);id++){
                    var c=new Companion(new Preferences{Look=look,Skin=id,Life=1,First=false},1793);
                    c.Office();
                    for(int i=0;i<258;i++){
                        if(i>=96&&i<156&&i%7==0)c.KeyBeat(c.Now);
                        if(i>=192&&i<245)c.PointerBeat(c.Now,6*Math.Sin(i*.04),4*Math.Cos(.22*i),i%17==0);
                        c.Tick((i+1)/60d,1d/60,.23,-.33,0,0,true);
                        if(i>95&&i%4==0){Measure(c.F.FreezePose());used++;}
                    }
                }
                Console.WriteLine("office joints look={0} samples={1} neck={2:G4} hand={3:G4} shoulder={4:G4}",look,used,neck,grip,shoulder);
                if(!(neck<.00001&&grip<.00001&&shoulder<.00001))
                    throw new InvalidOperationException("Office pose joint drift");
            }
            maps.Clear();
        }
    }
}
