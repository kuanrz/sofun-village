using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Runtime.InteropServices;

public partial class Desk {
    Button toolsButton;
    internal Form SceneGallery(int initial=-1){
        var f=Sheet("Select a scene",748,490);
        UI.Text(f,"Scenes",18,8,152,38,23,true);
        int period=initial<0?light.SelectedIndex:initial;
        var times=new Button[3];
        var tiles=new Button[photos.Length];
        Action<int> select=delegate(int value){
            period=value;
            for(int j=0;j<3;j++)UI.Select(times[j],j==period);
            for(int j=0;j<tiles.Length;j++){
                var old=tiles[j].Tag as Bitmap;
                tiles[j].Tag=SceneThumb(j,period);
                if(old!=null)old.Dispose();
                tiles[j].Invalidate();
            }
        };
        int[] order={1,0,2};
        for(int c=0;c<3;c++){
            int slot=order[c];
            times[slot]=UI.Action(f,light.Items[slot],395+c*114,9,109,36,delegate{select(slot);});
        }
        UI.Text(f,"Choose a time, then a scene. Switching scenes clears weather.",17,436,532,36,14);
        for(int i=0;i<photos.Length;i++){
            int index=i;
            var tile=tiles[i]=UI.Action(f,Scenes[i],16+i%4*181,56+i/4*125,173,117,delegate{
                f.Tag=Tuple.Create(index,period);f.DialogResult=DialogResult.OK;
            });
            tile.Font=UI.Type(13,true);
            tile.TextAlign=ContentAlignment.BottomCenter;
            tile.AccessibleName=Scenes[i];
            if(mode.SelectedIndex==SceneViews[i]){
                tile.ForeColor=UI.Green;tile.FlatAppearance.BorderColor=UI.Green;tile.FlatAppearance.BorderSize=2;
            }
            tile.Disposed+=delegate{if(tile.Tag!=null)((Bitmap)tile.Tag).Dispose();};
            tile.Paint+=delegate(object sender,PaintEventArgs e){
                UI.Tile(e.Graphics,tile,mode.SelectedIndex==SceneViews[index]);
            };
        }
        select(period);
        f.CancelButton=UI.Action(f,"Back",559,433,173,44,delegate{f.DialogResult=DialogResult.Cancel;});
        return f;
    }
    [DllImport("winmm.dll")] static extern uint waveOutGetNumDevs();
    string IntroFlag {get{return file+".tour09";}}
    void Welcome(){
        RunBenchmark(false);
        if(File.Exists(UpdateFlag))CheckVersion();
        if(!File.Exists(IntroFlag))Tour();
    }
    internal Form TourSheet(){
        var f=Sheet("Welcome to SPECTRE",510,338);
        var count=UI.Text(f,"",24,16,456,30,14,true);
        count.ForeColor=UI.Green;
        var title=UI.Text(f,"",24,57,465,44,23,true);
        var bodyText=UI.Text(f,"",24,107,455,119,16);
        string[] titles={"Connect your projector","Measure the picture","Start and stop a session"};
        string[] tips={
            "Press Win + P and choose Extend. Keep this window on the main display. Setup will find a single projector. With no projector, you can rehearse on this laptop.",
            "Use a ruler on the projected line. Enter the measured length, then verify the room dimensions and viewing distance. Check the grid again whenever you move the projector.",
            "Choose a scene and distance in Quick Start. Press Start to show it and Esc to stop. Open Tools for performance, backups and help. F1 opens Tools too."};
        int step=0;
        Button back=null,next=null;
        Action draw=delegate{
            count.Text="QUICK START     /     "+(step+1)+" OF 3";
            title.Text=titles[step];bodyText.Text=tips[step];back.Enabled=step>0;
            next.Text=step==2?"Set up now":"Next";
        };
        f.CancelButton=UI.Action(f,"Skip tour",24,270,110,42,delegate{f.Close();});
        back=UI.Action(f,"Back",218,270,110,42,delegate{if(step>0)step--;draw();});
        next=UI.Action(f,"Next",340,270,146,42,delegate{if(step==2)f.DialogResult=DialogResult.OK;else{step++;draw();}},true);
        f.AcceptButton=next;draw();return f;
    }
    void Tour(){
        using(var f=TourSheet()){
            bool setup=f.ShowDialog(this)==DialogResult.OK;
            try{WriteProfile(IntroFlag,new[]{"seen"});}catch(Exception){notice.Text="Tour settings unavailable";}
            if(setup)SetupOutput();
        }
    }
    void SetupOutput(){
        if(live!=null)return;
        var screens=Screen.AllScreens.Where(s=>!s.Primary).ToArray();
        if(screens.Length>1 && route.SelectedIndex==0){
            SetSimple(false);Go(2);MessageBox.Show(this,"Select a projector under Screen, then press F1 and choose Set up again.");return;
        }
        if(!PrepareDesk())return;
        if(screens.Length==0){CheckDisplay();return;}
        if(!RoomChecked){
            using(var wizard=new Guide(this,false)){
                wizard.method.SelectedIndex=2;
                if(wizard.ShowDialog(this)!=DialogResult.OK)return;
                changedDisplay=true;UpdateQuick();
            }
        }
        CheckDisplay();
    }
    internal string Report(){
        string displays=string.Join("\r\n",Screen.AllScreens.Select((s,i)=>
            (s.Primary?"Main":"Extended")+" display "+(i+1)+"     "+s.Bounds.Width+" × "+s.Bounds.Height));
        string storage="Writable";
        try{
            string dir=Path.GetDirectoryName(file);
            Directory.CreateDirectory(dir);
            using(var probe=new FileStream(Path.Combine(dir,Guid.NewGuid().ToString("N")+".tmp"),FileMode.CreateNew,FileAccess.Write,FileShare.None,1,FileOptions.DeleteOnClose))probe.WriteByte(0);
        }catch(Exception){storage="Check write permissions";}
        string audio;
        try{audio=waveOutGetNumDevs()==0?"No output detected":"Output detected";}catch(Exception){audio="Unavailable";}
        return "SPECTRE "+Releases.Current+"     /     Windows x64     /     "+Environment.ProcessorCount+" logical CPUs"+"\r\n"+displays+
            "\r\nAlignment     "+(RoomChecked?"Confirmed":"Needs check")+
            "\r\nAudio     "+audio+"     /     Storage     "+storage+
            "\r\nHardware composition     "+(WeatherVisual.Available?"Eligible":"Software only")+
            "\r\n"+performance.Replace("\r","").Replace("\n","\r\n");
    }
    internal Form SupportSheet(){
        var f=Sheet("Tools and offline help",572,564);
        UI.Text(f,"Equipment check",22,10,293,39,21,true);
        UI.Action(f,"Set up",398,13,152,36,delegate{f.DialogResult=DialogResult.OK;},true).Enabled=live==null;
        var report=UI.Add(f,new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,BackColor=UI.Surface,
            BorderStyle=BorderStyle.None,ForeColor=UI.Ink,Font=UI.Type(14),AccessibleName="Equipment report",Text=Report()},22,61,528,141);
        UI.Action(f,"Refresh",22,211,110,36,delegate{report.Text=Report();});
        UI.Action(f,"Save report…",142,211,132,36,delegate{
            using(var save=new SaveFileDialog{FileName="SPECTRE-report.txt",Filter="Text|*.txt"}){
                if(save.ShowDialog(f)==DialogResult.OK)try{File.WriteAllText(save.FileName,report.Text);}catch(Exception ex){MessageBox.Show(f,ex.Message);}
            }
        });
        UI.Action(f,"Performance",284,211,132,36,delegate{using(var env=EnvironmentSheet())env.ShowDialog(f);report.Text=Report();}).Enabled=live==null;
        UI.Action(f,"Recovery",426,211,124,36,delegate{f.DialogResult=DialogResult.Retry;}).Enabled=live==null;
        UI.Text(f,"No picture? Choose Extend with Win + P, then run Set up.\nSlow weather? Try Eco or Still under Advanced › Scene.\nNo sound? Check Windows output, volume and projection.",22,254,525,73,14);
        UI.Action(f,"Replay tour",22,336,133,36,delegate{f.DialogResult=DialogResult.Yes;}).Enabled=live==null;
        var auto=UI.Add(f,new CheckBox{Text="Check private GitHub at startup via gh",Checked=File.Exists(UpdateFlag),Font=UI.Type(14)},174,336,376,36);
        auto.CheckedChanged+=delegate{
            try{
                if(auto.Checked){WriteProfile(UpdateFlag,new[]{"yes"});CheckVersion();}
                else File.Delete(UpdateFlag);
            }catch(Exception ex){auto.Enabled=false;MessageBox.Show(f,ex.Message);}
        };
        var statusLabel=UI.Text(f,updateState,22,385,530,31,14,true);
        var tick=new Timer{Interval=350};
        tick.Tick+=delegate{statusLabel.Text=updateState;};tick.Start();f.Disposed+=delegate{tick.Dispose();};
        UI.Action(f,"Check now",22,424,120,36,CheckVersion);
        UI.Action(f,"Releases",152,424,114,36,delegate{BrowseRelease("latest");});
        UI.Action(f,"Get v0.11 ZIP",276,424,126,36,delegate{BrowseRelease("tag/v0.11.0");});
        Button rollback=null;
        rollback=UI.Action(f,"Roll back…",412,424,138,36,delegate{Rollback(f,rollback);});
        rollback.Enabled=live==null;
        UI.Text(f,"Rollback verifies the original v0.11 ZIP and extracts it to a new folder. Keep both folders. Only open one version at a time.",22,471,395,76,13);
        f.CancelButton=UI.Action(f,"Close",435,493,115,39,delegate{f.Close();});
        return f;
    }
    void Tools(){
        using(var f=SupportSheet()){
            switch(f.ShowDialog(this)){
                case DialogResult.OK:SetupOutput();break;
                case DialogResult.Retry:OpenRecovery();break;
                case DialogResult.Yes:Tour();break;
            }
        }
    }
}
