using System;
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
        sealed class Probe{
            const int width=414,height=400,x0=207,y0=350;
            readonly byte[] pixel=new byte[width*height*4];
            readonly DrawingVisual drawing=new DrawingVisual();
            readonly RenderTargetBitmap target=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            int checkedCount,edges,empty,first,sharp,extremes;
            int lo=999,hi=-999,top=999,bottom=-999;
            readonly List<string> lines=new List<string>();
            readonly string name;
            readonly MomentCache[] last={new MomentCache(),new MomentCache(),new MomentCache()};
            sealed class MomentCache {internal double X,Y;internal string Name="";}
            internal Probe(string label){name=label;RenderOptions.SetBitmapScalingMode(drawing,BitmapScalingMode.HighQuality);}
            internal void FrameCheck(Companion c,string id,int pos,bool chip){
                if(checkedCount%200==0){
                    var pr=System.Diagnostics.Process.GetCurrentProcess();
                    File.AppendAllText("checks/"+name+"-memory.tsv",checkedCount+" "+id+" "+pos+" "+(pr.PrivateMemorySize64/1048576)+"MB\n");
                }
                try{
                using(var dc=drawing.RenderOpen()){
                    dc.PushTransform(new TranslateTransform(x0,y0));new Actor(dc,1).Paint(c.Pose,c.F);
                    if(chip)new Ui(dc).Chip(c,false);
                    dc.Pop();
                }
                var bmp=target;bmp.Clear();
                bmp.Render(drawing);bmp.CopyPixels(pixel,width*4,0);
                int l=width,r=-1,t=height,b=-1,visible=0,inside=0;
                double px=0,py=0,weight=0;
                for(int i=3;i<pixel.Length;i+=4){
                    byte a=pixel[i];if(a<9)continue;
                    int x=(i/4)%width,y=(i/4)/width;
                    if(x<l)l=x;if(x>r)r=x;if(y<t)t=y;if(y>b)b=y;
                    if(a>100&&x>24&&y>24&&x<width-24&&y<height-24){
                        visible++;
                        px+=x*a;py+=y*a;weight+=a;inside++;
                    }
                }
                l-=x0;r-=x0;t-=y0;b-=y0;
                lo=Math.Min(lo,l);hi=Math.Max(hi,r);top=Math.Min(top,t);bottom=Math.Max(bottom,b);
                bool cut=l<=-183||r>=182||t<=-326||b>=25;
                bool missing=visible<630;
                var p=last[c.Pref.Look];
                if(inside>150){
                    px/=weight;py/=weight;
                    if(p.Name==id&&pos>0&&Math.Abs(p.X-px)+Math.Abs(p.Y-py)>62){sharp++;if(sharp<18)lines.Add("jump? "+id+" frame "+pos);}
                    p.X=px;p.Y=py;p.Name=id;
                }
                if(cut)edges++;if(missing)empty++;
                if(l< -151||r>151||t< -300||b>15)extremes++;
                if(cut||missing){
                    if(first<100)lines.Add((cut?"cut ":"empty ")+id+" frame="+pos+" ["+l+","+t+".."+r+","+b+"] ink="+visible);
                    if(first<18)FilePng("checks/"+name+"-bad"+first+".png",bmp);
                    first++;
                }
                checkedCount++;
                }catch(Exception error){
                    File.WriteAllText("checks/"+name+"-error.txt",id+" "+pos+" "+c.F.Cue+" "+error.GetType().Name+" "+error.Message+" "+error.StackTrace);
                    throw;
                }
            }
            internal void Summary(){
                string line=String.Format("frames {0} edge {1} empty {2} jumps {3} envelope [{4}..{5}, {6}..{7}] near {8}",checkedCount,edges,empty,sharp,lo,hi,top,bottom,extremes);
                Console.WriteLine(line);lines.Insert(0,line);File.WriteAllLines("checks/"+name+"-edges.txt",lines.ToArray());if(edges+empty>0)Environment.ExitCode=1;
            }
        }
        static void Perimeter(string[] args){
            var q=new Probe(args[1]);
            int n=args.Length>2?Int32.Parse(args[2]):26;
            int variations=args.Length>3?Int32.Parse(args[3]):2;
            foreach(int look in new[]{0,2}){
                for(int v=0;v<variations;v++)
                    foreach(Scene sc in Moves.Shorts[look]){
                        int z=look*1003+v*132+(int)sc;
                        var c=NewPet(look,39000+z);c.Surprise(sc);
                        c.F.SceneSide=(v+(int)sc)%2==0?-1:1;c.F.SceneVariant=v%4;
                        if(v%2==1)c.Clock.Start(c.Now,12);
                        string id="type"+look+"-"+sc+"-"+v;
                        for(int k=0;k<n;k++){
                            Run(c,c.F.SceneDuration*(k==0?.28:1)/(double)n);
                            if(v%2==1&&(k==n/3||k==n/2))c.Tap(23,-120,Zone.Head);
                            q.FrameCheck(c,id,k,true);
                        }
                    }
                for(int v=0;v<variations;v++){
                    var actor=NewPet(look,4242+look*66+v);
                    for(int m=0;m<8;m++){
                        if(m==1)actor.StartFocus();
                        if(m==2)actor.Pause();
                        if(m==3){actor.StopFocus();actor.Rhythm();}
                        if(m==4){actor.Rhythm();actor.Nap();actor.F.Hat=v%2==1;}
                        if(m==5){actor.Wake();actor.BeginDrag(0,0);actor.F.DragKind=v%2+1;}
                        if(m==6){actor.Drop();actor.Celebrate();}
                        if(m==7){actor.Office();if(look==2&&v>0)actor.Wear(new[]{0,13,19,37}[v%4]);}
                        string id=look+"-"+actor.Pose+"-"+m+"-"+v;
                        for(int k=0;k<2*n;k++){
                            if(m<=3&&k%(n/4)==1)actor.Tap(62*(k%2==0?1:-1),-119,(Zone)((v+k)%6));
                            if(m==5){
                                actor.F.Swing=31*Math.Sin(k*6.28/n);actor.F.Lag=27*Math.Sin(k*6.28/n-1.23);
                                actor.F.DragSpeed=.95;
                                actor.F.GripScale=v%2==0?1:.64;
                            }
                            if(m==7){
                                if(k%18<9&&k%2==0)actor.KeyBeat(actor.Now);
                                if(k%18==10||k%18==11)actor.MouseBeat(actor.Now,(DeskButton)(1+(k/18)%3));
                            }
                            Run(actor,3.8/n,m==3?.87:0,.87,.23);
                            q.FrameCheck(actor,id,k,true);
                        }
                    }
                }
                Console.WriteLine("shape {0} done",look);
            }
            q.Summary();
        }
    }
}
