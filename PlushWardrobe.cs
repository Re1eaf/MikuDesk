using System;
using System.Windows;
using System.Windows.Media;

namespace MikuDesk
{
    // Every suit is registered in the original #12 joint space; no pose has a
    // separate flattened costume. Only the small wardrobe samples are stills.
    internal static class PlushWardrobe
    {
        internal const int Count=15;
        static readonly string[] names={
            "原版", "樱花垂耳", "薄荷黑猫", "蜂糖小熊", "竹叶团子",
            "雪铃白狐", "雨天小蛙", "深海小鲸", "草莓奶霜", "柠檬苏打",
            "焦糖布丁", "抹茶卷卷", "月亮晚安", "雪夜极光", "南瓜魔女", "像素节拍"
        };
        // Base hair, dip, top, secondary fabric, ribbon, embroidery, dark fabric.
        static readonly string[] colors={
            "",
            "FFB5CD F480AA FFF5EB E97E9C E54B7A FFD263 763D5E",
            "66DED0 27ADB3 344052 5C637A F77492 FFE38A 202538",
            "F6C56E E2914A C17B4B FBE1A5 FFAD34 FFF2CC 643D37",
            "92DFB2 40AE8F FDF9EC 38A184 E75053 FFE196 253B40",
            "EFF8FA A9DAE0 FFF2D7 BA2541 E3444A FFC952 633142",
            "8BD888 3EAD83 FFD263 F2A843 53B978 9CE8EC 234D50",
            "81D7F0 418DC9 396DB4 244582 FAEAD2 FFAA80 193568",
            "FF9DAD ED5F82 FFF5E6 F5798F E73A55 7BC68E 892C51",
            "74E6EB 3AB3D2 E3FFFE 298DB6 FFD94D 63DCAA 244B75",
            "FFD58F E79050 FFF1C4 BF6540 EA4755 FFD960 763D30",
            "BCD878 6BA665 FFF6DF 92B959 BA485A FFE09D 444C35",
            "B6AAEE 7572C6 6765AB 423F82 FFDB80 FFF3D1 333266",
            "C6F4FF 6DC7ED F8FCFF 86C5F2 3897D6 FFE19F 325383",
            "9269B5 56418C 493969 332B50 FF8B3B FFE381 282238",
            "29D4D6 1586B7 253148 535875 FA4C87 C6FE63 1A1D35"
        };
        static readonly PlushSuit[] rack=new PlushSuit[Count+1];
        static readonly DrawingGroup[] cards=new DrawingGroup[Count+1];
        internal static bool Valid(int id){return id>=0&&id<=Count;}
        internal static string Title(int id){return names[Valid(id)?id:0];}
        internal static PlushSuit Get(int id){
            if(id<=0||id>Count)return null;
            return rack[id]??(rack[id]=new PlushSuit(id,colors[id]));
        }
        internal static double Extra(int id){
            var suit=Get(id);
            return suit==null?0:suit.Extra;
        }
        internal static DrawingGroup Thumb(int id){
            if(!Valid(id))id=0;
            if(cards[id]!=null)return cards[id];
            var g=new DrawingGroup();
            using(var context=g.Open()){
                new PlushRig(context,.7).Draw(Pose.Seat,new Frame{Look=0,Plain=true,PlushSkin=id});
            }
            g.Freeze();
            return cards[id]=g;
        }
    }

