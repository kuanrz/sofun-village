using System;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;
using Microsoft.Win32;

public class Choice : Button {
    public readonly List<string> Items=new List<string>();
    public event EventHandler SelectedIndexChanged;
    int index=-1;
    public int SelectedIndex {
        get{return index;}
        set{
            if(value<0 || value>=Items.Count)throw new ArgumentOutOfRangeException();
            bool changed=index!=value;
            index=value;Text=Items[index];
            if(changed && SelectedIndexChanged!=null)SelectedIndexChanged(this,EventArgs.Empty);
        }
    }
    public int HiddenIndex=-1;
    public Choice(){
        FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
        TextAlign=ContentAlignment.MiddleLeft;Padding=new Padding(4,0,20,0);
        AccessibleRole=AccessibleRole.DropList;
    }
    protected override void OnClick(EventArgs args){
        var popup=new ContextMenuStrip{Font=Font,ShowCheckMargin=true,ShowImageMargin=false};
        var order=Enumerable.Range(0,Items.Count);
        if(Items.Count==Room.Names.Length)order=new[]{9,10,8,17,18,19,20,21,22,23,24,14,15,16,7,11,0,1,2,3};
        if(Items.Count==Room.Fixtures.Length)order=new[]{6,7,8,9,10,1,2,4,5,3,0};
        foreach(int i in order){
            if((Items.Count==Room.Names.Length && (i==14 || i==11 || i==0)) ||
               (Items.Count==Room.Fixtures.Length && (i==1 || i==5)))popup.Items.Add(new ToolStripSeparator());
            if(i==HiddenIndex)continue;
            int id=i;
            var item=new ToolStripMenuItem(Items[i]){Checked=i==index};
            item.Click+=delegate{SelectedIndex=id;};
            popup.Items.Add(item);
        }
        popup.Closed+=delegate{BeginInvoke(new Action(popup.Dispose));};
        popup.Show(this,0,Height);
    }
    protected override void OnPaint(PaintEventArgs e){
        if(!Enabled){
            e.Graphics.Clear(UI.Field);
            TextRenderer.DrawText(e.Graphics,Text,Font,new Rectangle(8,0,Width-16,Height),UI.Sub,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
            return;
        }
        base.OnPaint(e);
        int x=Width-15,y=Height/2;
        using(var brush=new SolidBrush(ForeColor))
            e.Graphics.FillPolygon(brush,new[]{new Point(x-4,y-2),new Point(x+4,y-2),new Point(x,y+2)});
    }
}
public partial class Desk : Form {
    public Panel body=new Panel();
    public bool fullscreen;
    Rectangle prior;
    public Canvas draft=new Canvas();
    public TextBox[] values=new TextBox[10];
    public Choice mode,fixture,route;
    Label status,info;
    public List<Output> outputs=new List<Output>();
    public Room live;
    public bool dark,testing;
    bool loading=true,closing;
    List<Screen[]> routes=new List<Screen[]>();
    string file;
    public Desk(bool test,string path) {
        testing=test; file=path;
        Text="SPECTRE   /   Range projection";
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        AutoScaleMode=AutoScaleMode.None;
        KeyPreview=true;
        StartPosition=FormStartPosition.Manual;
        var area=Screen.PrimaryScreen.WorkingArea;
        Location=new Point(area.X+8,area.Y+8);
        BuildView();
        SetupAnimation();
        loading=false;UpdateFixture();
        SetupResume();
        BuildQuick();
        KeyDown+=Shortcut;
        if(!test){

            Shown+=delegate{Welcome();};
            SystemEvents.DisplaySettingsChanged+=Changed;
        }
        FormClosed+=delegate{if(!testing)SystemEvents.DisplaySettingsChanged-=Changed; Stop();};
    }
    void Shortcut(object sender,KeyEventArgs e){
        if(e.KeyCode==Keys.F1)Tools();
        else if(Simple && (e.KeyCode==Keys.F11 || e.KeyCode==Keys.F5)){
            if(e.KeyCode==Keys.F11 && live!=null)Stop();else StartQuick();
        }
        else if(Simple && e.KeyCode==Keys.Escape)Stop();
        else if(e.KeyCode==Keys.F5)Present();
        else if(e.KeyCode==Keys.F8)Toggle();
        else if(e.KeyCode==Keys.F11)Full();
        else if(e.KeyCode==Keys.Escape){if(fullscreen)Full();else Stop();}
        else return;
        e.SuppressKeyPress=true;
    }
    void Changed(object sender,EventArgs e){
        if(IsHandleCreated && !IsDisposed)BeginInvoke(new Action(ResetRoutes));
    }
    public void ResetRoutes(){changedDisplay=true;message="Display changed. Check the connection.";Stop();loading=true;Routes();loading=false;RefreshDraft();notice.Text="Check display";if(quick!=null)SetSimple(true);if(!testing)RunBenchmark(false);}
    void Routes(){
        route.Items.Clear();routes.Clear();
        route.Items.Add("Auto  ·  F11 uses external if available");routes.Add(new Screen[0]);
        var screens=Screen.AllScreens.Where(s=>!s.Primary).OrderBy(s=>s.Bounds.Left).ToArray();
        foreach(var s in screens){
            route.Items.Add(s.DeviceName+"     "+s.Bounds.Width+" × "+s.Bounds.Height);routes.Add(new[]{s});
        }
        if(screens.Length>1){
            route.Items.Add("Span all external screens  /  left to right");routes.Add(screens);
            route.Items.Add("Span all external screens  /  reversed");routes.Add(screens.Reverse().ToArray());
        }
        route.SelectedIndex=0;
    }
    void UpdateFixture(){
        int n=fixture.SelectedIndex;
        if(n==5){measure.Set(values[6],customWidth);measure.Set(values[7],customHeight);}
        if(n!=3 && n!=5){measure.Set(values[6],n==0?"1000":n==8?"325":n==9?"255":n==10?"655":"455");measure.Set(values[7],n==0?"1000":(n==1 || n==4 || n==6)?"1145":n==8?"405":n==9?"285":"560");}
        RefreshDraft();
    }
    string[] Fields(){return values.Select(measure.Get).ToArray();}
    public Room RefreshDraft(){
        if(loading)return null;
        notice.Text=activeName;
        UpdateLayoutControls();
        values[9].Enabled=false;
        try{
            if(fixture.SelectedIndex==5 && userPicture==null)throw new FormatException("Use Load picture to choose a PNG or JPEG.");
            if(fixture.SelectedIndex==5 && (values[6].Text.Trim()=="" || values[7].Text.Trim()==""))throw new FormatException("Enter the real width and height of your picture.");
            var r=Room.Parse(Fields(),mode.SelectedIndex,fixture.SelectedIndex);
            if(r.Pattern!=0 && r.Pattern!=3){
                r.Arrange(Placement());DescribeLayout(r);
            }
            if(r.Pattern==11)r.Local=Scenery.Local();
            r.Framing=framing.SelectedIndex;r.Light=light.SelectedIndex;r.Motion=Adapt(motion.SelectedIndex,performance,!testing && autoQuality);
            r.Volume=volume;r.CloudsMoving=drifting;
            r.Weather=weather.SelectedIndex;r.RainIntensity=rain.Value;r.FogIntensity=fog.Value;
            r.Artwork=ArtworkFor(r.Fixture);
            if(r.Fixture==5){customWidth=measure.Get(values[6]);customHeight=measure.Get(values[7]);}
            r.Visible=showObject.Checked && !Room.PhotoOnly(r.Pattern);
            var targets=routes[route.SelectedIndex];
            if(r.Pattern!=0 && r.Pattern!=3 && (r.Fixture==4 || r.Fixture==5) && r.Artwork==null)
                throw new FormatException("Choose Load picture or select an available figure.");
            var size=targets.Length==0?AutoDisplay():targets[0].Bounds;
            var box=r.Bounds(size.Width*Math.Max(1,targets.Length),size.Height);
            info.ForeColor=UI.Sub;
            info.Text=r.Pattern==0?"Measure the highlighted square in fullscreen to verify scale.":
                r.Pattern==3?"Check the left and right edges of each output.":
                Room.PhotoOnly(r.Pattern)?"Scenery only    /    Select a range below to show figures.":
                !r.Visible?"Figures hidden. Enable them in Figures.":
                String.Format("{0}   ·   {1:g} m   ·   {2} × {3} each\n{4:0.#} × {5:0.#} px {6}   ·   {7}",r.Count==1?"1 figure":r.Count+" figures",r.Range,measure.Inches?measure.Length(r.WallW):(r.WallW*1000).ToString("0.##"),measure.Small(r.WallH),box.Width,box.Height,targets.Length==0?"fullscreen":"on output",Math.Min(box.Width,box.Height)<2?"Too small to resolve":r.Fixture==4 && (box.Width>89 || box.Height>230)?"Photo enlarged":r.Pattern>=8 && r.Pattern!=11?Photography.Description(r.Pattern,size.Width*Math.Max(1,targets.Length),size.Height):r.Local!=null?r.Local.Width+" × "+r.Local.Height+" source":"Check scale with a ruler");
            draft.Frame=r;draft.Invalidate();State();Remember();return r;
        }catch(FormatException ex){Error(ex.Message);draft.Frame=null;draft.Invalidate();State();return null;}
    }
    void Error(string msg){info.ForeColor=UI.Alert;info.Text=msg;}
    internal bool PrepareDesk(){
        // Maximized windows can extend their invisible resize border onto a neighbour.
        // Use Windows' largest-overlap monitor, never an any-pixel intersection test.
        if(Screen.FromRectangle(Bounds).Primary)return true;
        var area=Screen.PrimaryScreen.WorkingArea;
        WindowState=FormWindowState.Normal;
        var size=new Size(Math.Min(Width,area.Width),Math.Min(Height,area.Height));
        Bounds=new Rectangle(area.Left+(area.Width-size.Width)/2,area.Top+(area.Height-size.Height)/2,size.Width,size.Height);
        if(Screen.FromRectangle(Bounds).Primary)return true;
        message="Could not return controls to the main screen. Check Windows display settings.";
        Error(message);UpdateQuick();return false;
    }
    public void Present(){
        var r=RefreshDraft();if(r==null)return;
        var targets=routes[route.SelectedIndex];
        if(targets.Any(t=>t.Primary || t.Bounds.IntersectsWith(Screen.PrimaryScreen.Bounds) || t.Bounds.Size!=targets[0].Bounds.Size)){
            Error("Use extended displays with matching resolutions for a span.");return;
        }
        if(targets.Length>0 && !PrepareDesk())return;
        if(outputs.Count==0){
            for(int i=0;i<Math.Max(1,targets.Length);i++){
                bool preview=targets.Length==0;
                var o=new Output(preview,i,Math.Max(1,targets.Length));
                if(preview){
                    var a=Screen.PrimaryScreen.WorkingArea;
                    int w=Math.Min(1100,Math.Max(300,a.Right-Right-20));
                    o.Bounds=new Rectangle(a.Right-w-8,a.Top+8,w,Math.Min(a.Height-24,(int)(w*.62)+40));
                }else o.Bounds=targets[i].Bounds;
                o.KeyDown+=Shortcut;
                o.FormClosed+=delegate{if(!closing)Stop();};
                o.Resize+=delegate{SyncAnimation();};
                o.Surface.AllowHardware=!testing;
                outputs.Add(o);
                if(!testing)o.Show();
                if(!preview && !o.FitPixels(targets[i].Bounds)){PixelFailure();return;}
            }
        }
        live=r;published=Fingerprint();dark=false;Apply();
    }
    internal static Rectangle FullBounds(Rectangle primary,IEnumerable<Rectangle> others){
        foreach(var bounds in others)if(!bounds.IntersectsWith(primary))return bounds;
        return primary;
    }
    internal Rectangle AutoDisplay(){
        return FullBounds(Screen.PrimaryScreen.Bounds,Screen.AllScreens.Where(s=>!s.Primary)
            .OrderBy(s=>s.Bounds.Left).Select(s=>s.Bounds));
    }
    string OutputPixels(){
        if(outputs.Count==0 || outputs[0].Surface.Preview)return "";
        var size=outputs[0].Surface.ClientSize;
        return "   ·   "+size.Width+" × "+size.Height+(outputs.Count>1?" each":"");
    }
    void PixelFailure(){
        Stop();message="Screen size mismatch. Check Windows display settings.";
        Error(message);State();
    }
    public void Full(){
        if(route.SelectedIndex!=0){
            if(outputs.Count!=0)Stop();
            else Present();
            return;
        }
        if(!fullscreen){
            var destination=AutoDisplay();
            if(destination!=Screen.PrimaryScreen.Bounds && !PrepareDesk())return;
            if(live==null){
                if(RefreshDraft()==null)return;
                Present();
            }else if(!dark && published!=Fingerprint()){
                if(RefreshDraft()==null)return;
                Present();
            }
            if(outputs.Count==0)return;
            var o=outputs[0];
            if(o.WindowState!=FormWindowState.Normal)o.WindowState=FormWindowState.Normal;
            prior=o.Bounds; o.Surface.Preview=false;
            o.FormBorderStyle=FormBorderStyle.None;
            if(!o.FitPixels(destination)){PixelFailure();return;}
            if(!testing){o.TopMost=true;o.Activate();}
            fullscreen=true;State();
        }else{
            var o=outputs[0];o.TopMost=false;o.FormBorderStyle=FormBorderStyle.Sizable;
            o.Surface.Preview=true;o.Bounds=prior;fullscreen=false;
            State();
            if(!testing)Activate();
        }
    }
    public void Toggle(){if(live==null)return;dark=!dark;Apply();}
    void Apply(){
        Sound();
        foreach(var o in outputs){o.Surface.Frame=dark?null:live;o.Surface.Invalidate();}
        State();
    }
    public void Stop(){
        Quiet();
        if(closing)return;
        closing=true;
        foreach(var o in outputs){o.Surface.Frame=null;if(!o.IsDisposed)o.Dispose();}
        outputs.Clear();fullscreen=false;live=null;dark=false;closing=false;if(!Disposing && !IsDisposed)State();
    }
}
