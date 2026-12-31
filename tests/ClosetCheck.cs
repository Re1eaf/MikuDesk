using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MikuDesk
{
    // Called by the STA test runner. No Show, native input, tray, session file or application loop.
    internal static class ClosetCheck
    {
        static void Require(bool ok,string label){
            if(!ok)throw new InvalidOperationException("Wardrobe: "+label);
        }

        // Measure the actual PanelFace independently of its hidden host. HitAt
        // must agree with the painted panel, including the transparent padding.
        static List<Hit> Layout(PanelFace face,Companion pet){
            var size=new Size(Ui.Width,Ui.Height);
            face.Measure(size);face.Arrange(new Rect(size));face.UpdateLayout();
            var canvas=new RenderTargetBitmap(Ui.Width,Ui.Height,96,96,PixelFormats.Pbgra32);
            canvas.Render(face);
            var pixel=new byte[4];
            canvas.CopyPixels(new Int32Rect(Ui.Pad+9,Ui.Pad+90,1,1),pixel,4,0);
            Require(pixel[3]>230,"panel did not render");
            var group=new DrawingGroup();
            List<Hit> controls;
            using(var dc=group.Open()){
                var ui=new Ui(dc);
                ui.Panel(pet,face.Page);
                controls=ui.Hits;
            }
            var keys=new HashSet<string>();
            var frame=new Rect(0,0,Ui.W,Ui.H);
            for(int i=0;i<controls.Count;i++){
                var h=controls[i];var r=h.Bounds;
                Require(keys.Add(h.Id)&&frame.Contains(r)&&r.Width>0&&r.Height>0,"invalid control "+h.Id);
                for(int j=0;j<i;j++){
                    Rect cross=Rect.Intersect(r,controls[j].Bounds);
                    Require(cross.IsEmpty||cross.Width<=0||cross.Height<=0,"overlap "+h.Id+" / "+controls[j].Id);
                }
                foreach(double x in new[]{r.Left+1,r.Left+r.Width*.5,r.Right-1})
                foreach(double y in new[]{r.Top+1,r.Top+r.Height*.5,r.Bottom-1}){
                    var hit=face.HitAt(new Point(x+Ui.Pad,y+Ui.Pad));
                    Require(hit!=null&&hit.Id==h.Id&&hit.Title==h.Title,"hit mismatch "+h.Id);
                }
            }
            Require(face.HitAt(new Point(1,1))==null,"padding is clickable");
            return controls;
        }
        static Hit Find(List<Hit> controls,string key){
            var h=controls.Find(delegate(Hit a){return a.Id==key;});
            Require(h!=null,"missing "+key);
            return h;
        }
        static void TurnTo(PanelFace face,Companion pet,int page){
            for(int turns=0;turns<Ui.OutfitPages&&pet.WardrobePage!=page;turns++)face.Activate("nextSkin");
            Require(pet.WardrobePage==page,"unreachable page "+page);
        }
        static void Wheel(PanelFace face,int delta){
            // Route an in-memory WPF event only to this detached test element.
            var e=new MouseWheelEventArgs(Mouse.PrimaryDevice,0,delta){RoutedEvent=Mouse.MouseWheelEvent};
            face.RaiseEvent(e);
            Require(e.Handled,"wheel event not handled");
        }
        static void Preview(PanelFace face,Companion pet,Hit card,int id){
            int saved=pet.Pref.Skin,page=pet.WardrobePage;
            var live=pet.F;
            face.TryOn(card.Id);
            var preview=pet.DressedFrame(id);
            Require(preview.Skin==id&&preview.Look==2&&preview.Flow==live.Flow&&preview.Cue==live.Cue,
                "preview lost the current pose "+id);
            if(saved!=id)Require(!Object.ReferenceEquals(preview,live),"mutated live frame "+id);
            var picture=new DrawingGroup();
            using(var dc=picture.Open())new Actor(dc,1).Paint(pet.Pose,preview);
            Require(!picture.Bounds.IsEmpty&&picture.Bounds.Height>100,"empty preview "+id);
            Require(pet.Pref.Skin==saved&&live.Skin==saved&&pet.WardrobePage==page,
                "preview changed the saved outfit or page "+id);
            Require(Object.ReferenceEquals(pet.DressedFrame(-1),live),"preview did not revert "+id);
        }

        // The visible-window timer cannot fire in a headless run. Seed only its
        // completed value to exercise real navigation, selection and reset cleanup.
        static void ActivePreview(PanelFace face,int id){
            face.TryOn("wear"+id);
            var trying=typeof(PanelFace).GetProperty("Trying",BindingFlags.Instance|BindingFlags.NonPublic);
            trying.SetValue(face,id,null);
            Require(face.Trying==id,"preview setup");
        }
        static bool Dirty(PetWindow host){
            return (bool)typeof(PetWindow).GetField("dirty",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(host);
        }

        static void TestCards(PetWindow host,PanelFace face){
            var pet=host.Model;
            var controls=Layout(face,pet);
            face.Activate(Find(controls,"wardrobe").Id);
            Require(face.Page==Page.Wardrobe&&pet.WardrobePage==22/Ui.OutfitSlots,"initial page");
            face.Activate("previousSkin");face.Activate("previousSkin");
            Require(pet.WardrobePage==0,"previous page");
            var seen=new HashSet<int>();
            for(int page=0;page<Ui.OutfitPages;page++){
                Require(pet.WardrobePage==page,"wrong page "+page);
                controls=Layout(face,pet);
                foreach(string key in new[]{"back","close","currentSkin","shuffleSkin","previousSkin","nextSkin"})Find(controls,key);
                int count=0;
                foreach(var h in controls){
                    if(!h.Id.StartsWith("wear",StringComparison.Ordinal))continue;
                    int id=Int32.Parse(h.Id.Substring(4));
                    Require(id==page*Ui.OutfitSlots+count&&seen.Add(id)&&h.Title==Costumes.Title(id),"wrong card or full title "+id);
                    Preview(face,pet,h,id);
                    count++;
                }
                Require(count==Math.Min(Ui.OutfitSlots,Costumes.Count+1-page*Ui.OutfitSlots),"card count "+page);
                ActivePreview(face,page*Ui.OutfitSlots);
                Wheel(face,-120);
                Require(face.Trying==-1,"wheel left a preview active");
            }
            Require(seen.Count==40&&pet.WardrobePage==0,"all 40 cards and wraparound");
            Wheel(face,120);Require(pet.WardrobePage==Ui.OutfitPages-1,"backward wheel");
            face.Activate("nextSkin");Require(pet.WardrobePage==0,"next button wraparound");
            face.Activate("currentSkin");Require(pet.WardrobePage==22/Ui.OutfitSlots,"return to saved outfit");
            Require(!Dirty(host)&&pet.Pref.Skin==22&&pet.F.Skin==22,"preview scheduled a settings save");
            ActivePreview(face,17);face.Activate("back");
            Require(face.Page==Page.Home&&face.Trying==-1,"back left a preview active");
            face.Activate("wardrobe");ActivePreview(face,16);face.Reset();
            Require(face.Page==Page.Home&&face.Trying==-1,"reset left a preview active");
            face.Activate("wardrobe");
            for(int id=0;id<=Costumes.Count;id++){
                int page=id/Ui.OutfitSlots;
                TurnTo(face,pet,page);
                controls=Layout(face,pet);
                ActivePreview(face,id);
                face.Activate(Find(controls,"wear"+id).Id);
                Require(face.Page==Page.Wardrobe&&pet.WardrobePage==page&&face.Trying==-1,"selection dismissed panel "+id);
                Require(Dirty(host)&&pet.Pref.Skin==id&&pet.F.Skin==id&&pet.Pref.Look==2&&pet.Pose==Pose.Classic,"selection "+id);
                face.Activate("back");face.Activate("wardrobe");
                Require(pet.WardrobePage==page,"reopen "+id);
            }
            face.Reset();
        }
        static void Shuffle(PetWindow host,int start){
            var pet=host.Model;
            pet.Wear(start);
            var face=new PanelFace(host,host.Panel);face.Activate("wardrobe");
            for(int round=0;round<2;round++){
                var seen=new HashSet<int>();
                for(int n=0;n<39;n++){
                    int previous=pet.Pref.Skin;
                    face.Activate("shuffleSkin");
                    int id=pet.Pref.Skin;
                    Require(id>=1&&id<=39&&previous!=id&&seen.Add(id),"shuffle repeat from "+start+" round "+round+" draw "+n);
                    Require(face.Page==Page.Wardrobe&&pet.WardrobePage==id/Ui.OutfitSlots&&pet.F.Skin==id,"shuffle page "+id);
                }
                Require(seen.Count==39,"incomplete shuffle round");
            }
        }
        static void ManualLast(PetWindow host){
            var pet=host.Model;
            pet.Wear(22);
            var face=new PanelFace(host,host.Panel);face.Activate("wardrobe");
            var unseen=new HashSet<int>();
            for(int id=1;id<=39;id++)unseen.Add(id);
            for(int n=0;n<38;n++){
                face.Activate("shuffleSkin");
                Require(unseen.Remove(pet.Pref.Skin),"repeat before manual selection");
            }
            int last=0;
            foreach(int id in unseen)last=id;
            Require(last>0&&unseen.Count==1,"last remaining outfit");
            TurnTo(face,pet,last/Ui.OutfitSlots);
            face.Activate(Find(Layout(face,pet),"wear"+last).Id);
            Require(pet.Pref.Skin==last,"manual last outfit");
            var seen=new HashSet<int>();
            ActivePreview(face,last);
            for(int n=0;n<39;n++){
                int old=pet.Pref.Skin;
                face.Activate("shuffleSkin");
                int id=pet.Pref.Skin;
                Require(face.Trying==-1&&old!=id&&id>0&&id<=39&&seen.Add(id),"shuffle rollover after manual last outfit");
            }
        }
        sealed class Keys:PresentationSource {
            public override Visual RootVisual{get;set;}
            public override bool IsDisposed{get{return false;}}
            protected override CompositionTarget GetCompositionTargetCore(){return null;}
        }
        static void Press(PanelFace face,Key key){
            var e=new KeyEventArgs(Keyboard.PrimaryDevice,new Keys(),0,key){RoutedEvent=Keyboard.PreviewKeyDownEvent};
            face.Keypress(e);Require(e.Handled,"unhandled "+key);
        }
        static void PlushCards(PetWindow host,PanelFace face){
            var pet=host.Model;var p=pet.Pref;
            var home=Layout(face,pet);
            Require(Find(home,"look0").Title.Contains(PlushWardrobe.Title(12))&&
                Find(home,"wardrobe").Title.Contains(PlushWardrobe.Title(12)),"FUFU menu title");
            face.Activate("wardrobe");
            Require(pet.WardrobeLook==0&&pet.WardrobePages==2&&pet.WardrobePage==1,"open on active FUFU");
            var controls=Layout(face,pet);
            Find(controls,"closetPlush");Find(controls,"closetNormal");
            Wheel(face,120);
            var seen=new HashSet<int>();
            for(int page=0;page<2;page++){
                controls=Layout(face,pet);
                Require(pet.WardrobePage==page,"FUFU wheel page");
                for(int i=0;i<Ui.OutfitSlots;i++){
                    int id=page*Ui.OutfitSlots+i;
                    var h=Find(controls,"wear"+id);
                    Require(seen.Add(id)&&h.Title==PlushWardrobe.Title(id),"FUFU title "+id);
                    face.TryOn(h.Id);
                    var f=pet.DressedFrame(id);
                    Require(f.Look==0&&f.PlushSkin==id&&f.Skin==22&&f.Cue==pet.F.Cue&&f.Flow==pet.F.Flow,
                        "FUFU preview "+id);
                    Require(p.PlushSkin==12&&pet.F.PlushSkin==12&&p.Look==0&&!Dirty(host),"FUFU preview saved");
                    var image=new DrawingGroup();
                    using(var dc=image.Open())new Actor(dc,.8).Paint(pet.DressedPose(f),f);
                    Require(!image.Bounds.IsEmpty&&image.Bounds.Height>95,"empty FUFU preview "+id);
                }
                ActivePreview(face,page*8+1);Wheel(face,-120);
                Require(face.Trying==-1,"FUFU wheel retained preview");
            }
            Require(seen.Count==16&&pet.WardrobePage==0,"FUFU catalogue");
            ActivePreview(face,2);face.Activate("closetNormal");
            Require(face.Trying==-1&&pet.WardrobeLook==2&&pet.WardrobePage==2&&p.Look==0,"normal tab selection");
            var other=pet.DressedFrame(17);
            Require(other.Look==2&&other.Skin==17&&other.PlushSkin==12&&pet.DressedPose(other)==Pose.Classic&&
                pet.Pose==Pose.Seat&&pet.F.Look==0&&pet.F.Skin==22&&!Dirty(host),"FUFU to normal try-on");
            face.Activate("closetPlush");face.Activate("wear16");
            Require(!Dirty(host)&&p.PlushSkin==12&&pet.WardrobePage==1,"invalid FUFU selection");
            Layout(face,pet);
            Press(face,Key.Right);Press(face,Key.Right);Press(face,Key.Right);
            Layout(face,pet);Press(face,Key.Left);
            Require(pet.WardrobeLook==2&&p.Look==0,"keyboard tab left");
            Layout(face,pet);Press(face,Key.Right);
            Require(pet.WardrobeLook==0&&p.Look==0&&!Dirty(host),"keyboard tab right");
            Press(face,Key.PageDown);Require(pet.WardrobePage==0,"keyboard next page");
            Layout(face,pet);Press(face,Key.Right);Press(face,Key.Right);
            Press(face,Key.Down);Press(face,Key.Down);Press(face,Key.Down);Press(face,Key.Enter);
            Require(face.Page==Page.Wardrobe&&p.PlushSkin==8&&pet.F.PlushSkin==8&&p.Skin==22&&Dirty(host),
                "keyboard selection on next row and page");
            for(int id=0;id<=PlushWardrobe.Count;id++){
                TurnTo(face,pet,id/Ui.OutfitSlots);
                ActivePreview(face,id);face.Activate(Find(Layout(face,pet),"wear"+id).Id);
                Require(face.Page==Page.Wardrobe&&face.Trying==-1&&pet.F.PlushSkin==id&&p.PlushSkin==id&&
                    pet.F.Skin==22&&p.Skin==22&&p.Look==0&&pet.Pose==Pose.Seat,"FUFU selection "+id);
                face.Activate("back");face.Activate("wardrobe");
                Require(pet.WardrobePage==id/Ui.OutfitSlots,"FUFU reopen "+id);
            }
            pet.Next();face.Activate("wardrobe");face.Activate("closetPlush");
            var plush=pet.DressedFrame(10);
            Require(plush.Look==0&&plush.PlushSkin==10&&pet.DressedPose(plush)==Pose.Seat&&pet.F.Look==2&&
                pet.F.PlushSkin==15&&pet.F.Skin==22,"normal to FUFU try-on");
            face.Activate("wear9");pet.Next();pet.Next();
            Require(p.Look==0&&p.PlushSkin==9&&p.Skin==22&&pet.F.PlushSkin==9,"double switch forgot selection");
        }
        static void TwoBags(PetWindow host){
            var face=new PanelFace(host,host.Panel);var c=host.Model;
            c.Wear(22);c.WearPlush(12);face.Activate("wardrobe");
            var normal=new HashSet<int>();var plush=new HashSet<int>();
            for(int n=0;n<78;n++){
                foreach(bool small in new[]{false,true}){
                    var bag=small?plush:normal;
                    face.Activate(small?"closetPlush":"closetNormal");
                    int before=c.CurrentOutfit,other=small?c.Pref.Skin:c.Pref.PlushSkin;
                    if(bag.Count==c.WardrobeCount)bag.Clear();
                    face.Activate("shuffleSkin");
                    int id=c.CurrentOutfit;
                    Require(c.WardrobeLook==(small?0:2)&&c.Pref.Look==c.WardrobeLook&&id>0&&id<=c.WardrobeCount&&
                        id!=before&&bag.Add(id)&&other==(small?c.Pref.Skin:c.Pref.PlushSkin)&&
                        c.WardrobePage==id/Ui.OutfitSlots,"interleaved shuffle "+n);
                }
            }
            face.Reset();
        }
        static void PlushModes(){
            foreach(Activity mode in Enum.GetValues(typeof(Activity))){
                var c=new Companion(new Preferences{Look=0,Skin=21,PlushSkin=7,Minutes=99,First=false},134);
                if(mode==Activity.Focus||mode==Activity.Office){c.StartFocus();c.Pause();}
                if(mode==Activity.Office)c.Office();
                if(mode==Activity.Nap)c.Nap();
                if(mode==Activity.Rhythm)c.Rhythm();
                for(int i=0;i<50;i++)c.Tick(c.Now+.02,.02,.21,-.28,.5,0,true);
                double u=c.F.U,beat=c.F.Beat,remaining=c.Clock.Left;var cue=c.F.Cue;var pose=c.Pose;
                bool paused=c.Clock.Paused;
                var f=c.DressedFrame(4);
                Require(c.Mode==mode&&c.CanTryOn&&f.PlushSkin==4&&f.Skin==21&&c.DressedPose(f)==pose&&
                    c.F.PlushSkin==7&&c.Pref.PlushSkin==7,"FUFU mode try-on "+mode);
                c.WearPlush(8);c.WearPlush(-1);c.WearPlush(16);
                Require(c.Pose==pose&&c.Mode==mode&&c.F.PlushSkin==8&&c.F.Skin==21&&c.Clock.Left==remaining&&
                    c.Clock.Paused==paused&&c.F.U==u&&c.F.Cue==cue&&c.F.Beat==beat,"FUFU mode reset "+mode);
            }
            var m=new Companion(new Preferences{Look=2,Skin=17,PlushSkin=4,First=false},44);
            m.StartFocus();m.Office();m.OpenWardrobe(0);
            var sample=m.DressedFrame(9);double before=m.Clock.Left;
            Require(sample.Look==0&&sample.PlushSkin==9&&m.F.Look==2&&m.DressedPose(sample)==Pose.Office&&
                Ui.InTimer(m,new Point(0,Ui.ChipY(m)))&&Ui.ChipY(m,sample)<0,"office preview clock");
            m.WearPlush(9);
            Require(m.Mode==Activity.Office&&m.Clock.Left==before&&m.F.Look==0&&m.F.PlushSkin==9,"desk cross-switch");
            m.Office();m.StopFocus();m.Surprise(Scene.Kitten);m.Tick(m.Now+.05,.05,0,0,0,0,true);
            m.WearPlush(10);
            Require(m.F.Scene==Scene.Kitten&&m.F.PlushSkin==10,"same-look scene restarted");
            string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"checks");
            Directory.CreateDirectory(dir);string file=Path.Combine(dir,"closet-"+Guid.NewGuid().ToString("N")+".ini");
            try{
                Require(m.Pref.Save(file),"save both looks");
                var again=new Companion(Preferences.Load(file),55);
                Require(again.Pref.Look==0&&again.F.Skin==17&&again.F.PlushSkin==10,"restore both looks");
                foreach(string value in new[]{"","plushSkin=16","plushSkin=-1","plushSkin=bad"}){
                    File.WriteAllText(file,"look=2\nskin=20\n"+value);
                    var p=Preferences.Load(file);
                    Require(p.Look==2&&p.Skin==20&&p.PlushSkin==0,"legacy selection "+value);
                }
            }finally{if(File.Exists(file))File.Delete(file);}
        }
        internal static void Evaluate(){
            Art.Load();
            var p=new Preferences{Look=2,Skin=22,X=550,Y=430,First=false,IdleNap=false};
            var host=new PetWindow(p,null,null,true);
            var face=new PanelFace(host,host.Panel);
            try{
                TestCards(host,face);
                Shuffle(host,22);Shuffle(host,0);ManualLast(host);
                var pet=host.Model;
                pet.StartFocus();
                Require(pet.Clock.Active&&!pet.CanTryOn&&Object.ReferenceEquals(pet.DressedFrame(8),pet.F),"focus preview");
                face.Activate("wardrobe");face.Activate("wear8");
                Require(pet.Clock.Active&&pet.Pose==Pose.Classic&&pet.Pref.Skin==8,"selection stopped focus");
                Require(!host.IsVisible&&!host.Panel.IsVisible&&!host.HasTray,"window or tray unexpectedly visible");
                Console.WriteLine("Wardrobe OK: 40 cards, previews and selections; 5 pages; 5 complete shuffle rounds including manual rollover; focus preserved.");
            }finally{face.Reset();host.Close();}
            var plush=new PetWindow(new Preferences{Look=0,Skin=22,PlushSkin=12,X=550,Y=430,First=false,IdleNap=false},null,null,true);
            var panel=new PanelFace(plush,plush.Panel);
            try{
                PlushCards(plush,panel);TwoBags(plush);PlushModes();
                Require(!plush.IsVisible&&!plush.Panel.IsVisible&&!plush.HasTray,"FUFU test opened a window");
                Console.WriteLine("FUFU wardrobe OK: 16 cards, 2 tabs, cross-look preview, keyboard, wheel, independent shuffle, all modes and persistence.");
            }finally{panel.Reset();plush.Close();}
        }
    }
}
