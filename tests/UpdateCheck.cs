using System;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace MikuDesk {
    internal sealed partial class PlushRig {
        // Measure the actual drawn silhouette in source coordinates at every
        // point of the blink. Do not rely on the width declared by the rig.
        internal static Rect TestEye(bool left,int kind,double amount){
            var picture=new DrawingGroup();
            using(var pen=picture.Open()){
                var r=new PlushRig(pen,1.8);
                r.f=new Frame{Blink=kind==0?amount:0};
                r.a=new Motion{
                    Sleep=kind==1||kind==4?amount:0,
                    Smile=kind==2||kind==4?amount:0,
                    LidL=left&&kind==3?amount:0,LidR=!left&&kind==3?amount:0
                };
                r.Eye(left);
            }
            return picture.Bounds;
        }
    }

    internal partial class Studio {
        static void CheckPair(){
            string file=System.IO.Path.GetFullPath("checks/migration.ini");
            foreach(int old in new[]{0,1,2})foreach(int prior in new[]{18,19,20,21,22}){
                File.WriteAllText(file,"look="+old+"\nskin=5\nzoom=180\nx=-249\ny=850\nwelcome=1\nenergy=2\nminutes=39\nencore="+prior+"\nlastShows=18,19,20,21\n");
                var p=Preferences.Load(file);int expected=old==0?0:2;
                Verify(p.Look==expected&&p.LastScene==(prior<21?0:prior),"invalid former style or scene restored");
                Verify(p.Save(file),"save migrated file");
                var q=Preferences.Load(file);
                Verify(q.Look==expected&&q.Skin==5&&q.Percent==180&&q.X==-249&&q.Y==850&&!q.First&&q.Minutes==39&&q.Life==2,"preference lost");
            }
            Verify(!Enum.IsDefined(typeof(Pose),1)&&Ui.Looks[0]=="FUFU"&&Ui.Looks[2]=="普通","unavailable appearance");
            var pet=NewPet(0,312);
            pet.Choose(1);Verify(pet.Pref.Look==0,"invalid selection mutated the look");
            pet.Wear(5);pet.StartFocus();pet.Office();Run(pet,.85);
            for(int i=0;i<24;i++){
                int before=pet.Pref.Look;pet.Next();Run(pet,.42);
                Verify(pet.Pref.Look==2-before&&pet.Pref.Skin==5&&pet.Clock.Active&&pet.Pose==Pose.Office,"switch lost office, costume or timer");
            }
            uint bytes=(uint)(IntPtr.Size*2+32);
            foreach(ushort other in new ushort[]{0,2,8,32,64,128,256,512,1024,2048,0x20a})
                Verify(PressSignal.MousePress(bytes,0,other)==DeskButton.None,"motion, release, wheel or side button triggered a click");
            Verify(PressSignal.MousePress(bytes,1,1)==DeskButton.None&&PressSignal.MousePress(bytes-1,0,1)==DeskButton.None&&
                   PressSignal.MousePress(bytes+1,0,1)==DeskButton.None,"bad mouse packet");
            Verify(PressSignal.MousePress(bytes,0,1)==DeskButton.Left&&PressSignal.MousePress(bytes,0,4|2)==DeskButton.Right&&
                   PressSignal.MousePress(bytes,0,16|8)==DeskButton.Middle,"mouse buttons");
            foreach(int look in new[]{0,2}){
                var c=NewPet(look,921);c.Office();Run(c,.85);
                c.MouseBeat(c.Now,DeskButton.Left);Run(c,.021);
                c.MouseBeat(c.Now,DeskButton.Right);Run(c,.116);
                Verify(c.F.Work.Button==DeskButton.Left&&c.F.Work.Click>.95,"missing first click");
                Run(c,.061);
                Verify(c.F.Work.Click<.17,"double click never released");
                Run(c,.063);
                Verify(c.F.Work.Button==DeskButton.Right&&c.F.Work.Click>.95,"lost second click");
                for(int i=0;i<170;i++){
                    c.MouseBeat(c.Now,DeskButton.Middle);Run(c,.007);
                    if(i%16==0)c.KeyBeat(c.Now);
                    var w=c.F.Work;
                    Verify(w.Mouse<=1&&w.Click>=0&&w.Click<=1,"burst overflow");
                }
                Run(c,.72);
                Verify(c.F.Work.Click==0&&c.F.Work.ClickWave==0&&c.F.Work.ClickReturn==0,"stale click backlog");
                Run(c,.7);c.MouseBeat(c.Now,DeskButton.Right);c.Office();c.Office();Run(c,.15);
                Verify(c.F.Work.Click==0&&c.F.Work.ClickWave==0,"stale reentry press");
            }
            int samples=0;double maxWidth=0,maxSkew=0;
            foreach(bool left in new[]{true,false})for(int kind=0;kind<5;kind++)for(int k=0;k<=100;k++){
                var r=PlushRig.TestEye(left,kind,k*.01);
                double skew=Math.Abs(r.X+r.Width*.5-(left?514:620));
                Verify(!r.IsEmpty&&skew<1.51&&r.Width>5&&r.Width<25.15,"eyelid width/centre "+left+"/"+kind+"/"+k+" "+r);
                Verify(Math.Abs(r.Y+r.Height*.5-(left?879:880))<4.4,"eyelid height");
                if(k==100)Verify(r.Height<12,"eye failed to close");
                maxWidth=Math.Max(maxWidth,r.Width);maxSkew=Math.Max(maxSkew,skew);samples++;
            }
            Console.WriteLine("two styles, migration, mouse packets and bursts OK. FUFU {0} eye bounds: max width {1:F2}, max shift {2:F2}",samples,maxWidth,maxSkew);
        }
    }
}
