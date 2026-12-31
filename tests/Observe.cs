using System;
using System.Diagnostics;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace MikuDesk
{
    internal partial class Studio
    {
        sealed class FlowStat {
            internal int gestures,near,back3,same,adjacent,gap=1000000;
            internal int nscene,repeatScene,shortest=999,nearScene,nearFam,shortBack;
            internal double maxQuiet,quiet,occupied;
            internal Dictionary<Cue,int> types=new Dictionary<Cue,int>();
            internal Dictionary<Scene,int> shorts=new Dictionary<Scene,int>();
            internal Dictionary<Cue,int> saved=new Dictionary<Cue,int>();
            internal Dictionary<Scene,int> seen=new Dictionary<Scene,int>();
            internal Dictionary<int,int> variants=new Dictionary<int,int>();
            internal HashSet<int> reads=new HashSet<int>();
            internal int family=-1,previous=-1;
            int last=-1,twins=-1;
            internal void Act(Frame f){
                int symbolic=(int)f.Cue;
                if(saved.ContainsKey(f.Cue)){
                    int d=gestures-saved[f.Cue];
                    if(d==1)near++;if(d<=3)back3++;
                    gap=Math.Min(gap,d);
                }
                int k=symbolic*8+f.Variation*2+(f.Side>0?1:0);
                if(variants.ContainsKey(k)&&gestures-variants[k]<=8)same++;
                variants[k]=gestures;
                int fam=Moves.Family(f.Cue);
                if(fam==family)nearFam++;
                family=fam;
                if(previous>=0){int next=previous*100+symbolic;if(reads.Contains(next))adjacent++;reads.Add(next);}
                saved[f.Cue]=gestures++;previous=symbolic;
                if(!types.ContainsKey(f.Cue))types.Add(f.Cue,0);
                types[f.Cue]++;
            }
            internal void SceneChange(Frame f){
                if(seen.ContainsKey(f.Scene)){
                    int a=nscene-seen[f.Scene];shortest=Math.Min(shortest,a);
                    if(a<=1)repeatScene++;if(a<=3)nearScene++;
                }
                seen[f.Scene]=nscene++;
                int seq=2000*(int)f.Scene+f.SceneVariant*2+(f.SceneSide>0?1:0);
                if(last==seq||twins==seq)shortBack++;twins=last;last=seq;
                if(!shorts.ContainsKey(f.Scene))shorts.Add(f.Scene,0);shorts[f.Scene]++;
            }
            internal string Print(string title,double duration){
                return String.Format("{0,-16} acts {1,4} unique {2,2} again {3,3} back3 {4,4} min {5,2} exact8 {6,3} sameFamily {7,4} pairs {8,3} shorts {9,3}/{10,2} adjacent {11} next3 {12,2} min {13,2} moving {14,3:0}% rest {15,4:0.0}s",
                    title,gestures,types.Count,near,back3,Math.Min(gap,99),same,nearFam,reads.Count,nscene,shorts.Count,repeatScene,nearScene,Math.Min(shortest,99),100*occupied/duration,maxQuiet);
            }
        }
        static void Observation(string[] args) {
            string label=args.Length>1?args[1]:"first";
            var report=new List<string>();
            int errors=0,events=0,scenes=0,doubles=0;
            int duration=args.Length>2?Int32.Parse(args[2]):7200;
            int count=0,react=0;
            int[][] modes={new[]{0,0},new[]{0,1},new[]{0,2},new[]{1,1},new[]{2,1},new[]{3,1},new[]{4,1},new[]{5,1},new[]{6,1}};
            var sw=Stopwatch.StartNew();
            foreach(int look in new[]{0,2})foreach(int[] m in modes){
                var c=new Companion(new Preferences{Look=look,Life=m[1],Minutes=99,IdleNap=false},454+look*43+m[0]*17+m[1]*141);
                var stats=new FlowStat();
                switch(m[0]){
                    case 1:case 2:c.StartFocus();c.Clock.Start(0,650);if(m[0]==2)c.Pause();break;
                    case 3:c.Rhythm();break;
                    case 4:c.Nap();break;
                    case 5:c.BeginDrag(0,0);break;
                    case 6:c.Office();break;
                }
                double dt=1.0/20;
                int prev=0,shows=0;
                for(int k=0;k<duration*20;k++){
                    double t=(k+1)*dt;
                    double x=.7*Math.Sin(t*1.6),y=.49*Math.Sin(t*.42);
                    if(c.Holding)c.Travel(40*x,40*y,dt,1.15);
                    else c.Observe(t,600*x+990,y*40,720,false);
                    if(m[0]==6){
                        if(k%307<48&&k%3==0)c.KeyBeat(t);
                        if(k%307>=60&&k%307<80)c.PointerBeat(t,24*x,12*y,false);
                        if(k%307==82||k%307==83||k%307==142)c.MouseBeat(t,(DeskButton)(1+(k/307)%3));
                        var w=c.F.Work;
                        if(double.IsNaN(w.Click+w.Typing+w.Mouse+w.ClickWave)||w.Click<0||w.Click>1||w.Mouse<0||w.Mouse>1.001)errors++;
                    }
                    c.Tick(t,dt,x,y,m[0]==3?.14+Math.Max(0,Math.Cos(t*11))*.82:0,0,true);
                    if(c.Life.ActivityCount!=prev){
                        stats.Act(c.F);
                        prev=c.Life.ActivityCount;
                    }
                    if(c.Life.SceneCount!=shows){
                        stats.SceneChange(c.F);shows=c.Life.SceneCount;
                    }
                    if(c.F.Scene!=Scene.None||c.F.Cue!=Cue.None){stats.occupied+=dt;stats.quiet=0;}
                    else{stats.quiet+=dt;stats.maxQuiet=Math.Max(stats.maxQuiet,stats.quiet);}
                    if(Double.IsNaN(c.F.X+c.F.Y+c.F.W+c.F.Hair+c.F.Power+c.F.Energy+c.F.Blink+c.F.Swing))errors++;
                    count++;
                }
                string name=look+"-"+(m[0]==0?"Idle-"+m[1]:m[0]==2?"Pause":c.Pose.ToString());
                report.Add(stats.Print(name,duration));
                if(stats.near>0||stats.repeatScene>0)errors++;
                events+=stats.gestures;scenes+=stats.nscene;doubles+=stats.near;
            }
            foreach(int look in new[]{0,2}){
                foreach(var zone in new[]{Zone.Head,Zone.Hair,Zone.Face,Zone.Foot,Zone.Rub,Zone.Hold,Zone.Hover,Zone.Shake}){
                    var c=NewPet(look,2179+look*11+(int)zone);
                    var stat=new FlowStat();
                    for(int i=0;i<128;i++){
                        c.Life.Contact(zone,c.Pose,-.92,.81,c.Now);
                        Run(c,.25);if(c.Life.Waiting)errors++;
                        stat.Act(c.F);react++;
                        if(zone==Zone.Hold){Run(c,1);c.Life.EndHold(c.Now);}
                        Run(c,1.15);
                    }
                    report.Add(stat.Print(look+"-"+zone,1));
                    if(stat.near>0)errors++;
                }
                var pet=NewPet(look,2168);
                var sb=new FlowStat();
                for(int i=0;i<256;i++){
                    pet.Surprise();sb.SceneChange(pet.F);Run(pet,.96);
                }
                report.Add(sb.Print(look+"-Theater",1));
                if(sb.repeatScene>0)errors++;
            }
            report.Add(String.Format("summary ticks={0}, hours={1:0.0}, events={2}, immediate={3}, scenes={4}, responses={5}, warnings={6}, elapsed={7:0.000}s",count,count/72000.0,events,doubles,scenes,react,errors,sw.Elapsed.TotalSeconds));
            File.WriteAllLines("checks/observe-"+label+".txt",report.ToArray());
            Console.WriteLine(String.Join("\n",report.ToArray()));
            if(errors>0)Environment.ExitCode=1;
        }
    }
}
