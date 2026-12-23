using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly:System.Reflection.AssemblyVersion("0.12.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("0.12.0.0")]
internal static class Releases {
    internal const string Current="0.12.0", Url="https://github.com/kuanrz/sofun-village/releases/";
    const string Previous="5118DB47FA34125DAA6274122A8E2B2FB68E7700778ECEAFE9B8405321F0CF8C";
    internal static string Compare(string tag){
        Version v;
        if(!tag.StartsWith("v") || !Version.TryParse(tag.Substring(1),out v) || v.Build<0 || v.Revision>=0)
            return "Unknown release. Check GitHub.";
        return v>new Version(Current)?"Update available   "+tag:v==new Version(Current)?"Up to date   "+tag:"Installed build is newer.";
    }
    internal static string Latest(){
        var gh=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"GitHub CLI","gh.exe");
        if(!File.Exists(gh))return "No GitHub CLI. Use Releases to check manually.";
        try{
            var start=new ProcessStartInfo(gh,"api --hostname github.com repos/kuanrz/sofun-village/releases/latest --jq .tag_name"){
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,
                WorkingDirectory=Path.GetDirectoryName(gh)};
            start.EnvironmentVariables["GH_PROMPT_DISABLED"]="1";
            start.EnvironmentVariables["GH_NO_UPDATE_NOTIFIER"]="1";
            using(var p=Process.Start(start)){
                p.BeginErrorReadLine();
                if(!p.WaitForExit(12000)){p.Kill();return "Check timed out. Try again when online.";}
                if(p.ExitCode==0)return Compare(p.StandardOutput.ReadToEnd().Trim());
            }
        }catch(Exception){}
        return "Offline or no repository access. Check GitHub sign-in.";
    }
    internal static string Restore(string zip,string parent){
        using(var stream=File.OpenRead(zip))
        using(var hash=SHA256.Create()){
            if(BitConverter.ToString(hash.ComputeHash(stream)).Replace("-","")!=Previous)
                throw new InvalidDataException("Choose the original v0.11.0 Windows ZIP. Its checksum must match GitHub.");
            stream.Position=0;
            using(var archive=new ZipArchive(stream,ZipArchiveMode.Read)){
                var folder=Path.Combine(parent,"SPECTRE-v0.11.0-"+Guid.NewGuid().ToString("N").Substring(0,10));
                Directory.CreateDirectory(folder);
                foreach(string name in new[]{"SOURCES.txt","START HERE.txt","SPECTRE.exe"}){
                    using(var input=archive.GetEntry(name).Open())
                    using(var output=new FileStream(Path.Combine(folder,name),FileMode.CreateNew,FileAccess.Write))input.CopyTo(output);
                }
                return folder;
            }
        }
    }
}
public partial class Desk {
    string updateState="Automatic checks off";
    bool checking;
    string UpdateFlag {get{return file+".updates";}}
    async void CheckVersion(){
        if(checking || testing)return;
        checking=true;updateState="Checking GitHub…";
        updateState=await Task.Run(()=>Releases.Latest());
        checking=false;
        if(!IsDisposed && updateState.StartsWith("Update available"))toolsButton.Text="Update ready";
    }
    void BrowseRelease(string page){
        try{Process.Start(Releases.Url+page);}catch(Exception){MessageBox.Show(this,Releases.Url+page);}
    }
    async void Rollback(Form owner,Button button){
        using(var dialog=new OpenFileDialog{Title="Choose the original v0.11.0 ZIP",Filter="Windows ZIP|*.zip"})
        using(var target=new FolderBrowserDialog{Description="Create a separate v0.11 folder here"}){
            if(dialog.ShowDialog(owner)!=DialogResult.OK || target.ShowDialog(owner)!=DialogResult.OK)return;
            string source=dialog.FileName,root=target.SelectedPath;
            button.Enabled=false;
            try{
                var path=await Task.Run(()=>Releases.Restore(source,root));
                if(!IsDisposed)MessageBox.Show(this,"Close v0.12 before opening SPECTRE.exe in the restored folder. Both versions share your settings.\n\n"+path);
            }catch(Exception ex){if(!IsDisposed)MessageBox.Show(this,ex.Message);}
            finally{if(!button.IsDisposed)button.Enabled=true;}
        }
    }
}
