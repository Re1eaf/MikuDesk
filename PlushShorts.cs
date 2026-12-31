using System;
using System.Windows;
using System.Windows.Media;

namespace MikuDesk
{
    // Props, hands and the doll all use the unscaled coordinates of the shirt.
    // The prop is drawn between the upper arms and the mitten ends of the sleeves.
    internal sealed class PlushShorts : Ink, PlushRig.IInterlude
    {
        static readonly Brush Outline=ColorBrush("#161923"), Cream=ColorBrush("#FFF7E2"),
            Toast=ColorBrush("#E7AE77"), Tea=ColorBrush("#A8674A"), Cocoa=ColorBrush("#6B4034"),
            Pink=ColorBrush("#FF7893"), Peach=ColorBrush("#FFB499"), Gold=ColorBrush("#FFD267"),
            LagoonBlue=ColorBrush("#38C8D4"), Cloud=ColorBrush("#F7FDFF"), Pale=ColorBrush("#BDEDE9"),
            Leaf=ColorBrush("#32B887"), LeafDeep=ColorBrush("#15956E"), Amber=ColorBrush("#E39826"),
            Ginger=ColorBrush("#FFCF91"), Fog=ColorBrush("#C3CCD8"), Clay=ColorBrush("#CF825C");
        const double Rad=Math.PI/180;
        readonly double px;
        double u,t,side,g,show,scale,x,y,tilt;
        int variant;
        Scene scene;
        double sip,hold,wag,catRoll,catBlink,catStretch;
        Point nib;
        double pencil,progress,pride;
        Point[] motif;

        internal PlushShorts(DrawingContext dc,double pixels):base(dc){px=pixels;}
        static double S(double a){return Math.Sin(a);}
        static double C(double a){return Math.Cos(a);}
        double At(double a,double b){return Fx.Smooth((u-a)/(b-a));}
        double Arch(double a,double b,double c,double e){return Frame.Arch(u,a,b,c,e);}
        double Beat(double a,double b,double c){return Fx.Pulse(u-a,b-a,c-a);}
        Point Prop(double dx,double dy){
            double h=tilt*Rad;
            return new Point(x+scale*(dx*C(h)-dy*S(h)),y+scale*(dy*C(h)+dx*S(h)));
        }
        internal void Draw(Frame f){
            scene=f.Scene;u=Fx.Unit(f.SceneU);t=f.SceneT;
            side=f.SceneSide<0?-1:1;variant=f.SceneVariant%3;
            g=Fx.Unit(f.SceneGain);
            show=Arch(.026,.132,.875,.982);
            scale=.84+.16*show+.032*Beat(.096,.145,.202);
            new PlushRig(d,px).DrawWith(f,this);
        }

        void PlushRig.IInterlude.Choreograph(ref PlushRig.Motion a){
            a.Grip=Arch(.003,.126,.875,.997);
            switch(scene){
                case Scene.Tea:WarmHands(ref a);break;
                case Scene.Kitten:Cuddle(ref a);break;
                case Scene.Sketch:DrawPicture(ref a);break;
                default:a.Grip=0;break;
            }
        }
        void PlushRig.IInterlude.Props(){
            if(show<.001)return;
            Alpha(show);Move(x,y);Turn(tilt);Size(scale);
            switch(scene){
                case Scene.Tea:Cup();break;
                case Scene.Kitten:Cat();break;
                case Scene.Sketch:Sketchbook();break;
            }
            Pop(4);
        }

