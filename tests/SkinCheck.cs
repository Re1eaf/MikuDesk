using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MikuDesk
{
    // Run on the test runner's STA thread. No Window, application settings file,
    // external artwork directory, user input or audio device is needed.
    internal sealed class SkinCheck
    {
        const double Epsilon = .00001;
        static readonly string[] Layers = {
            "tailL","tailR","nape","back","legL","legR","armL","armR",
            "top","extra","lockL","lockR","fringe","sheen","hat"
        };
        static readonly Zone[] Areas = {Zone.Head,Zone.Hair,Zone.Face,Zone.Foot};
        readonly Dictionary<string,Matrix> world = new Dictionary<string,Matrix>();
        readonly Dictionary<ImageSource,string> images = new Dictionary<ImageSource,string>();
        readonly Dictionary<string,int> parts = new Dictionary<string,int>();
        readonly HashSet<string> titles = new HashSet<string>();
        readonly HashSet<string> previews = new HashSet<string>();
        readonly DrawingVisual visual = new DrawingVisual();
        const int Margin = 20, Width = PetFace.W + 2*Margin, Height = PetFace.H + 2*Margin;
        readonly RenderTargetBitmap canvas = new RenderTargetBitmap(Width,Height,96,96,PixelFormats.Pbgra32);
        readonly byte[] pixels = new byte[Width*Height*4];
        int id, graphs, rasterFrames, touches, saved, layerCount;
        double neckError, attachmentError;
        string context;

        internal static void Evaluate()
        {
            Art.Load();
            new SkinCheck().Run();
        }

        void Check(bool passed,string reason)
        {
            if(!passed)throw new InvalidOperationException("Skin "+id+" ("+context+"): "+reason);
        }

        // These are intentionally absent in this edition of ClassicHair39.
        // Test the public mapping against an independent inventory, including
        // the single short-haired outfit and both full back panels.
        static bool HasPart(int n,string name)
        {
            switch(name) {
                case "back":return n==9||n==37;
                case "tailL":case "tailR":return n!=37;
                case "extra":return n!=8&&n!=9&&n!=34&&n!=38;
                case "sheen":return n!=4&&n!=8&&n!=13&&n!=29;
                case "hat":return n!=34;
                default:return true;
            }
        }

        void Register(string name,int key)
        {
            // At 1x the classic front rig samples the original at .221. Some
            // pieces share the same PSD rectangle. Compare the actual cached
            // bitmap references, never just their bounding rectangles.
            var image=Art.Get(key).At(.221);
            Check(!images.ContainsKey(image),"aliased image "+name);
            images.Add(image,name);
        }

        void Index()
        {
            context="inventory";
            string title=Costumes.Title(id);
            Check(!String.IsNullOrWhiteSpace(title)&&titles.Add(title),"missing or duplicate title");
            parts.Clear();images.Clear();
            Register("face",1053);
            parts.Add("neck",Costumes.PartId(id,"neck"));
            Register("neck",parts["neck"]);
            parts.Add("legs",Costumes.PartId(id,"legs"));
            Register("legs",parts["legs"]);
            foreach(string name in Layers) {
                int key=Costumes.PartId(id,name);
                Check(HasPart(id,name)?key>0:key==0,"unexpected layer mapping for "+name);
                if(key==0)continue;
                parts.Add(name,key);
                Register(name,key);
                layerCount++;
            }
            // Eye and lip sprites can switch levels when blinking, smiling or
            // speaking. These small parts are shared by all 39 outfits.
            AddExpression("eyes",1072,1071,8074);
            AddExpression("brows",1061);
            AddExpression("mouth",1065,1066,1067,8071,4044);
        }
        void AddExpression(string name,params int[] keys)
        {
            foreach(int key in keys)for(int level=0;level<=5;level++)
                images[Art.Get(key).At(.8/(1<<level))]=name;
        }

        void Inspect(Drawing drawing,Matrix parent)
        {
            var group=drawing as DrawingGroup;
            if(group!=null){
                if(group.Opacity<=.00001)return;
                Matrix local=group.Transform==null?Matrix.Identity:group.Transform.Value;
                local.Append(parent);
                foreach(Drawing child in group.Children)Inspect(child,local);
                return;
            }
            var image=drawing as ImageDrawing;
            string name;
            if(image==null||image.ImageSource==null||!images.TryGetValue(image.ImageSource,out name))return;
            // Include the image placement as well as the enclosing transforms.
            // A shifted rectangle under an otherwise correct joint is still drift.
            int key;
            if(parts.TryGetValue(name,out key)||name=="face"){
                Rect box=Art.Get(name=="face"?1053:key).Box;
                Rect r=image.Rect;
                double sx=r.Width/box.Width,sy=r.Height/box.Height;
                var map=new Matrix(sx,0,0,sy,r.X-sx*box.X,r.Y-sy*box.Y);
                map.Append(parent);parent=map;
            }
            // Each seated outfit has a fixed lap and two independent knees.
            // The upper segment is painted first when a sleeve is bent.
            if(!world.ContainsKey(name))world.Add(name,parent);
        }

        Matrix Require(string name)
        {
            Matrix m;
            Check(world.TryGetValue(name,out m),"missing visible "+name);
            Check(m.HasInverse,"singular transform "+name);
            return m;
        }
        static double Gap(Matrix a,Matrix b,double x,double y)
        {
            Point p=new Point(x,y);
            return (a.Transform(p)-b.Transform(p)).Length;
        }
        void Attached(string part,Matrix carrier,double x,double y)
        {
            if(!parts.ContainsKey(part))return;
            double error=Gap(Require(part),carrier,x,y);
            Check(error<Epsilon,part+" anchor drift "+error.ToString("G5")+" px");
            attachmentError=Math.Max(attachmentError,error);
        }
        void CheckPose(Companion pet,bool sample)
        {
            Check(pet.Pose==Pose.Classic&&pet.F.Look==2&&pet.F.Skin==id&&pet.Pref.Skin==id,
                  "classic pose and selected outfit disagree");
            var group=new DrawingGroup();
            using(var dc=group.Open())new Actor(dc,1).Paint(pet.Pose,pet.F);
            world.Clear();
            Inspect(group,Matrix.Identity);
            Matrix face=Require("face"),top=Require("top");
            double error=Gap(face,top,570,795);
            Check(error<Epsilon,"collar drift "+error.ToString("G5")+" px");
            neckError=Math.Max(neckError,error);
            Attached("nape",face,570,795);
            Attached("tailL",face,449,572);Attached("tailR",face,696,562);
            Attached("lockL",face,475,651);Attached("lockR",face,675,651);
            Attached("fringe",face,566,561);Attached("sheen",face,566,561);
            Attached("hat",face,570,795);
            Attached("neck",top,570,795);
            Attached("extra",top,575,1113);
            // 37 is a head veil. The other back panel (09) is a collar.
            if(id==37)Attached("back",face,570,795);
            else Attached("back",top,575,1113);
            Require("eyes");Require("brows");Require("mouth");
            Attached("legL",Require("legs"),529,1137);
            Attached("legR",Require("legs"),620,1137);
            Attached("armL",top,522,841);Attached("armR",top,629,841);
            graphs++;
            if(sample)Pixels(group);
        }

        void Pixels(DrawingGroup group)
        {
            // Draw a margin beyond the actual pet surface. A render clipped to
            // the surface itself cannot expose artwork escaping its bounds.
            using(var dc=visual.RenderOpen()){
                dc.PushTransform(new TranslateTransform(PetFace.Mid+Margin,PetFace.Foot+Margin));
                dc.DrawDrawing(group);dc.Pop();
            }
            canvas.Clear();canvas.Render(visual);canvas.CopyPixels(pixels,Width*4,0);
            int count=0,left=Width,right=-1,top=Height,bottom=-1;
            for(int i=3;i<pixels.Length;i+=4){
                byte alpha=pixels[i];
                if(alpha<9)continue;
                int x=(i/4)%Width,y=(i/4)/Width;
                if(x<left)left=x;if(x>right)right=x;
                if(y<top)top=y;if(y>bottom)bottom=y;
                if(alpha>=110)count++;
            }
            Check(count>=950&&bottom-top>=155&&right-left>=42,"blank or incomplete body");
            Check(left>Margin&&right<Margin+PetFace.W-1&&top>Margin&&bottom<Margin+PetFace.H-1,
                  "outside pet surface ["+left+","+top+" .. "+right+","+bottom+"]");
            rasterFrames++;
        }

        void Preview()
        {
            context="thumbnail";
            DrawingGroup thumb=Costumes.Thumb(id);
            Check(thumb!=null&&!thumb.Bounds.IsEmpty,"empty thumbnail");
            Rect b=thumb.Bounds;
            Check(b.Width>0&&b.Height>0,"invalid thumbnail bounds");
            const int size=100;
            double scale=Math.Min(96/b.Width,96/b.Height);
            using(var dc=visual.RenderOpen()){
                dc.PushTransform(new TranslateTransform(size*.5,size-2));
                dc.PushTransform(new ScaleTransform(scale,scale));
                dc.PushTransform(new TranslateTransform(-b.X-b.Width*.5,-b.Bottom));
                dc.DrawDrawing(thumb);dc.Pop();dc.Pop();dc.Pop();
            }
            canvas.Clear();canvas.Render(visual);
            byte[] bytes=new byte[size*size*4];
            canvas.CopyPixels(new Int32Rect(0,0,size,size),bytes,size*4,0);
            int visible=0;
            for(int i=3;i<bytes.Length;i+=4)if(bytes[i]>70)visible++;
            Check(visible>185,"blank thumbnail");
            Check(previews.Add(Convert.ToBase64String(bytes)),"duplicate thumbnail");
        }

        static void Tick(Companion c,int frames)
        {
            for(int i=0;i<frames;i++){
                double t=c.Now+1d/30;
                c.Tick(t,1d/30,.77*Math.Sin(t*3.1),.61*Math.Cos(t*1.9),0,0,false);
            }
        }
        Companion NewPet()
        {
            return new Companion(new Preferences{Look=2,Skin=id,IdleNap=false,First=false,
                Life=1,X=400,Y=320},51839+id);
        }
        void Motion()
        {
            var c=NewPet();
            context="initial pose";
            Tick(c,18);
            CheckPose(c,true);
            Point start=Require("face").Transform(new Point(570,550));
            double travel=0;
            for(int a=0;a<Areas.Length;a++){
                int side=(a+id)%2==0?1:-1;
                Zone zone=Areas[a];
                c.Tap((zone==Zone.Hair?51:16)*side,zone==Zone.Foot?-16:-170,zone);
                bool responded=false;
                for(int k=0;k<30;k++){
                    Tick(c,1);
                    context=zone+" "+c.F.Cue+" frame "+k;
                    if(c.F.Touch&&c.F.Cue!=Cue.None&&c.F.W>.15)responded=true;
                    CheckPose(c,k==6||k==17);
                    Point crown=Require("face").Transform(new Point(570,550));
                    travel=Math.Max(travel,(crown-start).Length);
                }
                Check(responded,"no touch response");
                touches++;
            }
            Check(travel>1,"head was stationary throughout the touch sequence");
            // Swapping the outfit during a gesture should change the visible
            // layer set without resetting the current reaction or its timing.
            context="mid-gesture change";
            Cue cue=c.F.Cue;double u=c.F.U;
            int other=id%Costumes.Count+1;
            c.Wear(other);
            Check(c.F.Skin==other&&c.Pref.Skin==other&&c.F.Cue==cue&&c.F.U==u,"gesture lost on swap");
            // Before allowing another tick, verify the actual visible source,
            // including the case where old and new costumes share dimensions.
            Register("newTop",Costumes.PartId(other,"top"));
            Register("newHair",Costumes.PartId(other,"fringe"));
            var group=new DrawingGroup();
            using(var dc=group.Open())new Actor(dc,1).Paint(c.Pose,c.F);
            world.Clear();Inspect(group,Matrix.Identity);
            Require("newTop");Require("newHair");
            Check(!world.ContainsKey("top"),"old outfit leaked through swap");
            graphs++;
            c.Wear(id);
            CheckPose(c,true);
        }

        void Persistence(string file)
        {
            context="state and settings";
            var c=NewPet();
            c.Choose(id%2*2);c.StartFocus();Tick(c,5);
            double remaining=c.Clock.Left;
            c.Wear(id);
            Check(c.Mode==Activity.Idle&&c.Pose==Pose.Classic&&c.Pref.Look==2&&
                  c.F.Skin==id&&c.Pref.Skin==id,"wear did not return to classic");
            Check(c.Clock.Active&&c.Clock.Left==remaining,"wear interrupted timer");
            c.Wear(-1);c.Wear(Costumes.Count+1);
            Check(c.F.Skin==id&&c.Pref.Skin==id,"accepted invalid skin");
            Tick(c,22);CheckPose(c,false);
            c.StopFocus();c.Rhythm();Tick(c,3);c.Rhythm();Tick(c,20);
            c.Nap();Tick(c,3);c.Wake();Tick(c,23);
            CheckPose(c,false);
            Check(c.Pref.Save(file),"could not save temporary settings");
            var restored=new Companion(Preferences.Load(file),19000+id);
            Check(restored.Pref.Skin==id&&restored.F.Skin==id&&restored.Pref.Look==2,"settings round-trip");
            saved++;
        }

        void Run()
        {
            context="catalogue";
            Check(Costumes.Count==39,"expected 39 outfits");
            Directory.CreateDirectory("checks");
            string file=Path.Combine("checks","skin-"+Guid.NewGuid().ToString("N")+".ini");
            try {
                for(id=1;id<=Costumes.Count;id++){
                    Index();Preview();Motion();Persistence(file);
                }
                id=0;
                context="legacy settings";
                foreach(string raw in new[]{"look=2\n","look=2\nskin=-1\n","look=2\nskin=40\n"}){
                    File.WriteAllText(file,raw);
                    Check(Preferences.Load(file).Skin==0,"missing or invalid saved skin must use original");
                }
                var original=NewPet();
                original.Wear(1);original.Wear(0);
                Check(original.F.Skin==0&&original.Pref.Skin==0,"could not restore original");
            }
            finally {
                if(File.Exists(file))File.Delete(file);
                if(File.Exists(file+".tmp"))File.Delete(file+".tmp");
            }
            Console.WriteLine("skins={0} layers={1} previews={2} touches={3} settings={4} graphs={5} pixels={6} neck={7:G3} attachment={8:G3}",
                Costumes.Count,layerCount,previews.Count,touches,saved,graphs,rasterFrames,neckError,attachmentError);
        }
    }
}
