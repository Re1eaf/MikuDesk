using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;

[assembly:AssemblyTitle("MIKU 01")]
[assembly:AssemblyDescription("初音未来桌宠 · MikuDesk")]
[assembly:AssemblyProduct("MikuDesk")]
[assembly:AssemblyVersion("2.7.0.0")]
[assembly:AssemblyFileVersion("2.7.0.0")]
[assembly:AssemblyCopyright("AE 模板 by 飞瞳 · 个人使用，请勿出售")]

namespace MikuDesk
{
    internal static class Program
    {
        [STAThread]
        static void Main(string[] args){
            if(AppUpdater.RunHelper(args))return;
            bool first;
            using(var wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\MikuDesk_01_Show_v1",out first)){
                if(!first){wake.Set();return;}
                try{
                    var app=new Application();
                    app.ShutdownMode=ShutdownMode.OnMainWindowClose;
                    Art.Load();
                    var pet=new PetWindow(Preferences.Load(Preferences.DefaultFile),wake,Preferences.DefaultFile);
                    pet.Loaded+=delegate{AppUpdater.NotifyStarted(args);};
                    foreach(string option in args){
                        int id;
                        if(option.StartsWith("--skin=",StringComparison.OrdinalIgnoreCase)
                           &&Int32.TryParse(option.Substring(7),out id)&&Costumes.Valid(id))
                            pet.Model.Wear(id);
                        else if(option.StartsWith("--plush=",StringComparison.OrdinalIgnoreCase)
                           &&Int32.TryParse(option.Substring(8),out id)&&PlushWardrobe.Valid(id))
                            pet.Model.WearPlush(id);
                    }
                    if(Array.IndexOf(args,"--office")>=0)pet.Model.Office();
                    else if(Array.IndexOf(args,"--rhythm")>=0)pet.Model.Rhythm();
                    app.Run(pet);
                }catch(Exception err){
                    MessageBox.Show("启动或运行时遇到问题。\n"+err.GetBaseException().Message,"MIKU 01",MessageBoxButton.OK,MessageBoxImage.Error);
                }
            }
        }
    }
}
