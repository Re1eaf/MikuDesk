using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace MikuDesk
{
    internal sealed class PanelHost:Window
    {
        internal readonly PanelFace Face;
        internal PanelHost(PetWindow host) {
            Title="MIKU 01 · 互动面板";
            WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
            AllowsTransparency=true;Background=Brushes.Transparent;
            Topmost=true;ShowInTaskbar=false;
            WindowStartupLocation=WindowStartupLocation.Manual;
            Width=Ui.Width;Height=Ui.Height;
            Face=new PanelFace(host,this);
            Content=Face;
            Deactivated+=delegate{if(IsVisible)Hide();};
            IsVisibleChanged+=delegate{
                // Synchronize immediately so navigating the menu never counts as office activity.
                host.Model.Quiet=IsVisible;
                if(!IsVisible)Face.Reset();
            };
            PreviewKeyDown+=delegate(object s,KeyEventArgs e){Face.Keypress(e);};
        }
        internal void Open(Point anchor,double z,bool fromTray){
            var bounds=Desktop.WorkAreaAt(anchor.X,anchor.Y);
            double scale=Desktop.ScaleAt(anchor.X,anchor.Y);
            double ww=Width*scale,hh=Height*scale;
            double margin=109*z*scale;
            double x=anchor.X-margin-ww, y=anchor.Y-hh+Ui.Pad*scale;
            if(x<bounds.Left)x=anchor.X+margin;
            if(fromTray){x=anchor.X-ww*.58;y=anchor.Y-hh+6*scale;}
            x=Fx.Clamp(x,bounds.Left,bounds.Right-ww); y=Fx.Clamp(y,bounds.Top,bounds.Bottom-hh);
            Face.Reset();Opacity=0;
            if(!IsVisible){Left=x/scale;Top=y/scale;Show();}
            Desktop.PlacePixels(this,(int)Math.Round(x),(int)Math.Round(y));
            Activate();Face.Focus();
            BeginAnimation(OpacityProperty,null);
            Opacity=1;
            BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(100)){FillBehavior=FillBehavior.Stop});
        }
    }

    internal sealed class PanelFace:FrameworkElement
    {
        readonly PetWindow host;
        readonly PanelHost window;
        internal Page Page;
        List<Hit> hits=new List<Hit>();
        string over,down,focus;
        readonly Random wardrobeRandom=new Random();
        readonly List<int> normalBag=new List<int>(),plushBag=new List<int>();
        readonly System.Windows.Threading.DispatcherTimer tryDelay=new System.Windows.Threading.DispatcherTimer();
        int pending=-1;
        internal int Trying {get;private set;}
        internal void ClearTryOn(){
            bool redraw=Trying>=0;
            tryDelay.Stop();pending=Trying=-1;
            if(redraw)host.Face.InvalidateVisual();
        }
        internal void TryOn(string key){
            int id;
            if(Page!=Page.Wardrobe||!host.Model.CanTryOn||key==null||!key.StartsWith("wear",StringComparison.Ordinal)||
               !Int32.TryParse(key.Substring(4),out id)||id<0||id>host.Model.WardrobeCount)id=-1;
            if(id==pending)return;
            pending=id;tryDelay.Stop();
            // Crossing the gutters between cards should not flash the saved costume.
            tryDelay.Interval=TimeSpan.FromMilliseconds(id<0?75:115);
            tryDelay.Start();
        }
        int ShuffleSkin(Companion m){
            // A bag of new outfits. The original is always available on the first sheet.
            var remaining=m.WardrobeLook==0?plushBag:normalBag;
            int current=m.CurrentOutfit;
            if(remaining.Count==1&&remaining[0]==current)remaining.Clear();
            if(remaining.Count==0)for(int i=1;i<=m.WardrobeCount;i++)remaining.Add(i);
            int avoid=remaining.IndexOf(current);
            int j=wardrobeRandom.Next(remaining.Count-(avoid>=0?1:0));
            if(avoid>=0&&j>=avoid)j++;
            int pick=remaining[j];
            remaining.RemoveAt(j);
            return pick;
        }
        bool pressed;
        internal PanelFace(PetWindow pet,PanelHost w){
            host=pet;window=w;Focusable=true;Trying=-1;
            tryDelay.Tick+=delegate{
                tryDelay.Stop();
                Trying=Page==Page.Wardrobe&&window.IsVisible?pending:-1;
                host.Face.InvalidateVisual();
            };
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
            MouseLeftButtonDown+=OnDown;MouseLeftButtonUp+=OnUp;MouseWheel+=OnWheel;
            MouseMove+=MoveOver;
            MouseLeave+=delegate{if(!pressed){Hover(null);ClearTryOn();}};
            LostMouseCapture+=delegate{pressed=false;down=null;InvalidateVisual();};
            MouseRightButtonUp+=delegate{window.Hide();};
        }
        internal void Reset() {
            if(IsMouseCaptured)ReleaseMouseCapture();
            ClearTryOn();Page=Page.Home;over=focus=down=null;pressed=false;ToolTip=null;
            InvalidateVisual();
        }
        protected override void OnRender(DrawingContext dc){
            base.OnRender(dc);
            var ui=new Ui(dc){Updates=host.Updates};
            ui.Move(Ui.Pad,Ui.Pad);
            ui.Panel(host.Model,Page,over,focus,down);
            ui.Pop();
            hits=ui.Hits;
        }
        internal Hit HitAt(Point p){
            p.Offset(-Ui.Pad,-Ui.Pad);
            foreach(var h in hits)if(h.Bounds.Contains(p))return h;
            return null;
        }
        void Hover(Hit h){
            string key=h==null?null:h.Id;
            if(over==key&&focus==null)return;
            TryOn(key);
            focus=null;over=key;Cursor=key==null?Cursors.Arrow:key=="slider"?Cursors.SizeWE:Cursors.Hand;
            bool tip=key!=null&&(key=="exit"||key=="theater"||key=="help"||key=="settings"||key=="close"||key=="resetZoom"||key=="plus"||key=="minus"||key=="shorter"||key=="longer");
            ToolTip=tip||key=="office"||key=="wardrobe"||key=="look2"||key=="look0"||key=="updates"||key=="startup"||(Page==Page.Wardrobe&&key!=null)?h.Title:null;
            InvalidateVisual();
        }
        void SetZoom(double x){
            int value=55+(int)Math.Round(125*Fx.Unit((x-Ui.Pad-46)/98));
            host.ZoomTo(value);InvalidateVisual();
        }
        void MoveOver(object sender,MouseEventArgs e){
            Point p=e.GetPosition(this);
            if(pressed&&down=="slider"){SetZoom(p.X);return;}
            Hover(HitAt(p));
        }
        void OnDown(object sender,MouseButtonEventArgs e){
            Point p=e.GetPosition(this);
            Hit h=HitAt(p);
            if(h==null){
                if(!new Rect(Ui.Pad,Ui.Pad,Ui.W,Ui.H).Contains(p))window.Hide();
                return;
            }
            // The check button may have just changed into an install button.
            if(h.Id=="installUpdate"&&e.ClickCount>1){e.Handled=true;return;}
            Hover(h);ToolTip=null;pressed=true;down=h.Id;CaptureMouse();
            if(down=="slider")SetZoom(p.X);
            InvalidateVisual();e.Handled=true;
        }
        void OnUp(object sender,MouseButtonEventArgs e) {
            string select=down;
            Hit hit=HitAt(e.GetPosition(this));
            pressed=false;down=null;ReleaseMouseCapture();
            if(hit!=null&&hit.Id==select&&select!="slider")Activate(select);
            if(hit==null){Hover(null);ClearTryOn();}
            InvalidateVisual();e.Handled=true;
        }
        void OnWheel(object sender,MouseWheelEventArgs e) {
            var model=host.Model;
            if(Page==Page.Home)host.ZoomTo(model.Pref.Percent+Math.Sign(e.Delta)*5);
            if(Page==Page.Theater){Activate(e.Delta>0?"previousShows":"nextShows");}
            if(Page==Page.Wardrobe&&e.Delta!=0&&!pressed)Activate(e.Delta>0?"previousSkin":"nextSkin");
            if(Page==Page.Focus&&!model.Clock.Active){model.Pref.Duration(model.Pref.Minutes+Math.Sign(e.Delta));host.Changed();}
            InvalidateVisual();e.Handled=true;
        }
        internal void Keypress(KeyEventArgs e){
            e.Handled=true;
            if(e.Key==Key.Escape){Activate(Page==Page.Home?"close":"back");return;}
            if(Page==Page.Wardrobe){
                if(e.Key==Key.PageUp||e.Key==Key.PageDown){
                    Activate(e.Key==Key.PageUp?"previousSkin":"nextSkin");return;
                }
                if(focus=="closetNormal"||focus=="closetPlush"){
                    if((e.Key==Key.Left&&focus=="closetPlush")||(e.Key==Key.Right&&focus=="closetNormal")){
                        Activate(e.Key==Key.Left?"closetNormal":"closetPlush");return;
                    }
                    if(e.Key==Key.Down){
                        focus="wear"+(host.Model.WardrobePage*Ui.OutfitSlots);
                        TryOn(focus);over=null;ToolTip=null;InvalidateVisual();return;
                    }
                }
                int id;
                if((e.Key==Key.Up||e.Key==Key.Down)&&focus!=null&&focus.StartsWith("wear",StringComparison.Ordinal)&&
                   Int32.TryParse(focus.Substring(4),out id)){
                    int step=e.Key==Key.Up?-4:4,total=host.Model.WardrobeCount+1;
                    id=(id+step+total)%total;
                    if(id/Ui.OutfitSlots!=host.Model.WardrobePage)Activate(step<0?"previousSkin":"nextSkin");
                    focus="wear"+id;TryOn(focus);over=null;ToolTip=null;InvalidateVisual();return;
                }
            }
            if((e.Key==Key.Enter||e.Key==Key.Space)&&focus!=null){Activate(focus);return;}
            if(e.Key==Key.Left||e.Key==Key.Right){
                if(Page==Page.Home&&focus=="slider"){Activate(e.Key==Key.Left?"minus":"plus");return;}
                if(Page==Page.Focus&&!host.Model.Clock.Active){Activate(e.Key==Key.Left?"shorter":"longer");return;}
            }
            if(e.Key==Key.Tab||e.Key==Key.Left||e.Key==Key.Right||e.Key==Key.Down||e.Key==Key.Up){
                if(hits.Count==0)return;
                int index=hits.FindIndex(delegate(Hit h){return h.Id==focus;});
                bool backwards=e.Key==Key.Left||e.Key==Key.Up||(e.Key==Key.Tab&&Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
                if(index<0&&backwards)index=0;
                focus=hits[(index+hits.Count+(backwards?-1:1))%hits.Count].Id;
                TryOn(focus);over=null;ToolTip=null;InvalidateVisual();return;
            }
            e.Handled=false;
        }
        void Go(Page page){
            ClearTryOn();Page=page;over=focus=down=null;ToolTip=null;hits.Clear();InvalidateVisual();
        }
        internal void Activate(string key){
            var m=host.Model;var p=m.Pref;
            bool dismiss=false,keyboard=focus!=null;
            switch(key){
                case "wardrobe":
                    m.OpenWardrobe(p.Look);Go(Page.Wardrobe);
                    if(keyboard)focus=p.Look==0?"closetPlush":"closetNormal";
                    return;
                case "currentSkin":
                    m.OpenWardrobe(m.WardrobeLook);Go(Page.Wardrobe);return;
                case "closetNormal":case "closetPlush":
                    m.OpenWardrobe(key=="closetNormal"?2:0);Go(Page.Wardrobe);
                    if(keyboard)focus=key;
                    return;
                case "previousSkin":case "nextSkin":
                    m.WardrobePage=(m.WardrobePage+(key=="nextSkin"?1:m.WardrobePages-1))%m.WardrobePages;
                    Go(Page.Wardrobe);
                    if(keyboard)focus=key;
                    return;
                case "shuffleSkin":
                    int random=ShuffleSkin(m);
                    if(m.WardrobeLook==0)m.WearPlush(random);else m.Wear(random);
                    Go(Page.Wardrobe);
                    if(keyboard)focus=key;
                    break;
                case "help":Go(Page.Help);return;
                case "theater":Go(Page.Theater);return;
                case "previousShows":case "nextShows":
                    int total=Ui.ShowSheets(p.Look);
                    m.ShowPage=(m.ShowPage+(key=="previousShows"?total-1:1))%total;
                    Go(Page.Theater);return;
                case "shuffle":m.Surprise();dismiss=true;break;
                case "showFocus":m.FocusLook();dismiss=true;break;
                case "level0":case "level1":case "level2":
                    p.Life=key[5]-'0';m.Life.CadenceChanged(m.Now);break;
                case "back":Go(Page==Page.Updates?Page.Settings:Page.Home);return;
                case "settings":Go(Page.Settings);return;
                case "updates":host.ReadStartup();Go(Page.Updates);return;
                case "startup":host.ToggleStartup();ToolTip=null;InvalidateVisual();return;
                case "autoUpdate":p.AutoUpdate=!p.AutoUpdate;break;
                case "checkUpdate":host.CheckUpdates(false);return;
                case "installUpdate":host.InstallUpdate();return;
                case "focus":Go(Page.Focus);return;
                case "close":window.Hide();return;
                case "exit":window.Hide();host.Quit();return;
                case "look2":case "look0":m.Choose(key[4]-'0');dismiss=true;break;
                case "nap":m.Nap();dismiss=true;break;
                case "office":
                    window.Hide();
                    m.Office();
                    if(m.Mode==Activity.Office&&m.InputWarning!=null)m.Say(m.InputWarning,2.8);
                    host.Face.InvalidateVisual();
                    return;
                case "rhythm":m.Rhythm();dismiss=true;break;
                case "minus":host.ZoomTo(p.Percent-5);break;
                case "plus":host.ZoomTo(p.Percent+5);break;
                case "resetZoom":case "slider":host.ZoomTo(100);break;
                case "shorter":p.Duration(p.Minutes-1);break;
                case "longer":p.Duration(p.Minutes+1);break;
                case "start":
                    if(host.Updates.Installing){host.ReadStartup();Go(Page.Updates);return;}
                    m.StartFocus();dismiss=true;break;
                case "pause":m.Pause();break;
                case "cancel":m.StopFocus();Go(Page.Home);break;
                case "top":p.OnTop=!p.OnTop;host.Topmost=p.OnTop;break;
                case "full":p.HideFull=!p.HideFull;break;
                case "idle":p.IdleNap=!p.IdleNap;break;
                case "through":host.SetThrough(!m.Through);break;
                case "home":host.Home();dismiss=true;break;
                case "hide":window.Hide();host.HideToTray();return;
                default:
                    if(key.StartsWith("wear",StringComparison.Ordinal)){
                        int id;
                        if(!Int32.TryParse(key.Substring(4),out id)||id<0||id>m.WardrobeCount)return;
                        ClearTryOn();
                        if(m.WardrobeLook==0)m.WearPlush(id);else m.Wear(id);
                    }
                    else if(key.StartsWith("time"))p.Duration(Ui.Times[key[4]-'0']);
                    else if(key.StartsWith("scene")){
                        int index;
                        if(!Int32.TryParse(key.Substring(5),out index)||!Ui.HasShow(p.Look,(Scene)index))return;
                        m.Surprise((Scene)index);dismiss=true;
                    }
                    else return;
                    break;
            }
            host.Changed();InvalidateVisual();
            if(dismiss)window.Hide();
        }
    }
}
