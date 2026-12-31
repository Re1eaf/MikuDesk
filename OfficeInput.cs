using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace MikuDesk
{
    // Only the Office window subscribes. InputSink does not take focus, suppress
    // normal mouse messages, or replace the existing left-drag and right-menu UI.
    internal sealed class PressSignal : IDisposable
    {
        const int InputMessage=0x00ff;
        const uint InputSink=0x100,Remove=1,ReadInput=0x10000003,KeyboardType=1,MouseType=0;
        const ushort Break=1,MouseUsage=2,KeyboardUsage=6;
        [StructLayout(LayoutKind.Sequential)]
        struct Device { internal ushort Page,Usage; internal uint Flags; internal IntPtr Target; }
        [StructLayout(LayoutKind.Sequential)]
        struct Header { internal uint Type,Size; IntPtr device,parameter; }
        // Only the transition flags are exposed. There are no fields for key
        // codes, text, mouse movement, positions or device-specific data.
        [StructLayout(LayoutKind.Explicit,Size=24)]
        struct Transition {
            [FieldOffset(2)] internal ushort KeyFlags;
            [FieldOffset(4)] internal ushort MouseButtons;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct Packet { internal Header Header; internal Transition Edge; }

        [DllImport("user32.dll",SetLastError=true)]
        static extern bool RegisterRawInputDevices(ref Device first,uint count,uint size);
        [DllImport("user32.dll",SetLastError=true)]
        static extern uint GetRawInputData(IntPtr source,uint command,out Packet result,ref uint bytes,uint headerBytes);

        static readonly uint HeaderBytes=(uint)Marshal.SizeOf(typeof(Header)),
            DeviceBytes=(uint)Marshal.SizeOf(typeof(Device)),PacketBytes=(uint)Marshal.SizeOf(typeof(Packet));
        readonly Action pressed;
        readonly Action<DeskButton> clicked;
        readonly HwndSource window;
        internal bool KeyboardActive{get;private set;}
        internal bool MouseActive{get;private set;}
        bool installed,disposed;

        internal PressSignal(Window host,Action onKey,Action<DeskButton> onClick){
            window=HwndSource.FromHwnd(new WindowInteropHelper(host).Handle);
            pressed=onKey;clicked=onClick;
        }
        bool Register(ushort usage,bool on){
            var device=new Device{Page=1,Usage=usage,Flags=on?InputSink:Remove,Target=on?window.Handle:IntPtr.Zero};
            return RegisterRawInputDevices(ref device,1,DeviceBytes);
        }
        internal void Enable(){
            if(disposed||window==null||window.IsDisposed)return;
            // Retry only the device that failed. One unavailable device must
            // not prevent the other from receiving events.
            if(pressed!=null&&!KeyboardActive)KeyboardActive=Register(KeyboardUsage,true);
            if(clicked!=null&&!MouseActive)MouseActive=Register(MouseUsage,true);
            if(!installed&&(KeyboardActive||MouseActive)){
                window.AddHook(OnMessage);installed=true;
            }
        }
        internal static bool IsPress(uint size,uint type,ushort flags){
            return (size==HeaderBytes+16||size==PacketBytes)&&type==KeyboardType&&(flags&Break)==0;
        }
        internal static DeskButton MousePress(uint size,uint type,ushort buttons){
            if(size!=PacketBytes||type!=MouseType)return DeskButton.None;
            // RAWMOUSE.usButtonFlags is a bit field. Ignore releases, wheel
            // rotation and movement, even when the mouse is polled at high rates.
            if((buttons&0x0001)!=0)return DeskButton.Left;
            if((buttons&0x0004)!=0)return DeskButton.Right;
            if((buttons&0x0010)!=0)return DeskButton.Middle;
            return DeskButton.None;
        }
        IntPtr OnMessage(IntPtr handle,int msg,IntPtr wp,IntPtr lp,ref bool handled){
            if(msg==InputMessage&&!disposed&&lp!=IntPtr.Zero){
                uint length=PacketBytes;
                Packet data;
                uint read=GetRawInputData(lp,ReadInput,out data,ref length,HeaderBytes);
                if(read!=uint.MaxValue&&data.Header.Size==read){
                    if(data.Header.Type==MouseType&&MouseActive){
                        var button=MousePress(read,data.Header.Type,data.Edge.MouseButtons);
                        if(button!=DeskButton.None)clicked(button);
                    }else if(KeyboardActive&&IsPress(read,data.Header.Type,data.Edge.KeyFlags))pressed();
                }
                data=default(Packet);
            }
            return IntPtr.Zero;
        }
        public void Dispose(){
            if(disposed)return;
            disposed=true;
            if(installed&&!window.IsDisposed)window.RemoveHook(OnMessage);
            if(MouseActive)Register(MouseUsage,false);
            if(KeyboardActive)Register(KeyboardUsage,false);
            installed=MouseActive=KeyboardActive=false;
        }
    }

    internal sealed partial class PetWindow
    {
        PressSignal officeSignals;
        bool previousActive;
        int fallbackButtons;
        Point previousMouse;
        double retryAt;
        bool InOffice{get{return !closed&&!quitting&&IsVisible&&!Panel.IsVisible&&!pressed&&Model.AcceptDeskInput;}}
        void BeatNow(){
            if(!InOffice)return;
            Model.KeyBeat(watch.Elapsed.TotalSeconds);
            if(!Testing)Vsync(true);
        }
        void ClickNow(DeskButton button){
            if(!InOffice||button==DeskButton.None)return;
            // The pet's own props and face already respond through WPF.
            // Through mode leaves those same pixels available to the app beneath.
            if(!Model.Through&&Desktop.PointerOnPet(this))return;
            Model.MouseBeat(watch.Elapsed.TotalSeconds,button);
            if(!Testing)Vsync(true);
        }
        void ReleaseOfficeInput(){
            previousActive=false;fallbackButtons=0;retryAt=0;
            if(officeSignals!=null){officeSignals.Dispose();officeSignals=null;}
        }
        internal void OfficeInput(double now,Point mouse){
            if(!InOffice){ReleaseOfficeInput();return;}
            if(officeSignals==null)officeSignals=new PressSignal(this,BeatNow,ClickNow);
            if((!officeSignals.KeyboardActive||!officeSignals.MouseActive)&&now>=retryAt){
                var previous=Model.InputWarning;
                officeSignals.Enable();
                Model.OfficeUnavailable=!officeSignals.KeyboardActive;
                Model.MouseUnavailable=!officeSignals.MouseActive;
                if(Model.InputWarning!=null&&Model.InputWarning!=previous)Model.Say(Model.InputWarning,2.8);
                retryAt=now+8;
            }
            if(!officeSignals.MouseActive){
                // Best-effort fallback if Windows declines the mouse subscription.
                // Never poll and process a raw down for the same device at once.
                int held=(Mouse.LeftButton==MouseButtonState.Pressed?1:0)|
                    (Mouse.RightButton==MouseButtonState.Pressed?4:0)|(Mouse.MiddleButton==MouseButtonState.Pressed?16:0);
                int newlyDown=held&~fallbackButtons;
                if(previousActive&&newlyDown!=0)ClickNow((newlyDown&1)!=0?DeskButton.Left:(newlyDown&4)!=0?DeskButton.Right:DeskButton.Middle);
                fallbackButtons=held;
            }
            if(previousActive){
                Vector movement=(mouse-previousMouse)/ScreenScale;
                // Position sampling is only for the sweep. Even a stationary
                // press or a press during a monitor warp arrives independently.
                if(movement.LengthSquared<600*600)
                    Model.PointerBeat(now,movement.X,movement.Y,false);
            }
            previousMouse=mouse;previousActive=true;
        }
    }
}
