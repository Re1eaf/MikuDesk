using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
namespace MikuDesk
{
    internal partial class Studio
    {
        static void ValidateEdition(){
            int titles=0,reacts=0,saves=0,touchSteps=0;
            var all=new HashSet<Scene>();
            foreach(int index in new[]{0,2}){
                var c=NewPet(index,312+index);
                var repertoire=Moves.Shorts[index];
                for(int page=0;page<Ui.ShowSheets(index);page++){
                    Ui panel=null;c.ShowPage=page;
                    Image(300,300,1,delegate(Studio s){panel=new Ui(s.d);panel.Panel(c,Page.Theater);});
                    foreach(var a in panel.Hits){
                        var center=new Point(a.Bounds.Left+a.Bounds.Width*.5,a.Bounds.Top+a.Bounds.Height*.5);
                        if(panel.Hits.Count(h=>h.Bounds.Contains(center))!=1)throw new Exception("overlap "+a.Id);
                        if(!a.Id.StartsWith("scene"))continue;
                        Scene id=(Scene)Int32.Parse(a.Id.Substring(5));
                        if(!repertoire.Contains(id))throw new Exception("Incompatible "+id);
                        c.Surprise(id);Run(c,c.F.SceneDuration*.42);
                        if(c.F.Scene!=id||!c.Life.Performing)throw new Exception("Cannot play "+id);
                        int prev=c.F.Encores;c.Tap(16,-114,Zone.Face);Run(c,.03);
                        if(c.F.Encores!=prev+1||c.F.Scene!=id)throw new Exception("Lost show "+id);
                        reacts++;
                        if(id==Scene.Bubbles&&c.F.BubbleEnd>=.7)throw new Exception("bubble");
                        if(id==Scene.Snapshot&&c.F.LightAt>=.61)throw new Exception("camera");
                        Run(c,c.F.SceneDuration*.63);
                        if(c.F.Scene!=Scene.None)throw new Exception("end "+id);
                        all.Add(id);titles++;
                    }
                }
                Verify(true,"repertoire and panel interaction "+index);
                var encore=NewPet(index,855+index);
                encore.Rhythm();Run(encore,1);
                for(int j=0;j<39;j++){encore.Tap(8,-104,Zone.Face);Run(encore,.44);}
                Verify(encore.Pose==Pose.Cheer,"39th touch thanks the user "+index);
                Run(encore,4.2);
                Verify(encore.Mode==Activity.Rhythm&&encore.Pose==Pose.Dance,"39th touch returns to rhythm "+index);
                encore.StartFocus();Run(encore,.4);encore.Taps=77;
                encore.Tap(6,-94,Zone.Face);Run(encore,1);
                Verify(encore.Mode==Activity.Focus&&encore.Clock.Active&&encore.Pose==Pose.Focus,"39th touch leaves focus uninterrupted "+index);
                encore.StopFocus();encore.Rhythm();Run(encore,.4);
                encore.Surprise(Scene.Snapshot);Run(encore,2.05);
                encore.Taps=116;encore.Tap(6,-94,Zone.Face);Run(encore,.14);
                Verify(encore.F.Scene==Scene.Snapshot&&encore.F.Encores==1,"39th touch can still trigger the camera "+index);
                Run(encore,9);Verify(encore.Mode==Activity.Rhythm,"camera returns to rhythm after 39 "+index);
                encore.Surprise(Scene.Bubbles);Run(encore,encore.F.SceneDuration*.42);
                encore.Taps=155;encore.Tap(6,-94,Zone.Face);Run(encore,.07);
                Verify(encore.F.BubbleEnd<.7&&encore.F.Scene==Scene.Bubbles,"39th touch still pops a bubble "+index);
                Run(encore,12);
                encore.Taps=194;encore.Tap(9,-93,Zone.Face);Run(encore,1);
                encore.Nap();Run(encore,4);
                Verify(encore.Pose==Pose.Sleep,"explicit rest overrides thank-you "+index);
                var history=new HashSet<Scene>();var bag=NewPet(index,1616);
                for(int i=0;i<repertoire.Length;i++){bag.Surprise();history.Add(bag.F.Scene);Run(bag,.95);}
                Verify(history.Count==repertoire.Length,"without replacement cycle "+index);
                var record=bag.F.Scene;
                string file=System.IO.Path.GetFullPath("checks/user"+index+".ini");
                bag.Life.Remember();bag.Pref.Percent=85;bag.Pref.X=-810;bag.Pref.Y=440;bag.Pref.Life=2;
                if(!bag.Pref.Save(file))throw new IOException();
                var again=new Companion(Preferences.Load(file),1616);
                again.Surprise();
                Verify(again.Pref.Life==2&&again.Pref.Look==index&&again.Pref.Percent==85&&again.Pref.X==-810&&again.Pref.Y==440&&again.F.Scene!=record,"remembers per-user settings and avoids replay "+index);saves++;
                c.StartFocus();Run(c,1.14);c.Pause();double left=c.Clock.Left;
                c.Next();Run(c,.65);
                Verify(c.Mode==Activity.Focus&&c.Clock.Paused&&c.Clock.Left==left&&c.F.Look==(2-index),"change look during pause "+index);
                c.Surprise(Scene.Bubbles);Run(c,8);
                Verify(c.Mode==Activity.Focus&&c.Clock.Paused&&c.Clock.Left==left,"pause survives interlude "+index);
                c.Pause();c.Rhythm();Run(c,.6);
                c.Surprise(Scene.Snapshot);Run(c,9.4);
                Verify(c.Mode==Activity.Rhythm&&!c.Clock.Paused&&c.Clock.Left<left-9,"playback mood restored "+index);
                c.StopFocus();c.Rhythm();Run(c,.7);
                c.Tap(25,-90,Zone.Hold);Run(c,.7);bool pressed=c.F.LongPress;
                c.Life.EndHold(c.Now);Run(c,3.5);Verify(pressed&&!c.F.LongPress&&!c.Life.Waiting,"hold and release "+index);
                c.Tap(19,-132,Zone.Hold);Run(c,.043);c.Life.EndHold(c.Now);Run(c,.44);
                Verify(!c.F.LongPress,"early release never sticks "+index);
                c.Pref.Life=0;c.Life.CadenceChanged(c.Now);int count=c.Life.SceneCount;
                Run(c,234);Verify(c.Life.SceneCount==count,"quiet mode "+index);
                c.Pref.Life=2;c.Life.CadenceChanged(c.Now);
                Run(c,270);Verify(c.Life.SceneCount>=count+2,"lively mode "+index);
                c.ManualHide=true;Run(c,9.1);c.ManualHide=false;Run(c,.4);
                Verify(c.Pose==(Pose)c.Pref.Look&&c.F.Scene==Scene.None&&!c.Life.Waiting,"hidden episode discarded "+index);
                c.F.RangeX=110;c.F.RangeY=252;c.Surprise(Scene.Comet);Run(c,1.3);
                Verify(c.Fit<.82&&c.Fit>.63,"edge fit "+index);
                Run(c,4.4);Verify(c.Fit==1,"edge scale settles "+index);
                var r=new Random(921+index);var stress=NewPet(index,371,2);
                for(int i=0;i<17000;i++) {
                    double dt=.011+r.NextDouble()*.029;
                    if(i%280==37)stress.Next();
                    if(i%409==53)stress.Rhythm();
                    if(i%239==190)stress.Surprise();
                    if(i%271==26)stress.Nap();
                    if(i%472==30)stress.StartFocus();
                    if(i%317==33&&stress.Clock.Active)stress.Pause();
                    if(i%481==88)stress.StopFocus();
                    if(i%196==31)stress.BeginDrag(4,11);
                    if(stress.Holding){stress.Travel(500*Math.Sin(i*.019),320*Math.Cos(i*.17),dt,1);if(i%196==60)stress.Drop();}
                    if(i%8==1&&!stress.Holding)stress.Tap(r.Next(-74,75),r.Next(-166,-12),(Zone)r.Next(0,6));
                    if(i%50==39)stress.Life.EndHold(stress.Now);
                    stress.Tick(stress.Now+dt,dt,r.NextDouble()-.5,r.NextDouble()-.5,r.NextDouble(),0,true);
                    if(stress.F.W>1.0001||stress.F.W<-.0001||Double.IsNaN(stress.Fit+stress.F.Hair+stress.F.W+stress.F.U+stress.F.Swing))throw new Exception("invalid pose");
                    if(i%15==0){
                        var asset=new DrawingGroup();using(var dc=asset.Open()){
                            new Actor(dc,1.05).Paint(stress.Pose,stress.F);new Ui(dc).Chip(stress,false);
                        }
                    }
                    touchSteps++;
                }
                Verify(true,"rapid mode, drag, multi-click and hold interruptions "+index);
            }
            Verify(all.Count==19&&titles==29&&reacts==29&&saves==2,"19 stories / 29 style-story pairs");
            Console.WriteLine("passed: "+asserts+"; stress ticks "+touchSteps);
        }
    }
}