        // First warm both mittens, then cool the drink, sip and lean into the steam.
        void WarmHands(ref PlushRig.Motion a){
            double blow=Arch(.177,.231,.302,.356);
            double inhale=Beat(.119,.178,.24),swallow=Beat(.477,.554,.633);
            double sigh=Arch(.602,.68,.799,.89),eyes=Arch(.29,.389,.577,.655);
            sip=Arch(.302,.452,.565,.72);
            hold=Arch(.063,.23,.783,.924);
            x=138+side*(2.1*hold*S(t*2.33)-1.6*sip);
            y=128+(1-show)*20+2.8*S(2.5*t)-18*blow-64*sip-4*swallow;
            tilt=side*(1.7*S(2.8*t-.76)-3.8*sip);
            a.PawL=Prop(-58,11);a.PawR=Prop(58,11);
            a.GazeY=Fx.Mix(a.GazeY,5.8-4*sigh,g);
            a.GazeX=Fx.Mix(a.GazeX,side*3*S(t*1.6)*(1-sip),g);
            a.X+=side*g*(2.5*blow-4.4*sigh);
            a.Y+=6.5*blow+3.9*swallow+5*sigh-4*inhale;
            a.Roll=Fx.Mix(a.Roll,side*(3.7*inhale-2*blow-2.4*sip+9.8*sigh),g);
            a.Stretch+=.037*inhale-.034*blow+.026*sip-.029*swallow-.054*sigh;
            a.Fringe+=side*(.94*S(t*3.2-.86)*hold-.78*sigh);
            a.FoldL=.49*hold+.11*blow+.14*sigh;
            a.FoldR=.54*hold+.07*blow+.09*sigh;
            a.Drift+=side*2.9*hold*S(t*1.98-.53);
            a.Blush+=.33*g+.61*sip+.88*sigh;
            a.Round=Fx.Unit(blow+sip);a.Speak+=-.38*blow-.13*sip+.29*sigh;
            a.Hush=Fx.Unit(hold*(1-blow)*(1-sip)*(1-sigh));
            a.Sleep=eyes;a.Smile=sigh;
            a.BrowL-=3.6*inhale;a.BrowR-=3.6*inhale;
        }
        void Cup(){
            Brush glaze=variant==0?Pale:variant==1?Cream:Cloud;
            Brush drink=variant==0?Tea:variant==1?Leaf:Clay;
            Move(side*2,0);Scale(side,1);
            Path("M51 -29 C107 -42 105 25 52 24",Clear,Outline,22);
            Path("M51 -29 C107 -42 105 25 52 24",Clear,glaze,13);
            Pop(2);
            Box(-38,36,76,14,6,LagoonBlue,Outline,4.6);
            Path("M-64 -37 C-62 -5 -62 39 -28 43 Q0 48 28 43 C62 39 62 -5 64 -37Z",glaze,Outline,5);
            Path("M-46 11 Q-39 31 -22 32",Clear,Paper,6.6);
            d.DrawEllipse(Cream,Stroke(Outline,4.9),new Point(0,-37),64,14.5);
            d.DrawEllipse(drink,Stroke(Cocoa,2.6),new Point(0,-34),53,8.7);
            Path("M-21 -33 Q-8 -39 8 -35 Q21 -32 32 -36",Clear,Cream,3.8);
            Path("M0 -4 C-15 -21 -34 -2 0 21 C34 -2 15 -21 0 -4Z",Pink,Outline,3.9);
            double blow=Arch(.184,.248,.328,.39);
            double fade=(1-Arch(.321,.416,.611,.75))*.9;
            if(fade<=.001)return;
            for(int i=-1;i<=1;i+=2){
                double phase=t*1.06+i*.25;
                phase-=Math.Floor(phase);
                double opacity=fade*S(phase*Math.PI);
                Alpha(opacity);
                int way=i;
                Move(way*(22+15*blow)+4*S(phase*5),-52-21*phase);
                Turn(way*(6+36*blow));Scale(way,.65+.58*phase);
                const string steam="M0 0 C-18 -18 17 -24 1 -44";
                Path(steam,Clear,Toast,8);Path(steam,Clear,Paper,5.2);
                Pop(4);
            }
        }

