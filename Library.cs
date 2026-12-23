using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Drawing;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

public partial class Desk {
    // Normalize named presets without touching the operator's draft or published output.
    static string[] Upgrade(string[] a){
        if(a.Length==27 && a[0]=="SV5"){a=a.Concat(new[]{"0"}).ToArray();a[0]="SV6";}
        if(a.Length==28 && a[0]=="SV6"){a=a.Concat(new[]{"0"}).ToArray();a[0]="SV7";}
        if(a.Length==29 && a[0]=="SV7"){a=a.Concat(new[]{a[25]}).ToArray();a[0]="SV8";}
        if(a.Length==30 && a[0]=="SV8")a=a.Concat(new[]{"0","0","0"}).ToArray();
        else if(a.Length!=33 || a[0]!="SV9")throw new FormatException("Open this older room and save it again first.");
        a[0]="SV9";
        foreach(int i in new[]{3,21,31,32})if(a[i]!="0" && a[i]!="1")throw new FormatException();
        foreach(int i in new[]{22,23,25,27,28,29,30}){
            int n=int.Parse(a[i]);
            if(a[i]!=n.ToString())throw new FormatException();
            if(n<0 || n>(i==23 || i==28?3:i==25 || i>=29?100:2))throw new FormatException();
        }
        if(a.Any(x=>x.Length>1200 || x.Any(c=>c=='\0')))throw new FormatException();
        ProfileFrame(a);
        return a;
    }
    static Room ProfileFrame(string[] a){
        var r=Room.Parse(a.Skip(4).Take(10).ToArray(),int.Parse(a[1]),int.Parse(a[2]));
        r.Arrange(a.Skip(14).Take(7).ToArray());
        r.Light=int.Parse(a[22]);r.Weather=int.Parse(a[23]);r.Motion=int.Parse(a[27]);r.Framing=int.Parse(a[28]);
        r.RainIntensity=int.Parse(a[25]);r.FogIntensity=int.Parse(a[29]);
        r.Visible=a[3]=="1" && !Room.PhotoOnly(r.Pattern);
        return r;
    }
    string[] ReadNamed(string name){return Upgrade(File.ReadAllLines(PresetPath(name)));}
    internal Bitmap Thumbnail(string name){
        var a=ReadNamed(name);var r=ProfileFrame(a);
        using(var own=r.Fixture==5?FigureImage(ArtPath(a[24])):null){
            r.Artwork=own??ArtworkFor(r.Fixture);
            if(r.Pattern==11)r.Local=Scenery.Local();
            var result=new Bitmap(352,198);
            using(var g=Graphics.FromImage(result))Projection.Paint(g,result.Size,r,true,0,1);
            return result;
        }
    }
    internal bool Star(string name){
        var a=ReadNamed(name);a[32]=a[32]=="1"?"0":"1";
        WriteProfile(PresetPath(name),a);return a[32]=="1";
    }
    internal void CopyNamed(string name,string next,bool rename){
        var a=ReadNamed(name);a[26]=next;
        var dest=PresetPath(next);
        if(File.Exists(dest))throw new IOException("That name is already in use.");
        if(!rename)a[32]="0";
        WriteProfile(dest,a,false);
        if(!rename)return;
        File.Delete(PresetPath(name));
        if(activeName==name){activeName=next;RefreshDraft();FlushResume();}
    }
    static string PictureId(byte[] bytes){
        using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","");
    }
    static void Put(ZipArchive z,string entry,byte[] bytes){
        using(var stream=z.CreateEntry(entry,CompressionLevel.Fastest).Open())stream.Write(bytes,0,bytes.Length);
    }
    static byte[] ReadEntry(ZipArchive z,string name,int limit){
        var item=z.GetEntry(name);
        if(item==null || item.Length<1 || item.Length>limit)throw new InvalidDataException();
        var data=new byte[(int)item.Length];
        using(var stream=item.Open()){
            int n=0;
            while(n<data.Length){
                int k=stream.Read(data,n,data.Length-n);
                if(k==0)throw new InvalidDataException();
                n+=k;
            }
            if(stream.ReadByte()!=-1)throw new InvalidDataException();
        }
        return data;
    }
    internal void ExportPreset(string name,string path){
        var a=ReadNamed(name);
        byte[] picture=null;
        int fixtureId=int.Parse(a[2]);
        if(fixtureId==5)picture=File.ReadAllBytes(ArtPath(a[24]));
        if(fixtureId==4){
            if(Images.Reference==null)throw new IOException("The local reference is missing.");
            // Only the displayed crop travels, never the private phone screenshot.
            using(var crop=Images.Reference.Clone(new Rectangle(396,720,89,230),System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            using(var stream=new MemoryStream()){
                crop.Save(stream,System.Drawing.Imaging.ImageFormat.Png);picture=stream.ToArray();
                a[2]="5";a[24]=PictureId(picture);
            }
        }
        if(picture!=null && PictureId(picture)!=a[24])throw new InvalidDataException("The picture has changed.");
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            using(var f=new FileStream(tmp,FileMode.CreateNew))
            using(var z=new ZipArchive(f,ZipArchiveMode.Create)){
                Put(z,"setup.txt",Encoding.UTF8.GetBytes(string.Join("\n",a)));
                if(picture!=null)Put(z,"picture.img",picture);
            }
            if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    internal string ImportPreset(string path){
        if(new FileInfo(path).Length>35*1024*1024)throw new InvalidDataException();
        using(var f=File.OpenRead(path))
        using(var z=new ZipArchive(f,ZipArchiveMode.Read)){
            var a=Upgrade(new UTF8Encoding(false,true).GetString(ReadEntry(z,"setup.txt",65536)).Split('\n'));
            if(a.Any(x=>x.Contains("\r")))throw new InvalidDataException();
            int fixtureId=int.Parse(a[2]);
            if(fixtureId==4 || z.Entries.Count!=(fixtureId==5?2:1))throw new InvalidDataException();
            string name=a[26];
            for(int i=2;File.Exists(PresetPath(name));i++){
                var suffix=" ("+i+")";name=a[26].Substring(0,Math.Min(a[26].Length,40-suffix.Length))+suffix;
            }
            if(fixtureId==5){
                var bytes=ReadEntry(z,"picture.img",32*1024*1024);
                if(PictureId(bytes)!=a[24])throw new InvalidDataException();
                var dest=ArtPath(a[24]);Directory.CreateDirectory(Path.GetDirectoryName(dest));
                string tmp=dest+Guid.NewGuid().ToString("N")+".tmp";
                try{
                    File.WriteAllBytes(tmp,bytes);
                    using(var verified=FigureImage(tmp)){}
                    if(!File.Exists(dest))File.Move(tmp,dest);
                    else if(PictureId(File.ReadAllBytes(dest))!=a[24])throw new InvalidDataException();
                }finally{if(File.Exists(tmp))File.Delete(tmp);}
            }
            a[26]=name;WriteProfile(PresetPath(name),a,false);return name;
        }
    }
    Form Sheet(string caption,int w,int h){
        return new Form{Text=caption,ClientSize=new Size(w,h),BackColor=UI.PanelColor,Font=Font,ForeColor=UI.Ink,FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,ShowInTaskbar=false,MaximizeBox=false,MinimizeBox=false};
    }
    internal Form Library(){
        var form=Sheet("Preset library",724,461);
        UI.Text(form,"Saved setups",22,14,272,38,21,true);
        var list=UI.Add(form,new ListBox{BackColor=UI.Field,ForeColor=UI.Ink,BorderStyle=BorderStyle.None,Font=UI.Type(16),IntegralHeight=false,HorizontalScrollbar=true,AccessibleName="Saved setups"},22,68,300,310);
        var pic=UI.Add(form,new PictureBox{BackColor=Color.Black},350,68,352,198);
        form.Disposed+=delegate{if(pic.Image!=null)pic.Image.Dispose();};
        var title=UI.Text(form,"",350,14,352,40,18,true);title.AutoEllipsis=true;
        var detail=UI.Text(form,"",350,270,352,52);
        string selected=null;
        Action<string> refresh=null;
        Action<Action> attempt=action=>{try{action();}catch(Exception ex){MessageBox.Show(form,ex.Message,"Preset library");}};
        Action<bool> copy=rename=>{
            using(var dialog=Sheet(rename?"Rename preset":"Duplicate preset",380,155)){
                var box=UI.Input(dialog,"Preset name",selected,22,14,336);box.MaxLength=40;
                dialog.AcceptButton=UI.Action(dialog,"Save",248,97,110,38,delegate{dialog.DialogResult=DialogResult.OK;},true);
                dialog.CancelButton=UI.Action(dialog,"Cancel",128,97,110,38,delegate{dialog.DialogResult=DialogResult.Cancel;});
                box.SelectAll();
                if(dialog.ShowDialog(form)!=DialogResult.OK)return;
                string next=box.Text.Trim();CopyNamed(selected,next,rename);refresh(next);
            }
        };
        var star=UI.Action(form,"Favourite",350,332,112,40,delegate{attempt(delegate{Star(selected);refresh(selected);});});
        var renameButton=UI.Action(form,"Rename",470,332,112,40,delegate{attempt(delegate{copy(true);});});
        var duplicate=UI.Action(form,"Duplicate",590,332,112,40,delegate{attempt(delegate{copy(false);});});
        UI.Action(form,"Import…",22,398,142,40,delegate{attempt(delegate{
            using(var dialog=new OpenFileDialog{Filter="SPECTRE preset|*.spectre",RestoreDirectory=true})
                if(dialog.ShowDialog(form)==DialogResult.OK)refresh(ImportPreset(dialog.FileName));
        });});
        var export=UI.Action(form,"Export…",180,398,142,40,delegate{attempt(delegate{
            using(var dialog=new SaveFileDialog{Filter="SPECTRE preset|*.spectre",FileName=selected+".spectre",RestoreDirectory=true,Title="Save setup including any custom picture"})
                if(dialog.ShowDialog(form)==DialogResult.OK)ExportPreset(selected,dialog.FileName);
        });});
        var open=UI.Action(form,"Load in preview",512,398,190,40,delegate{LoadPreset(selected);form.Close();},true);
        form.CancelButton=UI.Action(form,"Close",350,398,142,40,delegate{form.Close();});
        list.DoubleClick+=delegate{if(open.Enabled)open.PerformClick();};
        list.SelectedIndexChanged+=delegate{
            selected=list.SelectedIndex<0?null:list.SelectedItem.ToString().Substring(2);
            if(pic.Image!=null){pic.Image.Dispose();pic.Image=null;}
            bool valid=false;title.Text=selected??"No saved setups";
            detail.Text="Use Save as… to create your first preset.";
            if(selected!=null)try{
                var a=ReadNamed(selected);var r=ProfileFrame(a);
                pic.Image=Thumbnail(selected);star.Text=a[32]=="1"?"Unfavourite":"Favourite";
                detail.Text=Room.Names[r.Pattern]+"    ·    "+r.Range+" m\n"+(r.HasWeather?"Rain "+r.Rain+"%    ·    Fog "+r.Fog+"%":"Clear")+"    ·    "+(a[30]=="0"?"Silent":"Sound "+a[30]+"%");
                valid=true;
            }catch(Exception){detail.Text="Unable to preview. Check the setup and picture.";}
            star.Enabled=renameButton.Enabled=duplicate.Enabled=export.Enabled=open.Enabled=valid;
        };
        refresh=name=>{
            list.Items.Clear();
            var names=Directory.Exists(Folder)?Directory.GetFiles(Folder,"p-*.txt").Select(x=>Path.GetFileNameWithoutExtension(x).Substring(2)).ToArray():new string[0];
            var rows=names.Select(x=>{bool fav=false;try{fav=ReadNamed(x)[32]=="1";}catch(Exception){}return (fav?"★ ":"  ")+x;}).OrderByDescending(x=>x[0]=='★').ThenBy(x=>x.Substring(2)).ToArray();
            list.Items.AddRange(rows);
            if(rows.Length>0)list.SelectedIndex=Math.Max(0,Array.FindIndex(rows,x=>x.Substring(2)==name));
            else{title.Text="No saved setups";detail.Text="Use Save as… to create your first preset.";star.Enabled=renameButton.Enabled=duplicate.Enabled=export.Enabled=open.Enabled=false;}
        };
        try{refresh(activeName);}catch(Exception ex){string error=ex.Message;form.Shown+=delegate{MessageBox.Show(form,error,"Preset library");};}return form;
    }
}
