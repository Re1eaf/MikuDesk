using System;
using System.IO;
using System.Reflection;
using System.Threading;
#if NEW_BUILD
[assembly:AssemblyVersion("2.10.0.0")]
#else
[assembly:AssemblyVersion("2.9.0.0")]
#endif

// Run the actual updater across separate processes, without loading the desktop,
// user settings or registry. Both tiny executables live under bin/checks.
namespace MikuDesk
{
    static class Probe
    {
        static int Main(string[] args){
            Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
            try{
                if(AppUpdater.RunHelper(args))return 0;
                if(args.Length==2&&args[0]=="--update-started"){
                    AppUpdater.NotifyStarted(args);
                    File.WriteAllText("started.txt",AppUpdater.CurrentVersion);
                    for(int i=0;i<80&&Directory.GetFiles(".","*.helper.exe").Length!=0;i++)
                        Thread.Sleep(100);
                    return 0;
                }
                var id=Guid.NewGuid();
                string stage=AppUpdater.Sidecar(id,"download");
                File.Copy("next.bin",stage);
                var release=new UpdateRelease{Version="2.10.0",Size=new FileInfo(stage).Length,Hash=AppUpdater.HashFile(stage)};
                AppUpdater.Install(release,stage);
                return 0;
            }catch(Exception e){
                File.WriteAllText("error.txt",e.ToString());
                return 1;
            }
        }
    }
}
