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
    public Choice(){
        FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
        TextAlign=ContentAlignment.MiddleLeft;Padding=new Padding(4,0,20,0);
        AccessibleRole=AccessibleRole.DropList;
    }
    protected override void OnClick(EventArgs args){
        var popup=new ContextMenuStrip{Font=Font,ShowCheckMargin=true,ShowImageMargin=false};
        for(int i=0;i<Items.Count;i++){
            int id=i;
            var item=new ToolStripMenuItem(Items[i]){Checked=i==index};
            item.Click+=delegate{SelectedIndex=id;};
            popup.Items.Add(item);
        }
        popup.Closed+=delegate{BeginInvoke(new Action(popup.Dispose));};
        popup.Show(this,0,Height);
    }
    protected override void OnPaint(PaintEventArgs e){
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
        Text="SOFUN Village   /   Projection desk";
        AutoScaleMode=AutoScaleMode.None;
        KeyPreview=true;
        StartPosition=FormStartPosition.Manual;
        var area=Screen.PrimaryScreen.WorkingArea;
        Location=new Point(area.X+8,area.Y+8);
        BuildView();
        loading=false;UpdateFixture();
        KeyDown+=Shortcut;
        if(!test){
            Shown+=delegate{Present();};
            SystemEvents.DisplaySettingsChanged+=Changed;
        }
        FormClosed+=delegate{if(!testing)SystemEvents.DisplaySettingsChanged-=Changed; Stop();};
    }
    void Shortcut(object sender,KeyEventArgs e){
        if(e.KeyCode==Keys.F5)Present();
        else if(e.KeyCode==Keys.F8)Toggle();
        else if(e.KeyCode==Keys.F11)Full();
        else if(e.KeyCode==Keys.Escape){if(fullscreen)Full();else Stop();}
        else return;
        e.SuppressKeyPress=true;
    }
    void Changed(object sender,EventArgs e){
        if(IsHandleCreated && !IsDisposed)BeginInvoke(new Action(ResetRoutes));
    }
    public void ResetRoutes(){Stop();loading=true;Routes();loading=false;RefreshDraft();notice.Text="Check display";}
    void Routes(){
        route.Items.Clear();routes.Clear();
        route.Items.Add("Laptop preview");routes.Add(new Screen[0]);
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
        if(n!=3 && n!=5){measure.Set(values[6],n==0?"1000":"455");measure.Set(values[7],n==0?"1000":(n==1 || n==4)?"1145":"560");}
        RefreshDraft();
    }
    string[] Fields(){return values.Select(measure.Get).ToArray();}
    public Room RefreshDraft(){
        if(loading)return null;
        notice.Text="";
        UpdateLayoutControls();
        values[9].Enabled=mode.SelectedIndex>=4 && mode.SelectedIndex<=6;
        try{
            if(fixture.SelectedIndex==5 && userPicture==null)throw new FormatException("Use Load picture to choose a PNG or JPEG.");
            if(fixture.SelectedIndex==5 && (values[6].Text.Trim()=="" || values[7].Text.Trim()==""))throw new FormatException("Enter the real width and height of your picture.");
            var r=Room.Parse(Fields(),mode.SelectedIndex,fixture.SelectedIndex);
            if(r.Pattern!=0 && r.Pattern!=3){
                r.Arrange(Placement());DescribeLayout(r);
            }
            if(r.Pattern==11)r.Local=Scenery.Local();
            r.Light=light.SelectedIndex;
            r.Weather=weather.SelectedIndex;
            r.Artwork=ArtworkFor(r.Fixture);
            if(r.Fixture==5){customWidth=measure.Get(values[6]);customHeight=measure.Get(values[7]);}
            r.Visible=showObject.Checked;
            var targets=routes[route.SelectedIndex];
            if(r.Pattern!=0 && r.Pattern!=3 && (r.Fixture==4 || r.Fixture==5) && r.Artwork==null)
                throw new FormatException("Choose Load picture or select an available figure.");
            var size=targets.Length==0?Screen.PrimaryScreen.Bounds:targets[0].Bounds;
            var box=r.Bounds(size.Width*Math.Max(1,targets.Length),size.Height);
            info.ForeColor=UI.Sub;
            info.Text=r.Pattern==0?"Measure the highlighted square in fullscreen to verify scale.":
                r.Pattern==3?"Check the left and right edges of each output.":
                !r.Visible?"Figures hidden. Enable them in Scene.":
                String.Format("{0}   ·   {1:g} m   ·   {2} × {3} each\n{4:0.#} × {5:0.#} px {6}   ·   {7}",r.Count==1?"1 figure":r.Count+" figures",r.Range,measure.Inches?measure.Length(r.WallW):(r.WallW*1000).ToString("0.##"),measure.Small(r.WallH),box.Width,box.Height,targets.Length==0?"fullscreen":"on output",Math.Min(box.Width,box.Height)<2?"Too small to resolve":r.Fixture==4 && (box.Width>89 || box.Height>230)?"Photo enlarged":r.Pattern>=12?Photography.Description(r.Pattern):r.Local!=null?r.Local.Width+" × "+r.Local.Height+" source":"Check scale with a ruler");
            draft.Frame=r;draft.Invalidate();State();return r;
        }catch(FormatException ex){Error(ex.Message);draft.Frame=null;draft.Invalidate();State();return null;}
    }
    void Error(string msg){info.ForeColor=UI.Alert;info.Text=msg;}
    public void Present(){
        var r=RefreshDraft();if(r==null)return;
        var targets=routes[route.SelectedIndex];
        if(targets.Any(t=>t.Bounds.IntersectsWith(Bounds) || t.Bounds.IntersectsWith(Screen.PrimaryScreen.Bounds) || t.Bounds.Size!=targets[0].Bounds.Size)){
            Error("Keep controls on primary. Spanning requires matching resolutions.");return;
        }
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
                outputs.Add(o);
                if(!testing){o.Show();if(!preview)o.Bounds=targets[i].Bounds;}
            }
        }
        live=r;published=Fingerprint();dark=false;Apply();
    }
    public void Full(){
        if(route.SelectedIndex!=0){Error("F11 is for the laptop preview only.");return;}
        if(!fullscreen){
            if(live==null){
                if(RefreshDraft()==null)return;
                Present();
            }else if(!dark && published!=Fingerprint()){
                if(RefreshDraft()==null)return;
                Present();
            }
            var o=outputs[0];
            if(o.WindowState!=FormWindowState.Normal)o.WindowState=FormWindowState.Normal;
            prior=o.Bounds; o.Surface.Preview=false;
            o.FormBorderStyle=FormBorderStyle.None;
            o.Bounds=Screen.PrimaryScreen.Bounds;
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
        foreach(var o in outputs){o.Surface.Frame=dark?null:live;o.Surface.Invalidate();}
        State();
    }
    public void Stop(){
        if(closing)return;
        closing=true;
        foreach(var o in outputs){o.Surface.Frame=null;if(!o.IsDisposed)o.Dispose();}
        outputs.Clear();fullscreen=false;live=null;dark=false;closing=false;if(!Disposing && !IsDisposed)State();
    }
    public void Save(){
        var room=RefreshDraft();if(room==null)return;
        try{
            room.Arrange(Placement());
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllLines(file+".tmp",new[]{"SV4",mode.SelectedIndex.ToString(),fixture.SelectedIndex.ToString(),showObject.Checked?"1":"0"}.Concat(Fields()).Concat(Placement()).Concat(new[]{measureMode.SelectedIndex.ToString(),light.SelectedIndex.ToString(),weather.SelectedIndex.ToString(),fixture.SelectedIndex==5?artId:"-"}));
            if(File.Exists(file))File.Replace(file+".tmp",file,file+".bak");else File.Move(file+".tmp",file);
            notice.Text="Room saved";
        }catch(Exception e){Error(e.Message);}
    }
    public void LoadRoom(){
        foreach(string path in new[]{file,file+".bak"}){
            try{
                var a=File.ReadAllLines(path);
                bool legacy=a.Length==14 && a[0]=="SV1";
                bool v4=a.Length==25 && a[0]=="SV4" && Array.IndexOf(new[]{"0","1","2","3"},a[23])>=0;
                bool current=(v4 || (a.Length==23 && a[0]=="SV3")) && (a[21]=="0" || a[21]=="1") && (a[22]=="0" || a[22]=="1" || a[22]=="2");
                if(!legacy && !current && (a.Length!=21 || a[0]!="SV2"))continue;
                if(a[3]!="1" && a[3]!="0")continue;
                var placement=legacy?Room.Defaults:a.Skip(14).Take(7).ToArray();
                int p=int.Parse(a[1]),f=int.Parse(a[2]);
                var saved=Room.Parse(a.Skip(4).Take(10).ToArray(),p,f);
                if(!legacy || (p!=0 && p!=3))saved.Arrange(placement);
                if(f==5){
                    if(!v4)continue;
                    var pic=FigureImage(ArtPath(a[24]));
                    userPicture=pic;artId=a[24];
                }
                loading=true;
                weather.SelectedIndex=v4?int.Parse(a[23]):0;
                measureMode.SelectedIndex=current?int.Parse(a[21]):0;
                light.SelectedIndex=current?int.Parse(a[22]):0;
                for(int i=0;i<10;i++)measure.Set(values[i],a[4+i]);
                SetPlacement(placement);
                mode.SelectedIndex=p;fixture.SelectedIndex=f;showObject.Checked=a[3]=="1";
                loading=false;RefreshDraft();notice.Text=path==file?"Room loaded":"Backup loaded";return;
            }catch(Exception){loading=false;}
        }
        Error("No valid saved room or backup found.");
    }
}
