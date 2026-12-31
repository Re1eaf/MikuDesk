using System;

namespace MikuDesk
{
    // Frame snapshots can outlive a pose during a transition. Keep its hand
    // positions and lights by value so a new key never moves the outgoing pose.
    internal enum DeskButton { None, Left, Right, Middle }
    internal struct DeskMotion {
        internal double L,R,Typing,Nod,Glance,Rest,Mouse,MouseX,MouseY,Click;
        internal double LeftX,RightX,LeftLift,RightLift,Trail,Sweep;
        internal int Expression;
        internal DeskButton Button;
        internal double ClickReturn,ClickWave;
        internal static double ScaleFor(int look){return look==0?.82:.965;}
        internal static double SurfaceFor(int look){return look==0?-34:-95;}
    }
    internal partial class Frame {
        internal DeskMotion Work;
    }

    internal partial class Companion
    {
        readonly TypingMotion fingers=new TypingMotion();
        internal bool OfficeUnavailable,MouseUnavailable;
        internal string InputWarning {get{return OfficeUnavailable?(MouseUnavailable?"键鼠响应暂不可用":"按键响应暂不可用"):MouseUnavailable?"鼠标点击响应受限":null;}}
        internal bool AcceptDeskInput{get{return Mode==Activity.Office&&Pose==Pose.Office&&!Holding&&!Quiet&&!Hidden;}}
        internal bool DeskMoving{get{return Pose==Pose.Office&&fingers.Moving(Now);}}
        internal void Office(){
            if(Holding)return;
            bool off=Mode==Activity.Office;
            afterShow=null;
            Mode=off?(Clock.Active?Activity.Focus:Activity.Idle):Activity.Office;
            AutoNap=false;partyAt=-90;lastPat=-90;dropAt=-90;
            ClearCaption();Rub=0;
            UpdatePose();
        }
        internal void KeyBeat(double now){
            if(AcceptDeskInput)fingers.Beat(now);
        }
        internal void PointerBeat(double now,double dx,double dy,bool click){
            if(AcceptDeskInput)fingers.Pointer(now,dx,dy,click?DeskButton.Left:DeskButton.None);
        }
        internal void MouseBeat(double now,DeskButton button){
            if(AcceptDeskInput&&button!=DeskButton.None)fingers.Pointer(now,0,0,button);
        }
        // A local tap on the depicted props is also a way to try the two
        // actions. Only on-screen geometry supplies the optional tap position.
        internal bool DeskProp(double x,double y,bool play=false){
            if(!AcceptDeskInput||F.Transition<.85)return false;
            double unit=DeskMotion.ScaleFor(F.Look);
            double u=x/unit,v=(y-DeskMotion.SurfaceFor(F.Look))/unit;
            if(v< -10.5||v>10.5)return false;
            if(u>=-22&&u<=52){
                if(play)fingers.Beat(Now,u);
                return true;
            }
            if(u>=54&&u<=85){
                if(play)fingers.Pointer(Now,(u-69)*2,v,DeskButton.Left);
                return true;
            }
            return false;
        }
        void ResetOffice(){fingers.Reset();F.Work=default(DeskMotion);}
        void StepOffice(double now,double dt){
            if(Hidden){ResetOffice();return;}
            fingers.Advance(ref F.Work,now,dt,Pref.Life);
        }
    }

