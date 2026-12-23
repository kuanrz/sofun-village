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
    internal bool SceneLanes {get{return AdaptiveScene.Supports(Pattern) && Fixture!=0 && Fixture!=3;}}
    internal bool AutoRow {get{return Pattern==9 && SceneLanes && Range==DepthRow*100;}}
    // Level cameras in render_uhd.py and environments.py. Distances are metres.
    internal sealed class CameraProfile {
        internal readonly double Horizon,Elevation,Lens,HalfWidth;
        internal CameraProfile(double horizon,double height,double lens,double halfWidth){
            Horizon=horizon;Elevation=height;Lens=lens;HalfWidth=halfWidth;
        }
    }
    static readonly CameraProfile[] cameras={
        new CameraProfile(.493,1.45,32.15,8.4), new CameraProfile(.5,1.58,36,8),
        new CameraProfile(.547,1.57,32.15,4.6), new CameraProfile(.589,1.64,32.15,5.8),
        new CameraProfile(.60,1.58,32.15,5.0), new CameraProfile(.49,1.58,32.15,5.1),
        new CameraProfile(.55,1.58,32.15,4.2), new CameraProfile(.54,1.58,32.15,5),
        new CameraProfile(.59,1.58,32.15,5), new CameraProfile(.57,1.58,32.15,6.8),
        new CameraProfile(.51,1.58,32.15,5)
    };
    internal CameraProfile Camera {get{return cameras[Pattern>=17?Pattern-14:Pattern-8];}}
    internal int DepthRow {get{return Range<150?1:Range<250?2:3;}}
    internal bool SpacingFitted;
    double LaneGap(int n){
        double gap=2*Camera.HalfWidth*Eye/(n*Range);
        double available=Width-WallW-2*Math.Abs(X+Width*Position/100);
        return Math.Max(WallW,Math.Min(gap,available/(n-1)));
    }
    internal double GroundLine {get{
        return Math.Min(.995,.5-Y/Height+Camera.Elevation*Eye/(Height*Range));
    }}
    public Room Arrange(string[] input){
        int n,spacing,anchor;
        if(input.Length!=7 || !int.TryParse(input[0],out n) || n<1 || n>100)
            throw new FormatException("Enter a whole number of figures from 1 to 100.");
        if(!int.TryParse(input[1],out spacing) || spacing<0 || spacing>2 ||
           !int.TryParse(input[4],out anchor) || anchor<0 || anchor>2)
            throw new FormatException("Invalid placement mode.");
        var centres=new double[n];var tops=new double[n];
        if(n>1){
            var gaps=spacing==0?Enumerable.Repeat(SceneLanes?LaneGap(n):Width/n,n-1).ToArray():Series(input[2],n-1,"Spacing",spacing==1);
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
        double shift=(Width-span)/2+Width*Position/100+(SceneLanes && spacing==0?X:0);
        if(span+WallW>Width+1e-9)
            throw new FormatException(String.Format("Row needs at least {0:0.###} m of screen width. Available: {1:g} m.",Math.Ceiling((span+WallW)*1000)/1000,Width));
        for(int i=0;i<n;i++){
            centres[i]+=shift;
            tops[i]=anchor==0?(SceneLanes?Math.Max(0,Height*GroundLine-WallH):(Height-WallH)/2):anchor==1?Height-(heights[i]-floor)-WallH:heights[i];
            if(centres[i]<WallW/2-1e-9 || centres[i]+WallW/2>Width+1e-9)
                throw new FormatException("Row would clip. Reduce the horizontal offset on the screen panel.");
            if(tops[i]<-1e-9 || tops[i]+WallH>Height+1e-9)
                throw new FormatException("Figure "+(i+1)+" is outside the lit area. Check height and screen position.");
        }
        SpacingFitted=SceneLanes && spacing==0 && n>1 && Math.Abs(span-2*Camera.HalfWidth*Eye*(n-1)/(n*Range))>1e-8;
        Centres=centres; Tops=tops;
        return this;
    }
}
public partial class Desk {
    public TextBox countBox,gapsBox,widthsBox,heightBox,floorBox;
    public Choice spacingMode,anchorMode;
    Label readout;
    string[] Placement(){
        return new[]{countBox.Text,spacingMode.SelectedIndex.ToString(),measure.Get(gapsBox),measure.Get(widthsBox),anchorMode.SelectedIndex.ToString(),measure.Get(heightBox),measure.Get(floorBox)};
    }
    void SetPlacement(string[] a){
        countBox.Text=a[0];spacingMode.SelectedIndex=int.Parse(a[1]);measure.Set(gapsBox,a[2]);measure.Set(widthsBox,a[3]);
        anchorMode.SelectedIndex=int.Parse(a[4]);measure.Set(heightBox,a[5]);measure.Set(floorBox,a[6]);
    }
    void LayoutPage(){
        var p=pages[1];
        Action update=delegate{RefreshDraft();};
        countBox=UI.Input(p,"Figures","1",20,4,64,update);
        UI.Text(p,"Even spacing presets",96,4,236,22,14,true);
        for(int i=0;i<numbers.Length;i++){
            string preset=numbers[i].ToString();
            counts[i]=UI.Action(p,preset,96+i*41,29,39,36,delegate{countBox.Text=preset;spacingMode.SelectedIndex=0;});
        }
        UI.Text(p,"Spacing",20,74,200,22,14,true);
        spacingMode=UI.Pick(p,"Spacing",new[]{"Auto · even lanes","Centre to centre","Shoulder to shoulder"},20,98,320);
        gapsBox=UI.Input(p,"Gap (m)","1",20,142,155,update);
        widthsBox=UI.Input(p,"Shoulder width (m)","0.45",185,142,155,update);
        layoutHint=UI.Text(p,"",20,140,320,57);
        anchorMode=UI.Pick(p,"Vertical position",new[]{"Auto height","Bottom above floor","Top below screen edge"},20,218,320);
        heightBox=UI.Input(p,"Height or inset (m)","0",20,263,155,update);
        floorBox=UI.Input(p,"Screen bottom (m)","0",185,263,155,update);
        Entry(p,8,"Row offset (%)","0",20,333,134);
        help=UI.Text(p,"",166,333,174,68,13);
        readout=UI.Text(p,"",20,404,320,48,13,true);
        spacingMode.SelectedIndexChanged+=delegate{RefreshDraft();};
        anchorMode.SelectedIndexChanged+=delegate{RefreshDraft();};
    }
    void UpdateLayoutControls(){
        bool many=countBox.Text.Trim()!="1";
        bool fixedGap=many && spacingMode.SelectedIndex!=0;
        UI.Group(gapsBox).Visible=fixedGap;
        UI.Group(widthsBox).Visible=fixedGap && spacingMode.SelectedIndex==2;
        UI.Group(heightBox).Visible=anchorMode.SelectedIndex!=0;
        UI.Group(floorBox).Visible=anchorMode.SelectedIndex==1;
        layoutHint.Visible=!fixedGap;
        layoutHint.Text=AdaptiveScene.Supports(mode.SelectedIndex) && fixture.SelectedIndex!=0 && fixture.SelectedIndex!=3?"Auto follows distance. Choose a gap or height to override.":many?"Each figure sits in the centre of its own equal-width lane.":"Choose two or more figures to set the distance between them.";
        int y=(anchorMode.SelectedIndex==0?267:333)+pages[1].AutoScrollPosition.Y;
        UI.Group(values[8]).Top=help.Top=y;readout.Top=y+68;
        help.Text=fixedGap || anchorMode.SelectedIndex!=0?"Enter one value or a list separated by spaces, left to right.":"Negative shifts left. Positive shifts right.";
        for(int i=0;i<counts.Length;i++)UI.Select(counts[i],countBox.Text==numbers[i].ToString() && spacingMode.SelectedIndex==0);
        readout.Text="";
    }
    void DescribeLayout(Room r){
        if(r.Count==1){readout.Text="One figure   /   centre "+measure.Length(r.Centres[0])+" "+measure.Unit+" from left";return;}
        var steps=Enumerable.Range(1,r.Count-1).Select(i=>r.Centres[i]-r.Centres[i-1]).ToArray();
        string step=measure.Length(steps.Min());
        if(steps.Max()-steps.Min()>1e-8)step+="–"+measure.Length(steps.Max());
        readout.Text=String.Format("{0} figures · {1} {3} apart · {2} {3} first to last",r.Count,step,measure.Length(steps.Sum()),measure.Unit);
    }
}