    internal enum PlushLayer { TailL, TailR, Back, Outfit, Fringe, EarL, EarR, Hat, ClipL, ClipR, Trinket }
    internal sealed class PlushSuit
    {
        internal readonly int Id;
        internal readonly Brush Hair,Dip,Top,Second,Ribbon,Bead,Dark,InkColor,Glow,Shade,Trim;
        internal readonly double Extra;
        readonly DrawingGroup[] pieces=new DrawingGroup[(int)PlushLayer.Trinket+1];
        internal PlushSuit(int id,string palette){
            Id=id;
            string[] c=palette.Split(' ');
            Hair=Ink.ColorBrush("#"+c[0]);Dip=Ink.ColorBrush("#"+c[1]);
            Top=Ink.ColorBrush("#"+c[2]);Second=Ink.ColorBrush("#"+c[3]);
            Ribbon=Ink.ColorBrush("#"+c[4]);Bead=Ink.ColorBrush("#"+c[5]);Dark=Ink.ColorBrush("#"+c[6]);
            InkColor=Mix(Dark,Ink.ColorBrush("#10131E"),.8);
            Glow=Mix(Hair,Brushes.White,.6);Shade=Mix(Hair,Dip,.45);Trim=Mix(Top,Second,.42);
            double high=0;
            for(int i=0;i<pieces.Length;i++){
                var g=new DrawingGroup();
                using(var ctx=g.Open())new PlushPattern(ctx,this).Draw((PlushLayer)i);
                if(g.Children.Count==0)continue;
                g.Freeze();pieces[i]=g;
                if(i>=(int)PlushLayer.Fringe)high=Math.Max(high,-g.Bounds.Top);
            }
            Extra=Math.Ceiling(high*.342);
        }
        static Brush Mix(Brush a,Brush b,double t){
            Color ca=((SolidColorBrush)a).Color,cb=((SolidColorBrush)b).Color;
            var m=new SolidColorBrush(Color.FromRgb((byte)Fx.Mix(ca.R,cb.R,t),(byte)Fx.Mix(ca.G,cb.G,t),(byte)Fx.Mix(ca.B,cb.B,t)));
            m.Freeze();return m;
        }
        internal DrawingGroup Piece(PlushLayer layer){return pieces[(int)layer];}
    }

