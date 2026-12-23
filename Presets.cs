using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

public partial class Desk {
    string activeName="";
    string[] pending,last;
    bool ready;
    readonly Timer autosave=new Timer{Interval=700};
    string Folder {get{return Path.Combine(Path.GetDirectoryName(file),"presets");}}
    string PresetPath(string name){
        if(string.IsNullOrWhiteSpace(name) || name.Length>40 || name!=name.Trim() || name.EndsWith(".") || name.IndexOfAny(Path.GetInvalidFileNameChars())>=0)
            throw new FormatException("Use a valid file name of 1 to 40 characters.");
        return Path.Combine(Folder,"p-"+name+".txt");
    }
    void SetupResume(){
        notice.AutoEllipsis=true;
        autosave.Tick+=delegate{FlushResume();};
        FormClosing+=delegate{FlushResume();};
        Disposed+=delegate{autosave.Dispose();};
        if(File.Exists(file)||File.Exists(file+".bak"))LoadRoom();
        ready=true;
    }
    string[] Snapshot(string name){
        var fields=Fields();
        var positions=Placement();
        Room.Parse(fields,mode.SelectedIndex,fixture.SelectedIndex).Arrange(positions);
        return new[]{"SV8",mode.SelectedIndex.ToString(),fixture.SelectedIndex.ToString(),showObject.Checked?"1":"0"}
            .Concat(fields).Concat(positions).Concat(new[]{measureMode.SelectedIndex.ToString(),light.SelectedIndex.ToString(),
                weather.SelectedIndex.ToString(),fixture.SelectedIndex==5?artId:"-",rain.Value.ToString(),name,motion.SelectedIndex.ToString(),framing.SelectedIndex.ToString(),fog.Value.ToString()}).ToArray();
    }
    static void WriteProfile(string path,string[] lines){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var tmp=path+Guid.NewGuid().ToString("N")+".tmp";
        try{
            File.WriteAllLines(tmp,lines);
            if(File.Exists(path))File.Replace(tmp,path,path+".bak");else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    void Remember(){
        if(!ready)return;
        try{pending=Snapshot(activeName);}catch(FormatException){return;}
        autosave.Stop();
        if(last!=null && last.SequenceEqual(pending)){pending=null;return;}
        if(!testing)autosave.Start();
    }
    internal void FlushResume(){
        autosave.Stop();
        if(pending==null)return;
        try{WriteProfile(file,pending);last=pending;pending=null;}
        catch(Exception){notice.Text="Resume save failed";}
    }
    public void Save(){
        if(RefreshDraft()==null)return;
        pending=Snapshot(activeName);FlushResume();
    }
    internal void SavePreset(string name){
        string path=PresetPath(name);
        if(RefreshDraft()==null)throw new FormatException("Check your measurements before saving.");
        var lines=Snapshot(name);
        WriteProfile(path,lines);
        activeName=name;notice.Text=name;
        pending=lines;FlushResume();
    }
    void SaveAs(){
        using(var form=new Form{Text="Save preset",StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,
            ClientSize=new Size(376,152),Font=Font,BackColor=BackColor,ForeColor=ForeColor,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false}){
            var input=UI.Input(form,"Preset name",activeName,20,16,336);
            input.MaxLength=40;
            var cancel=UI.Action(form,"Cancel",144,98,100,36,delegate{form.DialogResult=DialogResult.Cancel;});
            var ok=UI.Action(form,"Save",256,98,100,36,delegate{
                try{
                    var name=input.Text.Trim();
                    if(File.Exists(PresetPath(name)) && MessageBox.Show(form,"Replace “"+name+"”?","Save preset",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                    SavePreset(name);form.DialogResult=DialogResult.OK;
                }catch(Exception e){MessageBox.Show(form,e.Message,"Could not save");}
            },true);
            form.AcceptButton=ok;form.CancelButton=cancel;
            form.ActiveControl=input;input.SelectAll();form.ShowDialog(this);
        }
    }
    internal static readonly string[] Scenes={"Outdoor range","Urban blocks","Indoor hall","Bay Atrium","Rainforest Atrium","Waterfront Promenade","Heritage Arcade","Garden Conservatory","Tropical Courtyard","Civic Plaza","Coastal Pavilion","Toa Payoh","Bukit Timah","Bishan Park at night"};
    static readonly int[] SceneViews={9,10,8,17,18,19,20,21,22,23,24,14,15,16};
    internal void ApplyScene(int index){
        // Scenes change the backdrop only. Retain room, figure scale, range and layout.
        loading=true;
        try{
            mode.SelectedIndex=SceneViews[index];
            light.SelectedIndex=mode.SelectedIndex==16?2:mode.SelectedIndex==15?1:0;
            weather.SelectedIndex=0;
            activeName="";
        }finally{loading=false;}
        RefreshDraft();
    }
    void ChoosePreset(){
        var menu=new ContextMenuStrip{Font=Font,ShowCheckMargin=true,ShowImageMargin=false};
        menu.Closed+=delegate{BeginInvoke((Action)menu.Dispose);};
        menu.Items.Add("Local scenes").Enabled=false;
        for(int i=0;i<Scenes.Length;i++){
            int scene=i;
            menu.Items.Add(Scenes[i],null,delegate{ApplyScene(scene);});
        }
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("My room presets").Enabled=false;
        menu.Items.Add("Save as…",null,delegate{SaveAs();});
        try{
            var names=Directory.Exists(Folder)?Directory.GetFiles(Folder,"p-*.txt").Select(x=>Path.GetFileNameWithoutExtension(x).Substring(2)).OrderBy(x=>x).ToArray():new string[0];
            menu.Items.Add(new ToolStripSeparator());
            if(names.Length==0)menu.Items.Add("No saved presets").Enabled=false;
            foreach(var item in names){
                string name=item;
                var button=new ToolStripMenuItem(name.Replace("&","&&")){Checked=name==activeName};
                button.Click+=delegate{LoadPreset(name);};
                menu.Items.Add(button);
            }
        }catch(IOException){Error("Cannot read the presets folder.");}
        catch(UnauthorizedAccessException){Error("Cannot read the presets folder.");}
        menu.Show(loadRoom,0,loadRoom.Height);
    }
    public void LoadRoom(){LoadProfile(file,null);}
    internal void LoadPreset(string name){LoadProfile(PresetPath(name),name);}
    void LoadProfile(string source,string name){
        foreach(string path in new[]{source,source+".bak"}){
            try{
                var a=File.ReadAllLines(path);
                bool legacy=a.Length==14 && a[0]=="SV1";
                bool v8=a.Length==30 && a[0]=="SV8";
                bool v7=v8 || (a.Length==29 && a[0]=="SV7");
                int camera=v7?int.Parse(a[28]):0;
                if(camera<0 || camera>2)continue;
                bool v6=v7 || (a.Length==28 && a[0]=="SV6");
                int animationMode=v6?int.Parse(a[27]):0;
                if(animationMode<0 || animationMode>2)continue;
                bool v5=v6 || (a.Length==27 && a[0]=="SV5");
                int strength=v5?int.Parse(a[25]):55;
                int mist=v8?int.Parse(a[29]):strength;
                if(strength<0 || strength>100 || mist<0 || mist>100)continue;
                bool v4=(v5 || (a.Length==25 && a[0]=="SV4")) && Array.IndexOf(new[]{"0","1","2","3"},a[23])>=0;
                bool current=(v4 || (a.Length==23 && a[0]=="SV3")) && (a[21]=="0" || a[21]=="1") && (a[22]=="0" || a[22]=="1" || a[22]=="2");
                if(!legacy && !current && (a.Length!=21 || a[0]!="SV2"))continue;
                if(a[3]!="1" && a[3]!="0")continue;
                var placement=legacy?Room.Defaults:a.Skip(14).Take(7).ToArray();
                int p=int.Parse(a[1]),f=int.Parse(a[2]);
                var saved=Room.Parse(a.Skip(4).Take(10).ToArray(),p,f);
                if(!legacy || (p!=0 && p!=3))saved.Arrange(placement);
                bool missing=f==4 && ArtworkFor(4)==null;
                if(f==5){
                    if(!v4)continue;
                    var image=ArtPath(a[24]);
                    missing=!File.Exists(image);
                    if(!missing){userPicture=FigureImage(image);artId=a[24];}
                }
                loading=true;
                rain.Value=strength;fog.Value=mist;
                motion.SelectedIndex=animationMode;framing.SelectedIndex=camera;
                weather.SelectedIndex=v4?int.Parse(a[23]):0;
                measureMode.SelectedIndex=current?int.Parse(a[21]):0;
                light.SelectedIndex=current?int.Parse(a[22]):0;
                for(int i=0;i<10;i++)measure.Set(values[i],a[4+i]);
                SetPlacement(placement);
                mode.SelectedIndex=p;fixture.SelectedIndex=missing?3:f;showObject.Checked=!missing && a[3]=="1";
                activeName=name??(v5?a[26]:"");
                loading=false;
                if(RefreshDraft()==null)continue;
                if(name!=null)FlushResume();
                else if(v5 && path==source)last=a;
                if(missing)notice.Text="Picture missing";
                else if(path!=source)notice.Text="Backup loaded";
                return;
            }catch(Exception){loading=false;}
        }
        Error("Could not restore this setup. Check the saved file and pictures.");
    }
}
