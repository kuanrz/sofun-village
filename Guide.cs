using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using System.Linq;

public partial class Desk {
    void OpenGuide(bool diagonalOnly){
        using(var wizard=new Guide(this,diagonalOnly))wizard.ShowDialog(this);
    }
    public sealed class Guide:Form {
        readonly Desk desk;
        readonly bool quick;
        public Panel sheet=new Panel();
        public int step;
        Panel[] groups=new Panel[4];
        Label progress,question,error,review,hint;
        Button back,next;
        public Button blankOutput;
        public Canvas sample;
        TextBox details;
        public Choice method,spacing,units,roomUnits;
        Measurements lengths=new Measurements();
        public TextBox width,height,diagonal,ratio,distance,number,gap,shoulders;
        string[] inputs,placement;
        string[] questions={"How large is the screen?","How far away is the viewer?","How should the figures line up?","Check your setup"};
        public Guide(Desk owner,bool diagonalOnly){
            desk=owner;quick=diagonalOnly;
            Text="Calibrate room";StartPosition=FormStartPosition.CenterParent;
            AutoScaleMode=AutoScaleMode.None;Font=UI.Type(14);ForeColor=UI.Ink;
            FormBorderStyle=FormBorderStyle.FixedDialog;MinimizeBox=MaximizeBox=false;
            ClientSize=new Size(508,493);BackColor=Color.White;
            UI.Add(this,sheet,0,0,508,493);sheet.BackColor=Color.White;
            progress=UI.Text(sheet,"",26,16,178,26,14,true);progress.ForeColor=UI.Green;
            question=UI.Text(sheet,"",26,45,460,42,23,true);
            for(int i=0;i<4;i++)groups[i]=UI.Add(sheet,new Panel{BackColor=Color.White},26,94,456,265);
            var p=groups[0];
            UI.Text(p,"Measure the lit image only. For a wide display, use the combined screen size.",0,0,454,48);
            method=UI.Pick(p,"Measurement method",new[]{"Width and height","Diagonal and aspect ratio"},0,58,452);
            width=UI.Input(p,"Width (m)",owner.values[0].Text,0,114,218);
            height=UI.Input(p,"Height (m)",owner.values[1].Text,234,114,218);
            diagonal=UI.Input(p,"Diagonal","",0,114,148);
            units=UI.Pick(p,"Diagonal units",new[]{"inches","cm"},156,139,110);
            var screen=owner.routes[owner.route.SelectedIndex];
            var size=screen.Length==0?Screen.PrimaryScreen.Bounds:screen[0].Bounds;
            int w=size.Width*Math.Max(1,screen.Length),h=size.Height,a=w,b=h;
            while(b!=0){int t=a%b;a=b;b=t;}
            ratio=UI.Input(p,"Aspect ratio",(w/a)+":"+(h/a),278,114,174);
            hint=UI.Text(p,"",0,187,452,68);
            method.SelectedIndexChanged+=delegate{Options();};
            if(quick)method.SelectedIndex=1;
            p=groups[1];
            UI.Text(p,"Measure straight from the viewer’s eye position to the screen. Set the simulated target distance separately in Scene.",0,0,452,72);
            distance=UI.Input(p,"Distance to screen (m)",owner.values[2].Text,0,90,216);
            UI.Text(p,"Keep this measurement when switching between 100 m, 200 m and 300 m.",0,175,452,55);
            p=groups[2];
            number=UI.Input(p,"Figures",owner.countBox.Text,0,2,100,Options);
            UI.Text(p,"Spacing",116,2,320,21,14,true);
            spacing=UI.Pick(p,"Spacing",owner.spacingMode.Items.ToArray(),116,27,336);
            spacing.SelectedIndex=owner.spacingMode.SelectedIndex;
            gap=UI.Input(p,"Gap (m)",owner.gapsBox.Text,0,83,218);
            shoulders=UI.Input(p,"Shoulder width (m)",owner.widthsBox.Text,234,83,218);
            explanation=UI.Text(p,"",0,155,452,100);
            spacing.SelectedIndexChanged+=delegate{Options();};
            review=UI.Text(groups[3],"",0,0,452,52,15,true);
            sample=UI.Add(groups[3],new Canvas{Diagram=true,AccessibleName="Figure positions on the screen"},0,60,452,100);
            details=UI.Add(groups[3],new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Font=UI.Type(14),ForeColor=UI.Sub,BackColor=Color.White,BorderStyle=BorderStyle.None,AccessibleName="Spacing measurements"},0,169,452,47);

