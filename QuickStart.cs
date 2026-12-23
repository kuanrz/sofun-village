using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

public partial class Desk {
    Panel quick;
    Button switchDesk,checkWall,setupWall,startWall,endWall,defaults,transfer;
    Label destination,instructions,setupState,summary,quickStatus,quickDetail,quickName;
    Button[] quickRanges=new Button[4],quickCounts=new Button[6];
    public bool Simple {get;private set;}
    string checkedRoom="",message="";
    bool changedDisplay;
    string Receipt {get{return file+".display";}}
    string DisplayKey(){
        return route.SelectedIndex+"|"+string.Join("|",Screen.AllScreens.Select(s=>s.DeviceName+s.Bounds.ToString()+s.Primary));
    }
    string RoomKey(){
        return DisplayKey()+"|"+string.Join("|",Fields().Take(3));
    }
    internal bool RoomChecked {get{return !changedDisplay && checkedRoom==RoomKey();}}
    internal void ConfirmGrid(){
        checkedRoom=RoomKey();changedDisplay=false;
        try{WriteProfile(Receipt,new[]{checkedRoom});}
        catch(Exception){message="Check saved for this session only.";}
        UpdateQuick();
    }
    void BuildQuick(){
        try{if(File.Exists(Receipt))checkedRoom=File.ReadAllText(Receipt).Trim();}catch(IOException){}catch(UnauthorizedAccessException){}
        quick=UI.Add(body,new Panel{BackColor=UI.PanelColor,AutoScroll=true},0,65,368,500);
        switchDesk=UI.Action(head,"Advanced",0,14,126,36,delegate{SetSimple(!Simple);});
        quickName=UI.Text(head,"QUICK START",196,0,128,64,13,true);quickName.ForeColor=UI.Green;
        destination=UI.Text(quick,"",22,14,328,36,21,true);
        instructions=UI.Text(quick,"",22,53,322,55,14);
        checkWall=UI.Action(quick,"2   Check grid",183,118,153,40,CheckDisplay);
        setupWall=UI.Action(quick,"1   Calibrate",22,118,153,40,delegate{OpenGuide(false);UpdateQuick();});
        setupState=UI.Text(quick,"",22,162,325,30,13,true);
        UI.Add(quick,new Panel{BackColor=UI.Line},22,199,314,1);
        UI.Text(quick,"Distance (m)",22,208,316,28,15,true);
        for(int i=0;i<4;i++){
            int j=i;
            quickRanges[i]=UI.Action(quick,ranges[i].ToString(),22+80*i,240,74,39,delegate{values[3].Text=ranges[j].ToString();});
            quickRanges[i].AccessibleName=ranges[i]+" metres";
        }
        UI.Text(quick,"Figures",22,289,316,27,15,true);
        for(int i=0;i<6;i++){
            int j=i;
            quickCounts[i]=UI.Action(quick,numbers[i].ToString(),22+53*i,320,49,39,delegate{countBox.Text=numbers[j].ToString();});
            quickCounts[i].AccessibleName=numbers[i]+" figures";
        }
        defaults=UI.Action(quick,"Reset scene",22,381,153,38,ResetScene);
        transfer=UI.Action(quick,"Room file…",183,381,153,38,RoomFiles);
        summary=UI.Text(quick,"",22,427,316,36,13);
        quickStatus=UI.Text(bottom,"",22,5,300,33,17,true);
        quickDetail=UI.Text(bottom,"",22,35,300,31,13);
        quickDetail.AutoEllipsis=true;
        startWall=UI.Action(bottom,"Start",0,14,182,46,StartQuick,true);
        endWall=UI.Action(bottom,"Stop   Esc",0,14,104,46,Stop);
        if(info.ForeColor==UI.Alert)message=info.Text;
        else if(notice.Text=="Picture missing" || notice.Text=="Backup loaded")message=notice.Text;
        SetSimple(true);
    }
    public void SetSimple(bool value){
        Simple=value;
        right.Visible=measureMode.Visible=calibrate.Visible=full.Visible=show.Visible=status.Visible=activeOutput.Visible=!value;
        quick.Visible=quickStatus.Visible=quickDetail.Visible=startWall.Visible=quickName.Visible=value;
        switchDesk.Text=value?"Advanced  ›":"‹  Quick start";
        if(!value)message="";
        FitView();if(!value && draft.Frame!=null)RefreshDraft();else State();
    }
    void FitQuick(int w){
        if(quick==null)return;
        quick.Bounds=right.Bounds;
        switchDesk.Left=w-148;
        calibrate.Left=w-284;saveRoom.Left=w-(Simple?266:402);loadRoom.Left=w-(Simple?384:520);
        notice.Width=Math.Max(0,loadRoom.Left-328);
        notice.Visible=notice.Width>50;
        if(!Simple && w<850){measureMode.Width=90;measureMode.Left=184;}
        else{measureMode.Width=109;measureMode.Left=198;}
        startWall.Left=w-204;endWall.Left=w-318;
        if(Simple)blank.Left=w-450;
        quickDetail.Width=quickStatus.Width=w-(live==null?240:474);
    }
    void UpdateQuick(){
        if(quick==null)return;
        endWall.Visible=Simple && live!=null;
        blank.Visible=!Simple || live!=null;
        if(!Simple)return;
        var frame=draft.Frame;
        var chosen=routes[route.SelectedIndex];
        var target=chosen.Length==0?AutoDisplay():chosen[0].Bounds;
        bool external=target!=Screen.PrimaryScreen.Bounds;
        bool multi=chosen.Length==0 && Screen.AllScreens.Count(s=>!s.Primary)>1;
        bool readyToShow=external && !multi && RoomChecked;
        destination.Text=!external?"Connect a projector":multi?"Choose a display":chosen.Length>1?"Multiple displays":"External display";
        instructions.Text=!external?"Connect the cable. Press Win + P and choose Extend. You can still try scenes here.":multi?"Open Advanced, then Screen. Choose the projector you want to use.":changedDisplay?"Display changed. Check the grid before showing your scene.":RoomChecked?"Select a scene below the preview. Check the grid again if the projector moved.":"Calibrate once for this room. Then check the projected grid with a ruler.";
        setupState.Text=!external?"Laptop only":multi?"Multiple screens detected":target.Width+" × "+target.Height+"    /    "+(RoomChecked?"Grid confirmed":"Grid check needed");
        setupState.ForeColor=readyToShow?UI.Green:Color.FromArgb(255,202,125);
        checkWall.Enabled=external && !multi && live==null && frame!=null && chosen.Length<=1;
        setupWall.Enabled=live==null && !multi;
        transfer.Enabled=live==null;
        if(chosen.Length>1){instructions.Text="Use Advanced for multi-screen projection.";readyToShow=false;}
        bool editable=AdaptiveScene.Supports(mode.SelectedIndex) && showObject.Checked;
        for(int i=0;i<4;i++){
            quickRanges[i].Enabled=editable;
            UI.Select(quickRanges[i],values[3].Text==ranges[i].ToString());
        }
        for(int i=0;i<6;i++){
            quickCounts[i].Enabled=editable;
            UI.Select(quickCounts[i],countBox.Text==numbers[i].ToString());
        }
        summary.Text=editable && frame!=null?Photography.Description(frame.Pattern,(int)Math.Ceiling(target.Width*AdaptiveScene.Zoom(frame)),(int)Math.Ceiling(target.Height*AdaptiveScene.Zoom(frame))):!editable?"Use Reset scene for a standard figure layout.":"Reset keeps room measurements and saved presets.";
        if(editable && frame!=null && (frame.Framing!=0 || frame.Range>300 ||
            Math.Abs(AdaptiveScene.RequiredZoom(frame)-AdaptiveScene.Zoom(frame))>.001))
            summary.Text+=" · Approx. perspective";
        quickDetail.Width=quickStatus.Width=body.Width-(live==null?240:474);
        quickStatus.Text=live==null?"Preview only":dark?"Screen blanked":published!=Fingerprint()?"Changes pending":outputs[0].Surface.Preview?"Laptop preview":"Showing on screen";
        quickStatus.ForeColor=live!=null && !dark?UI.Green:UI.Ink;
        quickDetail.Text=live!=null?Room.Names[live.Pattern]+"   ·   "+live.Range+" m"+OutputPixels()+"   ·   "+(dark?"F8 to restore":"F8 to blank"):!external?"The preview stays on this computer.":readyToShow?"Ready to show on the external display.":"Setup changes stay in the preview.";
        if(message.Length>0)quickDetail.Text=message;
        startWall.Text=live!=null?(dark?"Restore   F8":"Apply changes   F5"):multi || chosen.Length>1?"Choose display":!external?"Laptop preview":!readyToShow?"Verify grid":"Start   F11";
        startWall.Enabled=dark || (frame!=null && (live==null || published!=Fingerprint()));
        if(live!=null && !dark && published==Fingerprint())startWall.Text="Up to date";
        if(frame!=null && frame.Visible && AdaptiveScene.Supports(frame.Pattern)){
            info.Text=frame.Range+" m   ·   "+frame.Count+(frame.Count==1?" figure":" figures")+"   ·   "+fixture.Text+"   ·   "+(frame.HasWeather?weather.Text:"Clear")+"   ·   "+light.Text;
        }
    }
    public void ResetScene(){
        loading=true;
        try{
            fixture.SelectedIndex=6;UpdateFixture();showObject.Checked=true;
            values[3].Text="100";values[8].Text="0";SetPlacement(Room.Defaults);
            motion.SelectedIndex=0;framing.SelectedIndex=0;rain.Value=fog.Value=55;
        }finally{loading=false;}
        message="";ApplyScene(0);
    }
    public void StartQuick(){
        message="";
        if(dark){Toggle();return;}
        if(draft.Frame==null)return;
        if(live!=null){
            if(!outputs[0].Surface.Preview && !RoomChecked){message="Stop and check the grid before applying changes.";UpdateQuick();return;}
            if(published!=Fingerprint())Present();return;
        }
        if(routes[route.SelectedIndex].Length>1 || (route.SelectedIndex==0 && Screen.AllScreens.Count(s=>!s.Primary)>1)){SetSimple(false);Go(2);return;}
        if(AutoDisplay()==Screen.PrimaryScreen.Bounds){Present();return;}
        if(!RoomChecked){CheckDisplay();return;}
        Full();
        if(!testing)Activate();
    }
    void CheckDisplay(){
        if(!checkWall.Enabled || testing)return;
        string key=RoomKey();
        var selected=routes[route.SelectedIndex];
        var area=selected.Length==0?AutoDisplay():selected[0].Bounds;
        if(!PrepareDesk())return;
        var grid=Room.Parse(Fields(),0,0);
        using(var screen=new Output(false,0,1){Bounds=area,FormBorderStyle=FormBorderStyle.None,TopMost=true})
        using(var confirm=new Form{Text="Check display",ClientSize=new Size(480,235),StartPosition=FormStartPosition.CenterParent,
            FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false,BackColor=UI.PanelColor,KeyPreview=true})
        using(var timeout=new Timer{Interval=60000}){
            screen.Surface.Frame=grid;
            UI.Text(confirm,"Check the projector   ·   "+area.Width+" × "+area.Height,22,12,440,40,20,true);
            UI.Text(confirm,"Check all four edges. Measure the highlighted square against its label. The top right stripes should be distinct up close.\n\nThe grid closes in 60 seconds. Esc or F8 closes it now.",22,54,438,108,15);
            var cancel=UI.Action(confirm,"Close",22,174,160,42,delegate{confirm.DialogResult=DialogResult.Cancel;});
            UI.Action(confirm,"Grid matches",264,174,194,42,delegate{confirm.DialogResult=DialogResult.OK;},true);
            confirm.CancelButton=cancel;
            confirm.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.F8)confirm.DialogResult=DialogResult.Cancel;};
            var deadline=DateTime.UtcNow.AddSeconds(60);
            timeout.Tick+=delegate{if(key!=RoomKey() || DateTime.UtcNow>=deadline)confirm.DialogResult=DialogResult.Cancel;};
            screen.Show(this);
            if(!screen.FitPixels(area)){PixelFailure();return;}
            timeout.Interval=500;timeout.Start();
            var result=confirm.ShowDialog(this);
            timeout.Stop();
            bool valid=screen.Visible && key==RoomKey();
            screen.Close();
            if(result==DialogResult.OK && valid){message="";ConfirmGrid();}
            else{changedDisplay=true;message="Check the display and calibration, then try again.";UpdateQuick();}
        }
    }
    internal void ExportRoom(string path){
        if(draft.Frame==null)throw new FormatException("Fix the settings before exporting.");
        File.WriteAllLines(path,new[]{"SPECTRE-ROOM-1"}.Concat(Fields().Take(3)));
    }
    internal void ImportRoom(string path){
        if(new FileInfo(path).Length>1024)throw new FormatException("Select a SPECTRE room file.");
        var data=File.ReadAllLines(path);
        if(data.Length!=4 || data[0]!="SPECTRE-ROOM-1")throw new FormatException("Select a SPECTRE room file.");
        var fields=Fields();
        Array.Copy(data,1,fields,0,3);
        Room.Parse(fields,mode.SelectedIndex,fixture.SelectedIndex).Arrange(Placement());
        loading=true;
        try{for(int i=0;i<3;i++)measure.Set(values[i],fields[i]);}
        finally{loading=false;}
        changedDisplay=true;message="Room loaded. Confirm the grid on this display.";
        RefreshDraft();
    }
    void RoomFiles(){
        var menu=new ContextMenuStrip{Font=Font};
        menu.Closed+=delegate{BeginInvoke((Action)menu.Dispose);};
        menu.Items.Add("Import measurements…",null,delegate{RoomFile(false);});
        menu.Items.Add("Export measurements…",null,delegate{RoomFile(true);});
        menu.Show(transfer,0,transfer.Height);
    }
    void RoomFile(bool save){
        using(FileDialog dialog=save?(FileDialog)new SaveFileDialog{FileName="Shed.spectre"}:new OpenFileDialog()){
            dialog.Filter="SPECTRE measurements (*.spectre)|*.spectre";
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            try{
                if(save){ExportRoom(dialog.FileName);message="Saved screen width, height and viewing distance.";}
                else ImportRoom(dialog.FileName);
            }catch(FormatException ex){message=ex.Message;}
            catch(IOException){message="Check the file and try another folder.";}
            catch(UnauthorizedAccessException){message="Choose a folder you can access.";}
            UpdateQuick();
        }
    }
}
