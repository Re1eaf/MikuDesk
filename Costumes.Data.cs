// ClassicHair39 ids, with seated lap and shin parts in the native PSD coordinates.
using System.Windows;
namespace MikuDesk
{
    internal static partial class Costumes
    {
        internal const int Count = 39;
        static readonly string[] CostumeNames = {
            "原版",
            "青葱经典",
            "薄荷融雪",
            "恋战心章",
            "余光消失",
            "我的王冠",
            "蔬菜汁派对",
            "苹果与莓果茶",
            "旧时刻表",
            "套娃节拍",
            "深海微光",
            "琥珀耳机与破洞长袜",
            "提线小丑与白面具",
            "千本樱军帽振袖",
            "彩色拼贴与对话发夹",
            "音箱少女与机械双角",
            "荧光黄边与斜挎小包",
            "菊冠与浅黄巫女服",
            "海底蓝水手服",
            "糖果粉露肩毛衣",
            "紫色法袍与莓红领结",
            "拼布与线轴",
            "蓝频共振",
            "绯红丝结",
            "幽影碎晶",
            "红白触角",
            "夜色天际线",
            "电音王冠",
            "黑白心箭",
            "沙色旅人",
            "火花准星",
            "铅笔排线",
            "黑白切面",
            "夏日蓝水手",
            "焦糖橘套装",
            "桃粉格纹与光环",
            "珊瑚粉与蝙蝠结",
            "黑白头巾与双线领",
            "匿名方框",
            "白衫青领带"
        };
        static readonly int[] Mask = {
            0, 514919, 514919, 514919, 383847, 514919, 514919, 514919, 379751, 510831, 514919, 514919, 514919, 383847, 514919, 514919, 514919, 514919, 514919, 514919, 514919, 514919, 514919, 514919, 514919, 514919, 514919, 514919, 514919, 383847, 514919, 514919, 514919, 514919, 248679, 514919, 514919, 514924, 510823, 514919
        };
        internal static string Title(int id) {
            return CostumeNames[id>=1 && id<=Count ? id : 0];
        }
        internal static int PartId(int id,string slot) {
            if(id<0 || id>Count) return 0;
            int part=(40+id)*1000;
            if(id==0 && slot!="legs" && slot!="hands" && slot!="neck" && slot!="face") return 0;
            switch(slot) {
                case "tailL": return (Mask[id] & 1) == 0 ? 0 : part+0;
                case "tailR": return (Mask[id] & 2) == 0 ? 0 : part+1;
                case "nape": return (Mask[id] & 4) == 0 ? 0 : part+2;
                case "back": return (Mask[id] & 8) == 0 ? 0 : part+3;
                case "legs": return id==0?1029:part+4;
                case "legL": return (Mask[id] & 32) == 0 ? 0 : part+5;
                case "legR": return (Mask[id] & 64) == 0 ? 0 : part+6;
                case "hands": return 40007;
                case "armL": return (Mask[id] & 256) == 0 ? 0 : part+8;
                case "armR": return (Mask[id] & 512) == 0 ? 0 : part+9;
                case "neck": return 40010;
                case "top": return (Mask[id] & 2048) == 0 ? 0 : part+11;
                case "extra": return (Mask[id] & 4096) == 0 ? 0 : part+12;
                case "face": return 40013;
                case "lockL": return (Mask[id] & 16384) == 0 ? 0 : part+14;
                case "lockR": return (Mask[id] & 32768) == 0 ? 0 : part+15;
                case "fringe": return (Mask[id] & 65536) == 0 ? 0 : part+16;
                case "sheen": return (Mask[id] & 131072) == 0 ? 0 : part+17;
                case "hat": return (Mask[id] & 262144) == 0 ? 0 : part+18;
                case "thumb": return part+19;
                default: return 0;
            }
        }
        internal static Point Pivot(int id,string slot) {
            switch(slot) {
                case "tailL": return new Point(449, 572);
                case "tailR": return new Point(696, 562);
                case "nape": case "hat": return new Point(570, 795);
                case "legL": return new Point(529, 1137);
                case "legR": return new Point(620, 1137);
                case "armL": return new Point(522, 841);
                case "armR": return new Point(629, 841);
                case "top": case "extra": case "back": return new Point(575, 1113);
                case "lockL": return new Point(475, 651);
                case "lockR": return new Point(675, 651);
                case "fringe": case "sheen": return new Point(566, 561);
                default: return new Point(570, 795);
            }
        }
    }
}
