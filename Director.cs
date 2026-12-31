using System;
using System.Collections.Generic;

namespace MikuDesk
{
    internal sealed class Director
    {
        readonly Random dice;
        readonly Repertoire acts,shows,fx;
        readonly MotionClock motion;
        readonly PulseFollower pulse;
        readonly Frame f;
        readonly Preferences prefs;
        readonly Burst[] bursts={new Burst(),new Burst(),new Burst(),new Burst(),new Burst(),new Burst()};
        double start=-80,duration,stop,playAt,showAt,showStart,heldFrom=-80,lastDelight=-80;
        double lastMove=-5,previousTime,heat=.08,left=1;
        int previousFamily,previousVariant=-1,flipCount,chain,stamp,grabs;
        // Last use of each left/right and variant pair, independently per gesture.
        // No mouse position, active application or wall-clock history is retained.
        readonly Dictionary<int,int[]> accents=new Dictionary<int,int[]>();
        bool initiated,wasHidden;
        struct Reaction {
            internal Cue Cue;
            internal double Side, Length, Input, Power;
            internal bool Direct, Hold;
        }
        Reaction queued;
        double fadeStart,fadeTime,fadeU,fadeW,replyAge=-90;
        double spring,speed,sideSpring,sideSpeed,lastNudge=-100;
        bool released;
        internal bool Waiting {get{return queued.Cue!=Cue.None;}}
        internal double InterruptAt {get{return fadeStart+fadeTime;}}

