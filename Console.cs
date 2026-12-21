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
    readonly Color paper=Color.FromArgb(221,231,237), muted=Color.FromArgb(162,182,194), field=Color.FromArgb(31,45,57);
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
        BackColor=Projection.Ink;
        ForeColor=paper;
        Font=new Font("Segoe UI",10);
        KeyPreview=true;
        StartPosition=FormStartPosition.Manual;
        var area=Screen.PrimaryScreen.WorkingArea;
        ClientSize=new Size(552,Math.Min(area.Height-64,890));
        MinimumSize=new Size(390,440);
        Location=new Point(area.X+8,area.Y+8);
        body.Size=new Size(524,830);
        body.BackColor=BackColor;
        var scroll=new Panel{Dock=DockStyle.Fill,AutoScroll=true};
        scroll.Controls.Add(body); Controls.Add(scroll);
        LabelAt("SOFUN   /   VILLAGE",20,10,240,24,11,Projection.Mint,true);
        status=LabelAt("LAPTOP PREVIEW",256,10,248,24,9,muted,true);
        status.TextAlign=ContentAlignment.MiddleRight;
        draft.SetBounds(20,44,484,176); body.Controls.Add(draft);
        info=LabelAt("",20,222,490,46,9,paper,false);
        LabelAt("OUTPUT",20,273,100,22,9,muted,true);
        route=ListAt(20,297,484,new[]{"Laptop  /  separate preview window"});
        Routes();
        LabelAt("SCREEN & VIEWPOINT   /   metres",20,338,265,26,9,muted,true);
        ActionAt("Diagonal + aspect ratio…",284,334,220,31,false,delegate{DiagonalDialog();});
        string[] names={"Width","Height","To screen","Target (m)","Eye X  ±","Eye Y  ±","Width mm","Height mm","Offset %","Pan °"};
        string[] initial={"4","2.25","5","100","0","0","1000","1000","0","0"};
        int[] xs={20,119,218,20,317,416,20,119,218,317};
        int[] ys={366,366,366,438,366,366,582,582,582,582,582};
        for(int i=0;i<values.Length;i++){
            LabelAt(names[i],xs[i],ys[i],94,20,9,muted,false);
            var t=new TextBox{Text=initial[i],BorderStyle=BorderStyle.FixedSingle,BackColor=field,ForeColor=paper,Font=new Font("Segoe UI",12),AccessibleName=names[i]};
            t.SetBounds(xs[i],ys[i]+22,88,30); body.Controls.Add(t);
            t.TextChanged+=delegate{RefreshDraft();}; values[i]=t;
        }
        foreach(int d in new[]{100,200,300}){
            int range=d;
            ActionAt(d+" m",119+(d/100-1)*99,459,88,32,false,delegate{values[3].Text=range.ToString();});
        }
        ActionAt("Centre",416,459,88,32,false,delegate{values[4].Text=values[5].Text=values[8].Text="0";});
        LabelAt("VIEW",20,508,220,20,9,muted,true);
        LabelAt("CALIBRATION OBJECT",267,508,240,20,9,muted,true);
        mode=ListAt(20,532,234,Room.Names);
        fixture=ListAt(267,532,237,Room.Fixtures);
        mode.SelectedIndexChanged+=delegate{RefreshDraft();};
        fixture.SelectedIndexChanged+=delegate{UpdateFixture();};
        ActionAt("Reset",416,603,88,30,false,delegate{values[9].Text=values[8].Text="0";});
        showObject.ForeColor=paper;showObject.Text="Show reference object in scene views";
        showObject.SetBounds(20,640,480,26); showObject.Checked=true;
        showObject.CheckedChanged+=delegate{RefreshDraft();};body.Controls.Add(showObject);
        ActionAt("Save room",20,676,150,34,false,delegate{Save();});
        ActionAt("Load room",180,676,150,34,false,delegate{LoadRoom();});
        ActionAt("Refresh screens",340,676,164,34,false,delegate{ResetRoutes();});
        ActionAt("Show   F5",20,728,234,46,true,delegate{Present();});
        ActionAt("Blank / restore   F8",267,728,237,46,false,delegate{Toggle();});
        ActionAt("Laptop fullscreen   F11",20,783,234,35,false,delegate{Full();});
        LabelAt("Esc exits fullscreen or closes output.",267,783,237,35,9,muted,false);
        route.SelectedIndexChanged+=delegate{if(!loading){Stop();RefreshDraft();}};
        CreateLayout();
        loading=false;UpdateFixture();
        KeyDown+=Shortcut;
        if(!test){
            Shown+=delegate{Present();};
            SystemEvents.DisplaySettingsChanged+=Changed;
        }
        FormClosed+=delegate{if(!testing)SystemEvents.DisplaySettingsChanged-=Changed; Stop();};
    }
    public CheckBox showObject=new CheckBox();
    Label LabelAt(string s,int x,int y,int w,int h,int pts,Color c,bool bold) {
        var l=new Label{Text=s,ForeColor=c,Font=new Font("Segoe UI",pts,bold?FontStyle.Bold:FontStyle.Regular),TextAlign=ContentAlignment.MiddleLeft};
        l.SetBounds(x,y,w,h);body.Controls.Add(l);return l;
    }
    Choice ListAt(int x,int y,int w,string[] items){
        var b=new Choice{AccessibleName=items[0]==Room.Names[0]?"View":items[0]==Room.Fixtures[0]?"Object":"Output",BackColor=field,ForeColor=paper,Font=new Font("Segoe UI",10)};
        b.Items.AddRange(items);b.SelectedIndex=0;b.SetBounds(x,y,w,33);body.Controls.Add(b);return b;
    }
    Button ActionAt(string text,int x,int y,int w,int h,bool primary,Action action){
        var b=new Button{Text=text,BackColor=primary?Projection.Mint:field,ForeColor=primary?BackColor:paper,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",10,FontStyle.Bold),UseVisualStyleBackColor=false};
        b.FlatAppearance.BorderSize=0;b.SetBounds(x,y,w,h);b.Click+=delegate{action();};body.Controls.Add(b);return b;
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
    public void ResetRoutes(){Stop();loading=true;Routes();loading=false;RefreshDraft();status.Text="RECHECK DISPLAYS";}
    void Routes(){
        route.Items.Clear();routes.Clear();
        route.Items.Add("Laptop  /  separate preview window");routes.Add(new Screen[0]);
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
    void DiagonalDialog(){
        using(var dialog=new Form{Text="Screen diagonal",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(405,212),FormBorderStyle=FormBorderStyle.FixedDialog,BackColor=BackColor,ForeColor=paper,Font=Font,MaximizeBox=false,MinimizeBox=false}){
            var desc=new Label{ForeColor=paper,Text="Active screen diagonal and width : height",AutoSize=true,Location=new Point(14,15)};
            var diag=new TextBox{Text="100",Location=new Point(16,52),Width=82};
            var units=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Location=new Point(105,52),Width=90};
            units.Items.AddRange(new[]{"inches","cm"});units.SelectedIndex=0;
            var ratio=new ComboBox{Location=new Point(206,52),Width=173};
            ratio.Items.AddRange(new[]{"16:9","16:10","4:3","21:9","32:9"});var bounds=Screen.PrimaryScreen.Bounds;
            int a0=bounds.Width,b0=bounds.Height;
            while(b0!=0){int next=a0%b0;a0=b0;b0=next;}
            ratio.Text=(bounds.Width/a0)+":"+(bounds.Height/a0);
            var hint=new Label{ForeColor=paper,Text="Choose a ratio or type your own, e.g. 32:10. Use the entire lit area for a panorama.",Location=new Point(16,94),Size=new Size(370,54)};
            var ok=new Button{Text="Apply dimensions",Location=new Point(16,157),Size=new Size(362,38),BackColor=Projection.Mint,ForeColor=BackColor,FlatStyle=FlatStyle.Flat};
            dialog.Controls.AddRange(new Control[]{desc,diag,units,ratio,hint,ok});dialog.AcceptButton=ok;
            ok.Click+=delegate{
                try{
                    var a=ratio.Text.Split(':');
                    if(a.Length!=2)throw new FormatException();
                    Func<string,double> num=t=>double.Parse(t.Replace(',','.'),System.Globalization.NumberStyles.AllowDecimalPoint|System.Globalization.NumberStyles.AllowLeadingWhite|System.Globalization.NumberStyles.AllowTrailingWhite,System.Globalization.CultureInfo.InvariantCulture);
                    var size=Room.Diagonal(num(diag.Text),num(a[0]),num(a[1]),units.SelectedIndex==0);
                    for(int i=0;i<2;i++)values[i].Text=size[i].ToString("0.######",System.Globalization.CultureInfo.InvariantCulture);
                    dialog.Close();
                }catch(FormatException){hint.Text="Check the diagonal, units and ratio, e.g. 16:9.";hint.ForeColor=Color.Salmon;}
                catch(OverflowException){hint.Text="Number too large.";}
            };
            dialog.ShowDialog(this);
        }
    }
    void UpdateFixture(){
        int n=fixture.SelectedIndex;
        values[6].Enabled=values[7].Enabled=n==3;
        if(n!=3){values[6].Text=n==0?"1000":"455";values[7].Text=n==0?"1000":(n==1 || n==4)?"1145":"570";}
        RefreshDraft();
    }
    string[] Fields(){return values.Select(v=>v.Text).ToArray();}
    public Room RefreshDraft(){
        if(loading)return null;
        UpdateLayoutControls();
        values[9].Enabled=mode.SelectedIndex>=4 && mode.SelectedIndex<=6;
        try{
            var r=Room.Parse(Fields(),mode.SelectedIndex,fixture.SelectedIndex);
            if(r.Pattern!=0 && r.Pattern!=3){
                r.Arrange(Placement());DescribeLayout(r);
            }
            r.Visible=showObject.Checked;
            var targets=routes[route.SelectedIndex];
            if(r.Fixture==4 && (targets.Length>0 || Images.Reference==null))throw new FormatException("Photo preview requires the original local reference and laptop mode.");
            string msg=targets.Length==0?"Laptop preview • simulated scale only":"Confirm wall size with a physical ruler";
            if(targets.Length>0) {
                var box=r.Bounds(targets[0].Bounds.Width*targets.Length,targets[0].Bounds.Height);
                msg=String.Format("{0:0.0} × {1:0.0} px   •   {2}",box.Width,box.Height,Math.Min(box.Width,box.Height)<2?"Too small to resolve":"Check wall ruler");
            }
            if(targets.Length==0){
                var screen=Screen.PrimaryScreen.Bounds;
                var px=r.Bounds(screen.Width,screen.Height);
                msg=String.Format("F11 at {0} × {1}   /   {2:0.#} × {3:0.#} px   •   {4}",screen.Width,screen.Height,px.Width,px.Height,Math.Min(px.Width,px.Height)<2?"Low resolution":"Verify with ruler");
            }
            if(r.Fixture==4)msg="UK size • SAF unverified   /   "+msg.Split('•')[0];
            info.ForeColor=paper;
            info.Text=String.Format("Object at {0:g} m    /    {1:0.##} × {2:0.##} mm on wall\n{3}",r.Range,r.WallW*1000,r.WallH*1000,msg);
            draft.Frame=r;draft.Invalidate();return r;
        }catch(FormatException ex){Error(ex.Message);draft.Frame=null;draft.Invalidate();return null;}
    }
    void Error(string msg){info.ForeColor=Color.Salmon;info.Text=msg;}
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
                    int w=Math.Min(1100,Math.Max(400,a.Right-Right-20));
                    o.Bounds=new Rectangle(a.Right-w-8,a.Top+8,w,Math.Min(a.Height-24,(int)(w*.62)+40));
                }else o.Bounds=targets[i].Bounds;
                o.KeyDown+=Shortcut;
                o.FormClosed+=delegate{if(!closing)Stop();};
                outputs.Add(o);
                if(!testing){o.Show();if(!preview)o.Bounds=targets[i].Bounds;}
            }
        }
        live=r;dark=false;Apply();
    }
    public void Full(){
        if(route.SelectedIndex!=0){Error("F11 is for the laptop preview only.");return;}
        if(!fullscreen){
            if(RefreshDraft()==null)return;
            Present();
            var o=outputs[0];
            if(o.WindowState!=FormWindowState.Normal)o.WindowState=FormWindowState.Normal;
            prior=o.Bounds; o.Surface.Preview=false;
            o.FormBorderStyle=FormBorderStyle.None;
            o.Bounds=Screen.PrimaryScreen.Bounds;
            if(!testing){o.TopMost=true;o.Activate();}
            fullscreen=true;status.Text="LAPTOP FULLSCREEN";
        }else{
            var o=outputs[0];o.TopMost=false;o.FormBorderStyle=FormBorderStyle.Sizable;
            o.Surface.Preview=true;o.Bounds=prior;fullscreen=false;
            status.Text="LAPTOP PREVIEW";
            if(!testing)Activate();
        }
    }
    public void Toggle(){if(live==null)return;dark=!dark;Apply();}
    void Apply(){
        foreach(var o in outputs){o.Surface.Frame=dark?null:live;o.Surface.Invalidate();}
        status.Text=dark?"BLANKED":route.SelectedIndex==0?"LAPTOP PREVIEW":"PRESENTING";
    }
    public void Stop(){
        if(closing)return;
        closing=true;
        foreach(var o in outputs){o.Surface.Frame=null;if(!o.IsDisposed)o.Dispose();}
        outputs.Clear();fullscreen=false;live=null;dark=false;status.Text="OUTPUT CLOSED";closing=false;
    }
    public void Save(){
        var room=RefreshDraft();if(room==null)return;
        try{
            room.Arrange(Placement());
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllLines(file+".tmp",new[]{"SV2",mode.SelectedIndex.ToString(),fixture.SelectedIndex.ToString(),showObject.Checked?"1":"0"}.Concat(Fields()).Concat(Placement()));
            if(File.Exists(file))File.Replace(file+".tmp",file,file+".bak");else File.Move(file+".tmp",file);
            status.Text="ROOM SAVED";
        }catch(Exception e){Error(e.Message);}
    }
    public void LoadRoom(){
        foreach(string path in new[]{file,file+".bak"}){
            try{
                var a=File.ReadAllLines(path);
                bool legacy=a.Length==14 && a[0]=="SV1";
                if(!legacy && (a.Length!=21 || a[0]!="SV2"))continue;
                if(a[3]!="1" && a[3]!="0")continue;
                var placement=legacy?Room.Defaults:a.Skip(14).ToArray();
                int p=int.Parse(a[1]),f=int.Parse(a[2]);
                var saved=Room.Parse(a.Skip(4).Take(10).ToArray(),p,f);
                if(!legacy || (p!=0 && p!=3))saved.Arrange(placement);
                loading=true;
                for(int i=0;i<10;i++)values[i].Text=a[4+i];
                SetPlacement(placement);
                mode.SelectedIndex=p;fixture.SelectedIndex=f;showObject.Checked=a[3]=="1";
                loading=false;UpdateFixture();status.Text=path==file?"ROOM LOADED":"BACKUP LOADED";return;
            }catch(Exception){loading=false;}
        }
        Error("No valid saved room or backup found.");
    }
}
