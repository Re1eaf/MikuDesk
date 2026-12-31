using System;
using System.IO;
using System.Net;
using System.Net.Cache;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace MikuDesk
{
    internal sealed class UpdateRelease
    {
        internal string Version, Hash;
        internal long Size;
    }

    internal static partial class AppUpdater
    {
        const string Repository="Re1eaf/MikuDesk";
        const string Latest="https://api.github.com/repos/"+Repository+"/releases/latest";
        const long MaxPackage=64*1024*1024;
        static readonly Version Current=typeof(AppUpdater).Assembly.GetName().Version;
        internal static string CurrentVersion {get{return Current.ToString(3);}}

        [DataContract] sealed class ReleaseInfo {
            [DataMember(Name="tag_name",IsRequired=true)] public string Tag {get;set;}
            [DataMember(Name="draft",IsRequired=true)] public bool Draft {get;set;}
            [DataMember(Name="prerelease",IsRequired=true)] public bool Preview {get;set;}
            [DataMember(Name="assets")] public Asset[] Assets {get;set;}
        }
        [DataContract] sealed class Asset {
            [DataMember(Name="name")] public string Name {get;set;}
            [DataMember(Name="state")] public string State {get;set;}
            [DataMember(Name="size")] public long Size {get;set;}
            [DataMember(Name="digest")] public string Digest {get;set;}
        }

        internal static Version ParseVersion(string text){
            Version version;
            if(text==null || !Regex.IsMatch(text,@"\A[0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}\z") ||
                !Version.TryParse(text+".0",out version)||version.ToString(3)!=text||
                version.Major>65534||version.Minor>65534||version.Build>65534)
                throw new InvalidDataException("版本号无效，请稍后重试。");
            return version;
        }

        internal static UpdateRelease Parse(Stream json, Version installed){
            var info=(ReleaseInfo)new DataContractJsonSerializer(typeof(ReleaseInfo)).ReadObject(json);
            if(info==null||String.IsNullOrEmpty(info.Tag)||info.Tag[0]!='v')
                throw new InvalidDataException("无法识别 GitHub 发布信息。");
            if(info.Draft||info.Preview)return null;
            string version=info.Tag.Substring(1);
            if(ParseVersion(version)<=installed)return null;
            Asset found=null;
            foreach(var asset in info.Assets??new Asset[0]){
                if(asset==null||asset.Name!="MikuDesk.exe")continue;
                if(found!=null)throw new InvalidDataException("发现重复的更新包。");
                found=asset;
            }
            if(found==null||found.State!="uploaded"||found.Size<=0||found.Size>MaxPackage||
                !Regex.IsMatch(found.Digest??"",@"\Asha256:[0-9a-fA-F]{64}\z"))
                throw new InvalidDataException("新版缺少有效的更新包或校验信息。");
            return new UpdateRelease{Version=version,Hash=found.Digest.Substring(7),Size=found.Size};
        }

        // Only the GitHub API can supply metadata. Release downloads may use GitHub's CDN.
        internal static bool Trusted(Uri uri,bool package){
            if(uri==null||!uri.IsAbsoluteUri||uri.Scheme!=Uri.UriSchemeHttps||
               !uri.IsDefaultPort||uri.UserInfo.Length!=0)return false;
            if(!package)return uri.AbsoluteUri==Latest;
            return uri.Host=="github.com"||uri.Host=="release-assets.githubusercontent.com"||
                   uri.Host=="objects.githubusercontent.com";
        }

        static void Get(Uri uri,Stream output,long limit,bool package){
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            for(int redirects=0;redirects<=4;redirects++){
                if(!Trusted(uri,package))throw new InvalidDataException("更新地址无效，已停止下载。");
                var req=(HttpWebRequest)WebRequest.Create(uri);
                req.UserAgent="MikuDesk/"+CurrentVersion;
                req.CachePolicy=new RequestCachePolicy(RequestCacheLevel.NoCacheNoStore);
                req.AllowAutoRedirect=false;
                req.Timeout=package?30000:12000;
                req.ReadWriteTimeout=req.Timeout;
                req.Accept=package?"application/octet-stream":"application/vnd.github+json";
                using(var res=(HttpWebResponse)req.GetResponse()){
                    int code=(int)res.StatusCode;
                    if(code==301||code==302||code==303||code==307||code==308){
                        if(!package||String.IsNullOrEmpty(res.Headers["Location"]))break;
                        uri=new Uri(uri,res.Headers["Location"]);
                        continue;
                    }
                    if(code!=200||res.ContentLength>limit)
                        throw new InvalidDataException("更新数据不完整或大小异常。");
                    using(var input=res.GetResponseStream()){
                        var buffer=new byte[65536];
                        long total=0;
                        int read;
                        while((read=input.Read(buffer,0,buffer.Length))>0){
                            total+=read;
                            if(total>limit)throw new InvalidDataException("下载超出预期大小。");
                            output.Write(buffer,0,read);
                        }
                    }
                    return;
                }
            }
            throw new InvalidDataException("GitHub 下载地址已变更，请稍后重试。");
        }

        internal static UpdateRelease Check(){
            try{
                using(var json=new MemoryStream()){
                    Get(new Uri(Latest),json,1024*1024,false);
                    json.Position=0;
                    return Parse(json,Current);
                }
            }catch(InvalidDataException){throw;}
             catch(WebException e){
                using(var response=e.Response as HttpWebResponse){
                    if(response!=null&&response.StatusCode==HttpStatusCode.NotFound)
                        throw new InvalidOperationException("暂时没有可用的正式版，请稍后重试。",e);
                    if(response!=null&&((int)response.StatusCode==403||(int)response.StatusCode==429))
                        throw new InvalidOperationException("GitHub 访问受限，请稍后重试。",e);
                }
                throw new InvalidOperationException("无法连接 GitHub，请检查网络后重试。",e);
            }catch(Exception e){throw new InvalidOperationException("无法读取版本信息，请稍后重试。",e);}
        }

        internal static string HashFile(string path){
            using(var input=File.OpenRead(path))
            using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(input)).Replace("-","");
        }

        internal static void VerifyPackage(UpdateRelease release,string path){
            if(new FileInfo(path).Length!=release.Size||release.Size<=0||release.Size>MaxPackage||
               !String.Equals(HashFile(path),release.Hash,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("下载校验失败，请重新下载。");
            var assembly=AssemblyName.GetAssemblyName(path);
            if(assembly.Name!="MikuDesk"||assembly.Version!=ParseVersion(release.Version)||assembly.Version<=Current)
                throw new InvalidDataException("程序或版本号不匹配，已取消安装。");
        }

        internal static string Download(UpdateRelease release){
            if(ParseVersion(release.Version)<=Current||release.Size<=0||release.Size>MaxPackage)
                throw new InvalidDataException("新版信息已失效，请重新检查。");
            var uri=new Uri("https://github.com/"+Repository+"/releases/download/v"+release.Version+"/MikuDesk.exe");
            string path=Sidecar(Guid.NewGuid(),"download");
            try{
                using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    Get(uri,file,release.Size,true);
                VerifyPackage(release,path);
                return path;
            }catch(Exception e){
                Discard(path);
                if(e is InvalidDataException)throw;
                var web=e as WebException;
                if(web!=null&&web.Response!=null)web.Response.Dispose();
                if(e is UnauthorizedAccessException||e is IOException)
                    throw new InvalidOperationException("请将程序移至可写目录，并检查剩余空间。",e);
                throw new InvalidOperationException("下载失败，请检查网络后重试。",e);
            }
        }
    }
}
