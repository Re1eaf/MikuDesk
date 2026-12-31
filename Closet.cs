using System;
using System.Windows;
using System.Windows.Media;

namespace MikuDesk
{
    internal partial class Ui
    {
        internal const int OutfitSlots=8;
        internal const int OutfitPages=(Costumes.Count+OutfitSlots)/OutfitSlots;
        static string OutfitTitle(int look,int id){
            return look==0?PlushWardrobe.Title(id):Costumes.Title(id);
        }
        void WardrobeEntry(){
            int look=c.Pref.Look;
            Add("wardrobe",Looks[look]+" 衣橱 · "+OutfitTitle(look,look==0?c.Pref.PlushSkin:c.Pref.Skin),78,11,49,30);
            Box(78,13,49,26,10,Hot("wardrobe")?DarkHover:Button);
            Move(90,26);
            Path("M-2 -3.6 C-2.3 -6.8 2.6 -6.8 2.2 -3.8 Q2.1 -2.8 0 -1.7 V-.7 L6.7 3 Q7.7 4.5 6 4.5 H-6 Q-7.7 4.5 -6.7 3 L0 -.7",null,Mint,1.35);
            Pop();
            Text("衣橱",111,25.8,11.2,Paper,Bold);
        }
        void WardrobeTabs(){
            Box(43,11,126,30,11,Field);
            for(int i=0;i<CardLooks.Length;i++){
                int look=CardLooks[i];
                string key=look==0?"closetPlush":"closetNormal";
                double x=45+i*62;
                bool selected=c.WardrobeLook==look;
                Add(key,Looks[look]+" 衣橱 · "+((look==0?PlushWardrobe.Count:Costumes.Count)+1)+" 款",x,12,60,28);
                if(selected||Hot(key))Box(x,13,60,26,9,selected?Selected:Hover,selected?SelectedLine:null,1);
                Text(Looks[look],x+30,26.2,12,selected||Hot(key)?Lagoon:Secondary,selected?Bold:Normal);
            }
            Add("shuffleSkin","随机换一套"+Looks[c.WardrobeLook]+"装扮",174,11,60,30);
            Box(174,12,60,28,10,Hot("shuffleSkin")?DarkHover:Button);
            Move(188,26);
            Path("M-6 -4 H-4 C-1 -4 1 4 4 4 H6 M4 2 L6 4 L4 6 M-6 4 H-4 Q-2 4 -1 2 M1 -2 Q2 -4 4 -4 H6 M4 -6 L6 -4 L4 -2",null,Mint,1.45);
            Pop();Text("随机",214,26,11.8,Paper,Bold);
        }
        void DrawFigure(DrawingGroup figure,double x,double y,double width,double height){
            Rect r=figure.Bounds;
            if(r.IsEmpty||r.Height<=0||r.Width<=0)return;
            double scale=Math.Min(width/r.Width,height/r.Height);
            Move(x,y);Size(scale);Move(-r.X-r.Width/2,-r.Bottom);
            d.DrawDrawing(figure);Pop(3);
        }
        internal static string CardName(int id,string full){
            switch(id){
                case 7:return "苹果莓茶";
                case 11:return "琥珀耳机";
                case 12:return "提线小丑";
                case 13:return "千本樱";
                case 14:return "彩色拼贴";
                case 15:return "机械双角";
                case 16:return "荧光斜挎";
                case 17:return "菊冠巫女";
                case 18:return "海底水手";
                case 19:return "糖果毛衣";
                case 20:return "紫色法袍";
                case 33:return "夏日水手";
                case 35:return "格纹光环";
                case 36:return "珊瑚蝙蝠";
                case 37:return "黑白头巾";
                default:return full;
            }
        }
        void OutfitName(string name,double x,double y,double width,double size,Brush color,bool bold,double align=.5){
            var face=bold?Bold:Normal;
            var label=Run(name,size,color,face);
            if(label.Width>width)label=Run(name,size*width/label.Width,color,face);
            d.DrawText(label,new Point(x-label.Width*align,y-label.Height/2));
        }
        void Wardrobe(){
            int look=c.WardrobeLook,selected=c.CurrentOutfit;
            bool plush=look==0,other=look!=c.Pref.Look;
            int page=c.WardrobePage%c.WardrobePages,first=OutfitSlots*page;
            string hint=c.CanTryOn?(other?"悬停试穿，点击切换造型":"悬停试穿，点击穿上"):
                c.Clock.Active?"点击穿上，专注计时继续":other?"点击穿上并切换造型":"点击穿上这套";
            Text((c.WardrobeCount+1)+" 款  ·  "+hint,16,51,11,Secondary,Normal,0);
            for(int i=0;i<OutfitSlots&&first+i<=c.WardrobeCount;i++){
                int id=first+i;
                string key="wear"+id,name=OutfitTitle(look,id);
                bool on=id==selected,over=Hot(key);
                double x=15+(i%4)*63.25,y=63+(i/4)*74;
                Add(key,name,x,y,59.25,70);
                Box(x,y,59.25,70,10,on?Selected:over?Hover:Field,on?SelectedLine:null,1.2);
                var picture=plush?PlushWardrobe.Thumb(id):Costumes.Thumb(id);
                DrawFigure(picture,x+29.625,y+(plush?48:49)+(key==pressed?1:over?-1:0),plush?50:48,plush?40:45);
                if(on){Dot(x+50.5,y+8.75,5.5,Teal);Icon("check",x+50.5,y+8.75,8.7,Paper);}
                OutfitName(plush?name:CardName(id,name),x+29.625,y+59.4,54,10.6,on||over?Lagoon:Graphite,on);
            }
            string current=OutfitTitle(look,selected);
            Add("currentSkin","定位已选套装 · "+current,15,213,143,30);
            if(Hot("currentSkin"))Box(15,214,143,28,9,Ice);
            Dot(23,228,3,Teal);
            Text(other?"已选":"当前",32,228,11,Secondary,Normal,0);
            OutfitName(current,59,228,95,11.3,Lagoon,true,0);
            Small("previousSkin","上一页","back",175,228,16);
            Text((page+1)+" / "+c.WardrobePages,213,228,12,Secondary,Display);
            Small("nextSkin","下一页","forward",251,228,16);
        }
    }
}
