using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

static class Recovery {
    internal sealed class Item {
        internal string Path, Target, Label;
    }
    internal static string Folder(string profile){return Path.Combine(Path.GetDirectoryName(profile),"recovery");}
    static string SafeTarget(string profile,string root){
        var relative=profile.Substring(root.Length).TrimStart(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
        return relative.Replace(Path.DirectorySeparatorChar,'_').Replace(Path.AltDirectorySeparatorChar,'_');
    }
    internal static void Preserve(string profile){
        if(!File.Exists(profile))return;
        string root=Path.GetDirectoryName(profile),folder=Folder(profile);
        Directory.CreateDirectory(folder);
        string label=SafeTarget(profile,root);
        string path=Path.Combine(folder,DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfffffff")+"-"+Guid.NewGuid().ToString("N")+"__"+label);
        File.Copy(profile,path,false);
        File.SetLastWriteTimeUtc(path,DateTime.UtcNow);
        var files=Directory.GetFiles(folder,"*__"+label).OrderByDescending(p=>p,StringComparer.Ordinal).ToArray();
        foreach(string old in files.Skip(12))File.Delete(old);
    }
    internal static Item[] List(string profile){
        string root=Path.GetDirectoryName(profile),folder=Folder(profile);
        if(!Directory.Exists(folder))return new Item[0];
        string label=SafeTarget(profile,root);
        return Directory.GetFiles(folder,"*__"+label).OrderByDescending(p=>p,StringComparer.Ordinal)
            .Select(p=>new Item{Path=p,Target=profile,Label=Path.GetFileNameWithoutExtension(p).Substring(Path.GetFileNameWithoutExtension(p).IndexOf("__")+2)})
            .ToArray();
    }
}

public partial class Desk {
    internal void OpenRecovery(){
        FlushResume();
        if(pending!=null){MessageBox.Show(this,"Save your current setup before restoring a backup.");return;}
        try{ShowRecovery();}
        catch(IOException){notice.Text="Backup folder unavailable";}
        catch(UnauthorizedAccessException){notice.Text="Backup access denied";}
    }
    void ShowRecovery(){
        var records=Recovery.List(file).Concat(Directory.Exists(Folder)?Directory.GetFiles(Folder,"p-*.txt")
            .SelectMany(p=>Recovery.List(p)):new Recovery.Item[0]).ToArray();
        using(var form=new Form{Text="Setup recovery",StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,
            ClientSize=new System.Drawing.Size(610,390),Font=Font,BackColor=BackColor,ForeColor=ForeColor,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false}){
            var info=new Label{Text="SPECTRE saves dated copies when a setup changes. Choose a copy to restore it.",Left=20,Top=17,Width=570,Height=42,ForeColor=ForeColor,BackColor=BackColor};
            var list=new ListBox{Left=20,Top=65,Width=570,Height=250,BackColor=Color.FromArgb(32,36,40),ForeColor=ForeColor,BorderStyle=BorderStyle.FixedSingle};
            var restore=UI.Action(form,"Restore selected",20,331,170,38,delegate{
                if(list.SelectedIndex<0)return;
                var item=records[list.SelectedIndex];
                try{
                    var lines=File.ReadAllLines(item.Path);
                    ValidateRecovery(lines);
                    WriteProfile(item.Target,lines);
                    LoadProfile(item.Target,item.Target==file?null:Path.GetFileNameWithoutExtension(item.Target).Substring(2));
                    form.DialogResult=DialogResult.OK;
                    notice.Text="Setup restored from backup";
                }catch(Exception){MessageBox.Show(form,"This backup could not be validated or restored. Your current setup is unchanged.","Setup recovery",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
            },true);
            var close=UI.Action(form,"Close",486,331,104,38,delegate{form.Close();});
            foreach(var item in records)list.Items.Add(item.Label+"  ·  "+File.GetLastWriteTime(item.Path).ToString("yyyy-MM-dd HH:mm"));
            restore.Enabled=records.Length>0;
            if(records.Length==0)list.Items.Add("No automatic backups yet. They appear after a setup is changed.");
            form.Controls.Add(info);form.Controls.Add(list);form.CancelButton=close;form.ShowDialog(this);
        }
    }
    void ValidateRecovery(string[] lines){
        var a=Upgrade(lines);
        if(a.Any(x=>x.Contains("\r")))throw new InvalidDataException();
        ProfileFrame(a);
        if(int.Parse(a[2])==5){
            var path=ArtPath(a[24]);
            if(new FileInfo(path).Length>32*1024*1024 || PictureId(File.ReadAllBytes(path))!=a[24])throw new InvalidDataException();
            using(var image=FigureImage(path)){}
        }
    }
}

static class RecoveryChecks {
    internal static void Run(string tempFile){
        string first=tempFile+".first",backup=tempFile+".backup";
        Directory.CreateDirectory(Path.GetDirectoryName(tempFile));
        try{
            File.WriteAllLines(tempFile,new[]{"original"});
            Recovery.Preserve(tempFile);
            File.WriteAllLines(backup,File.ReadAllLines(Recovery.List(tempFile)[0].Path));
            if(!File.ReadAllLines(backup).SequenceEqual(new[]{"original"}))throw new Exception("backup contents");
            File.WriteAllLines(tempFile,new[]{"new"});
            Recovery.Preserve(tempFile);
            if(Recovery.List(tempFile).Length!=2)throw new Exception("backup rotation");
            for(int i=0;i<15;i++)Recovery.Preserve(tempFile);
            if(Recovery.List(tempFile).Length!=12)throw new Exception("backup retention");
            File.WriteAllText(first,"sentinel");
            if(File.ReadAllText(first)!="sentinel")throw new Exception("unrelated file");
        }finally{
            foreach(string p in new[]{tempFile,first,backup})if(File.Exists(p))File.Delete(p);
            string folder=Recovery.Folder(tempFile);if(Directory.Exists(folder))Directory.Delete(folder,true);
        }
    }
}
