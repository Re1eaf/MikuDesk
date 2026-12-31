using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;

namespace MikuDesk {
    // Compare fitted artwork to the supplied 01 pose rather than a standing
    // bounding box. A long skirt can conceal a joint that is correctly wired.
    internal static class SeatedLookCheck {
        static void Ensure(bool state,int skin,string detail){
            if(!state)throw new InvalidOperationException("Seated look "+skin+" "+detail);
        }
        static byte Alpha(int id,int x,int y){
            var p=Art.Get(id);var img=p.At(1.0);
            if(!p.Box.Contains(x+.5,y+.5))return 0;
            var px=new byte[4];
            img.CopyPixels(new Int32Rect(x-(int)p.Box.Left,y-(int)p.Box.Top,1,1),px,4,0);
            return px[3];
        }
        static void Visit(Drawing node,List<ImageSource> order){
            var image=node as ImageDrawing;
            if(image!=null){order.Add(image.ImageSource);return;}
            var group=node as DrawingGroup;
            if(group!=null)foreach(var child in group.Children)Visit(child,order);
        }
        static void Depth(int skin,Pose pose){
            var f=new Frame{Look=2,Plain=true,Skin=skin};
            var ink=new DrawingGroup();
            using(var dc=ink.Open())new ClassicRig(dc,1).Draw(pose,f);
            var order=new List<ImageSource>();Visit(ink,order);
            int previous=-1;
            foreach(var layer in new[]{"legs","top","legL","legR"}){
                var key=Costumes.PartId(skin,layer);
                int next=order.IndexOf(Art.Get(key).At(pose==Pose.Office?.222:.221));
                Ensure(next>previous,skin,pose+" knee hidden by "+layer);
                previous=next;
            }
        }
        internal static void Evaluate(){
            int most=0,checkedCount=0;
            for(int i=0;i<=Costumes.Count;i++){
                var hip=Costumes.PartId(i,"legs");
                Ensure(Alpha(hip,529,1137)>250&&Alpha(hip,620,1137)>250,i,"missing lap");
                if(i>0){Depth(i,Pose.Classic);Depth(i,Pose.Office);}
                foreach(int side in new[]{-1,1}){
                    int x=side<0?529:620,key=i==0?(side<0?1033:1037):Costumes.PartId(i,side<0?"legL":"legR");
                    int peak=1060;
                    while(peak<1137&&Alpha(key,x,peak)<128)peak++;
                    int diff=Math.Abs(peak-1090);most=Math.Max(most,diff);
                    Ensure(diff<7,i,"knee height "+peak);
                    Ensure(Alpha(key,x-36,peak+3)<85&&Alpha(key,x+36,peak+3)<85,i,"flat knee");
                    var img=Art.Get(key).At(1);
                    var line=new byte[4*(1456-1123)];
                    img.CopyPixels(new Int32Rect(x-(int)Art.Get(key).Box.Left,1123-(int)Art.Get(key).Box.Top,1,1456-1123),line,4,0);
                    for(int k=3;k<line.Length;k+=4)Ensure(line[k]>180,i,"gap between knee and shoe");
                    checkedCount++;
                }
            }
            Console.WriteLine("seated: {0} shins, largest knee height difference {1} source px, both normal and desk layers verified",checkedCount,most);
        }
    }
}
