using System;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace MikuDesk
{
    internal static class StartupRegistration
    {
        const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        const string Name="MikuDesk";
        // Identifies registrations we can retarget if the user moves the portable exe.
        const string Suffix="\" --mikudesk-startup";
        static string Executable {get{return Assembly.GetEntryAssembly().Location;}}
        static string Command(string path){return "\""+path+Suffix;}
        static object Read(RegistryKey key){
            return key==null?null:key.GetValue(Name,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
        }
        internal static bool Matches(object value,string path){
            return String.Equals(value as string,Command(path),StringComparison.OrdinalIgnoreCase);
        }
        internal static bool IsEnabled(){
            try{
                using(var key=Registry.CurrentUser.OpenSubKey(RunKey))
                    return Matches(Read(key),Executable);
            }catch(Exception e){
                throw new InvalidOperationException("无法读取开机自启，请检查启动项权限。",e);
            }
        }

        internal static void Apply(object value,string path,bool enable,Action<string> write){
            if(Matches(value,path)){
                if(!enable)write(null);
                return;
            }
            if(!enable)return;
            if(value!=null){
                string prior=value as string;
                if(prior==null||!prior.StartsWith("\"",StringComparison.Ordinal)||
                   !prior.EndsWith(Suffix,StringComparison.Ordinal)||
                   prior.IndexOf('"',1)!=prior.Length-Suffix.Length)
                    throw new InvalidOperationException("已有同名的启动项。请先在 Windows 中检查 MikuDesk 启动项。");
            }
            string command=Command(path);
            if(command.Length>260)
                throw new InvalidOperationException("启动路径过长，请把桌宠移到较短的路径后重试。");
            write(command);
        }

        internal static void SetEnabled(bool enabled){
            try{
                using(var key=enabled?Registry.CurrentUser.CreateSubKey(RunKey):Registry.CurrentUser.OpenSubKey(RunKey,true)){
                    if(key==null){
                        if(!enabled)return;
                        throw new IOException();
                    }
                    Apply(Read(key),Executable,enabled,delegate(string command){
                        if(command==null)key.DeleteValue(Name,false);
                        else key.SetValue(Name,command,RegistryValueKind.String);
                    });
                    if(Matches(Read(key),Executable)!=enabled)throw new IOException();
                }
            }catch(InvalidOperationException){throw;}
             catch(Exception e){
                throw new InvalidOperationException("无法修改开机自启，请检查当前用户的启动项权限。",e);
            }
        }
    }
}
