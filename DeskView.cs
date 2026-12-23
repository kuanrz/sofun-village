using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Reflection;
using System.Globalization;

static class UI {
    public static readonly Color Ink=Color.FromArgb(244,248,246), Sub=Color.FromArgb(181,195,196),
        Surface=Color.FromArgb(10,14,16), Green=Color.FromArgb(112,235,194), Line=Color.FromArgb(61,75,87),
        Pale=Color.FromArgb(29,73,64), Alert=Color.FromArgb(255,149,119);
    public static readonly Color PanelColor=Color.FromArgb(22,28,30), Field=Color.FromArgb(39,48,51);
    public static Font Type(float px,bool strong=false){return new Font(strong?"Segoe UI Semibold":"Segoe UI",px,FontStyle.Regular,GraphicsUnit.Pixel);}
    public static T Add<T>(Control p,T c,int x,int y,int w,int h) where T:Control {
        c.SetBounds(x,y,w,h);p.Controls.Add(c);return c;
    }
    public static Label Text(Control p,string text,int x,int y,int w,int h,int px=14,bool strong=false){
        return Add(p,new Label{Text=text,Font=Type(px,strong),ForeColor=strong?Ink:Sub,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false},x,y,w,h);
    }
    public static Button Action(Control p,string text,int x,int y,int w,int h,Action click,bool primary=false){
        var b=Add(p,new Button{Text=text,Font=Type(14,true),FlatStyle=FlatStyle.Flat,BackColor=primary?Green:UI.Field,ForeColor=primary?Surface:Ink,UseVisualStyleBackColor=false,Cursor=Cursors.Hand},x,y,w,h);
        b.FlatAppearance.BorderSize=0;
        b.FlatAppearance.BorderColor=primary?Green:Line;
        b.FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(145,246,222):Pale;
        b.Paint+=delegate(object sender,PaintEventArgs e){
            if(b.Enabled){
                if(b.BackColor==Pale)using(var line=new SolidBrush(Green))e.Graphics.FillRectangle(line,0,b.Height-3,b.Width,3);
                if(b.Focused)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(b.ClientRectangle,-4,-4),b.ForeColor,b.BackColor);
                return;
            }
            var interior=Rectangle.Inflate(b.ClientRectangle,-1,-1);
            using(var brush=new SolidBrush(Field))e.Graphics.FillRectangle(brush,interior);
            TextRenderer.DrawText(e.Graphics,b.Text,b.Font,interior,Sub,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        };
        b.Click+=delegate{click();};return b;
    }
    public static void Tile(Graphics g,Button b,bool selected){
        var pic=b.Tag as Bitmap;
        if(pic==null || b.Width<1 || b.Height<1)return;
        var area=b.ClientRectangle;
        float scale=Math.Max(b.Width/(float)pic.Width,b.Height/(float)pic.Height);
        float sw=b.Width/scale,sh=b.Height/scale;
        g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.DrawImage(pic,area,(pic.Width-sw)/2,(pic.Height-sh)/2,sw,sh,GraphicsUnit.Pixel);
        var fade=new Rectangle(0,Math.Max(0,b.Height-54),b.Width,54);
        using(var gradient=new System.Drawing.Drawing2D.LinearGradientBrush(fade,Color.FromArgb(0,Surface),Color.FromArgb(249,Surface),90f))g.FillRectangle(gradient,fade);
        TextRenderer.DrawText(g,b.Text,b.Font,new Rectangle(6,b.Height-31,b.Width-12,25),Color.White,
            TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
        if(selected)using(var line=new SolidBrush(Green))g.FillRectangle(line,0,b.Height-4,b.Width,4);
        if(b.Focused || b.ClientRectangle.Contains(b.PointToClient(Cursor.Position)))
            using(var pen=new Pen(Ink,2))g.DrawRectangle(pen,1,1,b.Width-2,b.Height-2);
    }
    public static Choice Pick(Control p,string title,string[] items,int x,int y,int width){
        var b=Add(p,new Choice{AccessibleName=title,BackColor=UI.Field,ForeColor=Ink,Font=Type(14),Cursor=Cursors.Hand},x,y,width,36);
        b.FlatAppearance.BorderSize=1;b.FlatAppearance.BorderColor=Line;b.FlatAppearance.MouseOverBackColor=Surface;
        b.Items.AddRange(items);b.SelectedIndex=0;return b;
    }
    public static TextBox Input(Control p,string label,string value,int x,int y,int width,Action edit=null){
        var group=Add(p,new Panel{BackColor=p.BackColor},x,y,width,62);
        Text(group,label,0,0,width,21,14,true);
        var border=Add(group,new Panel{BackColor=Line},0,25,width,36);
        var content=Add(border,new Panel{BackColor=UI.Field},1,1,width-2,34);
        var t=Add(content,new TextBox{Text=value,BorderStyle=BorderStyle.None,BackColor=UI.Field,ForeColor=Ink,Font=Type(16),AccessibleName=label,MaxLength=1200},9,6,width-20,24);
        t.Enter+=delegate{border.BackColor=Green;t.SelectAll();};
        t.Leave+=delegate{border.BackColor=Line;};
        if(edit!=null)t.TextChanged+=delegate{edit();};
        return t;
    }
    public static Control Group(TextBox t){return t.Parent.Parent.Parent;}
    public static void Select(Button b,bool selected){
        b.BackColor=selected?Pale:UI.Field;b.ForeColor=selected?Green:Ink;
        b.FlatAppearance.BorderColor=selected?Green:Line;
        b.FlatAppearance.MouseOverBackColor=selected?Pale:Line;
    }
}
public partial class Desk {
    Panel left,right,bottom,head;
    Panel[] pages=new Panel[4];
    Button[] tabs=new Button[4],photos=new Button[11],distances=new Button[4],counts=new Button[6];
    readonly int[] ranges={25,100,200,300};
    int[] numbers={1,2,3,4,6,8},views={9,10,8,17,18,19,20,21,22,23,24};
    Button previousScenes,nextScenes;
    int scenePage,lastScene=-1;
    void ShowCards(int page){
        int pagesCount=(photos.Length+3)/4;
        scenePage=(page+pagesCount)%pagesCount;
        for(int i=0;i<photos.Length;i++)photos[i].Visible=i/4==scenePage;
    }
    Label laneHeading,laneValue;
    Label draftState,notice,title,help,layoutHint,sceneHint,activeOutput;
    Button blank,show,full,calibrate,saveRoom,loadRoom,import,resetSize;
    public int page;
    string published="";
    public Choice light,measureMode,weather,motion,framing;
    Label cameraLabel,ecoHint;
    Button[] figureKeys=new Button[5];
    public TrackBar rain,fog;
    Label rainText,fogText;
    TrackBar WeatherSlider(Control p,string name){
        var slider=UI.Add(p,new TrackBar{BackColor=UI.PanelColor,Minimum=0,Maximum=100,Value=55,TickStyle=TickStyle.None,SmallChange=1,LargeChange=10,AccessibleName=name+" intensity (%)",AutoSize=false},20,260,152,30);
        slider.ValueChanged+=delegate{RefreshDraft();};
        return slider;
    }
    void SetWeatherSlider(TrackBar slider,Label label,string name,bool enabled,int x,int width){
        slider.Visible=label.Visible=enabled;
        if(!enabled)return;
        label.Text=name+"   "+slider.Value+"%";
        label.Left=slider.Left=x;
        slider.Width=width;
    }
    public Measurements measure=new Measurements();
    void ChangeUnits(){
        bool was=loading;loading=true;
        try{measure.Switch(measureMode.SelectedIndex==1);}finally{loading=was;}
        RefreshDraft();
    }
    public CheckBox showObject=new CheckBox();
    static readonly string[] SceneFiles={"outdoor","urban","indoor","atrium","rainforest","waterfront","heritage","garden","courtyard","civic","coastal"};
    static Bitmap SceneThumb(int index,int period){
        string suffix=period==1?"-morning":period==2?"-night":"";
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(SceneFiles[index]+suffix+".thumb"))
        using(var img=Image.FromStream(stream))return new Bitmap(img);
    }
    string Fingerprint(){return string.Join("|",Fields().Concat(Placement()).Concat(new[]{mode.SelectedIndex.ToString(),fixture.SelectedIndex.ToString(),showObject.Checked.ToString(),light.SelectedIndex.ToString(),weather.SelectedIndex.ToString(),rain.Value.ToString(),fog.Value.ToString(),motion.SelectedIndex.ToString(),draft.Frame==null?"":draft.Frame.Motion.ToString(),framing.SelectedIndex.ToString(),volume.ToString(),drifting.ToString(),artId}));}
    TextBox Entry(Panel p,int i,string name,string initial,int x,int y,int w){
        return values[i]=UI.Input(p,name,initial,x,y,w,delegate{RefreshDraft();});
    }
    void BuildView(){
        BackColor=UI.Surface;ForeColor=UI.Ink;Font=UI.Type(14);
        var area=Screen.PrimaryScreen.WorkingArea;
        MinimumSize=new Size(806,642);
        ClientSize=new Size(Math.Min(1440,Math.Max(814,area.Width-48)),Math.Min(905,Math.Max(608,area.Height-64)));
        AutoScroll=true;
        body.BackColor=UI.Surface;Controls.Add(body);
        head=UI.Add(body,new Panel{BackColor=UI.PanelColor},0,0,900,64);
        UI.Text(head,"S P E C T R E",59,0,138,64,20,true);
        head.Paint+=delegate(object sender,PaintEventArgs e){
            var g=e.Graphics;
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using(var pen=new Pen(UI.Green,2)){
                for(int i=0;i<4;i++)g.DrawArc(pen,22,19,26,26,12+90*i,66);
                g.DrawLine(pen,19,32,29,32);g.DrawLine(pen,41,32,51,32);
                g.DrawLine(pen,35,16,35,26);g.DrawLine(pen,35,38,35,48);
                using(var dot=new SolidBrush(UI.Green))g.FillEllipse(dot,33,30,4,4);
            }
        };
        measureMode=UI.Pick(head,"Room units",new[]{"Metres","Inches"},198,14,109);
        notice=UI.Text(head,"",320,0,130,64,13);
        saveRoom=UI.Action(head,"Save as…",0,14,108,36,SaveAs);
        loadRoom=UI.Action(head,"Presets",0,14,108,36,ChoosePreset);
        calibrate=UI.Action(head,"Calibrate…",0,14,126,36,delegate{OpenGuide(false);});
        calibrate.ForeColor=UI.Green;calibrate.FlatAppearance.BorderColor=UI.Green;
        left=UI.Add(body,new Panel{BackColor=UI.Surface},0,65,520,460);
        title=UI.Text(left,"Preview",22,6,245,40,21,true);title.AutoEllipsis=true;
        draftState=UI.Text(left,"",265,6,230,40,14,true);draftState.TextAlign=ContentAlignment.MiddleRight;
        UI.Add(left,draft,22,50,460,260);
        info=UI.Text(left,"",22,312,460,48);
        previousScenes=UI.Action(left,"‹",0,0,30,60,delegate{ShowCards(scenePage-1);});
        nextScenes=UI.Action(left,"›",0,0,30,60,delegate{ShowCards(scenePage+1);});
        foreach(var arrow in new[]{previousScenes,nextScenes}){arrow.Font=UI.Type(25);arrow.BackColor=UI.Surface;}
        previousScenes.AccessibleName="Previous scenes";nextScenes.AccessibleName="Next scenes";

        for(int i=0;i<photos.Length;i++){
            int j=i;
            var b=photos[i]=UI.Action(left,Scenes[i],0,0,110,88,delegate{ApplyScene(j);});
            b.TextAlign=ContentAlignment.BottomCenter;b.Font=UI.Type(13,true);
            b.AccessibleName=Scenes[i]+" scene";
            b.Tag=SceneThumb(i,0);
            b.Paint+=delegate(object sender,PaintEventArgs e){
                UI.Tile(e.Graphics,b,mode!=null && mode.SelectedIndex==views[j]);
            };
            b.Disposed+=delegate{((Bitmap)b.Tag).Dispose();};
        }
        ShowCards(0);
        right=UI.Add(body,new Panel{BackColor=UI.PanelColor},520,65,368,490);
        for(int i=0;i<4;i++){
            int idx=i;int col=new[]{0,2,3,1}[i];
            tabs[i]=UI.Action(right,new[]{"Scene","Layout","Screen","Figures"}[i],16+col*84,12,84,38,delegate{Go(idx);});
            tabs[i].FlatAppearance.BorderSize=0;
            tabs[i].Paint+=delegate(object sender,PaintEventArgs e){if(page==idx)using(var brush=new SolidBrush(UI.Green))e.Graphics.FillRectangle(brush,0,35,84,3);};
            pages[i]=UI.Add(right,new Panel{BackColor=UI.PanelColor,AutoScroll=true},0,56,368,440);
        }
        ScenePage();LayoutPage();ScreenPage();
        measure.Register(values[0],values[1],values[2],values[4],values[5],values[6],values[7],gapsBox,widthsBox,heightBox,floorBox);
        measureMode.SelectedIndexChanged+=delegate{ChangeUnits();};
        bottom=UI.Add(body,new Panel{BackColor=UI.PanelColor},0,560,900,74);
        status=UI.Text(bottom,"Output closed",22,6,250,31,16,true);status.ForeColor=UI.Ink;
        activeOutput=UI.Text(bottom,"",22,35,300,30,13);activeOutput.ForeColor=Color.FromArgb(201,218,211);
        full=UI.Action(bottom,"Fullscreen   F11",0,16,142,42,Full);
        blank=UI.Action(bottom,"Blank   F8",0,16,122,42,Toggle);
        show=UI.Action(bottom,"Show   F5",0,16,148,42,Present,true);
        foreach(var b in new[]{full,blank}){
            b.BackColor=UI.Field;b.ForeColor=UI.Ink;b.FlatAppearance.BorderColor=UI.Line;b.FlatAppearance.MouseOverBackColor=UI.Line;
        }
        show.BackColor=UI.Green;show.ForeColor=UI.Surface;show.FlatAppearance.MouseOverBackColor=Color.FromArgb(145,246,222);
        Go(0);
        Resize+=delegate{FitView();};FitView();
    }
    public void FitView(){
        if(WindowState==FormWindowState.Minimized)return;
        int w=Math.Max(790,ClientSize.Width),h=Math.Max(604,ClientSize.Height);
        body.Size=new Size(w,h);
        head.Width=w;calibrate.Left=w-148;saveRoom.Left=w-266;loadRoom.Left=w-384;notice.Width=w-714;
        bottom.SetBounds(0,h-74,w,74);show.Left=w-170;blank.Left=w-304;full.Left=w-458;
        activeOutput.Width=w-494;status.Width=w-494;
        int l=w-369, ph=h-139;
        left.Size=new Size(l,ph);right.SetBounds(l+1,65,368,ph);
        FitQuick(w);
        foreach(var p in pages)p.Height=ph-56;
        UpdateLaneVisibility();
        title.Width=l-210;draftState.SetBounds(l-190,6,168,40);
        int th=Math.Min(108,Math.Max(78,ph/5));
        int previewH=ph-th-124;
        draft.SetBounds(22,50,l-44,previewH);
        previousScenes.SetBounds(16,ph-th-15,30,th);nextScenes.SetBounds(l-46,ph-th-15,30,th);
        info.SetBounds(22,draft.Bottom+1,l-44,54);
        for(int i=0;i<photos.Length;i++){
            var card=photos[i];int col=i%4;
            card.SetBounds(52+(l-98)*col/4,ph-th-15,(l-98)*(col+1)/4-(l-98)*col/4-6,th);
            card.Text=card.Width<180?new[]{"Outdoor","Urban","Indoor","Atrium","Forest","Bay walk","Arcade","Garden","Court","Civic","Coast"}[i]:Room.Names[views[i]];
        }
    }
    void ScenePage(){
        var p=pages[0];
        UI.Text(p,"View",20,6,190,22,14,true);
        mode=UI.Pick(p,"View",Room.Names,20,31,193);mode.SelectedIndex=9;
        UI.Text(p,"Time of day",224,6,116,22,14,true);
        light=UI.Pick(p,"Time of day",new[]{"Day","Morning","Night"},224,31,116);
        light.SelectedIndexChanged+=delegate{RefreshDraft();};
        UI.Text(p,"Distance (m)",20,83,318,20,14,true);
        for(int i=0;i<ranges.Length;i++){
            string v=ranges[i].ToString();
            distances[i]=UI.Action(p,v,20+i*59,108,55,36,delegate{values[3].Text=v;});
            distances[i].AccessibleName=v+" metres";
        }
        Entry(p,3,"Custom","100",254,83,86);
        UI.Text(p,"Effects quality",20,169,192,22,14,true);
        motion=UI.Pick(p,"Effects quality",new[]{"Eco","Full motion","Still"},20,194,193);
        motion.SelectedIndexChanged+=delegate{RefreshDraft();};
        UI.Text(p,"Weather",224,169,116,22,14,true);
        weather=UI.Pick(p,"Weather",new[]{"Clear","Rain","Fog","Rain + fog"},224,194,116);
        weather.SelectedIndexChanged+=delegate{RefreshDraft();};
        rainText=UI.Text(p,"",20,235,152,23,14,true);
        rain=WeatherSlider(p,"Rain");
        fogText=UI.Text(p,"",188,235,152,23,14,true);
        fog=WeatherSlider(p,"Fog");
        cameraLabel=UI.Text(p,"Scene framing",20,294,152,36,14,true);
        framing=UI.Pick(p,"Scene framing",new[]{"Auto fill","Wide","Close","Eye aligned"},176,294,164);
        framing.SelectedIndexChanged+=delegate{RefreshDraft();};
        ecoHint=UI.Text(p,"Eco limits rain and keeps fog still. Choose Still on slower laptops.",20,288,320,46);
        UI.Action(p,"Choose figures  ›",20,354,154,36,delegate{Go(3);});
        UI.Action(p,"Arrange layout  ›",186,354,154,36,delegate{Go(1);});
        UI.Action(p,"Sound, lighting and performance…",20,402,320,36,delegate{using(var form=EnvironmentSheet())form.ShowDialog(this);});
        laneHeading=UI.Text(p,"",20,450,320,22,12,true);
        laneHeading.ForeColor=UI.Green;
        laneValue=UI.Text(p,"",20,476,320,42,14);
        p=pages[3];
        UI.Text(p,"Figure",20,6,142,22,14,true);
        fixture=UI.Pick(p,"Figure",Room.Fixtures,20,31,320);
        for(int i=0;i<5;i++){
            int id=i+6;
            var b=figureKeys[i]=UI.Action(p,new[]{"11","12","12c","14","Triple"}[i],20+i*65,82,60,96,delegate{fixture.SelectedIndex=id;showObject.Checked=true;});
            b.AccessibleName=Room.Fixtures[id];b.TextAlign=ContentAlignment.BottomCenter;
            b.Paint+=delegate(object sender,PaintEventArgs e){
                var pic=ArtworkFor(id);
                float scale=Math.Min(48f/pic.Width,58f/pic.Height);
                e.Graphics.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                e.Graphics.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
                e.Graphics.DrawImage(pic,(60-pic.Width*scale)/2,7+(58-pic.Height*scale)/2,pic.Width*scale,pic.Height*scale);
            };
        }
        if(Images.Reference==null)fixture.HiddenIndex=4;
        fixture.SelectedIndex=6;
        showObject.Font=UI.Type(14);showObject.Checked=true;showObject.Text="Show figures";showObject.ForeColor=UI.Ink;
        UI.Add(p,showObject,196,2,144,28);
        import=UI.Action(p,"Load picture…",20,349,154,36,PickPicture);
        sceneHint=UI.Text(p,"",20,258,320,46,13);
        Entry(p,6,"Width (mm)","1000",20,191,154);Entry(p,7,"Height (mm)","1000",186,191,154);
        Entry(p,9,"Panorama angle (°)","0",20,191,174);
        resetSize=UI.Action(p,"Reset figure size",20,305,320,32,UpdateFixture);
        UI.Action(p,"Sources",186,349,154,36,delegate{
            using(var stream=System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("SOURCES.txt"))
            using(var reader=new System.IO.StreamReader(stream))
            using(var window=new Form{Text="Photo and figure sources",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(640,440)}){
                window.Controls.Add(new TextBox{ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Text=reader.ReadToEnd().Replace("\r\n","\n").Replace("\n",Environment.NewLine),Dock=DockStyle.Fill,Font=UI.Type(14),BackColor=UI.Field,ForeColor=UI.Ink});
                window.KeyPreview=true;
                window.KeyDown+=delegate(object o,KeyEventArgs e){if(e.KeyCode==Keys.F8)Toggle();if(e.KeyCode==Keys.Escape)window.Close();};
                window.ShowDialog(this);
            }
        });
        mode.SelectedIndexChanged+=delegate{RefreshDraft();};
        fixture.SelectedIndexChanged+=delegate{if(!loading)UpdateFixture();};
        showObject.CheckedChanged+=delegate{RefreshDraft();};
    }
    void ScreenPage(){
        var p=pages[2];
        UI.Text(p,"Output display",20,4,160,22,14,true);
        UI.Action(p,"Refresh",245,0,95,29,ResetRoutes);
        route=UI.Pick(p,"Output display",new[]{"Auto display"},20,34,320);
        Routes();route.SelectedIndexChanged+=delegate{if(!loading){Stop();RefreshDraft();if(!testing)RunBenchmark(false);}};
        Entry(p,0,"Width (m)","4",20,82,154);Entry(p,1,"Height (m)","2.25",186,82,154);
        UI.Action(p,"Measure screen…",20,150,320,33,delegate{OpenGuide(true);});
        Entry(p,2,"Distance to screen (m)","5",20,197,320);
        Entry(p,4,"Eye offset X (m)","0",20,271,154);Entry(p,5,"Eye offset Y (m)","0",186,271,154);
        UI.Action(p,"Centre eye",20,342,100,34,delegate{values[4].Text=values[5].Text="0";});
        UI.Action(p,"Wall grid",130,342,100,34,delegate{mode.SelectedIndex=0;});
        UI.Action(p,"Identify",240,342,100,34,delegate{mode.SelectedIndex=3;});
        UI.Action(p,"Check alignment…",20,385,320,36,CheckDisplay);
    }
    public void Go(int index){
        page=index;
        for(int i=0;i<4;i++){
            pages[i].Visible=i==index;UI.Select(tabs[i],i==index);tabs[i].Invalidate();
        }
    }
    public void SwitchPanel(){Go(page==1?0:1);}
    void UpdateLaneVisibility(){
        var frame=draft.Frame;
        laneHeading.Visible=laneValue.Visible=pages[0].Height>=520 && frame!=null && frame.Visible && AdaptiveScene.Supports(frame.Pattern);
    }
    void State(){
        bool invalid=draft.Frame==null;
        draftState.Text=invalid?"Check settings":live==null?"Private preview":published!=Fingerprint()?"Pending changes":dark?"Output blanked":"Up to date";
        draftState.ForeColor=invalid?UI.Alert:UI.Green;
        status.Text=live==null?"Output closed":dark?"Output blanked":fullscreen?(outputs[0].Bounds==Screen.PrimaryScreen.Bounds?"Laptop fullscreen":"External fullscreen"):route.SelectedIndex==0?"Laptop preview":"Presenting";
        activeOutput.Text=live==null?route.Text:Room.Names[live.Pattern]+(live.Pattern>=4?"    ·    "+(live.Pattern==16?"Night":light.Items[live.Light]):"")+(live.Pattern==0 || live.Pattern==3 || Room.PhotoOnly(live.Pattern)?"":"    ·    "+live.Range+" m")+(route.SelectedIndex==0?"":"    ·    "+route.Text);
        blank.Text=dark?"Restore   F8":"Blank   F8";blank.Enabled=live!=null;
        bool exitFull=fullscreen || (route.SelectedIndex!=0 && live!=null);
        full.Enabled=!invalid || exitFull;
        show.Enabled=!invalid;
        show.Text=dark?"Show now   F5":live!=null?"Update   F5":route.SelectedIndex==0?"Window   F5":"Project   F5";
        var dest=route.SelectedIndex==0?AutoDisplay():routes[route.SelectedIndex][0].Bounds;
        if(live==null)activeOutput.Text="F11   ·   "+(route.SelectedIndex>0 && routes[route.SelectedIndex].Length>1?"Span":dest==Screen.PrimaryScreen.Bounds?"Laptop":"External")+"   ·   "+(dest.Width*Math.Max(1,routes[route.SelectedIndex].Length))+" × "+dest.Height;
        else activeOutput.Text+=OutputPixels();
        var primary=route.SelectedIndex==0 && live==null?full:show;
        foreach(var action in new[]{full,show}){
            action.BackColor=action==primary?UI.Green:UI.Field;
            action.ForeColor=action==primary?UI.Surface:UI.Ink;
            action.FlatAppearance.BorderColor=action==primary?action.BackColor:UI.Line;
            action.FlatAppearance.MouseOverBackColor=action==primary?Color.FromArgb(145,246,222):UI.Line;
        }
        full.Text=exitFull?"Exit full   F11":"Fullscreen   F11";
        var frame=draft.Frame;
        title.Text=mode.Text+(frame!=null && frame.AutoRow && frame.Visible?"    /    Row 0"+frame.DepthRow:"");
        bool photo=Room.PhotoOnly(mode.SelectedIndex);
        bool hidden=mode.SelectedIndex==0 || mode.SelectedIndex==3 || photo;
        foreach(var key in distances)key.Enabled=!hidden;
        values[3].Enabled=!hidden;
        if(photo)title.Text+="    /    Photo";
        showObject.Enabled=!hidden;light.Enabled=mode.SelectedIndex>=4;
        if(hidden)readout.Text="Select a range to preview your layout.";
        if(lastScene!=mode.SelectedIndex){lastScene=mode.SelectedIndex;ShowCards(Math.Max(0,Array.IndexOf(views,lastScene))/4);}
        for(int i=0;i<photos.Length;i++){UI.Select(photos[i],views[i]==mode.SelectedIndex);photos[i].Invalidate();}
        for(int i=0;i<ranges.Length;i++)UI.Select(distances[i],values[3].Text==ranges[i].ToString());
        UI.Group(values[9]).Visible=false;
        if(mode.SelectedIndex==16)light.Enabled=false;
        light.Text=mode.SelectedIndex==16?"Night":light.Items[light.SelectedIndex];
        weather.Enabled=mode.SelectedIndex>=4 && !AdaptiveScene.Covered(mode.SelectedIndex);
        weather.Text=weather.Enabled?weather.Items[weather.SelectedIndex]:"Off";
        int effects=weather.Enabled?weather.SelectedIndex:0;
        int width=effects==3?152:320;
        SetWeatherSlider(rain,rainText,"Rain",(effects&1)!=0,20,width);
        SetWeatherSlider(fog,fogText,"Fog",(effects&2)!=0,effects==3?188:20,width);
        motion.Enabled=weather.Enabled;
        bool adaptive=AdaptiveScene.Supports(mode.SelectedIndex);
        cameraLabel.Visible=framing.Visible=adaptive;
        int offset=pages[0].AutoScrollPosition.Y;
        cameraLabel.Top=framing.Top=(effects!=0?294:250)+offset;
        ecoHint.Top=296+offset;
        ecoHint.Visible=adaptive?effects==0:weather.Enabled;
        ecoHint.Text=photo?"Scenery only. Select Outdoor, Urban or Indoor for figure layouts.":adaptive?(framing.SelectedIndex==0?"Auto fills the screen. Fill crop enlarges only the scenery.":framing.SelectedIndex==3?"Exact camera framing may leave borders. Use Auto fill for fullscreen.":"Framing changes the background only. Figure scale stays calibrated."):"Eco limits rain and keeps fog still. Choose Still on slower laptops.";
        UpdateLaneVisibility();
        if(frame!=null && adaptive){
            bool automatic=spacingMode.SelectedIndex==0 && anchorMode.SelectedIndex==0;
            laneHeading.Text=(frame.AutoRow?"ROW  0"+frame.DepthRow+"     /     ":"")+(automatic?"AUTO LAYOUT":"MANUAL LAYOUT");
            laneValue.Text=frame.Count+" × "+fixture.Text+"    ·    "+frame.Range+" m"+
                (frame.Count>1?"\n"+measure.Length(frame.Centres.Last()-frame.Centres.First())+" "+measure.Unit+" between outer centres":"\nSingle position");
        }
        for(int i=0;i<5;i++)UI.Select(figureKeys[i],fixture.SelectedIndex==6+i);
        UpdateQuick();
        SyncAnimation();
        bool sized=fixture.SelectedIndex!=0;
        UI.Group(values[6]).Visible=UI.Group(values[7]).Visible=sized;
        resetSize.Visible=sized && fixture.SelectedIndex!=3 && fixture.SelectedIndex!=5;
        sceneHint.Text=fixture.SelectedIndex==5?"Measure the whole picture, including margins. Use a tight crop for accurate sizing.":fixture.SelectedIndex==3?"Enter the physical dimensions of the test rectangle.":sized?"Editable estimates. SAF dimensions unverified.":"A one-metre square for checking scale.";
    }
}
