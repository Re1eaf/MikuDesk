using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
namespace MikuDesk
{
    internal partial class Ui
    {
        static readonly Scene[] General={Scene.Bubbles,Scene.Comet,Scene.Leek,Scene.Cloud,Scene.Stage,Scene.PaperBird,Scene.Drizzle,Scene.Fireflies,Scene.Snapshot,Scene.Plane};
        static readonly Scene[] FufuShows={Scene.Kitten,Scene.Tea,Scene.Sketch};
        static readonly Scene[] RegularShows={Scene.Hammock,Scene.Folder,Scene.Cable,Scene.Valentines,Scene.Teeter,Scene.Figurine};
        static Scene[] Features(int look){return look==0?FufuShows:RegularShows;}
        // Empty slots preserve the numeric scene IDs used in saved encores.
        static readonly string[] titles={"","大葱舞","追流星","纸飞机","泡泡","云朵床","追蝴蝶","小舞台","萤火虫",
            "文件夹","手办","摇摇椅","比心","平衡术","荡电线","暖手茶","抱小猫","涂鸦",null,null,null,"拍立得","太阳雨"};
        static readonly double[] progress={0,.38,.388,.18,.51,.47,.66,.404,.54,.48,.46,.37,.56,.385,.37,.47,.54,.76,0,0,0,.852,.72};
        static readonly Dictionary<int,DrawingGroup> programs=new Dictionary<int,DrawingGroup>();
        static int ShowTotal(int look){return Features(look).Length+General.Length;}
        internal static bool HasShow(int look,Scene scene){
            return Array.IndexOf(General,scene)>=0||Array.IndexOf(Features(look),scene)>=0;
        }
        internal static int ShowSheets(int look){return (ShowTotal(look)+7)/8;}
        internal static Scene TitleAt(int n,int look){
            var collection=Features(look);
            return n<collection.Length?collection[n]:General[n-collection.Length];
        }
        // Retain only the last outfit per scene. Browsing every costume
        // must not leave hundreds of performances in the panel's cache.
        static readonly Dictionary<int,int> stageOutfits=new Dictionary<int,int>();
        DrawingGroup Still(int look,Scene act){
            int outfit=look==0?c.Pref.PlushSkin:Moves.AltBody(act)?0:c.Pref.Skin;
            int key=100*look+(int)act;
            DrawingGroup pic;
            if(programs.TryGetValue(key,out pic)&&stageOutfits[key]==outfit)return pic;
            pic=new DrawingGroup();
            var pose=new Frame{Look=look,Skin=look==2?outfit:0,PlushSkin=look==0?outfit:0,SceneVariant=act==Scene.Snapshot?0:1,SceneSide=1,Scene=act,Flow=2.1,Time=1.42,Breath=.53,
                Side=1,Power=1,SceneDuration=Scenes.Length(act),Energy=.57,Beat=.98};
            Scenes.Animate(pose,progress[(int)act]);
            using(var dc=pic.Open()){
                new Actor(dc,.395).Paint((Pose)look,pose);
            }
            if(pic.CanFreeze)pic.Freeze();
            programs[key]=pic;stageOutfits[key]=outfit;return pic;
        }
        void Theater(){
            int look=c.Pref.Look,page=c.ShowPage%ShowSheets(look),offset=8*page;
            Text(Looks[look],113,26.5,11.3,Secondary,Normal);
            Add("shuffle","随机播放",154,11,78,30);
            Box(155,12,76,28,10,Hot("shuffle")?DarkHover:Button);
            Icon("play",170,26,13,Mint);
            Text("随机",202,26.5,12.1,Paper,Bold);
            int count=Math.Min(8,ShowTotal(look)-offset);
            for(int i=0;i<count;i++){
                double x=15+(i%4)*63.25,y=47+(i/4)*81;
                var act=TitleAt(i+offset,look);string k="scene"+(int)act;
                bool over=Hot(k);
                Add(k,titles[(int)act],x,y,59.25,76);
                Box(x,y,59.25,76,11,over?Selected:Field,over?SelectedLine:null,1.1);
                if(i+offset<Features(look).Length)Dot(x+7.5,y+8,2.1,Teal);
                double z=act==Scene.Snapshot?.185:act==Scene.Drizzle?.181:
                    act==Scene.Comet||act==Scene.Cable||act==Scene.Teeter?.188:act==Scene.Hammock?.21:
                    look==0?.233:.214;
                d.PushClip(new RectangleGeometry(new Rect(x+1,y+1,57.25,56),10,10));
                var still=Still(look,act);
                Rect area=still.Bounds;
                if((look==0?c.Pref.PlushSkin:c.Pref.Skin)>0&&!area.IsEmpty){
                    z=Math.Min(z,Math.Min(26/Math.Max(1,Math.Max(-area.Left,area.Right)),48/Math.Max(1,-area.Top)));
                }
                Move(x+29.6,y+53-(over?1.35:0));Size(z);d.DrawDrawing(still);Pop(3);
                Text(titles[(int)act],x+29.5,y+64.7,11.6,over?Lagoon:Graphite,over?Bold:Normal);
            }
            Dot(23,227,2.35,Teal);Text("造型专属",32,227,11.5,Secondary,Normal,0);
            Small("previousShows","上一页","back",175,226,16);
            Text((page+1)+" / "+ShowSheets(look),213,226,12,Secondary,Display);
            Small("nextShows","下一页","forward",251,226,16);
        }
    }
}
