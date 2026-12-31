using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;

namespace MikuDesk
{
    internal static partial class AppUpdater
    {
        // The helper is a disposable copy of the running version. No PowerShell, shell
        // commands, elevation or user-supplied destination path are involved.
        static readonly string Executable=typeof(AppUpdater).Assembly.Location;
        internal static string Sidecar(Guid id,string suffix){
            return Path.Combine(Path.GetDirectoryName(Executable),"MikuDesk-"+id.ToString("N")+"."+suffix);
        }
        static string Signal(Guid id,string step){return @"Local\MikuDesk-"+id.ToString("N")+"-"+step;}
        internal static void Discard(string path){
            try{if(!String.IsNullOrEmpty(path))File.Delete(path);}
            catch(IOException){}catch(UnauthorizedAccessException){}
        }
        static Process Start(string file,string args){
            return Process.Start(new ProcessStartInfo(file,args){
                UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(file)
            });
        }
        static bool WaitForSignal(Process child,EventWaitHandle signal,int seconds){
            var timer=Stopwatch.StartNew();
            while(timer.Elapsed.TotalSeconds<seconds){
                if(signal.WaitOne(80))return true;
                if(child.HasExited)return signal.WaitOne(0);
            }
            return false;
        }

        internal static void Install(UpdateRelease release,string path){
            Guid id;
            string name=Path.GetFileNameWithoutExtension(path);
            if(!name.StartsWith("MikuDesk-",StringComparison.Ordinal)||
               !Guid.TryParseExact(name.Substring("MikuDesk-".Length),"N",out id)||path!=Sidecar(id,"download"))
                throw new InvalidDataException("找不到本次更新的文件。");
            string worker=Sidecar(id,"helper.exe");
            try{
                VerifyPackage(release,path);
                File.Copy(Executable,worker);
                using(var ready=new EventWaitHandle(false,EventResetMode.AutoReset,Signal(id,"ready")))
                using(var parent=Process.GetCurrentProcess())
                using(var helper=Start(worker,"--apply-update "+id.ToString("N")+" "+parent.Id+" "+release.Version+" "+release.Hash)){
                    if(helper==null||!WaitForSignal(helper,ready,10))
                        throw new InvalidOperationException("更新助手未能启动，请检查文件权限后重试。");
                }
            }catch(Exception e){
                Discard(worker);
                if(e is InvalidDataException||e is InvalidOperationException)throw;
                throw new InvalidOperationException("无法启动更新，请将桌宠移至可写目录后重试。",e);
            }
        }

        // This runs before the single-instance check. Accept only a live copy of
        // this application as parent and derive the replacement target from it.
        internal static bool RunHelper(string[] args){
            if(args.Length==0||args[0]!="--apply-update")return false;
            Guid id;
            int pid;
            if(args.Length!=5||!Guid.TryParseExact(args[1],"N",out id)||
               !Int32.TryParse(args[2],NumberStyles.None,CultureInfo.InvariantCulture,out pid)||
               !String.Equals(Executable,Sidecar(id,"helper.exe"),StringComparison.OrdinalIgnoreCase))return true;
            string target,stage=Sidecar(id,"download"),backup=Sidecar(id,"bak");
            UpdateRelease release;
            try{
                using(var ready=EventWaitHandle.OpenExisting(Signal(id,"ready")))
                using(var parent=Process.GetProcessById(pid)){
                    target=parent.MainModule.FileName;
                    if(!String.Equals(Path.GetDirectoryName(target),Path.GetDirectoryName(Executable),StringComparison.OrdinalIgnoreCase)||
                       !String.Equals(Path.GetExtension(target),".exe",StringComparison.OrdinalIgnoreCase)||
                       String.Equals(target,Executable,StringComparison.OrdinalIgnoreCase)||HashFile(target)!=HashFile(Executable))return true;
                    release=new UpdateRelease{Version=args[3],Hash=args[4],Size=new FileInfo(stage).Length};
                    VerifyPackage(release,stage);
                    ready.Set();
                    if(!parent.WaitForExit(30000))return true;
                }
            }catch(Exception){return true;} // Parent keeps running if the handshake fails.

            try{
                if(HashFile(target)!=HashFile(Executable))throw new IOException("磁盘上的桌宠已变更。");
                VerifyPackage(release,stage);
                ReplaceAndStart(stage,target,backup,delegate{
                    using(var started=new EventWaitHandle(false,EventResetMode.AutoReset,Signal(id,"loaded"))){
                        VerifyPackage(release,target);
                        using(var child=Start(target,"--update-started "+id.ToString("N"))){
                            if(child==null)return false;
                            // Never kill a slow startup. Leave the backup intact if
                            // the window hasn't confirmed loading but the process lives.
                            if(WaitForSignal(child,started,45))return true;
                            if(!child.HasExited)throw new TimeoutException();
                            return false;
                        }
                    }
                });
            }catch(TimeoutException){
                MessageBox.Show("尚未收到新版的启动确认。旧版已保留在\n"+backup,"MikuDesk · 更新");
            }catch(Exception){
                Discard(stage);
                try{
                    if(File.Exists(target)&&HashFile(target)==HashFile(Executable)){
                        using(Start(target,"--update-restored "+id.ToString("N"))){}
                        return true;
                    }
                }catch(Exception){}
                MessageBox.Show("未能完成更新，请重新启动桌宠。"+(File.Exists(backup)?"\n旧版备份保留在\n"+backup:""),"MikuDesk · 更新");
            }
            return true;
        }

        internal static void ReplaceAndStart(string stage,string target,string backup,Func<bool> launch){
            File.Replace(stage,target,backup);
            try{
                if(!launch())throw new IOException("未能启动新版。");
            }catch(TimeoutException){throw;}
             catch{
                File.Replace(backup,target,null);
                throw;
            }
            Discard(backup);
        }

        // A successful process creation alone doesn't prove the WPF window loaded.
        internal static void NotifyStarted(string[] args){
            Guid id;
            if(args.Length!=2||!Guid.TryParseExact(args[1],"N",out id))return;
            if(args[0]=="--update-started"){
                try{using(var loaded=EventWaitHandle.OpenExisting(Signal(id,"loaded")))loaded.Set();}
                catch(WaitHandleCannotBeOpenedException){return;}
            }else if(args[0]=="--update-restored"){
                MessageBox.Show("更新未完成，已恢复原版本。请稍后重试。","MikuDesk · 更新");
            }else return;
            ThreadPool.QueueUserWorkItem(delegate{
                string worker=Sidecar(id,"helper.exe");
                for(int n=0;n<40&&File.Exists(worker);n++){
                    Thread.Sleep(250);
                    Discard(worker);
                }
            });
        }
    }
}
