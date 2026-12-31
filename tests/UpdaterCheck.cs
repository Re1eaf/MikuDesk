using System;
using System.IO;
using System.Text;

namespace MikuDesk
{
    internal partial class Studio
    {
        static UpdateRelease ReadTestRelease(string json){
            using(var stream=new MemoryStream(Encoding.UTF8.GetBytes(json)))
                return AppUpdater.Parse(stream,new Version(2,9,0,0));
        }
        static void CheckUpdater(){
            string digest=new string('a',64);
            string sample="{\"tag_name\":\"v2.10.0\",\"draft\":false,\"prerelease\":false,\"assets\":[{\"name\":\"MikuDesk.exe\",\"state\":\"uploaded\",\"size\":100,\"digest\":\"sha256:"+digest+"\"}]}";
            var next=ReadTestRelease(sample);
            Verify(next!=null&&next.Version=="2.10.0"&&next.Size==100&&next.Hash==digest,"valid numeric upgrade");
            foreach(var older in new[]{"2.9.0","2.8.12","1.99.99"})
                Verify(ReadTestRelease(sample.Replace("2.10.0",older))==null,"downgrade or same version");
            Verify(ReadTestRelease(sample.Replace("false","true"))==null,"unpublished version");
            foreach(var invalid in new[]{sample.Replace("v2.10.0","v02.10.0"),sample.Replace("v2.10.0","v2.10.0-rc1"),
                    sample.Replace("v2.10.0","v2.10.0/../x"),sample.Replace("v2.10.0","v99999.10.0"),
                    sample.Replace("MikuDesk.exe","other.exe"),sample.Replace("uploaded","new"),
                    sample.Replace(digest,"zzz"),sample.Replace("sha256:","md5:"),sample.Replace("100","999999999")}){
                bool rejected=false;
                try{ReadTestRelease(invalid);}catch(InvalidDataException){rejected=true;}
                Verify(rejected,"invalid release accepted");
            }
            Verify(AppUpdater.Trusted(new Uri("https://release-assets.githubusercontent.com/example"),true),"release CDN");
            foreach(string uri in new[]{"http://github.com/a","https://github.com.evil.example/a","https://github.com:9443/a",
                    "https://example.org@github.com/a","file:///C:/example","https://api.github.com/other"})
                Verify(!AppUpdater.Trusted(new Uri(uri),true)&&!AppUpdater.Trusted(new Uri(uri),false),"untrusted URL");

            string dir=System.IO.Path.GetFullPath("checks");
            string prefs=System.IO.Path.Combine(dir,"preferences-test.ini");
            File.WriteAllText(prefs,"skin=3\nzoom=115\n");
            var p=Preferences.Load(prefs);
            Verify(p.AutoUpdate,"default check for old preferences");
            p.AutoUpdate=false;
            Verify(p.Save(prefs),"save update preferences");
            p=Preferences.Load(prefs);
            Verify(!p.AutoUpdate&&p.Skin==3&&p.Percent==115,"preserve old preferences and opt-out");

            string built=System.IO.Path.GetFullPath("MikuDesk.exe");
            var pkg=new UpdateRelease{Version=AppUpdater.CurrentVersion,Hash=AppUpdater.HashFile(built),Size=new FileInfo(built).Length};
            foreach(bool corrupt in new[]{false,true}){
                if(corrupt){pkg.Hash=digest;pkg.Version="99.0.0";}
                bool rejected=false;
                try{AppUpdater.VerifyPackage(pkg,built);}catch(InvalidDataException){rejected=true;}
                Verify(rejected,corrupt?"wrong hash accepted":"same binary accepted");
            }

            string target=System.IO.Path.Combine(dir,"old.tmp"),stage=System.IO.Path.Combine(dir,"new.tmp"),backup=System.IO.Path.Combine(dir,"old.bak");
            File.WriteAllText(target,"old");
            File.WriteAllText(stage,"new");
            bool failed=false;
            try{AppUpdater.ReplaceAndStart(stage,target,backup,delegate{return false;});}
            catch(IOException){failed=true;}
            Verify(failed&&File.ReadAllText(target)=="old","failed startup must restore previous version");
            File.WriteAllText(stage,"new");
            AppUpdater.ReplaceAndStart(stage,target,backup,delegate{return File.ReadAllText(target)=="new";});
            Verify(File.ReadAllText(target)=="new"&&!File.Exists(backup),"swap cleanup");
            Console.WriteLine("Updates OK: release selection, download hosts, digest, opt-out, replacement and rollback.");
        }
    }
}
