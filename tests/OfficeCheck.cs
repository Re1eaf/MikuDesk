using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MikuDesk
{
    // Run on the existing STA test thread. All time and input impulses are synthetic.
    // No application window, input service or user preferences are opened.
    internal static class OfficeCheck
    {
        static void Check(bool ok,string message) {
            if(!ok)throw new InvalidOperationException("Office: "+message);
        }
        static Companion NewPet(int look,int skin=0) {
            var c=new Companion(new Preferences{Look=look,Skin=skin,Life=1,IdleNap=true,
                Minutes=1,First=false,X=425,Y=510},3447+look);
            Step(c,.8);
            return c;
        }
        static void Step(Companion c,double seconds,double idle=0) {
            double end=c.Now+seconds;
            while(c.Now<end-.000001){
                double dt=Math.Min(1d/60,end-c.Now);
                c.Tick(c.Now+dt,dt,.2,-.12,0,idle,true);
                var w=c.F.Work;
                double sum=w.L+w.R+w.Typing+w.Nod+w.Mouse+w.MouseX+w.MouseY+w.Click+w.Glance+w.Rest;
                Check(!double.IsNaN(sum)&&!double.IsInfinity(sum),"invalid motion");
            }
        }
        static void AtDesk(Companion c,int look,string reason) {
            Check(c.Pose==Pose.Office&&c.Mode==Activity.Office&&c.Pref.Look==look&&c.F.Look==look,
                reason+" look="+look);
        }
        static bool QuietHands(Companion c) {
            var w=c.F.Work;
            return Math.Abs(w.Typing)+Math.Abs(w.L)+Math.Abs(w.R)+Math.Abs(w.Mouse)+Math.Abs(w.Click)<.025;
        }
        static void Ignored(Companion c,string reason) {
            c.KeyBeat(c.Now);c.PointerBeat(c.Now,38,-22,true);c.MouseBeat(c.Now,DeskButton.Right);
            Step(c,.067);
            Check(QuietHands(c)&&!c.DeskMoving,"input leaked into "+reason);
        }
        static void Presses(Companion c) {
            double left=0,right=0,typing=0,nod=0;
            for(int k=0;k<8;k++){
                c.KeyBeat(c.Now);Step(c,.058);
                var w=c.F.Work;
                left=Math.Max(left,w.L);right=Math.Max(right,w.R);
                typing=Math.Max(typing,w.Typing);nod=Math.Max(nod,w.Nod);
                Step(c,.066);
            }
            Check(left>.04&&right>.04&&typing>.04&&nod>.001,"unresponsive hands or head");
        }
        static void Transitions(int look) {
            var c=NewPet(look);
            Ignored(c,"idle");
            c.Office();Step(c,.8);
            AtDesk(c,look,"independent entry");
            Check(!c.Clock.Active&&!c.F.ClockVisible,"started a timer on entry");
            double scale=DeskMotion.ScaleFor(look),y=DeskMotion.SurfaceFor(look);
            Check(!c.DeskProp(-72*scale,y)&&!c.DeskProp(0,y-28),"hit outside miniature props");
            c.Tap(-7*scale,y,Zone.Foot);Step(c,.057);
            Check(c.F.Work.L>.8&&c.F.Work.LeftX<0,"tap keyboard left");
            Step(c,.24);c.Tap(35*scale,y,Zone.Hair);Step(c,.06);
            Check(c.F.Work.R>.8&&c.F.Work.RightX>0,"tap keyboard right");
            Step(c,.37);c.Tap(70*scale,y,Zone.Hair);Step(c,.16);
            Check(c.F.Work.Click>.8&&c.F.Work.Mouse>.75&&c.Taps==0,"tap illustrated mouse");
            var desk=new OfficeDesk(null,c.F);
            Check(desk.Right.X/scale>54&&desk.Right.X>desk.Center&&desk.Left.X<desk.Center,"Miku left hand on screen-right mouse");
            Step(c,1.43);
            Presses(c);
            var frozen=c.F.FreezePose();double typing=frozen.Work.Typing;
            Step(c,1.1);c.PointerBeat(c.Now,28,-12,false);Step(c,.18);
            Check(c.F.Work.Mouse>.03,"mouse movement did not reach the desk");
            c.PointerBeat(c.Now,0,0,true);Step(c,.083);
            Check(c.F.Work.Click>.03,"stationary click did not register");
            Step(c,10.5,720);
            AtDesk(c,look,"idle timeout");
            Check(QuietHands(c)&&c.F.Work.Rest>.05&&!c.DeskMoving,"hands did not settle");
            Check(frozen.Work.Typing==typing,"a later press mutated a transition snapshot");

            c.Quiet=true;Ignored(c,"quiet panel");c.Quiet=false;
            foreach(bool manual in new[]{true,false}){
                Presses(c);
                c.ManualHide=manual;c.FullHide=!manual;Step(c,.12);
                Ignored(c,manual?"tray hide":"fullscreen hide");
                c.ManualHide=c.FullHide=false;Step(c,.17);
                AtDesk(c,look,"return from hide");
                Check(QuietHands(c),"replayed hidden input");Presses(c);
            }
            c.BeginDrag(30,20);c.Travel(95,57,.032,1);
            Check(c.Holding&&c.Pose==Pose.Drag,"drag did not start");
            Ignored(c,"drag");c.Drop();Step(c,.9);
            AtDesk(c,look,"drop");Presses(c);
            c.Next();Step(c,.8);AtDesk(c,(2-look),"style switch");
            c.Choose(look);Step(c,.8);AtDesk(c,look,"style restore");
            c.Surprise(Scene.Stage);Step(c,.2);
            Check(c.Life.Performing,"show did not start");Ignored(c,"show");
            Step(c,c.F.SceneDuration+1);
            AtDesk(c,look,"return from show");
            c.Office();Step(c,.8);
            Check(c.Pose==(Pose)look&&c.Mode==Activity.Idle&&!c.Clock.Active,"standalone exit");
            Ignored(c,"exit");
            c.Rhythm();Ignored(c,"rhythm");c.Nap();Ignored(c,"sleep");
        }
        static void Timer() {
            var c=NewPet(2,13);c.StartFocus();Step(c,.7);
            Ignored(c,"focus");double left=c.Clock.Left;
            c.Office();Step(c,1.15);AtDesk(c,2,"timer overlay");
            Check(c.Clock.Active&&c.F.ClockVisible&&c.Clock.Left<left&&c.Clock.Left>left-2,"timer reset");
            c.Pause();left=c.Clock.Left;
            // Simulate a suspended app using its monotonic clock and a small render step.
            c.Tick(c.Now+3600,.04,0,0,0,900,true);Step(c,.33);Presses(c);
            AtDesk(c,2,"paused timer");
            Check(c.Clock.Paused&&c.Clock.Active&&Math.Abs(c.Clock.Left-left)<.001,"paused timer advanced");
            c.Office();Step(c,.7);
            Check(c.Pose==Pose.Focus&&c.Clock.Paused,"exit should return to paused focus");
            c.Office();c.Pause();Step(c,.4);c.Wear(37);Step(c,.15);
            AtDesk(c,2,"wardrobe during timer");
            Check(c.Clock.Active&&!c.Clock.Paused&&c.Clock.Left<left&&c.F.Skin==37,"wardrobe reset clock");
            c.Office();Step(c,.7);
            Check(c.Pose==Pose.Focus&&c.Clock.Active&&!c.Clock.Paused,"return to running focus");
            c.Office();c.StopFocus();Step(c,.65);
            AtDesk(c,2,"cancel timer");Check(!c.Clock.Active&&!c.F.ClockVisible,"timer chip after cancellation");
            c.StartFocus();Step(c,.8);AtDesk(c,2,"start timer at desk");
            Check(c.Clock.Active&&c.F.ClockVisible,"timer not started from office");
            c.FocusLook();Step(c,.6);Check(c.Pose==Pose.Focus&&c.Clock.Active,"change to focus while timing");
            c.Office();Step(c,.8);c.ManualHide=true;
            c.Tick(c.Now+65,.05,0,0,0,65,true);
            Check(!c.Clock.Active&&c.PartyWaiting,"timer completion lost while hidden");
            c.ManualHide=false;Step(c,.22);
            Check(!c.PartyWaiting&&c.Pose==Pose.Cheer,"completion did not play on return");
            Step(c,4.2);AtDesk(c,2,"return from timer completion");
            Check(c.Pref.Skin==37&&c.F.Skin==37,"lost outfit after timer");
        }
        static void Settings() {
            string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"checks");
            Directory.CreateDirectory(dir);
            string file=Path.Combine(dir,"office-"+Guid.NewGuid().ToString("N")+".ini");
            try{
                File.WriteAllText(file,"look=2\nzoom=115\nminutes=39\nenergy=2\nx=123\ny=789\nwelcome=1\n");
                var pref=Preferences.Load(file);
                var c=new Companion(pref,667);Step(c,.8);
                Check(pref.Skin==0&&pref.Look==2&&pref.Minutes==39&&pref.Percent==115&&
                    c.Pose==Pose.Classic&&c.Mode==Activity.Idle,"old settings changed");
                c.Wear(9);c.Office();Step(c,.8);Presses(c);
                Check(pref.Save(file),"save isolated settings");
                var again=new Companion(Preferences.Load(file),669);Step(again,.8);
                Check(again.Mode==Activity.Idle&&again.Pose==Pose.Classic&&!again.Clock.Active&&
                    again.F.Skin==9&&again.Pref.Minutes==39&&again.Pref.Percent==115,
                    "office persisted or settings were lost on restart");
                Ignored(again,"restarted app");
            }finally{if(File.Exists(file))File.Delete(file);}
        }
        internal static void Logic() {
            foreach(int look in new[]{0,2})Transitions(look);
            Timer();Settings();BeatSequence();
            uint packet=(uint)(IntPtr.Size*2+24);
            Check(PressSignal.IsPress(packet,1,0)&&PressSignal.IsPress(packet,1,2)&&PressSignal.IsPress(packet,1,4),"keyboard down");
            Check(!PressSignal.IsPress(packet,1,1)&&!PressSignal.IsPress(packet,1,3)&&!PressSignal.IsPress(packet,1,5),"break transition");
            Check(!PressSignal.IsPress(packet,0,0)&&!PressSignal.IsPress(packet-1,1,0)&&!PressSignal.IsPress(uint.MaxValue,1,0),"wrong device or truncated");
        }
        static void BeatSequence(){
            var c=NewPet(2);c.Office();Step(c,1.64);
            c.PointerBeat(c.Now,38,7,false);Step(c,.26);
            Check(c.F.Work.Mouse>.95,"hand did not reach mouse");
            c.KeyBeat(c.Now);Step(c,.06);
            Check(c.F.Work.L>.9&&c.F.Work.R<.01,"first key after mouse must use free hand");
            Step(c,.22);Check(c.F.Work.Mouse<.02,"mouse reappeared after typing");
            for(int i=0;i<15;i++){
                c.KeyBeat(c.Now);c.KeyBeat(c.Now);Step(c,.055);
                var a=c.F.Work;
                Check(i%2==0?a.R>.7:a.L>.7,"alternate hands and coalesce simultaneous events");
                Step(c,.067);
            }
            double max=0;
            for(int i=0;i<57;i++){Step(c,.05);max=Math.Max(max,c.F.Work.Glance);}
            Check(max>.7,"pause should trigger an upward glance");
            Presses(c);Step(c,1.6);Check(c.F.Work.Glance<.03,"back-to-back repeated glance");
            c.Pref.Life=0;Step(c,15);Presses(c);Step(c,1.55);
            Check(c.F.Work.Glance<.03,"quiet setting must suppress unsolicited glances");
        }

        sealed class Raster {
            const int Width=440,Height=340,X=220,Y=306;
            readonly DrawingVisual visual=new DrawingVisual();
            readonly RenderTargetBitmap surface=new RenderTargetBitmap(Width,Height,96,96,PixelFormats.Pbgra32);
            readonly int[] a=new int[Width*Height],b=new int[Width*Height];
            internal int Frames;
            void Paint(Frame frame,int[] pixels) {
                using(var dc=visual.RenderOpen()){
                    dc.PushTransform(new TranslateTransform(X,Y));
                    new Actor(dc,1).Paint(Pose.Office,frame);
                    dc.Pop();
                    dc.DrawRectangle(Brushes.White,null,new Rect(1,1,4,4));
                }
                surface.Clear();surface.Render(visual);surface.CopyPixels(pixels,Width*4,0);
                Check(pixels[2*Width+2]==-1,"unbalanced clip or transform");
                int n=0,l=Width,r=0,t=Height,bot=0;
                for(int y=6;y<Height;y++)for(int x=0;x<Width;x++){
                    if((uint)pixels[y*Width+x]>>24<32)continue;
                    l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);bot=Math.Max(bot,y);n++;
                }
                Check(n>1500&&bot-t>72&&l>0&&r<Width-1&&t>6&&bot<Height-1,"missing or clipped office pose");
                Frames++;
            }
            internal int Difference(Frame first,Frame second) {
                Paint(first,a);Paint(second,b);
                int different=0;
                for(int i=0;i<a.Length;i++)if(a[i]!=b[i]){
                    for(int shift=0;shift<32;shift+=8)
                        if(Math.Abs(((a[i]>>shift)&255)-((b[i]>>shift)&255))>8){different++;break;}
                }
                return different;
            }
            internal int Feedback(Frame frame) {
                // Compare one instant twice. Breathing, blinking and gaze therefore
                // cannot masquerade as a visible response to a press.
                var moving=frame.FreezePose();var still=moving.FreezePose();
                still.Work=default(DeskMotion);
                still.Work.Rest=moving.Work.Rest;
                return Difference(moving,still);
            }
        }
        static int Pixels() {
            var image=new Raster();
            foreach(int look in new[]{0,2}){
                var c=NewPet(look);c.Office();Step(c,1);
                c.KeyBeat(c.Now);Step(c,.06);
                int keys=image.Feedback(c.F);
                Step(c,1.4);c.PointerBeat(c.Now,50,-14,false);Step(c,.25);
                c.PointerBeat(c.Now,0,0,true);Step(c,.067);
                int mouse=image.Feedback(c.F);
                Check(keys>=8&&mouse>=8,"no painted reaction for look "+look);
                int low=int.MaxValue;
                foreach(var btn in new[]{DeskButton.Left,DeskButton.Right,DeskButton.Middle}){
                    Step(c,1.7);c.MouseBeat(c.Now,btn);Step(c,.14);
                    var contact=c.F.FreezePose();var flat=contact.FreezePose();
                    flat.Work.Click=flat.Work.ClickWave=flat.Work.ClickReturn=0;
                    int delta=image.Difference(contact,flat);
                    Check(contact.Work.Click>.95&&contact.Work.Button==btn&&delta>32,"stationary downstroke "+btn+" look "+look+" pixels "+delta);
                    low=Math.Min(low,delta);
                }
                Console.WriteLine("office look={0} minimum press-only delta={1} px",look,low);
                Console.WriteLine("office look={0} key pixels={1} pointer pixels={2}",look,keys,mouse);
            }
            var pet=NewPet(0);
            pet.Office();Step(pet,.7);pet.Wear(1);Step(pet,1);
            AtDesk(pet,2,"put on first costume from FUFU");
            for(int id=1;id<=Costumes.Count;id++){
                pet.Wear(id);Step(pet,.08);
                AtDesk(pet,2,"costume "+id);
                Check(pet.CanTryOn&&pet.F.Skin==id&&pet.Pref.Skin==id,"not wearing "+id);
                int other=id==Costumes.Count?1:id+1;
                Frame preview=pet.DressedFrame(other);
                Check(preview.Skin==other&&pet.F.Skin==id&&pet.Pref.Skin==id,"preview changed selection "+id);
                pet.KeyBeat(pet.Now);Step(pet,.064);
                var moving=pet.F.FreezePose();
                Check(image.Difference(moving,moving.WithOutfit(0))>30,"reverted to default costume "+id);
                Check(image.Feedback(moving)>7,"typing absent in costume "+id);
            }
            return image.Frames;
        }
        internal static void Evaluate() {
            Art.Load();Logic();int frames=Pixels();
            Console.WriteLine("office: transitions, focus, suspension, settings, {0} outfits, {1} painted frames",Costumes.Count,frames);
        }
    }
}
