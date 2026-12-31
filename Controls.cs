using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace MikuDesk
{
    internal enum Page { Home, Settings, Focus, Help, Theater, Wardrobe, Updates }
    internal class Hit
    {
        internal string Id,Title;
        internal Rect Bounds;
        internal Hit(string id, string title,double x,double y,double w,double h){
            Id=id; Title=title;Bounds=new Rect(x,y,w,h);
        }
    }

    internal partial class Ui:Ink
    {
        internal const int W=280, H=254, Pad=18;
        internal const int Width=W+Pad*2, Height=H+Pad*2;
        static readonly Brush Selected=ColorBrush("#DDF8F4"), SelectedLine=ColorBrush("#4CD3C7"),
            Field=ColorBrush("#F4F8F9"), Button=ColorBrush("#15363F"), Hover=ColorBrush("#E8F3F4"),
            PaperLine=ColorBrush("#DEEBEC"),Track=ColorBrush("#D6E6E7"), Air=ColorBrush("#FAFDFE"),
            Alert=ColorBrush("#CE4361"),Warm=ColorBrush("#FFE9ED"),LightText=ColorBrush("#97BFC0"),
            ToggleOff=ColorBrush("#C9D8DA"),TimerFace=ColorBrush("#F015333C"),DarkHover=ColorBrush("#214A53");
        static readonly Brush[] Shadows=MakeShadows();
        static Brush[] MakeShadows(){
            var br=new Brush[16];
            for(int i=0;i<16;i++){
                var b=new SolidColorBrush(Color.FromArgb((byte)(1+Math.Round(6*Math.Pow((16-i)/16.0,2.2))),19,53,68));b.Freeze();br[i]=b;
            }return br;
        }
        // Saved preferences and the actor share these IDs. Display order is independent.
        internal static readonly string[] Looks={"FUFU",null,"普通"};
        static readonly int[] CardLooks={2,0};
        internal static readonly int[] Times={5,15,25,39,50};
        internal readonly List<Hit> Hits=new List<Hit>();
        string hot,focus,pressed;
        Companion c;
        internal Ui(DrawingContext dc):base(dc){}
        bool Hot(string key){return key==hot||key==focus;}
        void Add(string key,string name,double x,double y,double w,double h) {
            Hits.Add(new Hit(key,name,x,y,w,h));
        }
        internal void Icon(string key,double x,double y,double size,Brush b,double width=1.75) {
            Move(x,y);Size(size/24);Move(-12,-12);
            switch(key){
                case "x": Path("M6 6L18 18 M18 6L6 18",null,b,width+0.3);break;
                case "minus":Line(5,12,19,12,b,width+0.3);break;
                case "plus":Path("M5 12H19M12 5V19",null,b,width+0.3);break;
                case "forward":Path("M9.5 5L16.5 12L9.5 19",null,b,width+.5);break;
                case "back":Path("M14.5 5L7.5 12L14.5 19",null,b,width+0.5);break;
                case "check":Path("M4.7 12.2L9.7 17.1 19.4 6.8",null,b,width+1.1);break;
                case "gear":
                    Path("M9 2.9 L14.9 2.9 15.9 5.35 18.4 6.7 20.9 6.5 22.5 11.2 20.4 13.1 20 15.5 20.7 17.9 16.8 21.2 14.3 20 11.9 20.2 9.9 21.6 5.4 19.2 5.65 16.6 4.45 14.45 2.1 13.3 2.5 8.35 4.95 7.5 6.7 5.75 6.8 3.8 Z",null,b,width);
                    Dot(12,12,3.5,null,b,width);break;
                case "focus":Dot(12,13.5,8.05,null,b,width);Line(9.5,2.2,14.5,2.2,b,width);
                    Path("M12 9L12 13.5L15 15.25M18 7L19.7 5.3",null,b,width);break;
                case "office":
                    Box(2.2,3.7,19.6,13,2.2,null,b,width);
                    Path("M12 16.8V20.4 M7.7 20.4H16.3 M6.1 8L8.7 10.3 6.1 12.6 M11.5 12.5H15.8",null,b,width);
                    break;
                case "nap":Path("M 20.8,15.3 A 9.62,9.62 0 0 1 8.6,3.2 A 9.35,9.35 0 1 0 20.8,15.3Z",null,b,width);
                    Spark(16.8,6.6,3.6,b);break;
                case "wake":Dot(12,12,4.6,null,b,width);for(int i=0;i<8;i++){Turn(45*i,12,12);Line(12,2.1,12,4.2,b,width);Pop();}break;
                case "rhythm":Path("M 8.6,17.3 L8.6,6 20,3.6 20,15.1 M8.8 9L20 6.5",null,b,width);
                    Oval(5.9,17.55,3.55,2.8,b);Oval(17.25,15.45,3.55,2.8,b); break;
                case "play":Path("M6.6 4.7 Q6.6 2.9 8.6 4 L20.2 11 Q21.8 12 20.2 13 L8.6 20 Q6.6 21.1 6.6 19 Z",b); break;
                case "pause":Box(5,4,5,16,1.45,b);Box(14,4,5,16,1.45,b);break;
                case "stop":Box(4.4,4.4,15.2,15.2,2.6,b);break;
                case "help": Dot(12,12,9.1,null,b,width);Path("M9 9 C9.4 5.2 15.3 5.5 15.3 9.2 C15.3 11.7 12 11.7 12 14",null,b,width);Dot(12,17,1.08,b);break;
                case "exit": Path("M7 5.2 A8.8 8.8 0 1 0 17 5.2 M12 2.5V11",null,b,width+0.2);break;
                case "hide": Path("M2.25 12 Q12 -2.7 21.75 12 Q12 26.7 2.25 12Z M4 20 L20 4",null,b,width);
                    Dot(12,12,3,null,b,width);break;
                case "home":Box(2.5,4,19,14,2.5,null,b,width);Path("M8.7 21H15.3 M12 18V21 M13 10L17 14 M17 10.5V14H13.5",null,b,width);break;
            }
            Pop(3);
        }
        internal void Logo(double x,double y,double size=1) {
            Move(x,y);Size(size);
            WaveLogo(11,0,19,Teal);
            Text("MIKU",31,-.6,17,Graphite,Black,0);
            Turn(9,82,0);Text("01",88,.3,15.5,Teal,Display);Pop();
            Pop(2);
        }
        void Small(string button,string name,string icon,double x,double y,double size=18,double radius=15) {
            var over=Hot(button);
            Add(button,name,x-radius,y-15,2*radius,30);
            if(over)Box(x-radius+1,y-14,2*radius-2,28,9,button=="exit"?Warm:button==pressed?Ice:Hover);
            Icon(icon,x,y,size,over?(button=="exit"?Alert:Lagoon):Secondary);
        }
        internal void Panel(Companion state,Page page,string hover=null,string keyboard=null,string down=null) {
            c=state; hot=hover;focus=keyboard;pressed=down;
            for(int i=15;i>=0;i--) {
                double e=i*.87;
                Box(-e,-e+5,W+2*e,H+e*2,21+e,Shadows[i]);
            }
            Box(0,0,W,H,21,Paper,PaperLine,.8);
            if(page==Page.Home){
                Logo(13,26,.635);
                WardrobeEntry();
                Add("theater","挑一段演出 · 中键随机播放",130,11,56,30);
                Box(130,13,56,26,10,Hot("theater")?Selected:Ice);
                Move(141,26);Size(.83);Path("M -6 0 Q -1 -1 0 -7 Q 1 -1 6 0 Q 1 1 0 7 Q -1 1 -6 0Z",Teal);
                Dot(5.3,-5.25,1.6,Coral);Pop(2);
                Text("小剧场",165,25.8,11.1,Lagoon,Bold);
                Small("help","使用说明","help",200,26,18,12.5);
                Small("settings","桌面设置","gear",226,26,19,12.5);
                if(Updates!=null&&Updates.Release!=null)Dot(233,19,3.5,Red,Paper,1);
            }else{
                Small("back","返回","back",26,26,18);
                if(page==Page.Wardrobe)WardrobeTabs();
                else Text(page==Page.Focus?"专注计时":page==Page.Settings?"桌面设置":page==Page.Theater?"小剧场":page==Page.Updates?"更新与启动":"互动指南",48,26,14,Graphite,Bold,0);
            }
            Small("close","收起面板","x",252,26,18,page==Page.Home?12.5:15);
            switch(page){
                case Page.Home:Home();break;
                case Page.Focus:FocusPage();break;
                case Page.Settings:SettingsPage();break;
                case Page.Updates:UpdatePage();break;
                case Page.Help:Help();break;
                case Page.Theater:Theater();break;
                case Page.Wardrobe:Wardrobe();break;
            }
            if(focus!=null){
                var target=Hits.Find(delegate(Hit h){return h.Id==focus;});
                if(target!=null){
                    var r=target.Bounds;
                    bool card=focus=="look2"||focus=="look0";
                    if(card)r.Inflate(2,2);
                    Box(r.X,r.Y,r.Width,r.Height,card?15:8,null,Teal,1.5);
                }
            }
        }
        void Home(){
            for(int column=0;column<CardLooks.Length;column++){
                int look=CardLooks[column];
                string key="look"+look;
                double x=16+128*column,center=x+60;
                bool on=c.Pref.Look==look,over=Hot(key);
                string title=Looks[look];
                if(look==0)title+=" · "+PlushWardrobe.Title(c.Pref.PlushSkin);
                else if(c.Mode==Activity.Idle||c.Mode==Activity.Office)title+=" · "+Costumes.Title(c.Pref.Skin);
                Add(key,title,x,51,120,94);
                Box(x,51,120,94,13,on?Selected:over?Hover:Field,on?SelectedLine:null,1.3);
                double baseY=118+(pressed==key?1:over?-2:0);
                DrawFigure(Sample(column,over),center,baseY,98,60);
                if(on){Dot(x+106,65,7.3,Teal);Icon("check",x+106,65,10.5,Paper);}
                Text(Looks[look],center,131,12,on||over?Lagoon:Secondary,on?Bold:Normal);
            }
            ModeButton("focus",c.Clock.Active?c.Clock.Label:"专注",c.Clock.Active,16,57);
            ModeButton("office",c.Mode==Activity.Office?"下班":"办公",c.Mode==Activity.Office,77,57);
            ModeButton("rhythm",c.Mode==Activity.Rhythm?"停止":"律动",c.Mode==Activity.Rhythm,138,61);
            ModeButton("nap",c.Mode==Activity.Nap?"唤醒":"小憩",c.Mode==Activity.Nap,203,61);
            Line(18,201.5,262,201.5,Edge,1);
            Small("minus","缩小","minus",27,226,16);
            Small("plus","放大","plus",163,226,16);
            Add("slider","拖动调节大小",44,210,102,32);
            double z=(c.Pref.Percent-55)/125.0,knob=46+z*98;
            Box(46,224,98,4,2,Track);
            Box(46,224,knob-46,4,2,Teal);
            Dot(knob,226,Hot("slider")?7:6,Paper,Teal,2.4);
            Add("resetZoom","恢复默认大小",180,211,45,30);
            Text(c.Pref.Percent+"%",200,226.6,13,Hot("resetZoom")?Teal:Graphite,Display);
            Line(230,218,230,234,Edge,1);
            Small("exit","退出桌宠","exit",252,226,18);
        }
        // Keep just the current stills for each card. A wardrobe change only invalidates
        // the dressed preview, and the static menu needn't redraw both rigs each frame.
        sealed class CardStill {
            internal Pose Role;
            internal int Skin;
            internal bool Paused,Hat;
            internal DrawingGroup Picture;
        }
        static readonly CardStill[,] samples=new CardStill[CardLooks.Length,2];
        DrawingGroup Sample(int column,bool over){
            int look=CardLooks[column];
            if(look==2&&c.Mode==Activity.Idle)return Costumes.Thumb(c.Pref.Skin);
            Pose role=c.Mode==Activity.Office?Pose.Office:c.Mode==Activity.Rhythm?Pose.Dance:
                c.Mode==Activity.Focus?Pose.Focus:c.Mode==Activity.Nap?Pose.Sleep:(Pose)look;
            int skin=look==0?c.Pref.PlushSkin:role==Pose.Office?c.Pref.Skin:0;
            bool paused=role==Pose.Focus&&c.Clock.Paused,hat=role==Pose.Sleep&&c.F.Hat;
            int slot=over&&role!=Pose.Office?1:0;
            var still=samples[column,slot];
            if(still!=null&&still.Role==role&&still.Skin==skin&&still.Paused==paused&&still.Hat==hat)
                return still.Picture;
            var drawing=new DrawingGroup();
            var f=new Frame{Look=look,Skin=look==2?skin:0,PlushSkin=look==0?skin:0,Time=.6,Flow=1.2,Breath=.32,Paused=paused,Hat=hat,
                Beat=.85,BeatHit=.52,Energy=.68,U=.37,W=slot*.84,Side=1,Power=1,
                Cue=slot==0?Cue.None:role==Pose.Sleep?Cue.Dream:role==Pose.Focus?Cue.Think:role==Pose.Dance?Cue.Sway:Cue.Wink};
            using(var dc=drawing.Open())new Actor(dc,.5).Paint(role,f);
            if(drawing.CanFreeze)drawing.Freeze();
            samples[column,slot]=new CardStill{Role=role,Skin=skin,Paused=paused,Hat=hat,Picture=drawing};
            return drawing;
        }
        const string OfficeInfo="办公跟随打字和点击，不记录输入";
        void ModeButton(string key,string text,bool on,double x,double width){
            var color=on?Paper:(Hot(key)?Lagoon:Graphite);
            bool timer=key=="focus"&&on;
            bool unavailable=key=="office"&&on&&c.InputWarning!=null;
            string title=key=="office"?(unavailable?c.InputWarning:on?"下班后停止响应":"收起面板后开始响应")+"\n"+OfficeInfo+"\n鼠标左键亮青色，右键亮粉色，中键亮黄色":text;
            Add(key,title,x,155,width,34);
            Box(x,155,width,34,10,on?Button:Hot(key)?Ice:Paper,on||Hot(key)?null:Edge,1);
            double icon=timer?13.5:16,gap=timer?2:3;
            var label=Run(text,timer?12.2:11.8,color,timer?Display:Bold);
            double left=x+(width-icon-gap-label.Width)*.5;
            Icon(on&&key=="nap"?"wake":key,left+icon/2,172,icon,on?Mint:Teal,1.9);
            d.DrawText(label,new Point(left+icon+gap,172-label.Height/2));
            if(unavailable)Dot(x+width-5.8,161,2.6,Coral);
        }
        void Option(int i,string key,string label,bool on,string tooltip=null) {
            double y=57+i*29;
            Add(key,tooltip??label,15,y-14,250,28);
            if(Hot(key))Box(14,y-14,252,28,9,Field);
            Text(label,22,y,12.7,Graphite,Normal,0);
            Box(222,y-10,36,20,10,on?Teal:ToggleOff);
            Dot(on?248:232,y,7.3,Paper);
        }
        void Footer(double x,double w,string key,string label,string icon) {
            Add(key,label,x,208,w,33);
            Brush color=key=="exit"?Alert:Hot(key)?Lagoon:Secondary;
            if(Hot(key))Box(x,208,w,33,9,key=="exit"?Warm:Ice);
            Icon(icon,x+w/2-16,224.5,16,color);
            Text(label,x+w/2+10,224.5,12.5,color,Bold);
        }
        void SettingsPage() {
            UpdateEntry();
            Option(0,"top","始终置顶",c.Pref.OnTop);
            Option(1,"full","同屏全屏时隐藏",c.Pref.HideFull);
            Option(2,"idle","空闲 10 分钟后小憩",c.Pref.IdleNap);
            Option(3,"through","鼠标穿透 · 从托盘恢复",c.Through);
            Text("活跃度",22,181,12.7,Graphite,Normal,0);
            Box(92,166,168,30,10,Field);
            string[] levels={"安静","自然","活泼"};
            for(int i=0;i<3;i++){
                string k="level"+i;
                double x=93+i*55;
                bool on=c.Pref.Life==i;
                Add(k,levels[i],x,166,55,30);
                if(on||Hot(k))Box(x+1,168,53,26,8,on?Selected:Hover,on?SelectedLine:null,.95);
                Text(levels[i],x+27.5,181.1,11.9,on?Lagoon:Secondary,on?Bold:Normal);
            }
            Line(18,204.5,262,204.5,Edge,1);
            Footer(14,80,"home","归位","home"); Footer(100,80,"hide","隐藏","hide"); Footer(186,80,"exit","退出","exit");
        }
        void Help() {
            string[] k={"点额头、脸、发梢或脚","摸头 / 长按","双击 / 滚轮","拖动 / 轻晃","按鼠标中键","右键 / 托盘"};
            string[] v={"不同回应","亲近一下","换造型 / 缩放","拎起来","随机小剧场","打开面板 / 找回"};
            for(int i=0;i<6;i++){
                double y=55+23*i;
                Text(k[i],22,y,12.5,Graphite,Bold,0);Text(v[i],258,y,12.5,Secondary,Normal,1);
            }
            Box(16,190,248,51,10,Field);
            Icon("office",32,205,15,Teal);
            Text(OfficeInfo,46,205,11,Lagoon,Normal,0);
            Icon("rhythm",32,226,15,Teal);
            Text("律动跟随扬声器音量，不录音",46,226,11,Lagoon,Normal,0);
        }
        void ActionButton(string id,string icon,string label,double x,double w,bool dark){
            Add(id,label,x,195,w,42);
            Box(x,195,w,42,13,dark?Hot(id)?DarkHover:Button:Hot(id)?Hover:Field);
            double half=label.Length*6.7;
            Icon(icon,x+w/2-half-4,216,16,dark?Mint:Secondary);
            Text(label,x+w/2+11,216,13.2,dark?Paper:Graphite,Bold);
        }
        void FocusPage(){
            bool active=c.Clock.Active;
            string digits=active?c.Clock.Label:String.Format("{0:00}:00",c.Pref.Minutes);
            if(!active){
                Small("shorter","减少一分钟","minus",40,92,19);
                Small("longer","增加一分钟","plus",240,92,19);
            }
            Text(digits,140,94,45,Graphite,Display);
            if(active){
                Box(33,135,214,5,2.5,Track);
                Box(33,135,Math.Max(5,214*c.Clock.Progress),5,2.5,Teal);
                if(c.Mode!=Activity.Focus){
                    Add("showFocus","回到专注造型",48,147,184,34);
                    Box(51,149,178,30,10,Hot("showFocus")?Selected:Ice);
                    Text("回到专注造型",140,164,12.3,Lagoon,Bold);
                }else Text(c.Clock.Paused?"已暂停":"已专注 "+(int)((c.Clock.Total-c.Clock.Left)/60)+" 分钟",140,164,12.3,Lagoon,Bold);
                ActionButton("cancel","stop","结束",16,95,false);
                ActionButton("pause",c.Clock.Paused?"play":"pause",c.Clock.Paused?"继续":"暂停",121,143,true);
            }else{
                for(int i=0;i<5;i++){
                    double x=16+51*i;bool on=c.Pref.Minutes==Times[i];string key="time"+i;
                    Add(key,Times[i]+" 分钟",x,138,44,30);
                    Box(x,138,44,30,9,on?Ice:Hot(key)?Hover:Field,on?SelectedLine:null);
                    Text(Times[i]+"′",x+22,153.7,14,on?Lagoon:Secondary,Display);
                }
                ActionButton("start","play","开始专注",16,248,true);
            }
        }

        internal static double ChipY(Companion state,Frame frame=null){
            if(frame==null)frame=state.F;
            double y=-Actor.ChipHeight(state.DressedPose(frame),frame)-26;
            if(state.Clock.Active&&frame.Scene!=Scene.None)y=Fx.Mix(y,-298,Fx.Smooth(frame.SceneGain*1.3));
            return Math.Max(y,19-frame.RangeY/state.FitFor(frame));
        }
        internal static bool InTimer(Companion state, Point local){
            return state.Clock.Active&&!state.Holding&&Math.Abs(local.X)<=54 && Math.Abs(local.Y-ChipY(state))<=15;
        }
        internal void Chip(Companion state,bool hover,Frame frame=null) {
            if(state.Holding)return;
            if(frame==null)frame=state.F;
            double y=ChipY(state,frame);
            if(state.Clock.Active){
                var clock=state.Clock;
                Box(-54,y-14,108,28,14,hover?DarkHover:TimerFace);
                WaveLogo(-37,y,12,clock.Paused?LightText:Mint,clock.Paused?0:state.Now*4.8);
                Text(clock.Label,0,y+.45,15,Paper,Display);
                Icon(clock.Paused?"play":"pause",37,y,13,clock.Paused?Mint:Paper);
                y-=36;
            }
            if(state.HasCaption&&y>=Math.Max(-307,17-frame.RangeY/state.FitFor(frame))){
                var msg=Run(state.Caption,12.3,Graphite,Bold);
                double w=msg.Width+30;
                Alpha(state.CaptionAlpha);Move(0,y-3*(1-state.CaptionAlpha));
                Box(-w/2,-14,w,30,15,Shadows[0]);
                Box(-w/2,-15,w,29,14.5,Paper,PaperLine,.9);
                d.DrawText(msg,new Point(-msg.Width*.5,-msg.Height*.5-.5));
                Pop(2);
            }
        }
    }
}
