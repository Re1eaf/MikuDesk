using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MikuDesk
{
    internal partial class Studio
    {
        static List<Hit> UpdateLayout(PetWindow host,PanelFace face){
            var size=new Size(Ui.Width,Ui.Height);
            face.InvalidateVisual();
            face.Measure(size);face.Arrange(new Rect(size));face.UpdateLayout();
            var surface=new RenderTargetBitmap(Ui.Width,Ui.Height,96,96,PixelFormats.Pbgra32);
            surface.Render(face);
            var picture=new DrawingGroup();
            using(var dc=picture.Open()){
                var ui=new Ui(dc){Updates=host.Updates};
                ui.Panel(host.Model,face.Page);
                var frame=new Rect(0,0,Ui.W,Ui.H);
                for(int i=0;i<ui.Hits.Count;i++){
                    var target=ui.Hits[i];
                    Verify(frame.Contains(target.Bounds),"Update panel overflow: "+target.Id);
                    var box=target.Bounds;
                    var hit=face.HitAt(new Point(Ui.Pad+box.X+box.Width/2,Ui.Pad+box.Y+box.Height/2));
                    Verify(hit!=null&&hit.Id==target.Id,"Missing hit target: "+target.Id);
                    for(int j=0;j<i;j++){
                        var r=Rect.Intersect(target.Bounds,ui.Hits[j].Bounds);
                        Verify(r.IsEmpty||r.Width<=0||r.Height<=0,"Update controls overlap: "+target.Id);
                    }
                }
                return ui.Hits;
            }
        }
        // The testing flag suppresses all registry, preference, tray and network actions.
        static void CheckUpdateUI(){
            var prefs=new Preferences{First=false,X=500,Y=430};
            var host=new PetWindow(prefs,null,null,true);
            var face=new PanelFace(host,host.Panel);
            var u=host.Updates;
            try{
                face.Activate("settings");
                Verify(UpdateLayout(host,face).Exists(h=>h.Id=="updates"),"Update entry missing");
                face.Activate("updates");
                Verify(face.Page==Page.Updates&&prefs.AutoUpdate,"Update defaults");
                var items=UpdateLayout(host,face);
                Verify(items.Exists(h=>h.Id=="startup")&&items.Exists(h=>h.Id=="autoUpdate"),"Startup controls missing");
                Verify(items.Exists(h=>h.Id=="checkUpdate")&&!items.Exists(h=>h.Id=="installUpdate"),"No release yet");
                face.Activate("autoUpdate");
                Verify(!prefs.AutoUpdate,"Cannot disable startup update check");
                u.Startup=false;
                u.Checking=true;
                Verify(!UpdateLayout(host,face).Exists(h=>h.Id=="checkUpdate"),"Duplicate check allowed");
                u.Checking=false;
                u.Startup=true;
                u.Checked=true;
                u.Release=new UpdateRelease{Version="2.7.1"};
                host.Model.StartFocus();
                Verify(UpdateLayout(host,face).Exists(h=>h.Id=="installUpdate"),"Install action missing");
                u.Downloading=true;
                Verify(!UpdateLayout(host,face).Exists(h=>h.Id=="installUpdate"||h.Id=="checkUpdate"),"Concurrent download allowed");
                u.Downloading=false;
                u.Installing=true;
                Verify(u.Busy&&!UpdateLayout(host,face).Exists(h=>h.Id=="installUpdate"||h.Id=="checkUpdate"),"Concurrent install allowed");
                host.Model.StopFocus();
                face.Activate("focus");
                face.Activate("start");
                Verify(face.Page==Page.Updates&&!host.Model.Clock.Active,"Started a focus timer during handoff");
                u.Installing=false;
                host.Model.StartFocus();
                u.Error="无法连接 GitHub，请检查网络后重试。";
                Verify(UpdateLayout(host,face).Exists(h=>h.Id=="checkUpdate"),"Retry action missing");
                face.Activate("back");
                Verify(face.Page==Page.Settings&&host.Model.Clock.Active,"Back must preserve focus timer");
                face.Activate("back");
                Verify(face.Page==Page.Home&&!host.HasTray&&!host.IsVisible,"Update test side effects");
                Console.WriteLine("Update UI OK: settings, startup, version check, download, retry and focus timer.");
            }finally{host.Close();}
        }
    }
}
