using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

public partial class Desk {
    Panel quick;
    Button galleryButton,switchDesk,checkWall,setupWall,startWall,endWall,defaults,transfer;
    Label destination,instructions,setupState,summary,quickStatus,quickDetail;
    internal Button[] periods=new Button[3];
    Button[] quickRanges=new Button[4],quickCounts=new Button[6];
    public bool Simple {get;private set;}
    string checkedRoom="",message="";
    bool changedDisplay;
    string Receipt {get{return file+".display";}}
    string DisplayKey(){
        return route.SelectedIndex+"|"+string.Join("|",Screen.AllScreens.Select(s=>s.DeviceName+s.Bounds.ToString()+s.Primary));
    }
    string RoomKey(){
        return DisplayKey()+"|"+string.Join("|",Fields().Take(3).Concat(Fields().Skip(4).Take(2)));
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
        toolsButton=UI.Action(head,"Tools   F1",196,14,116,36,Tools);
        galleryButton=UI.Action(head,"Scenes",320,14,82,36,delegate{
            using(var f=SceneGallery())if(f.ShowDialog(this)==DialogResult.OK){
                var choice=(Tuple<int,int>)f.Tag;
                ApplyScene(choice.Item1,choice.Item2);
            }
        });
        destination=UI.Text(quick,"",22,29,328,34,22,true);
        instructions=UI.Text(quick,"",22,63,322,49,14);
        checkWall=UI.Action(quick,"2   Check grid",183,115,153,36,CheckDisplay);
        setupWall=UI.Action(quick,"1   Set up",22,115,153,36,SetupOutput);
        setupState=UI.Text(quick,"",22,6,325,24,13,true);
        UI.Add(quick,new Panel{BackColor=UI.Line},22,162,314,1);
        foreach(var link in new[]{toolsButton,galleryButton,saveRoom,loadRoom})link.BackColor=head.BackColor;
        UI.Text(quick,"Time of day",22,169,316,24,14,true);
        int[] order={1,0,2};
        for(int i=0;i<3;i++){
            int slot=order[i];
            periods[slot]=UI.Action(quick,light.Items[slot],22+106*i,196,102,36,delegate{light.SelectedIndex=slot;});
        }
        UI.Text(quick,"Distance (m)",22,239,316,24,14,true);
        for(int i=0;i<4;i++){
            int j=i;
            quickRanges[i]=UI.Action(quick,ranges[i].ToString(),22+80*i,266,74,36,delegate{values[3].Text=ranges[j].ToString();});
            quickRanges[i].AccessibleName=ranges[i]+" metres";
        }
        UI.Text(quick,"Figures",22,309,316,24,14,true);
        for(int i=0;i<6;i++){
            int j=i;
            quickCounts[i]=UI.Action(quick,numbers[i].ToString(),22+53*i,336,49,36,delegate{countBox.Text=numbers[j].ToString();});
            quickCounts[i].AccessibleName=numbers[i]+" figures";
        }
        defaults=UI.Action(quick,"Reset scene",22,383,153,36,ResetScene);
        transfer=UI.Action(quick,"Room file…",183,383,153,36,RoomFiles);
        summary=UI.Text(quick,"",22,422,316,40,13);
        quickStatus=UI.Text(bottom,"",22,5,300,33,17,true);
        quickDetail=UI.Text(bottom,"",22,35,300,31,13);
        quickDetail.AutoEllipsis=true;
        startWall=UI.Action(bottom,"Start",0,14,182,46,()=>{if(live!=null && !dark && outputs[0].Surface.Preview && published==Fingerprint())QuickFullscreen();else StartQuick();},true);
        endWall=UI.Action(bottom,"Stop   Esc",0,14,104,46,Stop);
        if(info.ForeColor==UI.Alert)message=info.Text;
        else if(notice.Text=="Picture missing" || notice.Text=="Backup loaded")message=notice.Text;
        SetSimple(true);
    }
    public void SetSimple(bool value){
        Simple=value;
        right.Visible=measureMode.Visible=calibrate.Visible=full.Visible=show.Visible=status.Visible=activeOutput.Visible=!value;
        quick.Visible=quickStatus.Visible=quickDetail.Visible=startWall.Visible=toolsButton.Visible=value;
        switchDesk.Text=value?"Advanced  ›":"‹  Quick start";
        if(!value)message="";
        FitView();if(!value && draft.Frame!=null)RefreshDraft();else State();
    }
    void FitQuick(int w){
        if(quick==null)return;
        quick.Bounds=right.Bounds;
        int gap=Math.Min(24,Math.Max(0,(quick.Height-465)/5));
        foreach(Control c in quick.Controls){
            if(c.Tag==null)c.Tag=c.Top;
            int y=(int)c.Tag;
            c.Top=y+gap*(y>=383?5:y>=309?4:y>=239?3:y>=169?2:y>=115?1:0);
        }
        switchDesk.Left=w-148;
        calibrate.Left=w-284;saveRoom.Left=w-(Simple?266:402);loadRoom.Left=w-(Simple?384:520);
        galleryButton.Visible=Simple;
        notice.Left=galleryButton.Visible?414:320;
        notice.Width=Math.Max(0,loadRoom.Left-notice.Left-8);
        notice.Visible=notice.Width>50;
        if(!Simple && w<850){measureMode.Width=Math.Min(93,w-716);measureMode.Left=188;}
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
        instructions.Text=!external?"F11 fills this screen. For a projector, connect the cable and choose Extend with Win + P.":multi?"Open Advanced, then Screen. Choose the projector you want to use.":changedDisplay?"Display changed. Check the grid before showing your scene.":RoomChecked?"Select a scene below the preview. Check the grid again if the projector moved.":"Calibrate once for this room. Then check the projected grid with a ruler.";
        setupState.Text=!external?"Laptop only":multi?"Multiple screens detected":target.Width+" × "+target.Height+"    /    "+(RoomChecked?"Grid confirmed":"Grid check needed");
        setupState.ForeColor=readyToShow?UI.Green:Color.FromArgb(255,202,125);
        checkWall.Enabled=!multi && live==null && frame!=null;
        checkWall.Text=external?"2   Check grid":"Try grid";
        setupWall.Enabled=live==null;
        transfer.Enabled=live==null;
        if(chosen.Length>1){instructions.Text="Use Advanced for multi-screen projection.";readyToShow=false;}
        for(int i=0;i<3;i++){
            periods[i].Enabled=light.Enabled;
            UI.Select(periods[i],(mode.SelectedIndex==16?2:light.SelectedIndex)==i);
        }
        bool editable=AdaptiveScene.Supports(mode.SelectedIndex) && showObject.Checked;
        for(int i=0;i<4;i++){
            quickRanges[i].Enabled=editable;
            UI.Select(quickRanges[i],values[3].Text==ranges[i].ToString());
        }
        for(int i=0;i<6;i++){
            quickCounts[i].Enabled=editable;
            UI.Select(quickCounts[i],countBox.Text==numbers[i].ToString());
        }
        summary.Text=editable && frame!=null?Photography.Description(frame,target.Width,target.Height):!editable?"Use Reset scene for a standard figure layout.":"Reset keeps room measurements and saved presets.";
        if(editable && frame!=null)summary.Text=light.Items[frame.Light]+" · "+summary.Text+" · "+AdaptiveScene.Status(frame);
        quickDetail.Width=quickStatus.Width=body.Width-(live==null?240:474);
        quickStatus.Text=live==null?"Preview only":dark?"Screen blanked":published!=Fingerprint()?"Changes pending":outputs[0].Surface.Preview?"Laptop preview":"Showing on screen";
        quickStatus.ForeColor=live!=null && !dark?UI.Green:UI.Ink;
        quickDetail.Text=live!=null?Room.Names[live.Pattern]+"   ·   "+live.Range+" m"+OutputPixels()+"   ·   "+(dark?"F8 to restore":"F8 to blank"):!external?"F5 opens a window. F11 fills this screen.":readyToShow?"Ready to show on the external display.":"Setup changes stay in the preview.";
        if(message.Length>0)quickDetail.Text=message;
        startWall.Text=live!=null?(dark?"Restore   F8":"Apply changes   F5"):multi || chosen.Length>1?"Choose display":!external?"Fullscreen   F11":!readyToShow?"Verify grid":"Start   F11";
        startWall.Enabled=dark || (frame!=null && (live==null || published!=Fingerprint()));
        if(live!=null && !dark && published==Fingerprint()){
            startWall.Enabled=outputs[0].Surface.Preview && frame!=null;
            startWall.Text=startWall.Enabled?"Fullscreen   F11":"Up to date";
        }
        if(frame!=null && frame.Visible && AdaptiveScene.Supports(frame.Pattern)){
            info.Text=frame.Range+" m   ·   "+frame.Count+(frame.Count==1?" figure":" figures")+"   ·   "+fixture.Text+"   ·   "+(frame.HasWeather?weather.Text:"Clear")+"   ·   "+light.Text;
        }
    }
    public void ResetScene(){
        loading=true;
        try{
            fixture.SelectedIndex=6;UpdateFixture();showObject.Checked=true;
            values[3].Text="100";values[8].Text="0";SetPlacement(Room.Defaults);
            volume=0;drifting=false;motion.SelectedIndex=0;framing.SelectedIndex=0;rain.Value=fog.Value=55;
        }finally{loading=false;}
        message="";ApplyScene(0);
    }
    internal void QuickFullscreen(){
        if(live!=null && !outputs[0].Surface.Preview){Stop();return;}
        if(live!=null){
            if(route.SelectedIndex==0 && Screen.AllScreens.Count(s=>!s.Primary)>1){SetSimple(false);Go(2);return;}
            if(AutoDisplay()!=Screen.PrimaryScreen.Bounds && !RoomChecked){
                message="Stop and verify the grid before projecting.";UpdateQuick();return;
            }
            Full();return;
        }
        StartQuick();
    }
    public void StartQuick(){StartQuick(true);}
    internal void StartQuick(bool fill){
        message="";
        if(dark){Toggle();return;}
        if(draft.Frame==null)return;
        if(live!=null){
            if(!outputs[0].Surface.Preview && outputs[0].Bounds!=Screen.PrimaryScreen.Bounds && !RoomChecked){message="Stop and check the grid before applying changes.";UpdateQuick();return;}
            if(published!=Fingerprint())Present();return;
        }
        if(!fill && route.SelectedIndex==0){Present();return;}
        if(routes[route.SelectedIndex].Length>1 || (route.SelectedIndex==0 && Screen.AllScreens.Count(s=>!s.Primary)>1)){SetSimple(false);Go(2);return;}
        if(AutoDisplay()==Screen.PrimaryScreen.Bounds){if(fill)Full();else Present();return;}
        if(!RoomChecked){CheckDisplay();return;}
        Full();
        if(!testing)Activate();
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
