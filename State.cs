using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace MikuDesk
{
    internal sealed class Preferences
    {
        // Keep on-disk look IDs stable. Retired ID 1 resumes in the normal outfit.
        int look;
        internal int Look {get{return look;}set{look=value<=0?0:2;}}
        internal int Skin, PlushSkin, Percent=100, Minutes=25, Life=1, LastScene;
        internal string PreviousActs="",PreviousShows="";
        internal bool OnTop=true, HideFull=true, IdleNap=true, First=true, AutoUpdate=true;
        internal double X=double.NaN, Y=double.NaN;
        internal double Zoom { get {return Percent*.01;} }
        internal void ZoomTo(int n){Percent=(int)Fx.Clamp(5*Math.Round(n/5.0),55,180);}
        internal void Duration(int n){Minutes=(int)Fx.Clamp(n,1,99);}
        static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
        internal static string DefaultFile {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MikuDesk","preferences.ini"); }
        }
        internal static Preferences Load(string file){
            var p=new Preferences();
            try{
                if (!File.Exists(file)) return p;
                foreach(string line in File.ReadAllLines(file)){
                    var cut=line.IndexOf('='); if(cut<1)continue;
                    if(line.StartsWith("lastActs=",StringComparison.Ordinal)&&line.Length<40){p.PreviousActs=line.Substring(cut+1);continue;}
                    if(line.StartsWith("lastShows=",StringComparison.Ordinal)&&line.Length<40){p.PreviousShows=line.Substring(cut+1);continue;}
                    int n; if(!Int32.TryParse(line.Substring(cut+1),NumberStyles.Integer,Inv,out n))continue;
                    switch(line.Substring(0,cut)){
                        case "look": p.Look=n;break;
                        case "skin": p.Skin=Costumes.Valid(n)?n:0;break;
                        case "plushSkin": p.PlushSkin=PlushWardrobe.Valid(n)?n:0;break;
                        case "energy":p.Life=(int)Fx.Clamp(n,0,2);break;
                        case "encore":p.LastScene=Enum.IsDefined(typeof(Scene),n)?n:0;break;
                        case "zoom": p.ZoomTo(n);break;
                        case "minutes": p.Duration(n);break;
                        case "topmost":p.OnTop=n!=0;break;
                        case "fullScreenHide":p.HideFull=n!=0;break;
                        case "autoNap":p.IdleNap=n!=0;break;
                        case "autoUpdate":p.AutoUpdate=n!=0;break;
                        case "x":p.X=n;break;
                        case "y":p.Y=n;break;
                        case "welcome":p.First=n==0;break;
                    }
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}
            return p;
        }
        internal bool Save(string file) {
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                var text=String.Format(Inv,"look={0}\r\nzoom={1}\r\nminutes={2}\r\ntopmost={3}\r\nfullScreenHide={4}\r\nautoNap={5}\r\nx={6:0}\r\ny={7:0}\r\nwelcome=1\r\nenergy={8}\r\nencore={9}\r\nlastShows={10}\r\nlastActs={11}\r\nskin={12}\r\nplushSkin={13}\r\n",
                    Look,Percent,Minutes,OnTop?1:0,HideFull?1:0,IdleNap?1:0,X,Y,Life,LastScene,PreviousShows,PreviousActs,Skin,PlushSkin);
                text+="autoUpdate="+(AutoUpdate?"1":"0")+"\r\n";
                string tmp=file+".tmp";
                File.WriteAllText(tmp,text,new UTF8Encoding(false));
                if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
                return true;
            }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
        }
    }

    // All time is elapsed seconds from a monotonic clock. Rendering cadence never determines duration.
    internal sealed class Countdown
    {
        internal bool Active,Paused;
        internal double Total,Left;
        double end;
        internal double Progress {get{return Total<=0?0:Fx.Unit(1-Left/Total);}}
        internal string Label {get{int sec=Math.Max(0,(int)Math.Ceiling(Left));return String.Format("{0:00}:{1:00}",sec/60,sec%60);}}
        internal void Start(double now,int minutes) {Active=true;Paused=false;Left=Total=minutes*60;end=now+Left;}
        internal bool Check(double now) {
            if(!Active || Paused)return false;
            Left=Math.Max(0,end-now);
            if(Left>0)return false;
            Active=false;return true;
        }
        internal void Toggle(double now) {
            if(!Active)return;
            if(Paused){end=now+Left;Paused=false;}
            else {Left=Math.Max(0,end-now);Paused=true;}
        }
        internal void Cancel(){Active=false;Paused=false;Left=Total=0;}
    }

    internal enum Activity { Idle, Focus, Rhythm, Nap, Office }
    internal partial class Companion
    {
        internal readonly Preferences Pref;
        internal readonly Frame F=new Frame();
        internal readonly Countdown Clock=new Countdown();
        internal readonly Director Life;
        internal bool Holding,Through,ManualHide,FullHide;
        internal bool Hidden {get{return ManualHide||FullHide;}}
        internal Activity Mode;
        internal double Now;
        internal Pose Pose;
        internal bool AutoNap;
        internal string Caption;
        internal double CaptionStart,CaptionEnd;
        internal double Rub;
        internal int Taps,ShowPage,WardrobePage;
        internal int WardrobeLook {get;private set;}
        internal int WardrobeCount {get{return WardrobeLook==0?PlushWardrobe.Count:Costumes.Count;}}
        internal int WardrobePages {get{return WardrobeCount/Ui.OutfitSlots+1;}}
        internal int CurrentOutfit {get{return WardrobeLook==0?Pref.PlushSkin:Pref.Skin;}}
        internal void OpenWardrobe(int look){
            WardrobeLook=look==0?0:2;
            WardrobePage=CurrentOutfit/Ui.OutfitSlots;
        }
        internal bool PartyWaiting;
        internal double Proximity;
        internal bool Quiet, CanPlay;
        internal double FaceHeight {get{return Actor.FaceLine(Pose,F);}}
        // Near a monitor edge the performance can momentarily fit its props inside
        // the work area. This never changes the saved scale or the position of the feet.
        internal double Fit {get{return FitFor(F);}}
        internal double FitFor(Frame frame) {
                if(Holding)return 1;
                double h=Math.Min(326,frame.RangeY),w=Math.Min(183,frame.RangeX);
                double fit=1;
                if(Pose==Pose.Office&&frame.Look==2)fit=Math.Min(1,Math.Min(w/117,h/247));
                if(frame.Scene!=Scene.None){
                    double radius=frame.Scene==Scene.Tea||frame.Scene==Scene.Kitten||frame.Scene==Scene.Sketch?123:
                        frame.Scene==Scene.Cable||frame.Scene==Scene.Hammock?121:
                        frame.Scene==Scene.Plane||frame.Scene==Scene.Comet||frame.Scene==Scene.PaperBird||frame.Scene==Scene.Snapshot?164:135;
                    double top=Clock.Active?316:frame.Scene==Scene.Comet?313:frame.Scene==Scene.Drizzle?278:
                        frame.Look==2?255:216;
                    fit=Math.Min(Math.Min((w-1)/radius,(h-2)/top),1);
                    fit=Fx.Mix(1,fit,Fx.Smooth(frame.SceneGain*1.45));
                }
                return Fx.Clamp(fit,.64,1);
        }
        double partyAt=-90, lastPat=-100,dropAt=-100,appearanceAt=-90;
        double prevX,swingV,dragV,lastShake=-20,maxDrag,dragAt,prevY,dragY,spin;
        double nextNotice=2, lastNear=-100,arrival=-1,loiter=-1;
        double trackX=-20000,trackY=-20000,lastPointer,lastIntent=-20,shakeAmount,direction,enterSide;
        double inputNow;
        int directionChanges;
        bool looked,firstDrag=true;
        int dressedCarry,carryRepeats,carriedCount;
        Activity? afterShow;
        internal Companion(Preferences p):this(p,Guid.NewGuid().GetHashCode()){}
        internal Companion(Preferences p,int seed){
            Pref=p;Pose=(Pose)Pref.Look;
            if(!Costumes.Valid(p.Skin))p.Skin=0;
            if(!PlushWardrobe.Valid(p.PlushSkin))p.PlushSkin=0;
            F.Skin=p.Skin;F.PlushSkin=p.PlushSkin;
            OpenWardrobe(p.Look);
            var day=DateTime.Today;
            F.Hat=day.Month==8&&day.Day==31;
            Life=new Director(F,p,seed);
        }
        internal void Say(string s,double seconds){Caption=s;CaptionStart=Now;CaptionEnd=Now+seconds;}
        internal bool HasCaption {get{return !String.IsNullOrEmpty(Caption)&&Now<CaptionEnd&&!Holding;}}
        internal double CaptionAlpha {get{return Fx.Smooth((Now-CaptionStart)/.14)*Fx.Smooth((CaptionEnd-Now)/.22);}}
        internal void ClearCaption(){Caption=null;}
        internal void Choose(int i){
            if(i!=0&&i!=2)return;
            bool changed=Pref.Look!=i;
            Pref.Look=i;OpenWardrobe(i);if(changed)ShowPage=0;
            partyAt=-90;lastPat=-90;ClearCaption();
            if(!changed&&Mode==Activity.Idle&&!Life.Performing){
                Life.Contact(Zone.Return,Pose,F.X,.43,Now);return;
            }
            UpdatePose(true);
        }
        internal bool CanTryOn {
            get {
                if(Holding||Life.Performing)return false;
                if(WardrobeLook!=Pref.Look)return Pose!=Pose.Cheer;
                return WardrobeLook==0||Pose==Pose.Classic||Pose==Pose.Office;
            }
        }
        internal Pose DressedPose(Frame frame){
            if(frame.Look==2&&Pref.Look!=2&&Pose!=Pose.Office)return Pose.Classic;
            return Pose<=Pose.Classic?(Pose)frame.Look:Pose;
        }
        internal Frame DressedFrame(int preview){
            if(preview<0||preview>WardrobeCount||!CanTryOn)return F;
            if(WardrobeLook==Pref.Look&&preview==CurrentOutfit)return F;
            var sample=WardrobeLook==0?F.WithPlushOutfit(preview):F.WithOutfit(preview);
            // Preview the other look without changing the live director or copying
            // a pose transition and particles from the previous body.
            if(WardrobeLook!=Pref.Look){
                sample.Look=WardrobeLook;sample.Previous=null;sample.Transition=1;sample.Bursts=null;
            }
            return sample;
        }
        // All outfits have a frontal and a seated desk pose. Changing either keeps the clock.
        internal void Wear(int id){
            if(!Costumes.Valid(id)||Holding)return;
            bool atDesk=Mode==Activity.Office;
            bool entering=Pref.Look!=2||Life.Performing||(Pose!=Pose.Classic&&Pose!=Pose.Office);
            if(Pref.Look!=2)ShowPage=0;
            Pref.Look=2;
            Mode=atDesk?Activity.Office:Activity.Idle;AutoNap=false;afterShow=null;partyAt=-90;
            ClearCaption();
            if(entering)UpdatePose(true);
            // Let the current blink, gesture and secondary motion finish across a quick swap.
            Pref.Skin=F.Skin=id;
            OpenWardrobe(2);
        }
        internal void WearPlush(int id){
            if(!PlushWardrobe.Valid(id)||Holding)return;
            // Changing fabric leaves the live pose, timer, beat and current scene intact.
            if(Pref.Look!=0)Choose(0);
            Pref.PlushSkin=F.PlushSkin=id;
            OpenWardrobe(0);
        }
        internal void Next(){Choose(Pref.Look==0?2:0);}
        internal void Rhythm(){
            Mode=Mode==Activity.Rhythm?(Clock.Active?Activity.Focus:Activity.Idle):Activity.Rhythm;
            AutoNap=false;partyAt=-90;lastPat=-90;ClearCaption();UpdatePose();
        }
        internal void Nap(bool automatic=false){
            if(Mode==Activity.Nap){Wake();return;}
            Mode=Activity.Nap;AutoNap=automatic;partyAt=-90;lastPat=-90;
            ClearCaption();UpdatePose();
        }
        internal void Wake(){
            Mode=Clock.Active?Activity.Focus:Activity.Idle;AutoNap=false;
            dropAt=Now;ClearCaption();UpdatePose(false,false,true);
        }
        internal void StartFocus(){
            Clock.Start(Now,Pref.Minutes);
            if(Mode!=Activity.Office)Mode=Activity.Focus;
            partyAt=-90;lastPat=-90;
            AutoNap=false;ClearCaption();F.Paused=false;UpdatePose();
        }
        internal void StopFocus(){
            Clock.Cancel();F.Paused=false;if(Mode==Activity.Focus)Mode=Activity.Idle;
            ClearCaption();UpdatePose();
        }
        internal void FocusLook(){
            if(Clock.Active&&!Holding&&Mode!=Activity.Focus){Mode=Activity.Focus;partyAt=-90;AutoNap=false;ClearCaption();UpdatePose();}
        }
        internal void Pause(){
            Clock.Toggle(Now);F.Paused=Clock.Paused;
            Life.PauseChanged(Pose,Now,F.Paused);
        }
        internal void Celebrate(){
            PartyWaiting=false;
            Mode=Mode==Activity.Office||afterShow==Activity.Office?Activity.Office:Activity.Idle;
            afterShow=null;AutoNap=false;partyAt=Now;lastPat=-90;
            string[] lines=Pref.Look==0?new[]{"辛苦啦，伸个懒腰吧","书签夹好啦，休息一下","完成了，抱抱！"}:
                new[]{"这次也很棒，休息一下吧","辛苦啦，下一首稍后开始","完成了，起来走走吧"};
            Say(lines[(int)Life.R(0,lines.Length)],3.9);UpdatePose();
        }
        internal void Tap(double x,bool rub=false){Tap(x,-FaceHeight*.65,rub?Zone.Rub:Zone.Face);}
        internal void Tap(double x,double y,Zone area){
            if(Mode==Activity.Nap){Wake();return;}
            if(area==Zone.Rub&&Now-lastPat<1.04)return;
            if(Holding||Through)return;
            if(Pose==Pose.Cheer&&Now-partyAt<.3)return;
            if(area!=Zone.Hold&&area!=Zone.Rub&&DeskProp(x,y,true))return;
            ClearCaption();Rub=0;lastPat=Now;
            double sx=Fx.Clamp(x/(Pref.Look==2?52:75),-1,1);
            double sy=Fx.Clamp(-y/FaceHeight,0,1);
            Taps++;
            // The thank-you is a temporary pose. Keep rhythm running underneath it.
            // A live prop (camera shutter, bubbles, etc.) gets the touch first.
            if(Taps%39==0&&!Clock.Active&&!Life.Performing){
                partyAt=Now;Say("39！谢谢你 ♪",3.5);UpdatePose(true);return;
            }
            Life.Contact(area,Pose,sx,sy,Now);
        }
        internal Zone Area(double x,double y){
            double h=-y/FaceHeight,ax=Math.Abs(x);
            if(Pose==Pose.Focus&&Pref.Look==2){
                if(h<.26)return Zone.Foot;
                if(x< -36||x>37)return Zone.Hair;
                return h>.80?Zone.Head:Zone.Face;
            }
            double hair=Pref.Look==2?25:39;
            if(h<.24&&ax<hair+10)return Zone.Foot;
            if(ax>=hair&&h<.88)return Zone.Hair;
            if(h>.76+(Pref.Look==2?.10:0))return Zone.Head;
            return Zone.Face;
        }
        internal void Surprise(Scene chosen=Scene.None){
            if(Holding)return;
            if(Mode==Activity.Nap||Mode==Activity.Rhythm||Mode==Activity.Focus||Mode==Activity.Office||Pose==Pose.Cheer){
                afterShow=Mode==Activity.Focus||Mode==Activity.Rhythm||Mode==Activity.Office?(Activity?)Mode:null;
                AutoNap=false;Mode=Activity.Idle;partyAt=-90;UpdatePose();
            }
            ClearCaption();Rub=0;lastPat=-90;
            Life.StartShow(Now,true,chosen);
        }
        internal void BeginDrag(double x){BeginDrag(x,0);}
        internal void BeginDrag(double x,double y){
            F.GripScale=1;Holding=true;prevX=x;prevY=y;
            F.DragSpeed=dragV=dragY=swingV=F.Lag=F.Swing=maxDrag=spin=0;
            dragAt=Now;lastPat=-90;ClearCaption();UpdatePose();
            if(Pref.Look==2&&Pref.Skin>0){
                // Introduce both ways of carrying a costume, then vary the
                // order while preventing more than two identical lifts in a row.
                int kind=carriedCount==0?1:carriedCount==1?2:
                    carryRepeats>=2?3-dressedCarry:Life.R(0,1)<.53?1:2;
                carryRepeats=kind==dressedCarry?carryRepeats+1:1;
                dressedCarry=F.DragKind=kind;carriedCount++;
            }else{
                F.DragKind=Pref.Look==2?(firstDrag||Life.R(0,1)<.67?1:2):0;
                if(Pref.Look==2)firstDrag=false;
            }
        }
        internal void Travel(double x,double dt,double scale){Travel(x,prevY,dt,scale);}
        internal void Travel(double x,double y,double dt,double scale){
            if(!Holding)return;
            dt=Fx.Clamp(dt,.004,.06);scale=Math.Max(scale,.3);
            double speed=Fx.Clamp((x-prevX)/dt/scale,-2300,2300);
            double vertical=Fx.Clamp((y-prevY)/dt/scale,-2100,2100);
            prevX=x;prevY=y;
            dragV=Fx.Decay(dragV,speed,18,dt);dragY=Fx.Decay(dragY,vertical,14,dt);
            F.DragSpeed=Fx.Decay(F.DragSpeed,Fx.Unit((Math.Abs(dragV)+.6*Math.Abs(dragY))/970),14,dt);
            F.DragQuick=F.DragSpeed>.64;
            maxDrag=Math.Max(maxDrag,F.DragSpeed);
            double target=Fx.Clamp(dragV*.035,-28,28);
            if(F.DragKind==1)target*=.72;
            int n=(int)Math.Ceiling(dt/.009);double h=dt/n;
            for(int k=0;k<n;k++){
                double force=(target-F.Swing)*(Pref.Look==0?119:139);
                swingV+=(force-swingV*(Pref.Look==2?9.7:8.6))*h;
                F.Swing=Fx.Clamp(F.Swing+swingV*h,-31,31);
            }
            F.Lag=Fx.Decay(F.Lag,F.Swing,7.5,dt);
            spin=Fx.Decay(spin,Math.Abs(swingV),3,dt);
        }
        internal void Drop(){
            if(!Holding)return;
            Holding=false;dropAt=Now;F.Swing=F.Lag=0;
            bool hard=(maxDrag>.73&&Now-dragAt>.34)||spin>75;
            UpdatePose(false,true,false,hard);
            F.DragSpeed=0;F.DragQuick=false;
        }
        internal void UpdatePose(bool force=false,bool landing=false,bool wake=false,bool hard=false){
            Pose next=Holding?Pose.Drag:Now-partyAt<3.69?Pose.Cheer:Mode==Activity.Nap?Pose.Sleep:
                Mode==Activity.Rhythm?Pose.Dance:Mode==Activity.Focus?Pose.Focus:Mode==Activity.Office?Pose.Office:(Pose)Pref.Look;
            if(next!=Pose||force){
                var old=Pose;
                F.Change(Pose,next==Pose.Drag||old==Pose.Drag||F.Plain);
                if(next!=old)ResetOffice();
                Pose=next;appearanceAt=Now;F.Enter=0;
                Life.OnPose(next,Pref.Look,Now,force,landing,wake,hard);
            }
        }

        // Raw screen coordinates never leave this object. Only an approach, a pause
        // or a quick change in direction can provoke a spontaneous reaction.
        internal void Observe(double now,double x,double y,double distance,bool enabled){
            double elapsed=Fx.Clamp(now-inputNow,.004,.28);inputNow=now;
            double dx=x-trackX,dy=y-trackY;
            bool moved=dx*dx+dy*dy>2.25;
            if(moved){lastPointer=now;Life.Interest(now);}
            trackX=x;trackY=y;
            Proximity=Fx.Unit(1-Fx.Smooth((distance-105)/510));
            shakeAmount*=Math.Exp(-elapsed*3.3);
            if(!enabled||Through||Hidden||Mode!=Activity.Idle||Pose==Pose.Cheer||Holding||F.LongPress||Life.Performing){
                directionChanges=0;arrival=-1;loiter=-1;return;
            }
            if(distance<155){
                if(arrival<0){
                    enterSide=Math.Sign(x);
                    looked=false;
                    if(now-lastNear>33&&now>12&&Pref.Life>0&&Life.CanNotice(now)&&now>=nextNotice){
                        Life.Contact(Zone.Return,Pose,enterSide,.63,now);nextNotice=now+12;
                    }
                    arrival=now;
                }
                lastNear=now;
                if(Math.Abs(dx)>5&&Math.Abs(dx)<235){
                    if(Math.Sign(dx)!=direction&&Math.Abs(dx/elapsed)>172) {
                        if(now-lastIntent<.48)directionChanges++;else directionChanges=0;
                        lastIntent=now;direction=Math.Sign(dx);
                    }
                    shakeAmount+=Math.Min(72,Math.Abs(dx));
                }
                if(distance<89&&now-lastPointer>.49&&loiter<0)loiter=now;
                if(directionChanges>=3&&shakeAmount>92&&now-lastShake>5.8&&now-lastPat>1.35&&Pref.Life>0){
                    Life.Contact(Zone.Shake,Pose,Math.Sign(x),.61,now);
                    lastShake=now;directionChanges=0;shakeAmount=0;nextNotice=now+12;looked=true;
                }else if(!looked&&loiter>=0&&now-lastPointer>.92&&now-lastPointer<5&&now>=nextNotice&&
                    now-arrival>1.24&&Life.CanNotice(now)&&Pref.Life>0){
                    Life.Contact(Zone.Hover,Pose,Math.Sign(x),.7,now);looked=true;nextNotice=now+Life.R(8,16);
                }
            }else{
                if(distance>215){arrival=loiter=-1;directionChanges=0;}
            }

        }

        internal void Tick(double now,double dt,double lookX,double lookY,double peak,double idle,bool canSleep){
            Now=now;
            if(Clock.Check(now))PartyWaiting=true;
            if(!Hidden&&!Holding&&PartyWaiting)Celebrate();
            if(!Holding){
                if(Mode==Activity.Idle&&Pref.IdleNap&&idle>=600&&!Clock.Active&&now-partyAt>5&&canSleep)Nap(true);
                else if(AutoNap&&(idle<1.5||!Pref.IdleNap))Wake();
                if(afterShow.HasValue&&!Life.Performing){
                    Activity back=afterShow.Value;afterShow=null;
                    if(Mode==Activity.Idle&&Pose!=Pose.Cheer){
                        if(back==Activity.Rhythm)Rhythm();else if(back==Activity.Office)Office();else if(Clock.Active)FocusLook();
                    }
                }
            }
            UpdatePose();
            F.Paused=Clock.Paused;F.ClockVisible=Clock.Active;F.Progress=Clock.Progress;
            F.Enter=now-appearanceAt;F.Land=now-dropAt;F.Party=now-partyAt;F.Pat=now-lastPat;
            CanPlay=canSleep&&!Clock.Active&&!Quiet;
            if(Pose==Pose.Office)StepOffice(now,dt);
            Life.Tick(now,dt,Pose,lookX,lookY,Proximity,peak,!Hidden,canSleep&&!Quiet,Clock.Active?999:idle);
            Rub*=Math.Exp(-2.48*Fx.Clamp(dt,.001,.16));
        }
    }
}