        // The kitten stretches and touches its forehead to the doll's chin twice.
        void Cuddle(ref PlushRig.Motion a){
            double first=Beat(.215,.343,.49),second=Beat(.411,.563,.724);
            double rub=first+second,lean=Arch(.289,.376,.631,.793);
            double settle=Arch(.60,.738,.835,.931);
            hold=Arch(.071,.205,.829,.95);
            catStretch=Arch(.144,.313,.606,.765);
            catBlink=Fx.Unit(Arch(.281,.326,.597,.693)+Beat(.15,.166,.185)+Beat(.792,.81,.839));
            catRoll=side*(8.7*first-9.9*second+3.1*S(3.3*t));
            wag=side*(21*S(t*4.12)+7*S(t*6.51-.77));
            x=138+side*(6.9*first-7.7*second+2.65*S(2.07*t));
            y=119+20*(1-show)-10*catStretch-8*first-10*second+2.32*S(3.42*t);
            tilt=side*(2.2*S(t*2.6-.71)-2.3*first+3.1*second);
            a.PawL=Prop(-56,19);a.PawR=Prop(56,19);
            a.GazeX=Fx.Mix(a.GazeX,side*(4.6*S(t*1.28)+2.4*settle),g);
            a.GazeY=Fx.Mix(a.GazeY,5.7-2.1*lean,g);
            a.X+=side*(5.3*first-5.6*second);
            a.Y+=5*hold+4.5*rub-3*settle;
            a.Roll=Fx.Mix(a.Roll,side*(7.1*first-10.5*second+2.5*S(2.2*t)*hold+7*settle),g);
            a.Stretch+=-.036*hold-.036*rub+.052*settle;
            a.Fringe+=side*g*(1.43*S(t*3.3-.93)-.94*settle);
            a.FoldL=.516*hold+.165*lean+.069*first;
            a.FoldR=.493*hold+.184*lean+.079*second;
            a.Drift+=side*3.9*hold*S(t*1.64-.6);
            a.Blush+=.52*hold+.72*rub+.37*settle;
            a.Smile=lean;a.Hush=Fx.Unit(hold-.93*lean-.8*settle);
            a.Speak+=-.15*hold+.33*rub;
            a.BrowL-=4.6*settle;a.BrowR-=2.5*settle;
        }
        void Cat(){
            Brush fur=variant==0?Ginger:variant==1?Cream:Fog;
            Brush patch=variant==0?Clay:variant==1?Toast:Quiet;
            Scale(side,1);Turn(wag*side,34,40);
            const string tail="M31 39 Q81 58 95 25 Q102 9 91 -7";
            Path(tail,Clear,Outline,24);Path(tail,Clear,fur,15);
            Path("M96 5 Q95 1 91 -7",Clear,patch,14);
            Pop(2);
            Scale(1-.04*catStretch,1+.09*catStretch,0,58);
            d.DrawEllipse(fur,Stroke(Outline,4.8),new Point(0,19),51,43);
            Oval(0,30,30,28,Cream);
            for(int i=-1;i<=1;i+=2){
                double step=i*2*S(t*4-.7);
                d.DrawEllipse(Cream,Stroke(Outline,4.3),new Point(i*28,48+step),15,13);
            }
            Box(-37,1,74,18,7,LagoonBlue,Outline,4);
            Dot(0,20,9.7,Gold,Outline,3.7);
            Line(-2,23,2,23,Outline,3);
            Turn(catRoll,0,7);
            for(int i=-1;i<=1;i+=2){
                double flick=i==side?Beat(.15,.19,.24)+Beat(.738,.782,.83):Beat(.63,.695,.738);
                Scale(i,1);Turn(17*flick,37,-43);
                Path("M13 -48 L47 -77 Q56 -80 53 -31Z",fur,Outline,4.8);
                Path("M29 -48 L46 -64 L46 -42Z",Pink);
                Pop(2);
            }
            Path("M-51 -45 C-38 -58 38 -58 51 -45 C79 28 -79 28 -51 -45Z",fur,Outline,4.7);
            Path("M-21 -50 L-18 -38 M-5 -51 L-2 -35 M12 -51 L14 -40",Clear,patch,6);
            Oval(0,-10,25,13,Cream);
            for(int i=-1;i<=1;i+=2){
                Scale(i,1);
                Line(44,-17,65,-21,Outline,3.4);Line(44,-11,63,-7,Outline,3.4);
                Oval(32,-12,8.3,4.9,Peach);
                if(catBlink<.46)Oval(22,-22,4.6,6.6*(1-catBlink),Outline);
                else Path("M15 -22 Q22 -15 30 -22",Clear,Outline,4.3);
                Pop();
            }
            Path("M-10 -10 Q-6 -4 0 -11 Q6 -4 10 -10",Clear,Outline,3.8);
            Dot(0,-14,3.6,Cocoa);
            Pop(2);
        }