    // Driven only by the occurrence of a press. Left/right hands and highlighted
    // keys are choreographed locally, independent of keyboard layout and text.
    internal sealed class TypingMotion
    {
        double lAt,rAt,lastBeat,lastMouse,clickAt,lookAt,mousePower,yaw,pitch,pace,bounce,follow,start;
        double lTarget,rTarget,lGain,rGain,travel;
        int phrase,accent,look;
        const double ContactPeriod=.124;
        double nextGlance,nextClick;
        DeskButton button,pending;
        bool nextRight;
        internal TypingMotion(){Reset();}
        internal void Reset(){
            lAt=rAt=lastBeat=lastMouse=clickAt=lookAt=-1000;
            mousePower=yaw=pitch=pace=bounce=follow=travel=lTarget=rTarget=0;
            nextClick=-1000;button=pending=DeskButton.None;
            nextRight=false;phrase=accent=look=0;lGain=rGain=1;start=-1;nextGlance=-1000;
        }
        internal bool Moving(double now){
            return now-lastBeat<.79 || now-lastMouse<1.12 || now-clickAt<.43 ||
                now-lookAt>=0&&now-lookAt<1.34 || bounce>.01;
        }
        internal void Beat(double now,double? tapX=null){
            double between=now-lastBeat;
            if(between<.039)return;
            if(between>1.15){phrase=0;pace=0;}
            // On a switch from the mouse, the free hand begins immediately.
            bool clickBusy=now-clickAt<.195||pending!=DeskButton.None;
            bool right=nextRight&&travel<.42;
            if(now-lAt<.09&&travel<.55)right=true;
            if(tapX.HasValue)right=tapX.Value>=15&&travel<.42;
            if(clickBusy)right=false;
            double gain=1-.18*Fx.Smooth((.105-between)/.06);
            if(right){
                rAt=now;rGain=gain;
                rTarget=tapX.HasValue?Fx.Clamp(tapX.Value-30,-11,13):5.4*Math.Sin(2.79*accent+.2)+1.7*Math.Sin(.77*accent);
            }else{
                lAt=now;lGain=gain;
                lTarget=tapX.HasValue?Fx.Clamp(tapX.Value+1,-13,11):5.2*Math.Sin(2.13*accent-.65)-1.9*Math.Cos(1.11*accent);
            }
            nextRight=!right;
            // The small pattern counter is not tied to a character or a physical key.
            accent=(accent+1)%53;
            phrase=Math.Min(6,phrase+1);
            pace=Fx.Mix(pace,1-Fx.Smooth((between-.08)/.46),.49);
            // Do not replay stale pointer motion as the typing hand rises.
            if(!clickBusy)lastMouse=-1000;
            mousePower=0;
            lastBeat=now;
            if(phrase>=4&&now>=nextGlance){
                lookAt=now+1.08+.25*Math.Sin(.83*accent);
                look=accent%4;
            }
            else lookAt=-1000;
        }
        void PromoteClick(double now){
            if(pending==DeskButton.None||now<nextClick)return;
            button=pending;clickAt=nextClick;pending=DeskButton.None;
        }
        internal void Pointer(double now,double dx,double dy,DeskButton kind){
            double dist=Math.Sqrt(dx*dx+dy*dy);
            bool click=kind!=DeskButton.None;
            if(click){
                PromoteClick(now);
                // The arm needs a short reach from the keys. Keep one further
                // press for a double click, with no backlog after a rapid burst.
                if(now<clickAt+ContactPeriod){
                    nextClick=clickAt+ContactPeriod;pending=kind;
                }else{
                    clickAt=now+.082*(1-travel);button=kind;
                }
                mousePower=1;lookAt=-1000;
            }
            if(dist<.6&&!click)return;
            mousePower=Math.Min(1,mousePower+Math.Min(.77,dist*.026));
            if(mousePower>=.17)lastMouse=now;
            yaw=Fx.Clamp(yaw+dx*.021,-1,1);
            pitch=Fx.Clamp(pitch+dy*.026,-1,1);
        }
        static double Depression(double t){
            // Fast contact followed by a longer return, independent for both hands.
            return Frame.Arch(t,0,.036,.067,.203);
        }
        internal void Advance(ref DeskMotion a,double now,double dt,int life){
            dt=Fx.Clamp(dt,.001,.12);
            if(start<0)start=now;
            double left=now-lAt,right=now-rAt,quiet=now-lastBeat,idle=now-Math.Max(start,Math.Max(lastMouse,lastBeat));
            double key=1-Fx.Smooth((quiet-.17)/(.43+.25*pace));
            PromoteClick(now);
            double pressAge=now-clickAt;
            double contact=1-Fx.Smooth((pressAge-.152)/.095);
            double useMouse=Math.Max(contact,(1-Fx.Smooth((now-lastMouse-.52)/.56))*Fx.Smooth((quiet-.035)/.19));
            travel=Fx.Decay(travel,useMouse,useMouse>travel?14:21,dt);
            a.Mouse=travel;
            a.MouseX=Fx.Decay(a.MouseX,yaw,19,dt);
            a.MouseY=Fx.Decay(a.MouseY,pitch,19,dt);
            yaw*=Math.Exp(-dt*3.6);pitch*=Math.Exp(-dt*4.4);mousePower*=Math.Exp(-dt*8);
            a.Button=button;
            a.Click=Frame.Arch(pressAge,0,.041,.07,ContactPeriod);
            a.ClickReturn=Fx.Pulse(pressAge-.101,.07,.186);
            a.ClickWave=pressAge<0||pressAge>.335?0:Math.Max(.001,pressAge/.335);
            a.L=lGain*Depression(left);a.R=rGain*Depression(right);
            a.LeftLift=Fx.Pulse(left-.075,.095,.247);
            a.RightLift=Fx.Pulse(right-.075,.095,.247);
            a.LeftX=Fx.Decay(a.LeftX,lTarget*(1-Fx.Smooth((left-.6)/.54)),23,dt);
            a.RightX=Fx.Decay(a.RightX,rTarget*(1-Fx.Smooth((right-.6)/.54)),23,dt);
            double typingTarget=key*(.68+.32*pace);
            a.Typing=Fx.Decay(a.Typing,typingTarget,typingTarget>a.Typing?23:7,dt);
            bounce=Fx.Decay(bounce,Math.Max(a.L,a.R),12,dt);
            follow=Fx.Decay(follow,bounce,7,dt);
            a.Nod=bounce;a.Trail=follow;
            a.Sweep=Fx.Decay(a.Sweep,a.R-a.L,7,dt);
            double glance=life==0?0:Frame.Arch(now-lookAt,0,.34,.68,1.33)*(1-key)*(1-useMouse);
            // Finishing short phrases in quick succession should not repeat the same look up.
            if(glance>.46&&now>=nextGlance)nextGlance=now+9.4+3.5*Math.Sin(.59*accent);
            a.Glance=Fx.Decay(a.Glance,glance,12,dt);a.Expression=look;
            a.Rest=Fx.Decay(a.Rest,Fx.Smooth((idle-4.7)/3.8),idle>4.7?3.6:9.4,dt);
        }
    }
}