            UI.Text(groups[3],"Only your preview will change. Use Show to update the output.",0,220,452,43,14,true);
            error=UI.Text(sheet,"",26,354,454,62);error.ForeColor=UI.Alert;
            var cancel=UI.Action(sheet,"Cancel",26,429,94,40,delegate{DialogResult=DialogResult.Cancel;});
            back=UI.Action(sheet,"Back",215,429,90,40,delegate{MoveTo(step-1);});
            next=UI.Action(sheet,"Next",315,429,166,40,Advance,true);
            roomUnits=UI.Pick(sheet,"Room units",new[]{"Metres","Inches"},220,10,112);
            lengths.Register(width,height,distance,gap,shoulders);
            lengths.Set(width,owner.measure.Get(owner.values[0]));lengths.Set(height,owner.measure.Get(owner.values[1]));
            lengths.Set(distance,owner.measure.Get(owner.values[2]));lengths.Set(gap,owner.measure.Get(owner.gapsBox));
            lengths.Set(shoulders,owner.measure.Get(owner.widthsBox));
            roomUnits.SelectedIndexChanged+=delegate{lengths.Switch(roomUnits.SelectedIndex==1);};
            roomUnits.SelectedIndex=owner.measureMode.SelectedIndex;
            blankOutput=UI.Action(sheet,"",343,10,138,35,Blank);
            blankOutput.Enabled=desk.live!=null;
            UpdateBlank();
            KeyPreview=true;
            KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.F8){Blank();e.SuppressKeyPress=true;}};
            AcceptButton=next;CancelButton=cancel;
            MoveTo(0);
        }
        void UpdateBlank(){blankOutput.Text=desk.dark?"Restore    F8":"Blank    F8";}
        public void Blank(){desk.Toggle();UpdateBlank();}
        Label explanation;
        void Options(){
            bool direct=method.SelectedIndex==0;
            UI.Group(width).Visible=UI.Group(height).Visible=direct;
            units.Visible=UI.Group(diagonal).Visible=UI.Group(ratio).Visible=!direct;
            hint.Text=direct?"You can edit either value later in Screen.":"The ratio starts with the selected display. Change it if the lit image uses a different ratio, for example 16:10.";
            if(explanation==null)return;
            roomUnits.Visible=!quick && (step==0?direct:step<3);
            bool multiple=number.Text.Trim()!="1";
            spacing.Enabled=multiple;
            UI.Group(gap).Visible=multiple && spacing.SelectedIndex!=0;
            UI.Group(shoulders).Visible=multiple && spacing.SelectedIndex==2;
            explanation.Text=!multiple?"One figure uses the current horizontal offset.":spacing.SelectedIndex==0?"Each person gets an equal share of the screen width. You can fine-tune heights and offsets later in Layout.":
                (spacing.SelectedIndex==1?"Enter the real distance from one person’s centre to the next.":"Enter the clear space between shoulders and the measured shoulder width. The default width is an example.")+" Use one value for all or separate multiple values with spaces.";
        }
        public void MoveTo(int i){
            step=i;error.Text="";
            for(int k=0;k<4;k++)groups[k].Visible=k==step;
            progress.Text=quick?"Screen dimensions":"Calibration    /    "+(i+1)+" of 4";
            question.Text=questions[i];back.Visible=i!=0;
            next.Text=quick?"Apply dimensions":i==3?"Apply to preview":"Next";
            Options();
            if(Visible)(i==0?(method.SelectedIndex==0?width:diagonal):i==1?distance:i==2?number:(Control)next).Focus();
        }
        static double Read(string s,string name){
            double x;
            if(!double.TryParse(s.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out x) || !(x>0) || double.IsInfinity(x))
                throw new FormatException("Enter a positive number for "+name+".");
            return x;
        }
        public void Advance(){
            try{
                if(step==0){
                    inputs=desk.Fields();placement=desk.Placement();
                    if(method.SelectedIndex==1){
                        var parts=ratio.Text.Split(':');
                        if(parts.Length!=2)throw new FormatException("Use a ratio such as 16:9.");
                        var dims=Room.Diagonal(Read(diagonal.Text,"diagonal"),Read(parts[0],"ratio width"),Read(parts[1],"ratio height"),units.SelectedIndex==0);
                        for(int i=0;i<2;i++)inputs[i]=dims[i].ToString("0.######",CultureInfo.InvariantCulture);
                    }else{inputs[0]=lengths.Get(width);inputs[1]=lengths.Get(height);}
                    for(int i=0;i<2;i++){
                        double d=Read(inputs[i],"screen size");
                        if(d<.1 || d>500)throw new FormatException("Use a screen width and height between 0.1 and 500 metres.");
                    }
                    if(!quick){MoveTo(1);return;}
                }else if(step==1){
                    double d=Read(lengths.Get(distance),"viewing distance");
                    if(d<.1 || d>500)throw new FormatException("Use a distance between 0.1 and 500 metres.");
                    inputs[2]=lengths.Get(distance);MoveTo(2);return;
                }else if(step==2){
                    placement[0]=number.Text;placement[1]=spacing.SelectedIndex.ToString();
                    placement[2]=lengths.Get(gap);placement[3]=lengths.Get(shoulders);
                    Room room=Room.Parse(inputs,desk.mode.SelectedIndex,desk.fixture.SelectedIndex).Arrange(placement);
                    double span=room.Centres.Last()-room.Centres.First();
                    review.Text=String.Format("Screen {0} × {1}    ·    Viewer {2} away\n{3}    ·    {4}",lengths.Length(room.Width),lengths.Length(room.Height)+" "+lengths.Unit,lengths.Length(room.Eye)+" "+lengths.Unit,room.Count==1?"1 figure":room.Count+" figures",room.Count==1?"Single position":spacing.Text);
                    room.Pattern=1;room.Fixture=0;sample.Frame=room;
                    sample.Invalidate();
                    string label=spacing.SelectedIndex==1?"Centre spacing":"Clear gap";
                    details.Text=room.Count==1?"Position shown against the full screen.":spacing.SelectedIndex==0?
                        String.Format("Equal lanes, {0} {2} apart. First to last centre {1} {2}.",lengths.Length(room.Width/room.Count),lengths.Length(span),lengths.Unit):
                        label+" ("+lengths.Unit+")    "+gap.Text+(spacing.SelectedIndex==2?"\r\nShoulder width ("+lengths.Unit+")    "+shoulders.Text:"");
                    MoveTo(3);return;
                }
                desk.loading=true;
                try{
                    desk.measureMode.SelectedIndex=roomUnits.SelectedIndex;
                    for(int i=0;i<(quick?2:3);i++)desk.measure.Set(desk.values[i],inputs[i]);
                    if(!quick)desk.SetPlacement(placement);
                }finally{desk.loading=false;}
                if(desk.RefreshDraft()!=null)desk.notice.Text="Preview updated";
                DialogResult=DialogResult.OK;
            }catch(FormatException ex){error.Text=ex.Message;}
        }
    }
}
