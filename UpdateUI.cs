using System;
using System.Threading.Tasks;
using System.Windows;
using Forms=System.Windows.Forms;

namespace MikuDesk
{
    // Only touch these fields from the WPF dispatcher. Painting must never do I/O.
    internal sealed class UpdateStatus
    {
        internal bool? Startup;
        internal string StartupError,Error;
        internal bool Checking,Downloading,Installing,Checked;
        internal UpdateRelease Release;
        internal bool Busy { get {return Checking||Downloading||Installing;} }
    }

    internal sealed partial class PetWindow
    {
        internal readonly UpdateStatus Updates=new UpdateStatus();
        bool exitAfterInstall;

        // Keep the parent alive until the helper either owns the update or has failed.
        bool DeferUpdateExit(){
            if(!Updates.Installing)return false;
            exitAfterInstall=true;
            return true;
        }

        internal void ReadStartup(){
            if(Testing)return;
            try{
                Updates.Startup=StartupRegistration.IsEnabled();
                Updates.StartupError=null;
            }catch(Exception ex){
                Updates.Startup=null;
                Updates.StartupError=ex.Message;
            }
        }
        internal void ToggleStartup(){
            if(Testing)return;
            if(!Updates.Startup.HasValue){ReadStartup();return;}
            bool enable=!Updates.Startup.Value;
            try{
                StartupRegistration.SetEnabled(enable);
                Updates.Startup=enable;
                Updates.StartupError=null;
            }catch(Exception ex){Updates.StartupError=ex.Message;}
        }
        void UpdateNotice(string message){
            if(!HasTray||closed||quitting||Testing)return;
            if(Panel.IsVisible&&Panel.Face.Page==Page.Updates)return;
            tray.ShowBalloonTip(6000,"MikuDesk",message+"\n点击查看「更新与启动」",Forms.ToolTipIcon.Info);
        }
        internal async void CheckUpdates(bool automatic){
            if(Testing||closed||quitting||Updates.Busy)return;
            Updates.Checking=true;
            Updates.Release=null;
            Updates.Error=null;
            Panel.Face.InvalidateVisual();
            try{
                var latest=await Task.Run(()=>AppUpdater.Check());
                if(closed||quitting)return;
                Updates.Release=latest;
                Updates.Checked=true;
                if(!automatic||(Model.Pref.AutoUpdate&&latest!=null))
                    UpdateNotice(latest==null?"已是最新版本":"发现新版本 v"+latest.Version);
            }catch(Exception ex){
                Updates.Error=ex.Message;
                if(!automatic)UpdateNotice("检查失败，请稍后重试");
            }finally{
                Updates.Checking=false;
                if(!closed&&!quitting)Panel.Face.InvalidateVisual();
            }
        }
        internal async void InstallUpdate(){
            if(Testing||closed||quitting||Updates.Busy||Updates.Release==null)return;
            var release=Updates.Release;
            Updates.Downloading=true;
            Updates.Error=null;
            Panel.Face.InvalidateVisual();
            string path=null;
            try{
                path=await Task.Run(()=>AppUpdater.Download(release));
                if(closed||quitting)return;
                // A focus timer might also have been started during the download.
                if(Model.Clock.Active&&MessageBox.Show(this,
                    "安装 v"+release.Version+" 并重启会结束本次专注计时。\n仍要继续吗？",
                    "MikuDesk · 更新",MessageBoxButton.YesNo,MessageBoxImage.Question,
                    MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                if(closed||quitting)return;
                Updates.Installing=true;
                Updates.Downloading=false;
                Panel.Face.InvalidateVisual();
                await Task.Run(()=>AppUpdater.Install(release,path));
                path=null; // The installer now owns the file.
                exitAfterInstall=true;
            }catch(Exception ex){
                Updates.Error=ex.Message;
                if(!exitAfterInstall)UpdateNotice("更新失败，当前版本仍可使用");
            }finally{
                if(path!=null)AppUpdater.Discard(path);
                Updates.Downloading=Updates.Installing=false;
                if(!closed&&!quitting){
                    if(exitAfterInstall)Quit();
                    else Panel.Face.InvalidateVisual();
                }
            }
        }
    }

    internal partial class Ui
    {
        internal UpdateStatus Updates;

        void UpdateEntry(){
            bool available=Updates!=null&&Updates.Release!=null;
            Add("updates","开机自启 · 检查更新 · v"+AppUpdater.CurrentVersion,126,11,106,30);
            Box(126,12,106,28,10,Hot("updates")?Selected:Ice);
            if(available)Dot(137,26,3,Red);
            Text("更新与启动",173,26,12,Lagoon,Bold);
            Icon("forward",218,26,14,Lagoon);
        }
        void UpdatePage(){
            var u=Updates??new UpdateStatus();
            Text("v"+AppUpdater.CurrentVersion,224,26,12,Secondary,Display,1);
            if(u.Startup.HasValue){
                Option(0,"startup",u.StartupError==null?"开机自启":"开机自启 · 设置失败",u.Startup.Value,
                    u.StartupError??"登录 Windows 时启动此处的 MikuDesk");
            }else{
                Add("startup",u.StartupError??"重试读取开机自启设置",15,43,250,28);
                if(Hot("startup"))Box(14,43,252,28,9,Field);
                Text("开机自启 · 无法读取",22,57,12.7,Secondary,Normal,0);
                Text("重试",258,57,12,Lagoon,Bold,1);
            }
            Option(1,"autoUpdate","启动时自动检查更新",c.Pref.AutoUpdate);
            bool available=u.Release!=null;
            string title="MikuDesk 更新";
            string hint="通过 GitHub 检查，确认后才会下载";
            if(u.Installing){
                title="正在准备安装 v"+u.Release.Version;
                hint="更新助手就绪后将自动重启桌宠";
            }else if(u.Downloading){
                title="正在下载 v"+u.Release.Version;
                hint="校验通过后重启桌宠，请勿退出";
            }else if(u.Checking){
                title="正在检查更新";
                hint="可以收起面板，继续使用桌宠";
            }else if(u.Error!=null){
                title=available?"更新失败，已保留当前版本":"检查更新失败";
                hint=u.Error;
            }else if(available){
                title="发现新版本 v"+u.Release.Version;
                hint=c.Clock.Active?"重启会结束本次专注计时":"更新会保留衣装、位置和其他设置";
            }else if(u.Checked){
                title="已是最新版本";
                hint="当前版本 v"+AppUpdater.CurrentVersion;
            }
            Box(16,110,248,74,12,available&&u.Error==null?Ice:Field);
            Text(title,140,131,13.5,u.Error!=null?Alert:Graphite,Bold);
            var note=Run(hint,11.6,Secondary);
            note.TextAlignment=TextAlignment.Center;
            note.MaxTextWidth=230;
            note.MaxLineCount=2;
            note.Trimming=TextTrimming.CharacterEllipsis;
            d.DrawText(note,new Point(25,159-note.Height/2));
            // Keep different IDs so a pending mouse-up or keyboard repeat cannot start an install.
            if(u.Busy){
                Box(16,195,248,42,13,Field);
                Text(u.Installing?"正在启动更新助手…":u.Downloading?"正在下载并校验…":"正在检查…",140,216,13,Secondary,Bold);
            }else if(available){
                ActionButton("checkUpdate","check","重新检查",16,99,false);
                ActionButton("installUpdate","forward","下载并重启",121,143,true);
            }else{
                ActionButton("checkUpdate","check",u.Error==null?"检查更新":"重新检查",16,248,true);
            }
        }
    }
}
