using System;

namespace MikuDesk
{
    internal partial class Studio
    {
        static void CheckStartup(){
            // Exercise the same transitions as the registry adapter entirely in memory.
            string path=@"C:\桌宠 文件夹\MikuDesk.exe";
            string moved=@"D:\桌宠\MikuDesk.exe";
            object entry=null;
            int writes=0;
            Action<string> write=delegate(string value){entry=value;writes++;};
            Verify(!StartupRegistration.Matches(entry,path),"startup must default to off");
            StartupRegistration.Apply(entry,path,false,write);
            StartupRegistration.Apply(entry,path,true,write);
            Verify((string)entry=="\""+path+"\" --mikudesk-startup","quoted startup path");
            Verify(StartupRegistration.Matches(entry,path.ToUpperInvariant()),"Windows path matching");
            StartupRegistration.Apply(entry,path,true,write);
            Verify(writes==1&&!StartupRegistration.Matches(entry,moved),"repeat startup enable or moved executable");
            StartupRegistration.Apply(entry,moved,true,write);
            StartupRegistration.Apply(entry,path,false,write);
            Verify(writes==2&&StartupRegistration.Matches(entry,moved),"startup did not follow explicit move");
            StartupRegistration.Apply(entry,moved,false,write);
            Verify(writes==3&&entry==null,"disable current startup");
            foreach(object other in new object[]{42,"other.exe","\"other.exe\" --unrelated","\"x\" \"y\" --mikudesk-startup"}){
                StartupRegistration.Apply(other,path,false,write);
                bool rejected=false;
                try{StartupRegistration.Apply(other,path,true,write);}
                catch(InvalidOperationException){rejected=true;}
                Verify(rejected&&writes==3,"foreign startup entry changed");
            }
            bool tooLong=false;
            try{StartupRegistration.Apply(null,@"C:\"+new string('x',250)+".exe",true,write);}
            catch(InvalidOperationException){tooLong=true;}
            Verify(tooLong&&writes==3,"oversized startup command");
            Console.WriteLine("startup command, opt-in, relocation and collision handling OK (in memory)");
        }
    }
}
