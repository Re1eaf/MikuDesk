using System;
using System.Collections.Generic;

namespace MikuDesk
{
    internal enum Zone { Head, Face, Hair, Foot, Rub, Hold, Glide, Hover, Return, Shake, Drop, Intro, Focus, Wake }
    internal enum Scene {
        None, Leek, Comet, Plane, Bubbles, Cloud, PaperBird, Stage, Fireflies,
        Folder, Figurine, Hammock, Valentines, Teeter, Cable,
        Tea, Kitten, Sketch,
        // Saved scene history uses these numeric IDs. Leave 18..20 unused.
        Snapshot=21, Drizzle
    }
    internal enum Effect {
        None, Heart, Whirl, Star, Notes, Leek, Puff, Bubble, Question, Pop, Flower, Glint, Trail, Wind, Dream
    }
    internal enum Group { Idle, Focus, Pause, Sleep, Dance, Drag, Cheer, Head, Face, Hair, Foot, Rub, Hold, Hover, Drop, Welcome, Shake, Office }
    internal sealed class Burst
    {
        internal Effect Effect;
        internal double Started=-100, Age=10, Length, Side, Intensity, Y, X, Rotation;
        internal int Count, Flavor;
        internal bool Active {get{return Age>=0 && Age<Length;}}
        internal Burst Copy(){return (Burst)MemberwiseClone();}
    }
    internal partial class Frame
    {
        internal double SceneU, SceneT, SceneDuration=1, SceneSide=1, SceneGain, Transition=1, Lift, RangeX=183, RangeY=326;
        internal int SceneVariant, ActivityLevel=1, DragKind, TouchCount;
        internal Scene Scene;
        internal Pose PreviousPose;
        internal Frame Previous;
        internal Burst[] Bursts;
        internal double LastContact=100, WanderX, WanderY;
        internal double Compression, LeanImpact, EncoreTime=-10, EncoreAge=50, PlayImpulse, PointX, PointY;
        internal int Encores;
        internal double BubbleEnd=.707, LightAt=.61;
        internal bool LongPress, FromWake, ClockVisible, DragQuick;
        internal Frame FreezePose(){
            var image=(Frame)MemberwiseClone();
            image.Previous=null;image.Bursts=null;image.Transition=1;
            return image;
        }
        internal void Change(Pose prev,bool skip){
            if(skip)Previous=null;
            else {
                Previous=FreezePose();
                PreviousPose=prev;
            }
            Transition=skip?1:0;
        }
        internal static double Arch(double a,double start,double up,double down,double end) {
            return Fx.Smooth((a-start)/(up-start))*Fx.Smooth((end-a)/(end-down));
        }
    }

