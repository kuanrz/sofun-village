using System;
using System.Globalization;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

public partial class Room {
    public static readonly string[] Defaults={"1","0","1","0.45","0","0","0"};
    public double[] Centres, Tops;
    public int Count {get{return Centres==null?1:Centres.Length;}}
    static double[] Series(string text,int count,string name,bool positive=false){
        string[] parts=text.Trim().Split(new[]{' ',';','\t'},StringSplitOptions.RemoveEmptyEntries);
        if(parts.Length!=1 && parts.Length!=count)
            throw new FormatException(name+": enter one value or "+count+" values separated by spaces.");
        var values=new double[count];
        for(int i=0;i<count;i++){
            double x;
            if(!double.TryParse(parts[parts.Length==1?0:i].Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out x)
                || !(x>=0 && x<=1000) || (positive && x==0))
                throw new FormatException(name+": use "+(positive?"positive":"non-negative")+" metres.");
            values[i]=x;
        }
        return values;
    }
    public Room Arrange(string[] input){
        int n,spacing,anchor;
        if(input.Length!=7 || !int.TryParse(input[0],out n) || n<1 || n>100)
            throw new FormatException("Enter a whole number of figures from 1 to 100.");
        if(!int.TryParse(input[1],out spacing) || spacing<0 || spacing>2 ||
           !int.TryParse(input[4],out anchor) || anchor<0 || anchor>2)
            throw new FormatException("Invalid placement mode.");
        var centres=new double[n];var tops=new double[n];
        if(n>1){
            var gaps=spacing==0?Enumerable.Repeat(Width/n,n-1).ToArray():Series(input[2],n-1,"Spacing",spacing==1);
            var shoulders=spacing==2?Series(input[3],n,"Shoulder widths",true):new double[n];
            for(int i=1;i<n;i++){
                double step=gaps[i-1]+(shoulders[i-1]+shoulders[i])/2;
                if(step+1e-9<WallW)throw new FormatException("Figures overlap. Increase spacing or reduce the count.");
                centres[i]=centres[i-1]+step;
            }
        }
        var heights=anchor==0?new double[n]:Series(input[5],n,"Heights");
        double floor=anchor==1?Series(input[6],1,"Screen bottom")[0]:0;
        double span=centres[n-1];
        double shift=(Width-span)/2+Width*Position/100;
        if(span+WallW>Width+1e-9)
            throw new FormatException(String.Format("Row needs at least {0:0.###} m of screen width. Available: {1:g} m.",Math.Ceiling((span+WallW)*1000)/1000,Width));
        for(int i=0;i<n;i++){
            centres[i]+=shift;
            tops[i]=anchor==0?(Height-WallH)/2:anchor==1?Height-(heights[i]-floor)-WallH:heights[i];
            if(centres[i]<WallW/2-1e-9 || centres[i]+WallW/2>Width+1e-9)
                throw new FormatException("Row would clip. Reduce the horizontal offset on the screen panel.");
            if(tops[i]<-1e-9 || tops[i]+WallH>Height+1e-9)
                throw new FormatException("Figure "+(i+1)+" is outside the lit area. Check height and screen position.");
        }
        Centres=centres; Tops=tops;
        return this;
    }
}
public partial class Desk {
    public TextBox countBox,gapsBox,widthsBox,heightBox,floorBox;
    public Choice spacingMode,anchorMode;
    Panel layoutPanel=new Panel();
    Label readout;
    Button layoutSwitch;
    bool editingLayout;
    Control[] screenControls;
    string[] Placement(){
        return new[]{countBox.Text,spacingMode.SelectedIndex.ToString(),gapsBox.Text,widthsBox.Text,anchorMode.SelectedIndex.ToString(),heightBox.Text,floorBox.Text};
    }
    void SetPlacement(string[] a){
        countBox.Text=a[0];spacingMode.SelectedIndex=int.Parse(a[1]);gapsBox.Text=a[2];widthsBox.Text=a[3];
        anchorMode.SelectedIndex=int.Parse(a[4]);heightBox.Text=a[5];floorBox.Text=a[6];
    }
    TextBox Measure(string label,int x,int y,int w,string initial){
        LabelAt(label,x,y,w,20,9,muted,false);
        var box=new TextBox{Text=initial,AccessibleName=label,Font=new Font("Segoe UI",11),BackColor=field,ForeColor=paper,BorderStyle=BorderStyle.FixedSingle,MaxLength=1200};
        box.SetBounds(x,y+23,w,28);body.Controls.Add(box);
        box.TextChanged+=delegate{RefreshDraft();};return box;
    }
    public void SwitchPanel(){
        editingLayout=!editingLayout;
        foreach(var c in screenControls)c.Visible=!editingLayout;
        layoutPanel.Visible=editingLayout;
        if(editingLayout){
            if(mode.SelectedIndex==0 || mode.SelectedIndex==3)mode.SelectedIndex=1;
            showObject.Checked=true;
            layoutPanel.BringToFront();
        }
        RefreshDraft();
    }
    void CreateLayout(){
        layoutSwitch=ActionAt("Figure layout",263,266,241,29,true,SwitchPanel);
        screenControls=body.Controls.Cast<Control>().Where(c=>c.Top>=332 && c.Top<674).ToArray();
        var main=body;
        body=layoutPanel;body.BackColor=BackColor;body.SetBounds(0,332,524,341);
        countBox=Measure("Figures",20,2,74,"1");
        LabelAt("Even spacing presets",106,2,375,20,9,muted,false);
        int left=106;
        foreach(int n in new[]{1,2,3,4,6,8}){
            int preset=n;
            ActionAt(n+"",left,22,61,30,false,delegate{
                countBox.Text=preset.ToString();spacingMode.SelectedIndex=0;
            });
            left+=67;
        }
        LabelAt("SPACING    /    metres",20,60,235,22,9,muted,true);
        spacingMode=ListAt(20,84,234,new[]{"Even across screen","Centre to centre","Shoulder to shoulder"});
        gapsBox=Measure("Gap between neighbours",267,60,237,"1");
        widthsBox=Measure("Shoulder width per person (m)",20,125,234,"0.45");
        LabelAt("One value for all or a list from left to right, e.g.  1.2  1.5  1.2",267,125,237,54,9,muted,false);
        LabelAt("VERTICAL PLACEMENT",20,184,234,22,9,muted,true);
        anchorMode=ListAt(20,207,234,new[]{"Centred","Bottom above floor","Top below screen edge"});
        heightBox=Measure("Height or inset (m)",267,184,237,"0");
        floorBox=Measure("Screen bottom above floor (m)",20,248,234,"0");
        LabelAt("Use the lower edge of the lit image as the screen bottom.",267,246,237,52,9,muted,false);
        readout=LabelAt("",20,304,485,34,9,Projection.Mint,false);
        spacingMode.SelectedIndexChanged+=delegate{RefreshDraft();};
        anchorMode.SelectedIndexChanged+=delegate{RefreshDraft();};
        body=main;body.Controls.Add(layoutPanel);layoutPanel.Visible=false;
    }
    void UpdateLayoutControls(){
        bool many=countBox.Text.Trim()!="1";
        gapsBox.Enabled=many && spacingMode.SelectedIndex!=0;
        widthsBox.Enabled=many && spacingMode.SelectedIndex==2;
        heightBox.Enabled=anchorMode.SelectedIndex!=0;
        floorBox.Enabled=anchorMode.SelectedIndex==1;
        layoutSwitch.Text=editingLayout?"Back to screen settings":"Figure layout   /   "+countBox.Text;
        readout.Text="";
    }
    void DescribeLayout(Room r){
        if(r.Count==1){readout.Text="One figure   /   centre "+r.Centres[0].ToString("0.###")+" m from left";return;}
        var steps=Enumerable.Range(1,r.Count-1).Select(i=>r.Centres[i]-r.Centres[i-1]).ToArray();
        string step=steps.Min().ToString("0.###");
        if(steps.Max()-steps.Min()>1e-8)step+="–"+steps.Max().ToString("0.###");
        readout.Text=String.Format("{0} figures   /   {1} m centre spacing   /   {2:0.###} m first to last",r.Count,step,steps.Sum());
    }
}
