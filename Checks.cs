using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Drawing.Imaging;
using System.Linq;
using System.Collections.Generic;

static class Checks {
    static int n;
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);n++;}
    static bool Close(double a,double b){return Math.Abs(a-b)<.0001;}
    static void Invalid(Action action){try{action();}catch(FormatException){n++;return;}throw new Exception("Accepted invalid values");}
    static void Snap(Control control,string name){
        using(var b=new Bitmap(control.Width,control.Height)){
            control.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));
            b.Save("build/"+name+".png",ImageFormat.Png);
        }
    }
    public static int Run(){
        Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
        Directory.CreateDirectory("build");
        string temp=Path.Combine(Path.GetTempPath(),"sv-"+Guid.NewGuid().ToString("N"),"test.txt");
        try{
            var size=Room.Diagonal(100,16,9,true);
            Check(Close(size[0],2.2138)&&Close(size[1],1.24526),"inches");
            Check(Close(Room.Diagonal(254,16,9,false)[0],size[0]),"cm");
            Invalid(()=>Room.Diagonal(0,16,9,true));Invalid(()=>Room.Diagonal(100,0,9,true));
            using(var d=new Desk(true,temp)){
                d.Present();
                Check(!d.Visible && d.outputs.Count==1 && !d.outputs[0].Visible && d.outputs[0].Surface.Preview,"hidden windows");
                Room old=d.live;
                d.mode.SelectedIndex=1;
                foreach(int range in new[]{100,200,300,125}){
                    d.values[3].Text=range.ToString();
                    var f=d.draft.Frame;
                    Check(Close(f.WallW*1000,5000.0/range),"wall mm");
                    Check(Close(f.Bounds(3840,2160).Width,4800.0/range),"pixels");
                    using(var b=new Bitmap(3840,2160))
                    using(var g=Graphics.FromImage(b)){
                        Projection.Paint(g,b.Size,f,false,0,1);
                        int pixels=Enumerable.Range(0,b.Width).Count(x=>b.GetPixel(x,1080).ToArgb()==Projection.Mint.ToArgb());
                        Check(Math.Abs(pixels-4800.0/range)<=1,"rendered pixel width");
                    }
                }
                Check(d.live==old && d.outputs[0].Surface.Frame==old,"private edits");
                foreach(string bad in new[]{"","0","-1","NaN","Infinity","1e309","xyz","0.1"}){
                    d.values[3].Text=bad;d.Present();Check(d.live==old && d.draft.Frame==null,"invalid "+bad);
                }
                d.values[3].Text="100";d.Present();Check(d.live!=old,"publish");
                d.Toggle();Check(d.outputs[0].Surface.Frame==null,"blank");
                d.Toggle();Check(d.outputs[0].Surface.Frame==d.live,"restore");
                d.Save();d.values[3].Text="200";d.Save();
                File.WriteAllText(temp,"corrupt");d.LoadRoom();Check(d.values[3].Text=="100","backup recovery");
                d.fixture.SelectedIndex=1;Check(Close(d.draft.Frame.WallH,.05725),"UK11");
                d.fixture.SelectedIndex=2;Check(Close(d.draft.Frame.WallH,.0285),"UK12");
                d.fixture.SelectedIndex=0;d.mode.SelectedIndex=7;d.showObject.Checked=false;
                d.ClientSize=new Size(552,844);
                d.body.Parent=null;
                d.body.CreateControl();
                Snap(d.body,"desk");
                using(var img=new Bitmap("build/desk.png"))Check(img.GetPixel(65,750).ToArgb()==Projection.Mint.ToArgb(),"control panel render");
                d.Full();Check(d.fullscreen && !d.outputs[0].Surface.Preview && d.outputs[0].Bounds==Screen.PrimaryScreen.Bounds,"fullscreen");
                d.Full();Check(!d.fullscreen && d.outputs[0].Surface.Preview,"window restored");
                var o=d.outputs[0];o.Surface.Size=new Size(800,450);
                foreach(int view in new[]{0,1,2,3,4,5,6,7}){
                    d.mode.SelectedIndex=view;d.Present();
                    Check(d.live.Pattern==view,"view "+view);
                    o.Surface.Size=new Size(800,450);Snap(o.Surface,"view"+view);
                }
                d.mode.SelectedIndex=5;
                using(var all=Panorama.Render(d.draft.Frame,800,450,0,1))
                using(var left=Panorama.Render(d.draft.Frame,400,450,0,2))
                using(var right=Panorama.Render(d.draft.Frame,400,450,1,2)){
                    for(int x=0;x<800;x++)for(int y=0;y<450;y+=27)
                        if(all.GetPixel(x,y)!=(x<400?left:right).GetPixel(x%400,y))throw new Exception("seam");
                    n++;
                }
                d.fixture.SelectedIndex=4;
                if(Images.Reference!=null){
                    d.values[3].Text="10";d.showObject.Checked=true;d.Present();
                    Check(d.live.Fixture==4,"local only");Snap(o.Surface,"reference");
                }else Check(d.draft.Frame==null,"missing photo disabled");
                d.ResetRoutes();d.body.Dispose();Check(d.live==null && d.outputs.Count==0 && d.route.SelectedIndex==0,"disconnect");
            }
            File.WriteAllText("build/checks.txt","PASS "+n+" checks. Hidden forms, no desktop input. Local reference: "+(Images.Reference!=null));
            return 0;
        }catch(Exception ex){File.WriteAllText("build/checks.txt","FAIL after "+n+" checks. "+ex);return 1;}
        finally{if(File.Exists(temp))File.Delete(temp);if(File.Exists(temp+".bak"))File.Delete(temp+".bak");if(Directory.Exists(Path.GetDirectoryName(temp)))Directory.Delete(Path.GetDirectoryName(temp));}
    }
}