    // The shuffler exhausts the current pool before reusing it. A short shared
    // history also pushes away the last expression when the type of touch changes.
    internal sealed class Repertoire
    {
        sealed class Bag {
            internal readonly HashSet<int> Used=new HashSet<int>();
            internal int Last=-1;
        }
        readonly Dictionary<int,Bag> bags=new Dictionary<int,Bag>();
        readonly List<int> recent=new List<int>();
        readonly Random random;
        internal Repertoire(Random r){random=r;}
        internal int Pick<T>(int id,T[] choices,Func<T,int> map,Func<T,double> score=null){
            if(choices==null || choices.Length==0)throw new InvalidOperationException("Empty motion list");
            Bag bag;
            if(!bags.TryGetValue(id,out bag))bags[id]=bag=new Bag();
            bool all=true;
            for(int j=0;j<choices.Length;j++)if(!bag.Used.Contains(map(choices[j]))){all=false;break;}
            if(all)bag.Used.Clear();
            int best=-1;
            double high=double.NegativeInfinity;
            for(int k=0;k<choices.Length;k++){
                int value=map(choices[k]);
                if(bag.Used.Contains(value))continue;
                double rate=random.NextDouble()+(score==null?0:score(choices[k]));
                int ago=recent.IndexOf(value);
                if(ago==0)rate-=30;
                else if(ago>0){
                    int boundary=Math.Min(4,(choices.Length+1)/2);
                    rate-=ago<boundary-1?(boundary-ago)*3.8:1.35*(1.0-ago/7.0);
                }
                if(bag.Last==value)rate-=12;
                if(rate>high){best=k;high=rate;}
            }
            if(best<0)best=0;
            int chosen=map(choices[best]);
            // If the last remaining item in this bag was just used for a different
            // interaction, defer it one turn rather than display it twice in a row.
            if(choices.Length>1&&recent.Count>0&&(chosen==recent[0]||chosen==bag.Last)){
                int swap=-1, oldest=-1;
                for(int n=0;n<choices.Length;n++){
                    int v=map(choices[n]);
                    if(v==recent[0]||v==bag.Last)continue;
                    int pos=recent.IndexOf(v);
                    if(pos==-1)pos=10+random.Next(5);
                    if(pos>oldest){swap=n;oldest=pos;}
                }
                if(swap>=0){best=swap;chosen=map(choices[best]);}
            }
            bag.Last=chosen;bag.Used.Add(chosen);Remember(chosen);
            return best;
        }
        internal Cue Next(int id,Cue[] list,Func<Cue,double> bonus=null){
            return list[Pick(id,list,delegate(Cue v){return (int)v;},bonus)];
        }
        internal Scene NextScene(int id,Scene[] list){
            return list[Pick(id,list,delegate(Scene v){return 200+(int)v;})];
        }
        internal Effect NextEffect(int id,Effect[] list){
            return list[Pick(id,list,delegate(Effect e){return 400+(int)e;})];
        }
        internal void Remember(int id){
            recent.Remove(id);recent.Insert(0,id);if(recent.Count>7)recent.RemoveAt(7);
        }
        internal string Recent(int basis,int limit){
            var saved=new List<string>(limit);
            foreach(int item in recent){
                if(saved.Count>=limit)break;
                if(item>basis)saved.Add((item-basis).ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            return String.Join(",",saved.ToArray());
        }
        internal void Recall(string saved,int basis,int max,Func<int,bool> allowed=null){
            if(String.IsNullOrEmpty(saved)||saved.Length>32)return;
            string[] ids=saved.Split(',');
            for(int n=ids.Length-1;n>=0;n--){
                int key;
                if(Int32.TryParse(ids[n],out key)&&key>0&&key<=max&&(allowed==null||allowed(key)))Remember(key+basis);
            }
        }
    }

    internal static class Moves
    {
        // Both lists are indexed directly by the persisted look ID.
        internal static readonly Cue[][] Idle={
            new[]{Cue.Look,Cue.Listen,Cue.Hum,Cue.Stretch,Cue.Bashful,Cue.Wink,Cue.Ponder,Cue.Wave,Cue.Yawn,Cue.Balance,Cue.Giggle,Cue.Curious,Cue.Doze,Cue.Surprise,Cue.Play,Cue.Nuzzle,Cue.Peek,Cue.Bounce,Cue.Catch,Cue.Shake},
            new Cue[0],
            new[]{Cue.Hum,Cue.Stretch,Cue.Wave,Cue.Listen,Cue.Look,Cue.Bashful,Cue.Wink,Cue.Ponder,Cue.Yawn,Cue.Balance,Cue.Giggle,Cue.Curious,Cue.Doze,Cue.Surprise,Cue.Play,Cue.Nuzzle,Cue.Peek,Cue.Encore,Cue.Shake,Cue.Catch}
        };
        internal static readonly Cue[] Focus={Cue.Busy,Cue.Think,Cue.Listen,Cue.Hum,Cue.Stretch,Cue.Yawn,Cue.Wink,Cue.Greet};
        internal static readonly Cue[] Paused={Cue.Pause,Cue.Yawn,Cue.Listen,Cue.Stretch,Cue.Think,Cue.Hum};
        internal static readonly Cue[] Sleep={Cue.Dream,Cue.Relax,Cue.Doze,Cue.Float,Cue.Snore,Cue.Flick};
        internal static readonly Cue[] Rhythm={Cue.Solo,Cue.Hop,Cue.Sway,Cue.Spin,Cue.Wave,Cue.Salute,Cue.Shine,Cue.Play,Cue.Encore};
        internal static readonly Cue[] Held={Cue.Float,Cue.Balance,Cue.Flick,Cue.Shake,Cue.Surprise,Cue.Dizzy};
        internal static readonly Cue[] Head={Cue.Nuzzle,Cue.Wink,Cue.Bashful,Cue.Giggle,Cue.Bounce,Cue.Play,Cue.Hum,Cue.Greet};
        internal static readonly Cue[] Face={Cue.Boop,Cue.Surprise,Cue.Wink,Cue.Bashful,Cue.Curious,Cue.Peek,Cue.Giggle,Cue.Wave};
        internal static readonly Cue[] Hair={Cue.Tug,Cue.Shake,Cue.Surprise,Cue.Catch,Cue.Tickle,Cue.Balance,Cue.Peek};
        internal static readonly Cue[] Feet={Cue.Bounce,Cue.Balance,Cue.Tickle,Cue.Play,Cue.Stretch,Cue.Encore,Cue.Dizzy};
        internal static readonly Cue[] Rub={Cue.Nuzzle,Cue.Giggle,Cue.Tickle,Cue.Bashful,Cue.Peek,Cue.Wink,Cue.Hum};
        internal static readonly Cue[] Hold={Cue.Nuzzle,Cue.Bashful,Cue.Doze,Cue.Giggle,Cue.Hum};
        internal static readonly Cue[] Hover={Cue.Curious,Cue.Ponder,Cue.Peek,Cue.Listen,Cue.Look,Cue.Wink};
        internal static readonly Cue[] Start={Cue.Greet,Cue.Wave,Cue.Wink,Cue.Bounce,Cue.Stretch,Cue.Play};
        internal static readonly Cue[] Drop={Cue.Land,Cue.Bounce,Cue.Balance,Cue.Surprise,Cue.Shake};
        internal static readonly Cue[] Spin={Cue.Dizzy,Cue.Shake,Cue.Surprise,Cue.Balance,Cue.Tickle};
        internal static readonly Cue[] StudyTouch={Cue.Wink,Cue.Nuzzle,Cue.Boop,Cue.Greet,Cue.Stretch,Cue.Hum};
        internal static readonly Cue[] PauseTouch={Cue.Yawn,Cue.Greet,Cue.Wink,Cue.Think,Cue.Nuzzle};
        internal static readonly Cue[] DanceTouch={Cue.Encore,Cue.Shine,Cue.Spin,Cue.Salute,Cue.Wave,Cue.Hop};
        internal static readonly Scene[][] Shorts={
            new[]{Scene.Leek,Scene.PaperBird,Scene.Comet,Scene.Bubbles,Scene.Cloud,Scene.Stage,Scene.Fireflies,Scene.Plane,Scene.Tea,Scene.Kitten,Scene.Sketch,Scene.Snapshot,Scene.Drizzle},
            new Scene[0],
            new[]{Scene.Hammock,Scene.Valentines,Scene.Figurine,Scene.Teeter,Scene.Folder,Scene.Cable,Scene.PaperBird,Scene.Stage,Scene.Comet,Scene.Bubbles,Scene.Cloud,Scene.Plane,Scene.Leek,Scene.Fireflies,Scene.Snapshot,Scene.Drizzle}
        };
        internal static bool IsShow(int id){return id>0&&Enum.IsDefined(typeof(Scene),id);}
        internal static bool AltBody(Scene s){return s>=Scene.Folder&&s<=Scene.Cable;}
        internal static bool Tailored(Scene s){return s>=Scene.Tea&&s<=Scene.Sketch;}
        internal static int Family(Cue c){
            switch(c){
                case Cue.Yawn:case Cue.Doze:case Cue.Relax:case Cue.Dream: case Cue.Snore:return 1;
                case Cue.Listen:case Cue.Hum:case Cue.Solo:case Cue.Encore:case Cue.Sway:return 2;
                case Cue.Peek:case Cue.Bashful:case Cue.Wink:case Cue.Giggle:case Cue.Nuzzle:return 3;
                case Cue.Look:case Cue.Curious:case Cue.Ponder:case Cue.Think:case Cue.Surprise:case Cue.Boop:return 4;
                case Cue.Wave:case Cue.Greet:case Cue.Salute:case Cue.Stretch:case Cue.Shine:return 5;
                case Cue.Balance:case Cue.Bounce:case Cue.Hop:case Cue.Spin:case Cue.Play:case Cue.Tickle:return 6;
                default:return 7;
            }
        }
        internal static double Seconds(Cue a){
            switch(a){
                case Cue.Look: return 2.2;
                case Cue.Listen: return 2.9;
                case Cue.Hum: return 3.9;
                case Cue.Stretch: return 2.7;
                case Cue.Ponder:case Cue.Think:return 3.1;
                case Cue.Wink:case Cue.Boop:return 1.22;
                case Cue.Wave:case Cue.Greet:return 2.34;
                case Cue.Yawn: return 3.36;
                case Cue.Doze:return 4.18;
                case Cue.Snore:case Cue.Dream:case Cue.Float:case Cue.Relax:return 4.5;
                case Cue.Surprise:return 1.55;
                case Cue.Dizzy:return 2.25;
                case Cue.Giggle:case Cue.Hop:case Cue.Shake:return 1.82;
                case Cue.Bounce:case Cue.Land:return 1.24;
                case Cue.Encore:case Cue.Play:return 2.75;
                case Cue.Wake:return 2.16;
                case Cue.Busy:return 4.24;
                case Cue.Tug:case Cue.Tickle:return 1.7;
                case Cue.Nuzzle:return 2.26;
                default:return 2.15;
            }
        }
    }
}