    // Registered, frozen WPF layers. The two hair hinges stay at PSD y=920.
    // The head ornaments use (567,690), the shirt uses (429,908) as its origin.
    internal sealed partial class PlushPattern : Ink
    {
        readonly PlushSuit p;
        int id {get{return p.Id;}}
        Brush I {get{return p.InkColor;}}
        Brush H {get{return p.Hair;}}
        Brush L {get{return p.Glow;}}
        Brush D {get{return p.Dip;}}
        Brush A {get{return p.Top;}}
        Brush B {get{return p.Second;}}
        Brush R {get{return p.Ribbon;}}
        Brush G {get{return p.Bead;}}
        Brush K {get{return p.Dark;}}
        static readonly Brush Milk=ColorBrush("#FFFBF2"),Pink=ColorBrush("#FFADAF"),Hand=ColorBrush("#FCF2EB"),
            CoralRed=ColorBrush("#ED4760"),Sun=ColorBrush("#FFDA70"),Moss=ColorBrush("#47AC79"),
            Leaf=ColorBrush("#92DA87"),Pool=ColorBrush("#A2EEEF"),Mist=ColorBrush("#DCEAF1"),
            Berry=ColorBrush("#AC3356"),Honey=ColorBrush("#F6A346");
        internal PlushPattern(DrawingContext ctx,PlushSuit palette):base(ctx){p=palette;}
        internal void Draw(PlushLayer layer){
            switch(layer){
                case PlushLayer.TailL: HairLength(true);break;
                case PlushLayer.TailR: HairLength(false);break;
                case PlushLayer.Back: Headset();break;
                case PlushLayer.Outfit: Outfit();break;
                case PlushLayer.Fringe: Fringe();break;
                case PlushLayer.EarL: Ears(true);break;
                case PlushLayer.EarR: Ears(false);break;
                case PlushLayer.Hat: Hat();break;
                case PlushLayer.ClipL: Clip(true);break;
                case PlushLayer.ClipR: Clip(false);break;
                case PlushLayer.Trinket: Trinket();break;
            }
        }
        void P(string shape,Brush color,double size=4.6){Path(shape,color,I,size);}
        void O(double x,double y,double rx,double ry,Brush b,double size=4.5){
            d.DrawEllipse(b,Stroke(I,size),new Point(x,y),rx,ry);
        }
        void ClipTo(string path){d.PushClip(Shape(path));}
        void Star(double x,double y,double size,Brush b,double rot=0,double line=0){
            Move(x,y);Turn(rot);Size(size/10);
            Path("M0 -10 Q1.3 -10 3.3 -3.6 L9.2 -3 Q11 -2.3 6.1 2.1 L6.9 8 Q6.8 10 0 6.4 Q-6.9 10 -6.9 8 L-6.1 2.1 Q-11 -2.3 -9.2 -3 L-3.3 -3.6 Q-1.4 -10 0 -10Z",b,line<=0?null:I,line*10/size);
            Pop(3);
        }
        void Heart(double x,double y,double size,Brush b,double rot=0,double line=0){
            Move(x,y);Turn(rot);Size(size/10);
            Path("M0 -4 C-6 -13 -15 -3 -7 4 Q-3 8 0 10 Q3 8 7 4 C15 -3 6 -13 0 -4Z",b,line<=0?null:I,line*10/size);
            Pop(3);
        }
        void Flower(double x,double y,double radius,Brush petals,Brush button,double angle=0,double line=3.5){
            Move(x,y);Turn(angle);Size(radius/26);
            Path("M-9 -11 Q-12 -25 -5 -26 L0 -23 L5 -26 Q12 -25 9 -11 Q23 -19 25 -10 L22 -6 L26 -2 Q25 5 13 5 Q25 18 14 22 L10 19 L7 24 Q-1 24 0 12 Q-4 26 -11 23 L-12 18 L-18 19 Q-24 14 -13 5 Q-27 5 -26 -3 L-21 -6 L-24 -12 Q-20 -18 -9 -11Z",petals,line==0?null:I,line*26/radius);
            Dot(0,0,6.7,button);Pop(3);
        }
        void Bow(double x,double y,double z,Brush loop,Brush knot,double angle=0){
            Move(x,y);Turn(angle);Size(z);
            P("M-2 -2 Q-23 -28 -34 -17 Q-43 3 -34 18 Q-28 24 -2 6 Q24 24 34 17 Q43 4 34 -17 Q25 -28 2 -2Z",loop,4);
            Line(-19,-4,-9,0,I,3);Line(19,-4,9,0,I,3);
            Box(-10,-10,20,21,7,knot,I,3.7);
            Pop(3);
        }
        void Bell(double x,double y,double r){
            Move(x,y);Size(r/16);
            Dot(0,0,16,Sun,I,3.6);Path("M-15 2 Q0 9 15 2",null,I,3.1);
            Dot(0,6,4.4,I);Line(0,7,0,14,I,3);Oval(-5,-7,4,2.8,Milk);Pop(2);
        }
        void Paw(double x,double y,double size,double rot,Brush b){
            Move(x,y);Turn(rot);Size(size/14);
            Oval(-10,-4,3.3,4.8,b);Oval(0,-9,3.9,5,b);Oval(10,-4,3.3,4.8,b);
            Path("M-9 8 Q-10 5 -4 1 Q0 -1 4 1 Q11 6 9 10 Q7 14 0 12 Q-10 14 -9 8Z",b);
            Pop(3);
        }
        void Moon(double x,double y,double size,Brush b,double angle=0,double line=3.5){
            Move(x,y);Turn(angle);Size(size/23);
            Path("M7 -22 C-8 -16 -9 7 14 8 Q21 8 23 5 C16 31 -23 28 -23 0 Q-23 -25 7 -22Z",b,line==0?null:I,line*23/size);
            Pop(3);
        }
        void Flake(double x,double y,double size,Brush col,double thickness){
            Move(x,y);Size(size/23);
            for(int i=0;i<6;i++){
                Turn(i*60);Path("M0 0 V-22 M-5 -16 L0 -11 L5 -16",null,col,23*thickness/size);Pop();
            }
            Pop(2);
        }
    }
}