        internal int ActivityCount,SceneCount,ResponseCount;
        internal double NextAt {get{return playAt;}}
        internal bool Performing {get{return f.Scene!=Scene.None;}}
        internal bool IsMoving {get{return Performing || f.Cue!=Cue.None || f.Blink>.01 || f.LongPress||RecentlyBurst();}}
        internal Director(Frame pose,Preferences settings,int seed){
            f=pose;prefs=settings;
            dice=new Random(seed);
            acts=new Repertoire(dice);shows=new Repertoire(dice);fx=new Repertoire(dice);
            pulse=new PulseFollower(new Random(dice.Next()));
            motion=new MotionClock(new Random(dice.Next()));
            f.Bursts=bursts;f.Look=prefs.Look;f.ActivityLevel=prefs.Life;
            f.Flow=dice.NextDouble()*12;
            f.Side=Coin();
            acts.Recall(prefs.PreviousActs,0,(int)Cue.Flick);
            shows.Recall(prefs.PreviousShows,200,(int)Scene.Drizzle,Moves.IsShow);
            if(Moves.IsShow(prefs.LastScene))shows.Remember(200+prefs.LastScene);
            playAt=.43;showAt=R(28,49);
        }
        internal double R(double a,double b){return a+(b-a)*dice.NextDouble();}
        internal double Coin(){return dice.Next(2)==0?-1:1;}
        bool RecentlyBurst(){for(int i=0;i<bursts.Length;i++)if(bursts[i].Active)return true;return false;}
        int NewVariant(int key,double side){
            key+=f.Look*5000;
            int[] used;
            if(!accents.TryGetValue(key,out used))accents[key]=used=new int[8];
            int half=side>0?4:0;
            int best=0;double score=Double.NegativeInfinity;
            int now=++stamp;
            for(int i=0;i<4;i++){
                double rank=dice.NextDouble();
                if(previousVariant==i)rank-=2;
                int old=used[half+i],mirror=used[4-half+i];
                if(old>0)rank-=old+12>=now?6+.22*(old+12-now):1.42*Math.Exp((old-now)*.019);
                if(mirror>0)rank-=1.55*Math.Exp((mirror-now)*.047);
                if(rank>score){score=rank;best=i;}
            }
            used[half+best]=now;previousVariant=best;
            return best;
        }
        internal void Remember(){
            prefs.PreviousActs=acts.Recent(0,6);
            prefs.PreviousShows=shows.Recent(200,6);
        }
        double NewSide(double sign){
            if(sign==0){
                if(flipCount>1||dice.NextDouble()<.64)sign=-left;
                else sign=left;
            }
            sign=sign<0?-1:1;
            if(sign==left)flipCount++;else flipCount=0;
            left=sign;
            return sign;
        }
        internal void Pop(Effect type,double now,double side,double strength,double x=0,double y=0,int count=0) {
            if(type==Effect.None||f.Plain)return;
            int choice=0;
            for(int j=1;j<bursts.Length;j++)if(bursts[j].Started<bursts[choice].Started)choice=j;
            var b=bursts[choice];
            b.Effect=type;b.Started=now;b.Age=0;
            b.Rotation=R(-.32,.32);b.X=x;b.Y=y;
            b.Side=side;b.Flavor=dice.Next(4);
            b.Intensity=strength;
            b.Length=R(.91,1.28)*(type==Effect.Dream?2.6:type==Effect.Glint?.7:type==Effect.Flower?1.56:type==Effect.Wind?.65:1);
            b.Count=count==0?dice.Next(3,6):count;
        }
        void ClearParticles(){foreach(var b in bursts){b.Age=10;b.Started=-100;}}
        internal void Wipe(double now,bool clear=true){
            f.Scene=Scene.None;f.SceneU=f.SceneT=f.Lift=f.SceneGain=0;
            f.EncoreTime=-10;f.EncoreAge=50;f.Encores=0;f.PlayImpulse=0;f.BubbleEnd=.707;f.LightAt=.61;
            queued.Cue=Cue.None;
            replyAge=-90;released=false;
            f.Touch=false;f.LongPress=false;f.FromWake=false;
            f.Cue=Cue.None;f.U=f.W=0;start=-80;duration=0;stop=now;
            f.Power=1;chain=0;heldFrom=-80;
            playAt=now+R(.42,1.25);
            if(clear)ClearParticles();
            spring=speed=sideSpring=sideSpeed=f.Compression=f.LeanImpact=0;
        }
        internal void WakeFromHidden(double now){
            Wipe(now);showAt=now+R(38,84);
            motion.React(now,true);
        }
        double Gap(Pose pose){
            double a=prefs.Life==0?2.38:prefs.Life==2?.58:1;
            double speed=(prefs.Look==2?1.06:1)*(1-.22*heat);
            switch(pose){
                case Pose.Sleep:return R(3.95,9.7)*a;
                case Pose.Focus:return R(3.1,7.3)*a;
                case Pose.Office:return R(5.3,13.7)*a;
                case Pose.Cheer:return .03;
                case Pose.Drag:return R(.43,1.25);
                case Pose.Dance:return R(.09,.38);
                default:return (.92+Math.Pow(dice.NextDouble(),1.32)*3.97)*a*speed;
            }
        }
        double NextShowGap(){
            return prefs.Life==0?R(200,390):prefs.Life==2?R(27,62):R(54,114);
        }
        internal void CadenceChanged(double now){
            f.ActivityLevel=prefs.Life;
            playAt=Math.Max(stop,now)+R(.4,1.5)*(prefs.Life==0?3:1);
            showAt=now+NextShowGap()*.63;
        }
        Cue Weighted(Group group,Cue[] list){
            int family=previousFamily;
            return acts.Next(f.Look*100+(int)group,list,delegate(Cue c){
                int k=Moves.Family(c);
                double score=k==family?-.88:0;
                if(k==1)score+=heat>.45?-.88:.08;
                if(f.Look==0 && (k==3||k==4))score+=.22;
                if(f.Look==2 && (k==2||k==5))score+=.25;
                if(prefs.Life==0 && k==6)score-=.8;
                return score;
            });
        }
        void Start(Cue cue,Pose pose,double now,double length,double side,bool touch,double scale){
            f.Cue=cue;f.Side=NewSide(side);f.Variation=NewVariant(100*(int)pose+(int)cue,f.Side);
            acts.Remember((int)cue);
            f.Power=Fx.Clamp(R(.87,1.11)*scale,.61,1.14);f.Touch=touch;
            f.W=f.U=0;
            previousFamily=Moves.Family(cue);
            start=now;duration=Math.Max(.42,length);stop=start+duration;
            playAt=stop+Gap(pose);
            ActivityCount++;
            if(touch)ResponseCount++;
            if(cue==Cue.Nuzzle||cue==Cue.Bashful||cue==Cue.Doze)motion.React(now,true);
        }
        static readonly Cue[] OfficeBreaks={Cue.Look,Cue.Think,Cue.Hum,Cue.Listen,Cue.Yawn,Cue.Wink};
        static readonly Cue[] OfficeTouch={Cue.Boop,Cue.Greet,Cue.Wink,Cue.Listen,Cue.Nuzzle,Cue.Hum,Cue.Think};
        static Cue[] Candidates(Group g,int look){
            switch(g){
                case Group.Idle:return Moves.Idle[look];
                case Group.Office:return OfficeBreaks;
                case Group.Focus:return Moves.Focus;
                case Group.Pause:return Moves.Paused;
                case Group.Sleep:return Moves.Sleep;
                case Group.Dance:case Group.Cheer:return Moves.Rhythm;
                case Group.Drag:return Moves.Held;
                case Group.Head:return Moves.Head;
                case Group.Face:return Moves.Face;
                case Group.Hair:return Moves.Hair;
                case Group.Foot:return Moves.Feet;
                case Group.Rub:return Moves.Rub;
                case Group.Hold:return Moves.Hold;
                case Group.Hover:return Moves.Hover;
                case Group.Welcome:return Moves.Start;
                case Group.Drop:return Moves.Drop;
                case Group.Shake:return Moves.Spin;
                default:return Moves.Head;
            }
        }
        Group Category(Pose p){
            switch(p){
                case Pose.Drag:return Group.Drag;
                case Pose.Office:return Group.Office;
                case Pose.Focus:return f.Paused?Group.Pause:Group.Focus;
                case Pose.Dance:return Group.Dance;
                case Pose.Cheer:return Group.Cheer;
                case Pose.Sleep:return Group.Sleep;
                default:return Group.Idle;
            }
        }
        internal void OnPose(Pose p,int look,double now,bool switched,bool landing,bool waking,bool hard){
            Wipe(now); f.Look=look;
            initiated=true;
            showAt=Math.Max(now+(switched?10:5),Math.Min(showAt,now+NextShowGap()));
            if(p==Pose.Drag){
                f.DragKind=look==2?1:0;
                Cue entry=grabs++==0?Cue.Surprise:Weighted(Group.Drag,Moves.Held);
                Start(entry,p,now,R(.95,1.63),Coin(),false,1);
            }else if(p==Pose.Cheer){
                Start(Weighted(Group.Cheer,Moves.Rhythm),p,now,R(1.62,2.07),0,false,1.04);
            }else if(p==Pose.Sleep){
                Start(Cue.Doze,p,now,R(2.45,3.5),0,false,1);
            }else if(p==Pose.Office){
                Start(Cue.Greet,p,now,1.38,1,false,.74);
            }else if(p==Pose.Focus){
                Start(f.Paused?Cue.Pause:Cue.Busy,p,now,R(1.83,3.29),0,false,.97);
            }else if(p==Pose.Dance){
                Start(Weighted(Group.Dance,Moves.Rhythm),p,now,R(1.72,2.6),0,false,1);
            }else if(landing){
                Cue a=hard?Weighted(Group.Shake,Moves.Spin):Weighted(Group.Drop,Moves.Drop);
                Start(a,p,now,Moves.Seconds(a)*R(.84,1.03),0,false,1);
                Pop(hard?Effect.Whirl:Effect.Puff,now,f.Side,.9);
            }else if(waking){
                f.FromWake=true;Start(Cue.Wake,p,now,R(1.73,2.5),0,false,.96);
                Pop(Effect.Glint,now,f.Side,.69);
            }else{
                Cue a=Weighted(Group.Welcome,Moves.Start);
                Start(a,p,now,Moves.Seconds(a)*R(.81,1.03),0,false,.95);
                if(switched)Pop(Effect.Wind,now,f.Side,.65);
            }
        }
        internal void PauseChanged(Pose p,double now,bool pause){
            if(p!=Pose.Focus)return;
            queued.Cue=Cue.None;f.LongPress=false;
            Start(pause?Cue.Pause:Cue.Busy,p,now,pause?2.6:1.93,0,false,.92);
        }
        internal void Nudge(double x,double strength,double now){
            if(now-lastNudge<.085)return;
            lastNudge=now;
            speed=Fx.Clamp(speed+strength*20,-18,25);
            sideSpeed=Fx.Clamp(sideSpeed-strength*Fx.Clamp(x,-1,1)*16,-20,20);
        }
        void Impact(double dt){
            if(Math.Abs(spring)+Math.Abs(speed)+Math.Abs(sideSpring)+Math.Abs(sideSpeed)<.0001){
                spring=speed=sideSpring=sideSpeed=f.Compression=f.LeanImpact=0;return;
            }
            int count=(int)Math.Ceiling(dt/.0065);double delta=dt/count;
            for(int n=0;n<count;n++){
                speed+=(-371*spring-19.6*speed)*delta;
                spring+=speed*delta;
                sideSpeed+=(-182*sideSpring-16.5*sideSpeed)*delta;
                sideSpring+=sideSpeed*delta;
            }
            f.Compression=Fx.Clamp(spring,-.46,.75);
            f.LeanImpact=Fx.Clamp(sideSpring,-.79,.79);
        }
        void Acknowledge(Pose pose,Reaction a,double now){
            heldFrom=a.Hold?now:-80;f.LongPress=a.Hold&&!released;
            f.PatX=a.Input;f.TouchCount=chain;f.FromWake=false;
            if(a.Direct)replyAge=now;
            Start(a.Cue,pose,now,a.Length,a.Side,a.Direct,a.Power);
            released=false;
        }
        // Release an interrupted gesture at its own joint pivots before the next one
        // begins. Repeated input can replace the pending gesture but never extends the release.
        void Answer(Pose pose,Reaction a,double now){
            if(!Waiting&&f.Cue!=Cue.None&&f.W>.015&&stop>now+.02){
                // The longest sleeves sweep a much larger arc than the face.
                // The touch still gives immediate feedback through Nudge.
                double extra=0;
                if(pose==Pose.Classic&&f.Skin>0){
                    if(f.Cue==Cue.Stretch||f.Cue==Cue.Encore)extra=.105;
                    else if(f.Cue==Cue.Play||f.Cue==Cue.Catch)extra=.075;
                    else if(f.Cue==Cue.Wave||f.Cue==Cue.Hum||f.Cue==Cue.Greet)extra=.036;
                }
                fadeStart=now;fadeTime=Math.Min(stop-now,.085+(.139+extra)*Math.Sqrt(f.W));
                fadeU=f.U;fadeW=f.W;f.LongPress=false;
                queued=a;
            }else if(Waiting)queued=a;
            else Acknowledge(pose,a,now);
        }
        void ContactScene(double x,double y,double now,Zone zone){
            if(now-lastDelight<.16)return;
            heat=Fx.Unit(heat+.1);lastDelight=now;
            Nudge(x,.76,now);
            f.Encores++;
            f.PointX=x;f.PointY=y;
            f.EncoreTime=f.SceneT;f.EncoreAge=0;
            double sign=Math.Abs(x)>.13?Math.Sign(x):Coin();
            Effect e=Effect.Glint;
            switch(f.Scene){
                case Scene.Bubbles:
                    if(f.SceneU>.22&&f.SceneU<f.BubbleEnd-.025)f.BubbleEnd=f.SceneU+.024;
                    e=Effect.Bubble;break;
                case Scene.Cloud:case Scene.Comet:e=Effect.Star;break;
                case Scene.PaperBird:case Scene.Drizzle:case Scene.Tea:e=Effect.Flower;break;
                case Scene.Leek:e=f.Encores%2==0?Effect.Notes:Effect.Heart;break;
                case Scene.Kitten:case Scene.Valentines:case Scene.Folder:e=Effect.Heart;break;
                case Scene.Stage:case Scene.Figurine:e=f.Encores%2==1?Effect.Notes:Effect.Star;break;
                case Scene.Cable:case Scene.Plane:e=Effect.Wind;break;
                case Scene.Hammock:e=Effect.Dream;break;
            }
            if(f.Scene==Scene.Snapshot&&f.Encores==1&&f.SceneU<.51)
                f.LightAt=Math.Max(f.SceneU+.056,.24);
            Pop(e,now,sign,.88,x,y,3);
            ResponseCount++;
        }
        internal void Contact(Zone zone,Pose pose,double x,double y,double now){
            if(Performing){
                if(zone==Zone.Hover||zone==Zone.Glide||zone==Zone.Return)return;
                ContactScene(x,y,now,zone);return;
            }
            double sign=Math.Abs(x)>.105?Math.Sign(x):0;
            bool reach=zone==Zone.Hover||zone==Zone.Glide||zone==Zone.Return;
            Group g=zone==Zone.Rub?Group.Rub:zone==Zone.Hold?Group.Hold:zone==Zone.Head?Group.Head:zone==Zone.Face?Group.Face:
                zone==Zone.Hair?Group.Hair:zone==Zone.Foot?Group.Foot:zone==Zone.Shake?Group.Shake:
                zone==Zone.Return?Group.Welcome:Group.Hover;
            if(!reach){
                Nudge(x,zone==Zone.Rub?.65:1,now);
                if(now-lastDelight<2.3)chain++;else chain=0;
                lastDelight=now;heat=Fx.Unit(heat+.21);
            }
            Cue m;
            if(pose==Pose.Focus)m=Weighted(f.Paused?Group.Pause:Group.Focus,f.Paused?Moves.PauseTouch:Moves.StudyTouch);
            else if(pose==Pose.Office)m=Weighted(Group.Office,OfficeTouch);
            else if(pose==Pose.Dance||pose==Pose.Cheer)m=Weighted(Group.Dance,Moves.DanceTouch);
            else m=Weighted(g,Candidates(g,f.Look));
            // Long presses draw from a separate pool, keeping repeated affection varied.
            double len=Moves.Seconds(m)*(reach?R(.82,1.1):R(.84,1.01));
            if(m==Cue.Tickle||m==Cue.Shake||m==Cue.Dizzy)len=Math.Max(2.12,len);
            else if(m==Cue.Bounce||m==Cue.Encore||m==Cue.Tug||m==Cue.Play)len=Math.Max(1.76,len);
            released=false;
            Answer(pose,new Reaction{Cue=m,Side=sign,Input=x,
                Length=zone==Zone.Hold?2.16:Math.Max(reach?1.35:1.29,len),
                Hold=zone==Zone.Hold,Direct=!reach,Power=reach?.85:1.0},now);
            if(!reach) {
                Effect effect=Reactions.Select(fx,zone,f.Look,pose,m,chain);
                Pop(effect,now,sign==0?f.Side:sign,1,x,y);
            }else if(zone==Zone.Return&&prefs.Life>0){
                Pop(Effect.Glint,now,f.Side,.72);
            }
            if(zone!=Zone.Hover&&zone!=Zone.Glide)showAt=Math.Max(showAt,now+R(13,24));
        }
        internal void EndHold(double now){
            if(Waiting&&queued.Hold)released=true;
            if(!f.LongPress)return;
            f.LongPress=false;heldFrom=-80;
            start=now-f.U*duration;stop=start+duration;playAt=stop+R(1.48,2.8);
            Pop(Effect.Heart,now,f.Side,.81,0,.7,3);
        }
        internal void Interest(double now){lastMove=now;}
        internal bool CanNotice(double now){return !Performing && !f.LongPress && now>stop+.15 && now-lastDelight>3.3;}
        internal void StartShow(double now,bool manual,Scene pick=Scene.None){
            if(Performing&&f.SceneU<.09&&manual)return;
            if(pick!=Scene.None&&!Moves.IsShow((int)pick))return;
            Wipe(now,true);
            f.Look=prefs.Look;
            Scene s=pick==Scene.None?shows.NextScene(f.Look,Moves.Shorts[f.Look]):pick;
            f.Scene=s;f.SceneSide=NewSide(0);f.SceneVariant=NewVariant(1000+(int)s,f.SceneSide);
            shows.Remember(200+(int)s);
            f.SceneDuration=Scenes.Length(s)*R(.89,1.13);
            f.SceneT=0;f.SceneU=0;f.SceneGain=0;
            showStart=now;stop=now+f.SceneDuration;
            playAt=stop+R(1.7,3.4);
            showAt=stop+NextShowGap();
            prefs.LastScene=(int)s;
            SceneCount++;
            if(manual)heat=Fx.Unit(heat+.14);
            Scenes.Animate(f,0);
        }
        void Normal(Pose p,double now){
            if(p==Pose.Office && (f.Work.Typing>.06||f.Work.Mouse>.12||f.Work.Glance>.08)){
                playAt=now+R(1.4,3.4);return;
            }
            Group group=Category(p);
            Cue m=Weighted(group,Candidates(group,f.Look));
            double length=Moves.Seconds(m)*R(.82,1.19);
            double sign=0;
            if(p==Pose.Dance||p==Pose.Cheer)length=R(1.76,3.1);
            if(p==Pose.Drag)length=R(1.1,2.26);
            if(p==Pose.Sleep)length=R(2.78,5.88);
            if(group==Group.Idle){
                if(m==Cue.Look||m==Cue.Curious||m==Cue.Listen) {
                    sign=dice.NextDouble()<.6&&Math.Abs(f.X)>.45?Math.Sign(f.X):0;
                }
            }
            Start(m,p,now,length,sign,false,prefs.Life==0?.79:1);
            if(prefs.Life>0&&p!=Pose.Drag&&p!=Pose.Cheer&&p!=Pose.Dance){
                if(p==Pose.Sleep){
                    if(m==Cue.Dream||m==Cue.Float)Pop(Effect.Dream,now+.21,f.Side,.83);
                }else if(p!=Pose.Focus&&p!=Pose.Office){
                    if(m==Cue.Hum)Pop(Effect.Notes,now+.49,f.Side,.7);
                    else if(m==Cue.Surprise||m==Cue.Ponder)Pop(Effect.Question,now+.42,f.Side,.81);
                    else if(m==Cue.Wink || m==Cue.Catch)Pop(Effect.Glint,now+.23,f.Side,.85);
                    else if(m==Cue.Giggle&&dice.NextDouble()<.64)Pop(Effect.Flower,now+.36,f.Side,.68);
                }
            }
        }
        internal void Tick(double now,double clockDelta,Pose pose,double targetX,double targetY,double interest,double level,bool visible,bool allowAuto,double idleSeconds){
            double dt=Fx.Clamp(clockDelta,.001,.12);
            f.Time=now;f.ActivityLevel=prefs.Life;
            if(!visible){wasHidden=true;previousTime=now;return;}
            if(wasHidden||now-previousTime>5.2){
                wasHidden=false;
                if(f.Enter>.25&&pose!=Pose.Cheer)WakeFromHidden(now);
            }
            previousTime=now;
            foreach(var b in bursts)b.Age=now-b.Started;
            if(f.Previous!=null){
                double fade=pose==Pose.Sleep&&f.PreviousPose!=Pose.Sleep?.74:
                    f.FromWake?.452:pose==Pose.Cheer||f.PreviousPose==Pose.Cheer?.372:.297;
                f.Transition=Fx.Unit(f.Enter/fade);
                if(f.Transition>=1)f.Previous=null;
            }else f.Transition=1;
            if(!initiated&&now>playAt){
                initiated=true;
                if(pose==Pose.Seat||pose==Pose.Classic)OnPose(pose,prefs.Look,now,false,false,false,false);
            }
            Impact(dt);
            if(f.LongPress&&now-heldFrom>12)EndHold(now);
            if(Performing){
                if(now>=stop){f.Scene=Scene.None;f.W=f.U=f.Lift=f.SceneGain=0;f.Cue=Cue.None;}
                else Scenes.Animate(f,(now-showStart)/f.SceneDuration);
            }
            if(!Performing){
                if(Waiting){
                    double t=Fx.Unit((now-fadeStart)/fadeTime);
                    f.U=Fx.Unit(fadeU+fadeTime/Math.Max(.36,duration)*t*(1-.5*t));
                    f.W=fadeW*(1-Fx.Smooth(t));
                    if(t>=1){
                        var next=queued;queued.Cue=Cue.None;
                        Acknowledge(pose,next,now);
                    }
                }else if(f.Cue!=Cue.None){
                    if(f.LongPress && now-heldFrom>.65){
                        double h=now-heldFrom-.65;
                        f.U=.65/duration+.082*Math.Sin(h*4.61)*Fx.Smooth(h/.22);
                        stop=now+.7;playAt=stop+1.5;
                    }else f.U=Fx.Unit((now-start)/Math.Max(.01,duration));
                    double rise=f.Touch?Fx.Clamp(.365/duration,.142,.257):.202;
                    f.W=Frame.Arch(f.U,0,rise,.687,1);
                    if(now>=stop){
                        f.U=f.W=0;f.Cue=Cue.None;f.Touch=f.LongPress=f.FromWake=false;
                    }
                }
                if(initiated&&now>=playAt&&f.Cue==Cue.None&&!f.LongPress){
                    bool casual=pose==Pose.Seat||pose==Pose.Classic;
                    bool shortOk=casual&&prefs.Life>0 && idleSeconds<155 && now>=showAt && now-lastDelight>10;
                    if(allowAuto&&shortOk)StartShow(now,false);
                    else if(allowAuto||!casual)Normal(pose,now);
                    else playAt=now+.44;
                }
            }
            f.Pat=now-replyAge;
            heat=Fx.Decay(heat,.08,1/32.0,dt);
            double attention=Fx.Unit(.05+.95*Math.Exp(-Math.Max(0,now-lastMove)*.24)+Math.Min(.38,heat));
            f.Warmth=heat;
            f.LastContact=now-lastDelight;
            motion.Tick(f,pose,now,dt,targetX,targetY,attention,interest,0);
            if(f.FromWake)f.Blink=Math.Max(f.Blink,1-Fx.Smooth((f.Enter-.105)/.32));
            pulse.Tick(f,pose,level,dt);
            if(Performing&&f.Scene==Scene.Stage) {
                f.Energy=.56+.22*Math.Sin(f.SceneT*4.8);
                f.Beat=f.SceneT*5.8;
                f.BeatHit=Math.Pow(Math.Max(0,Math.Cos(f.Beat*2)),4);
            }

        }
    }
}