        // Doodles use the same advancing point for the ink and the pencil tip.
        static readonly Point[] Heart=HeartPoints(), Star=StarPoints();
        static readonly Point[] Leek={new Point(-35,26),new Point(-5,-9),new Point(-10,-32),
            new Point(3,-37),new Point(10,-17),new Point(25,-37),new Point(37,-28),
            new Point(18,-3),new Point(-19,38),new Point(-35,26)};
        static Point[] HeartPoints(){
            var points=new Point[73];
            for(int i=0;i<points.Length;i++){
                double v=Fx.Tau*i/(points.Length-1),s=S(v);
                points[i]=new Point(42*s*s*s,-5-2.43*(13*C(v)-5*C(2*v)-2*C(3*v)-C(4*v)));
            }
            return points;
        }
        static Point[] StarPoints(){
            var points=new Point[11];
            for(int i=0;i<points.Length;i++){
                double v=Fx.Tau*i/10,r=i%2==0?43:20;
                points[i]=new Point(r*S(v),2-r*C(v));
            }
            return points;
        }
        int TracePoint(out Point p){
            double v=progress*(motif.Length-1);
            int i=Math.Min(motif.Length-2,(int)v);
            p=motif[i]+(motif[i+1]-motif[i])*(v-i);
            return i;
        }
        void DrawPicture(ref PlushRig.Motion a){
            motif=variant==0?Heart:variant==1?Leek:Star;
            double draw=Arch(.123,.202,.64,.736);
            pride=Arch(.631,.74,.856,.935);
            hold=Arch(.085,.20,.793,.94);
            progress=At(.195,.633);
            Point tip;
            TracePoint(out tip);
            double floatUp=At(.634,.741)+(1-At(.116,.195));
            double sketchTilt=S(t*3.36)*1.42;
            x=132+1.5*S(t*2.2);y=117-13*pride+19*(1-show);
            tilt=-3*draw+sketchTilt+side*5.2*pride;
            nib=new Point(Fx.Mix(tip.X,68+4.3*S(4.11*t),floatUp),
                          Fx.Mix(tip.Y,-7+7.2*C(5*t),floatUp));
            pencil=Fx.Mix(-.62*nib.Y+2.9*S(t*8),-20+8*S(t*5.23),floatUp);
            a.PawL=Prop(-81,19);
            a.PawR=Prop(nib.X+49*C(pencil*Rad),nib.Y+49*S(pencil*Rad));
            a.GazeX=Fx.Mix(a.GazeX,(nib.X*.185)*(1-pride)-3*side*pride,g);
            a.GazeY=Fx.Mix(a.GazeY,5.5+tip.Y*.065*draw-6*pride,g);
            a.Lean+=draw*tip.X*.046;
            a.Y+=draw*(7+.092*tip.Y)-6*pride;
            a.Roll=Fx.Mix(a.Roll,draw*(4.2*side+tip.X*.107)+side*11*pride,g);
            a.Stretch+=-.036*draw+.065*pride;
            a.Fringe+=draw*.98*S(t*4.1-.5)-side*.64*pride;
            a.FoldL=.355*hold+.125*draw;a.FoldR=.266*hold+.131*draw;
            a.Drift+=g*2.9*S(2.43*t-.28);
            a.Fan+=10*pride;
            a.Blush+=.37*hold+.62*pride;
            a.Hush=draw;a.Round=Beat(.126,.167,.23);
            a.Speak+=pride*.27;a.Smile=pride;
            a.BrowL+=3.4*draw;a.BrowR-=3.1*draw;
        }
        void Trace(){
            if(progress<.0001)return;
            Point tip;int last=TracePoint(out tip);
            var line=new StreamGeometry();
            bool complete=progress>=.99999;
            using(var ctx=line.Open()){
                ctx.BeginFigure(motif[0],complete,complete);
                for(int i=1;i<=last;i++)ctx.LineTo(motif[i],true,false);
                ctx.LineTo(tip,true,false);
            }
            line.Freeze();
            Brush paint=variant==0?Pink:variant==1?Pale:Gold;
            Brush stroke=variant==0?Red:variant==1?LeafDeep:Amber;
            if(complete){
                Alpha(At(.633,.705));
                d.DrawGeometry(paint,null,line);
                if(variant==1){
                    d.PushClip(line);
                    Path("M-10 -50 H52 V6 L16 10 L-21 -15Z",Leaf);
                    Pop();
                }else if(variant==0)Path("M-29 -12 Q-26 -23 -14 -22",Clear,Cloud,5.3);
                else{Dot(-10,0,3.4,Outline);Dot(10,0,3.4,Outline);Path("M-4 7 Q0 13 4 7",Clear,Outline,3.4);}
                Pop();
            }
            d.DrawGeometry(null,Stroke(stroke,6.9),line);
        }
        void Sketchbook(){
            Box(-88,-58,176,122,10,LagoonBlue,Outline,4.9);
            Box(-85,-61,170,118,8,Cream,Outline,4.5);
            for(int i=-3;i<=3;i++){
                Line(i*21,-68,i*21,-53,Outline,7.5);
                Line(i*21,-66,i*21,-54,Fog,3.6);
            }
            Trace();
            if(pride>.01){
                Spark(-60,-18,(9+3*S(6*t))*pride,Gold);
                Spark(52,23,(10-4*S(6*t))*pride,LagoonBlue);
            }
            Move(nib.X,nib.Y);Turn(pencil);
            Brush body=variant==0?Pink:variant==1?Leaf:Gold;
            Path("M0 0 L20 -9 H99 Q109 0 99 9 H20Z",body,Outline,4.5);
            Path("M0 0 L20 -9 V9 Z",Toast,Outline,3.8);
            Path("M0 0 L10 -5 V5Z",Outline);
            Box(79,-9,8,18,1,Pale,Outline,3.3);
            Pop(2);
        }
    }
}
