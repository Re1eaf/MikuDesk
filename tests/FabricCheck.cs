using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MikuDesk
{
    // Follow the same draw graph used by the transparent pet. Checking the
    // saved ID alone would not catch a fallback to a different drag drawing.
    internal static class FabricCheck
    {
        static int figures,lifts;
        static void Check(bool result,string message){
            if(!result)throw new InvalidOperationException(message);
        }
        static DrawingGroup Draw(Companion c){
            var g=new DrawingGroup();
            using(var dc=g.Open())new Actor(dc).Paint(c.Pose,c.F);
            Check(!g.Bounds.IsEmpty&&g.Bounds.Width>15&&g.Bounds.Height>15,"Empty costume");
            figures++;
            return g;
        }
        static bool Contains(Drawing d,Drawing vector,ImageSource bitmap){
            if(vector!=null&&Object.ReferenceEquals(d,vector))return true;
            var img=d as ImageDrawing;
            if(img!=null)return bitmap!=null&&img.ImageSource==bitmap;
            var g=d as DrawingGroup;
            if(g!=null)foreach(var v in g.Children)if(Contains(v,vector,bitmap))return true;
            return false;
        }
        static void Plush(Drawing d,int id){
            var suit=PlushWardrobe.Get(id);
            foreach(var layer in new[]{PlushLayer.TailL,PlushLayer.TailR,PlushLayer.Fringe,PlushLayer.Outfit}){
                var part=suit.Piece(layer);
                Check(part!=null&&part.IsFrozen&&Contains(d,part,null),"FUFU layer changed: "+id+" "+layer);
            }
        }
        static void Classic(Drawing d,int skin,double px){
            foreach(string name in new[]{"top","fringe","armL","armR","legL","legR","hat","tailL","tailR"}){
                int part=Costumes.PartId(skin,name);
                if(part==0)continue;
                Check(Contains(d,null,Art.Get(part).At(px)),"Ordinary outfit changed: "+skin+" "+name);
            }
        }
        static void Step(Companion c,double seconds){
            int n=(int)Math.Ceiling(seconds*30);
            for(int j=0;j<n;j++)c.Tick(c.Now+seconds/n,seconds/n,.13,-.19,.24,0,false);
        }
        static void Lift(Companion c,int index){
            int skin=c.Pref.Skin,plush=c.Pref.PlushSkin,look=c.Pref.Look;
            Pose returnTo=c.Pose;
            c.BeginDrag(800,500);
            Check(c.Holding&&c.Pose==Pose.Drag,"Failed to begin drag");
            if(look==2&&index<2)Check(c.F.DragKind==index+1,"The two first carries should differ");
            if(look==0)Check(c.F.DragKind==0,"FUFU chain");
            for(int i=0;i<=36;i++){
                double t=i/60.0;
                c.Travel(800+175*Math.Sin(10*t),500+44*Math.Sin(8*t),1.0/60,1);
                c.F.GripScale=i<16?1:.64;
                c.Tick(c.Now+1.0/60,1.0/60,.22,-.25,0,0,false);
                if(i==0||i==11||i==23||i==36){
                    var g=Draw(c);
                    if(look==0)Plush(g,plush);else Classic(g,skin,c.F.DragKind==1?.184:.166);
                    Check(g.Bounds.Top>-326&&g.Bounds.Bottom<26&&g.Bounds.Left>-183&&g.Bounds.Right<183,"Carry clipped");
                }
            }
            c.WearPlush((plush%15)+1);c.Wear((skin%39)+1);
            Check(c.Pref.Look==look&&skin==c.F.Skin&&plush==c.F.PlushSkin,"Changed costume while held");
            c.Drop();Step(c,.15);
            Check(!c.Holding&&c.Pose==returnTo,"Failed to return to previous mode: "+c.Pose+" / "+returnTo);
            Check(c.Pref.Look==look&&c.F.Skin==skin&&c.F.PlushSkin==plush,"Changed on landing");
            var result=Draw(c);
            if(look==0)Plush(result,plush);
            else if(c.Pose==Pose.Classic)Classic(result,skin,.221);
            lifts++;
        }
        internal static void Evaluate(){
            int total=0;
            for(int i=1;i<=PlushWardrobe.Count;i++){
                var c=new Companion(new Preferences{Look=0,First=false,Skin=19,PlushSkin=i,IdleNap=false},5800+i);
                c.Quiet=true;Step(c,.83);
                Check(c.FaceHeight==145&&c.Area(0,-120)==Zone.Head,"Head target moved with costume");
                Plush(Draw(c),i);
                Lift(c,0);
                c.StartFocus();Step(c,1);c.Pause();Step(c,.71);
                double left=c.Clock.Left;
                Lift(c,0);
                Check(c.Clock.Paused&&c.Clock.Left==left,"Paused countdown changed on lift");
                c.Office();Step(c,1.12);Lift(c,0);
                c.Office();c.StopFocus();Step(c,1.14);
                c.Rhythm();Step(c,.9);Lift(c,0);c.Rhythm();Step(c,.98);
                c.Nap();Step(c,1.24);Lift(c,0);c.Wake();Step(c,.83);
                for(int j=0;j<13;j++){
                    var f=new Frame{Look=0,PlushSkin=i,Scene=Ui.TitleAt(j,0),SceneSide=1,Side=1,Power=.94,Flow=1.2};
                    f.SceneDuration=Scenes.Length(f.Scene);
                    Scenes.Animate(f,f.Scene==Scene.Snapshot?.8:.49);
                    var g=new DrawingGroup();
                    using(var dc=g.Open())new Actor(dc).Paint(Pose.Seat,f);
                    Plush(g,i);total++;
                }
            }
            for(int i=1;i<=Costumes.Count;i++){
                var c=new Companion(new Preferences{Look=2,Skin=i,PlushSkin=13,First=false,IdleNap=false},7500+i);
                c.Quiet=true;Step(c,.87);
                Lift(c,0);Lift(c,1);c.Office();Step(c,.96);Lift(c,2);
                int previous=0,n=0;
                for(int j=0;j<16;j++){
                    c.BeginDrag(500,520);
                    n=c.F.DragKind==previous?n+1:1;previous=c.F.DragKind;
                    Check(n<=2,"Too many consecutive identical carries");
                    c.Drop();Step(c,.12);
                }
            }
            Console.WriteLine("Costumes: {0} pose graphs, {1} lift/land sequences, {2} FUFU performances",figures,lifts,total);
        }
    }
}
