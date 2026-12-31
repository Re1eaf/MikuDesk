using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;

namespace MikuDesk
{
    internal sealed class PetFace:FrameworkElement {
        internal const int Mid=183, Foot=326, W=366, H=352;
        readonly PetWindow host;
        internal PetFace(PetWindow window){
            host=window;Focusable=false;
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
        }
        protected override void OnRender(DrawingContext dc){
            #if STUDIO
            Studio.Painted();
#endif
            var c=host.Model;
            double z=c.Pref.Zoom;
            dc.PushTransform(new ScaleTransform(z,z));dc.PushTransform(new TranslateTransform(Mid,Foot));
            int preview=host.Panel.IsVisible?host.Panel.Face.Trying:-1;
            var frame=c.DressedFrame(preview);
            double fit=c.FitFor(frame);
            dc.PushTransform(new ScaleTransform(fit,fit));
            new Actor(dc,z*host.ScreenScale*fit).Paint(c.DressedPose(frame),frame);
            new Ui(dc).Chip(c,host.TimerOver&&preview<0,frame);
            dc.Pop();dc.Pop();dc.Pop();
        }
    }

    internal sealed partial class PetWindow:Window
    {
        [StructLayout(LayoutKind.Sequential)]
        struct LastInput {internal uint Bytes,Ms;}
        [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput info);
        static double IdleSeconds(){
            var info=new LastInput{Bytes=(uint)Marshal.SizeOf(typeof(LastInput))};
            return GetLastInputInfo(ref info)?unchecked((uint)Environment.TickCount-info.Ms)*.001:0;
        }
        internal readonly Companion Model;
        internal readonly PetFace Face;
        internal readonly PanelHost Panel;
        internal double ScreenScale=1;
        internal bool TimerOver;
        internal bool Testing;
        readonly Stopwatch watch=Stopwatch.StartNew();
        readonly EventWaitHandle recall;
        readonly DispatcherTimer tick;
        readonly string prefsFile;
        Forms.NotifyIcon tray;
        Drawing.Icon trayIcon;
        OutputPeak meter;
        double last,checkAt,saveAt=Double.PositiveInfinity,idle,lastPointerAt,lastTimerUpdate=-1;
        int interval;
        bool pressed,timerDown,quitting,closed,dirty,skipDouble,heldFired;
        double heldSince;
        bool onVsync;
        Point holdLocal;
        int clicks;
        Point start,previous;
        internal Point Anchor {get{return new Point(Model.Pref.X,Model.Pref.Y);}}
        internal double Factor {get{return Model.Pref.Zoom*ScreenScale;}}
        internal bool HasTray {get{return tray!=null&&tray.Visible;}}
        internal PetWindow(Preferences prefs, EventWaitHandle wake,string file,bool testing=false) {
            Testing=testing;prefsFile=file;recall=wake;
            Model=new Companion(prefs);
            Title="MIKU 01 · 初音未来";
            WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize; AllowsTransparency=true;Background=Brushes.Transparent;
            Topmost=prefs.OnTop;ShowActivated=false;ShowInTaskbar=false;WindowStartupLocation=WindowStartupLocation.Manual;
            Face=new PetFace(this);Content=Face;
            Panel=new PanelHost(this);
            Panel.IsVisibleChanged+=delegate{if(Panel.IsVisible)ReleaseOfficeInput();};
            IsVisibleChanged+=delegate{if(!IsVisible)ReleaseOfficeInput();};
            Closing+=delegate(object sender,CancelEventArgs e){
                if(DeferUpdateExit()){e.Cancel=true;return;}
                ReleaseOfficeInput();
            };
            tick=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(24)};
            tick.Tick+=Tick;
            if(double.IsNaN(prefs.X)||double.IsNaN(prefs.Y))DefaultPosition();
            Constrain(Anchor,false);
            ResizeContent();
            Left=prefs.X/ScreenScale-PetFace.Mid*prefs.Zoom;Top=prefs.Y/ScreenScale-PetFace.Foot*prefs.Zoom;
            SourceInitialized+=delegate{Desktop.Attach(this);Place();};
            Loaded+=OnReady;
            Closed+=delegate{closed=true;Cleanup();};
            MouseLeftButtonDown+=Down;MouseLeftButtonUp+=Up;
            MouseRightButtonUp+=delegate(object sender,MouseButtonEventArgs e){
                if(pressed)return; OpenPanel(false);e.Handled=true;
            };
            MouseDown+=delegate(object sender,MouseButtonEventArgs e){
                if(e.ChangedButton!=MouseButton.Middle||pressed)return;
                if(Panel.IsVisible)Panel.Hide();
                Model.Surprise();Changed();e.Handled=true;
            };
            MouseMove+=PointerMove;MouseWheel+=Wheel;
            MouseLeave+=delegate{TimerOver=false;};
            LostMouseCapture+=delegate{if(pressed)CancelGrip();};
        }
        void OnReady(object sender,RoutedEventArgs e){
            Loaded-=OnReady;
            if(!Testing){
                CreateTray();
                SystemEvents.DisplaySettingsChanged+=DisplaysChanged;
                if(Model.Pref.First){Model.Say("双击换造型 · 右键打开面板",5.7);Model.Pref.First=false;}
                Changed();tick.Start();
                if(Model.Pref.AutoUpdate)CheckUpdates(true);
            }
            Place();Face.InvalidateVisual();
        }
        void CreateTray(){
            using(Stream stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Miku.ico")){
                trayIcon=new Drawing.Icon(stream,24,24);
            }
            tray=new Forms.NotifyIcon();
            tray.Icon=trayIcon;tray.Text="MIKU 01 · 初音未来";
            tray.MouseClick+=delegate(object s,Forms.MouseEventArgs e){
                if(closed||quitting)return;
                if(e.Button==Forms.MouseButtons.Left) Recall(true);
                else if(e.Button==Forms.MouseButtons.Right) {RestoreVisibility();OpenPanel(true);}
            };
            tray.BalloonTipClicked+=delegate{
                if(closed||quitting||pressed)return;
                RestoreVisibility();OpenPanel(true);Panel.Face.Activate("updates");
            };
            tray.Visible=true;
        }
        void DisplaysChanged(object s,EventArgs e){
            if(!closed)Dispatcher.BeginInvoke(new Action(delegate{
                if(!closed){Panel.Hide();Constrain(Anchor,false);Place();Changed();}
            }));
        }
        void ResizeContent(){Width=PetFace.W*Model.Pref.Zoom;Height=PetFace.H*Model.Pref.Zoom;}
        void DefaultPosition(){
            var r=Desktop.WorkAreaAt(0,0);double k=Desktop.ScaleAt(0,0);
            Model.Pref.X=r.Right-141*k*Model.Pref.Zoom;
            Model.Pref.Y=r.Bottom-20*k;
        }
        internal void Home(){
            DefaultPosition();Constrain(Anchor,false);Place();Changed();
        }
        internal void Constrain(Point target,bool moving,Point? mouse=null){
            Point pt=mouse??target;
            Rect bounds=Desktop.WorkAreaAt(pt.X,pt.Y);
            double s=Desktop.ScaleAt(pt.X,pt.Y);ScreenScale=s;
            double z=s*Model.Pref.Zoom;
            // Keep the feet on the chosen screen, while allowing drag through a negative-coordinate desktop.
            double padX=moving?93*Model.F.GripScale:110, padY=moving?224*Model.F.GripScale:252;
            double x=Fx.Clamp(target.X,bounds.Left+padX*z,bounds.Right-padX*z);
            double y=Fx.Clamp(target.Y,bounds.Top+padY*z,bounds.Bottom-8*z);
            Model.Pref.X=Math.Round(x);Model.Pref.Y=Math.Round(y);
            Model.F.RangeX=Math.Min(x-bounds.Left,bounds.Right-x)/z;
            Model.F.RangeY=(y-bounds.Top)/z;
        }
        internal void Place(){
            var p=Model.Pref;
            Desktop.PlacePixels(this,(int)Math.Round(p.X-PetFace.Mid*Factor),(int)Math.Round(p.Y-PetFace.Foot*Factor));
        }
        internal void ZoomTo(int n){
            if(Model.Holding)return;
            var p=Model.Pref;p.ZoomTo(n);ResizeContent();Constrain(Anchor,false);Place();Changed();
        }
        internal void Changed(){
            dirty=true;saveAt=watch.Elapsed.TotalSeconds+.48;
            Face.InvalidateVisual();
        }
        internal void SetThrough(bool on){
            if(pressed)CancelGrip();
            Desktop.SetPassThrough(this,on);Model.Through=on;
            if(on)Model.Say("点托盘里的初音可恢复",3.8);else Model.ClearCaption();
            Face.InvalidateVisual();
        }
        internal void OpenPanel(bool fromTray){
            if(Panel.IsVisible&&!fromTray){Panel.Hide();return;}
            Model.ClearCaption();
            Panel.Open(fromTray?Desktop.GetCursorPixels():Anchor,Model.Pref.Zoom,fromTray);
            Face.InvalidateVisual();
        }
        internal void HideToTray(){
            Model.ManualHide=true;Panel.Hide();SyncVisible();
        }
        void RestoreVisibility(){
            bool hidden=Model.Hidden;
            Model.ManualHide=Model.FullHide=false;
            if(hidden){Constrain(Anchor,false);SyncVisible();}
        }
        internal void Recall(bool viaTray){
            bool lost=Model.Through||Model.Hidden||!IsVisible;
            RestoreVisibility();
            if(Model.Through)SetThrough(false);
            if(!viaTray)Home();
            if(lost||!viaTray){Model.Say("我回来了 ♪",2);if(Panel.IsVisible)Panel.Hide();}
            else OpenPanel(true);
        }
        void SyncVisible(){
            if(Model.Hidden){
                if(Panel.IsVisible)Panel.Hide();
                if(IsVisible)Hide();
            }else if(!IsVisible&&!closed){
                ShowActivated=false;Show();Place();Face.InvalidateVisual();
            }
        }
        Point Local(Point screen){
            double z=Factor*Model.Fit;
            return new Point((screen.X-Model.Pref.X)/z,(screen.Y-Model.Pref.Y)/z);
        }
        void Wheel(object sender,MouseWheelEventArgs e){
            if(pressed)return;
            ZoomTo(Model.Pref.Percent+Math.Sign(e.Delta)*5);
            if(!Model.Clock.Active)Model.Say(Model.Pref.Percent+"%",.88);
            e.Handled=true;
        }
        void Down(object sender,MouseButtonEventArgs e){
            if(Panel.IsVisible)Panel.Hide();
            var where=Desktop.GetCursorPixels();
            Grip(where,e.ClickCount);
            if(!CaptureMouse())CancelGrip();
            e.Handled=true;
        }
        internal void Grip(Point where,int count){
            ReleaseOfficeInput();
            start=where;clicks=count;pressed=true;
            heldFired=false;heldSince=Model.Now;holdLocal=Local(where);
            timerDown=Ui.InTimer(Model,Local(where));Model.ClearCaption();
            if(!timerDown&&Model.Pose!=Pose.Sleep&&!Model.DeskProp(holdLocal.X,holdLocal.Y))Model.Life.Nudge(holdLocal.X/65,.81,Model.Now);
        }
        void PointerMove(object sender,MouseEventArgs e){
            var pt=Desktop.GetCursorPixels();
            if(pressed && e.LeftButton!=MouseButtonState.Pressed){CancelGrip();return;}
            Pointer(pt);
        }
        internal void CheckHold(double now) {
            if(!pressed||timerDown||Model.Holding||heldFired||now-heldSince<.42)return;
            heldFired=true;Model.Tap(holdLocal.X,holdLocal.Y,Zone.Hold);
        }
        internal void Pointer(Point pt){
            if(Panel.IsVisible)Panel.Face.ClearTryOn();
            var p=Local(pt);
            TimerOver=Ui.InTimer(Model,p);
            if(pressed&&!timerDown){
                var delta=pt-start;
                if(!Model.Holding&&delta.Length>4*ScreenScale)Model.BeginDrag(start.X,start.Y);
                if(Model.Holding){
                    var area=Desktop.WorkAreaAt(pt.X,pt.Y);
                    double z=Desktop.ScaleAt(pt.X,pt.Y)*Model.Pref.Zoom;
                    double g=Fx.Clamp(((area.Bottom-pt.Y)/z-9)/Actor.RingOffset,.64,1);
                    Model.F.GripScale=g;
                    Constrain(new Point(pt.X,pt.Y+Actor.RingOffset*g*z),true,pt);
                    Place();
                }
            }else if(!pressed){
                double h=Model.FaceHeight;
                if(p.Y<-.58*h&&p.Y> -h*1.08&&Math.Abs(p.X)<(Model.Pref.Look==2?42:63) && !TimerOver&&Model.Mode!=Activity.Nap&&Model.Now-lastPointerAt<.13){
                    Model.Rub+=Math.Min(16,Math.Abs(pt.X-previous.X)/Factor);
                    if(Model.Rub>76)Model.Tap(p.X,p.Y,Zone.Rub);
                }
                previous=pt;lastPointerAt=Model.Now;
            }
            Cursor=Model.Holding?Cursors.SizeAll:Cursors.Hand;
        }
        void Up(object sender,MouseButtonEventArgs e){
            if(!pressed)return;
            Point pt=Desktop.GetCursorPixels();
            LetGo(pt);
            ReleaseMouseCapture();e.Handled=true;
        }
        internal void LetGo(Point pt){
            if(!pressed)return;
            pressed=false;
            if(Model.Holding){DropGrip();skipDouble=true;}
            else if(timerDown){
                if(Ui.InTimer(Model,Local(pt)))Model.Pause();
                skipDouble=true;
            }
            else if(heldFired){Model.Life.EndHold(Model.Now);skipDouble=true;}
            else if(clicks%2==0&&!skipDouble){Model.Next();Changed();}
            else {
                skipDouble=Model.Mode==Activity.Nap;
                var pos=Local(pt);Model.Tap(pos.X,pos.Y,Model.Area(pos.X,pos.Y));
            }
            timerDown=false;Cursor=Cursors.Hand;Face.InvalidateVisual();
        }
        void CancelGrip(){
            pressed=false;timerDown=false;Model.Life.EndHold(Model.Now);heldFired=false;
            if(Model.Holding)DropGrip();
            if(IsMouseCaptured)ReleaseMouseCapture();
        }
        void DropGrip(){
            Model.Drop();Constrain(Anchor,false);Place();Changed();
        }
        void CheckDesktop(double now){
            checkAt=now+.44;
            idle=IdleSeconds();
            if(recall!=null&&recall.WaitOne(0)){Recall(false);return;}
            if(!pressed&&!Panel.IsVisible){
                bool hide=Model.Pref.HideFull&&Desktop.IsOtherFullscreen(this);
                if(hide!=Model.FullHide){Model.FullHide=hide;SyncVisible();}
            }
            if(dirty&&now>=saveAt)SaveNow();
        }
        void SaveNow() {
            dirty=false;Model.Life.Remember();
            if(!Model.Pref.Save(prefsFile))Model.Say("设置仅在本次生效",3.1);
        }
        void RenderPulse(object sender,EventArgs e){
            if(closed||quitting||!onVsync)return;
            double now=watch.Elapsed.TotalSeconds;
            if(now-last<.01185)return;
            Tick(sender,e);
        }
        void Vsync(bool on){
            if(on==onVsync)return;
            onVsync=on;
            if(on){CompositionTarget.Rendering+=RenderPulse;}
            else CompositionTarget.Rendering-=RenderPulse;
        }
        void Tick(object sender,EventArgs e){
            if(closed||quitting)return;
            if(onVsync&&sender==tick&&watch.Elapsed.TotalSeconds-last<.054)return;
            double now=watch.Elapsed.TotalSeconds,dt=now-last;last=now;
            if(now>=checkAt)CheckDesktop(now);
            Point mouse=Desktop.GetCursorPixels();
            Point p=Local(mouse);
            if(Model.Holding){
                if(Mouse.LeftButton==MouseButtonState.Released)CancelGrip();
                else Model.Travel(mouse.X,mouse.Y,dt,Factor);
            }
            CheckHold(now);
            double h=Model.FaceHeight;
            double dx=p.X,dy=p.Y+.62*h;
            double distance=Math.Sqrt(dx*dx+dy*dy),look=1-Fx.Smooth((distance-270)/640);
            if(Model.Through||Panel.IsVisible)look*=.5;
            double x=look*Fx.Clamp(dx/136,-1,1),y=look*Fx.Clamp(dy/125,-1,1);
            double energy=0;
            if(Model.Mode==Activity.Rhythm&&!Model.Hidden){
                if(meter==null)meter=new OutputPeak();
                energy=meter.Read();
            }else if(meter!=null){meter.Dispose();meter=null;}
            Model.Quiet=Panel.IsVisible;
            if(!Testing)OfficeInput(now,mouse);
            Model.Observe(now,dx,dy,distance,!pressed&&!Panel.IsVisible&&!TimerOver);
            Model.Tick(now,dt,x,y,energy,idle,!pressed&&!Panel.IsVisible);
            if(officeSignals!=null&&!InOffice)ReleaseOfficeInput();
            if(!Model.Hidden)Face.InvalidateVisual();
            if(Panel.IsVisible&&Math.Floor(now*4)!=lastTimerUpdate){
                lastTimerUpdate=Math.Floor(now*4);Panel.Face.InvalidateVisual();
            }
            if(tray!=null&&Math.Floor(now)!=Math.Floor(now-dt)) {
                string info="MIKU 01"+(Model.Clock.Active?(Model.Clock.Paused?" · 暂停 ":" · 专注 ")+Model.Clock.Label:" · 初音未来");
                if(Model.Through||Model.ManualHide)info+=" · 单击恢复";
                if(tray.Text!=info)tray.Text=info;
            }
            bool lively=Model.DeskMoving||pressed||Model.F.Pat<1.55||Model.F.Enter<.6||Model.F.Land<.62||Model.Pose==Pose.Dance||Model.Pose==Pose.Cheer||Model.HasCaption||Model.Life.IsMoving;
            bool animate=!Model.Hidden&&lively&&Model.Pose!=Pose.Sleep;
            Vsync(animate);
            int ms=Model.Hidden?240:animate?74:Model.Pose==Pose.Sleep?(lively?38:68):Model.Pose==Pose.Office?24:distance<350?23:37;
            if(ms!=interval){interval=ms;tick.Interval=TimeSpan.FromMilliseconds(ms);}
        }
        internal void Quit(){
            if(quitting||DeferUpdateExit())return;quitting=true;
            Close();
            if(!Testing&&Application.Current!=null)Application.Current.Shutdown();
        }
        void Cleanup(){
            ReleaseOfficeInput();
            tick.Stop();Vsync(false);
            if(!Testing){SystemEvents.DisplaySettingsChanged-=DisplaysChanged;SaveNow();}
            if(meter!=null)meter.Dispose();
            if(tray!=null){tray.Visible=false;tray.Dispose();}
            if(trayIcon!=null)trayIcon.Dispose();
            Panel.Close();
        }
    }
}
