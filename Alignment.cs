using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

public partial class Desk {
    internal bool BeginAlignment(){
        changedDisplay=true;
        checkedRoom="";
        try{System.IO.File.Delete(Receipt);return true;}
        catch(System.IO.IOException){return false;}
        catch(UnauthorizedAccessException){return false;}
    }
    internal static bool AlignmentResult(double expected,string x,string y,out string result){
        double w,h;
        var style=NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite;
        if(!double.TryParse(x.Replace(',','.'),style,CultureInfo.InvariantCulture,out w) ||
           !double.TryParse(y.Replace(',','.'),style,CultureInfo.InvariantCulture,out h) ||
           !(w>0 && h>0 && w<10000 && h<10000)){
            result="Enter both measured sides.";return false;
        }
        double dx=100*(w/expected-1),dy=100*(h/expected-1);
        bool ok=Math.Abs(dx)<=2.000001 && Math.Abs(dy)<=2.000001;
        result=String.Format("Width {0:+0.0;-0.0;0}%    ·    Height {1:+0.0;-0.0;0}%\n",dx,dy)+
            (ok?"Within 2%. Check edges and stripes.":"Outside 2%. Recheck size, zoom and scaling.");
        return ok;
    }
    internal Form AlignmentSheet(Room grid,Rectangle area,int count,bool practice){
        var form=Sheet(practice?"Grid rehearsal":"Check alignment",508,practice?574:414);
        int y=practice?160:0;
        if(practice)UI.Add(form,new Canvas{Preview=true,Frame=grid},22,12,464,144);
        UI.Text(form,practice?"Laptop practice   ·   no projector":count+" display"+(count==1?"":"s")+"    ·    "+area.Width*count+" × "+area.Height,22,y+8,465,40,20,true);
        double expected=(grid.Width>=1.2 && grid.Height>=1.2?1:.1)*(measure.Inches?1/.0254:100);
        string unit=measure.Inches?"in":"cm";
        UI.Text(form,(practice?"Try the expected values. This preview is scaled.":"Measure both sides of the highlighted square.")+"\nExpected side length   "+expected.ToString("0.###")+" "+unit,22,y+48,464,52,15);
        var x=UI.Input(form,"Width ("+unit+")","",22,y+111,222);
        var h=UI.Input(form,"Height ("+unit+")","",262,y+111,224);
        var result=UI.Text(form,"",22,y+182,464,58,14,true);
        var edges=UI.Add(form,new CheckBox{Text="All four edges are visible and the stripes are distinct",ForeColor=UI.Ink},22,y+246,462,30);
        var join=UI.Add(form,new CheckBox{Text="Grid lines meet across each seam in the correct order",ForeColor=UI.Ink,Visible=count>1},22,y+276,462,30);
        UI.Text(form,practice?"Practice does not confirm a display.":"Esc or F8 closes the grid. Auto-close after 3 minutes.",22,y+306,462,32,13);
        form.CancelButton=UI.Action(form,"Close",22,y+352,142,40,delegate{form.DialogResult=DialogResult.Cancel;});
        var ok=UI.Action(form,practice?"Finish practice":"Confirm alignment",266,y+352,220,40,delegate{form.DialogResult=DialogResult.OK;},true);
        Action update=delegate{
            string text;bool pass=AlignmentResult(expected,x.Text,h.Text,out text);
            result.Text=text;result.ForeColor=pass?UI.Green:UI.Sub;
            ok.Enabled=pass && edges.Checked && (count==1 || join.Checked);
        };
        x.TextChanged+=delegate{update();};h.TextChanged+=delegate{update();};
        edges.CheckedChanged+=delegate{update();};join.CheckedChanged+=delegate{update();};update();
        form.KeyPreview=true;
        form.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.F8)form.DialogResult=DialogResult.Cancel;};
        return form;
    }
    void CheckDisplay(){
        if(testing || live!=null || draft.Frame==null){Error("Stop output and check the measurements first.");return;}
        var selected=routes[route.SelectedIndex];
        if(selected.Length==0)selected=Screen.AllScreens.Where(s=>!s.Primary).ToArray();
        if(route.SelectedIndex==0 && selected.Length>1){SetSimple(false);Go(2);Error("Select a display or span first.");return;}
        bool practice=selected.Length==0;
        var area=practice?Screen.PrimaryScreen.Bounds:selected[0].Bounds;
        if(selected.Any(s=>s.Primary || s.Bounds.Size!=area.Size || s.Bounds.IntersectsWith(Screen.PrimaryScreen.Bounds))){
            Error("Use matching extended displays for a span.");return;
        }
        if(!PrepareDesk())return;
        string key=RoomKey();
        var grid=Room.Parse(Fields(),0,0);
        var walls=new List<Output>();
        using(var confirm=AlignmentSheet(grid,area,Math.Max(1,selected.Length),practice))
        using(var timeout=new Timer{Interval=500}){
            try{
                if(!practice && !BeginAlignment()){Error("Could not clear the previous display check. Check write access and retry.");return;}
                for(int i=0;i<selected.Length;i++){
                    var o=new Output(false,i,selected.Length){Bounds=selected[i].Bounds};
                    walls.Add(o);o.Surface.Frame=grid;o.Show(this);
                    if(!o.FitPixels(selected[i].Bounds)){PixelFailure();return;}
                }
                Func<bool> valid=()=>key==RoomKey() && walls.Select((o,i)=>o.Visible && o.Bounds==selected[i].Bounds && o.Surface.ClientSize==area.Size).All(v=>v);
                var deadline=DateTime.UtcNow.AddMinutes(3);
                timeout.Tick+=delegate{if(!valid() || (!practice && DateTime.UtcNow>=deadline))confirm.DialogResult=DialogResult.Cancel;};
                timeout.Start();
                bool accepted=confirm.ShowDialog(this)==DialogResult.OK && valid();
                if(!practice && accepted){message="";ConfirmGrid();notice.Text="Grid confirmed";}
                else if(!practice)message="Check the display and calibration, then try again.";
            }finally{
                timeout.Stop();foreach(var wall in walls)wall.Dispose();UpdateQuick();
            }
        }
    }
}
