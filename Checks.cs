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
                var legacy=File.ReadAllLines(temp+".bak").Take(14).ToArray();legacy[0]="SV1";
                d.SwitchPanel();d.countBox.Text="2";
                var pair=d.draft.Frame;
                Check(pair.Count==2 && Close(pair.Centres[0],1) && Close(pair.Centres[1],3),"even pair");
                d.countBox.Text="3";
                Check(Close(d.draft.Frame.Bounds(1501,800,1).Left+d.draft.Frame.Bounds(1501,800,1).Width/2,750.5),"odd centre");
                d.spacingMode.SelectedIndex=1;d.gapsBox.Text="1 1.5";
                Check(Close(d.draft.Frame.Centres[1],1.75),"custom steps");
                d.spacingMode.SelectedIndex=2;d.widthsBox.Text="0.4 0.5 0.6";
                Check(Close(d.draft.Frame.Centres[1]-d.draft.Frame.Centres[0],1.45) && Close(d.draft.Frame.Centres[2]-d.draft.Frame.Centres[1],2.05),"clear gaps");
                d.anchorMode.SelectedIndex=1;d.floorBox.Text="0.5";d.heightBox.Text="1 1.2 1";
                Check(Close(d.draft.Frame.Tops[1],1.5),"floor");
                d.anchorMode.SelectedIndex=2;d.heightBox.Text="1.6 1.5 1.6";
                Check(Close(d.draft.Frame.Tops[1],1.5),"top");
                d.Present();var row=d.live;
                d.values[3].Text="300";
                Check(Close(d.draft.Frame.Centres[0],row.Centres[0]) && Close(d.draft.Frame.WallH,row.WallH/3),"range independent");
                d.values[3].Text="100";d.Save();
                foreach(string gap in new[]{"4","-1","1 1 1","NaN",""}){
                    d.gapsBox.Text=gap;d.Present();Check(d.live==row && d.draft.Frame==null,"preserve row "+gap);
                }
                d.LoadRoom();Check(d.draft.Frame.Count==3 && Close(d.draft.Frame.Centres[2],3.75) && Close(d.draft.Frame.Tops[1],1.5),"layout reload");
                d.heightBox.Text="2.24";Check(d.draft.Frame==null,"reject offscreen");
                d.heightBox.Text="0.5";d.widthsBox.Text="0";Check(d.draft.Frame==null,"reject invalid width");
                d.spacingMode.SelectedIndex=1;d.gapsBox.Text="0.01";Check(d.draft.Frame==null,"reject overlap");
                d.gapsBox.Text="1";
                using(var img=new Bitmap(1600,900))
                using(var g=Graphics.FromImage(img)){
                    Projection.Paint(g,img.Size,d.draft.Frame,false,0,1);
                    Check(new[]{400,800,1200}.All(x=>img.GetPixel(x,210).ToArgb()==Projection.Mint.ToArgb()) && img.GetPixel(600,210).ToArgb()!=Projection.Mint.ToArgb(),"three rendered centres");
                }
                d.countBox.Text="2";d.gapsBox.Text="4";d.values[0].Text="6";
                Check(Close(d.draft.Frame.Centres[0],1)&&Close(d.draft.Frame.Centres[1],5),"4 m centres");
                d.spacingMode.SelectedIndex=2;d.widthsBox.Text="0.45";
                Check(Close(d.draft.Frame.Centres[1]-d.draft.Frame.Centres[0],4.45),"4 m clear");
                File.WriteAllLines(temp,legacy);d.LoadRoom();
                Check(d.draft.Frame.Count==1 && d.spacingMode.SelectedIndex==0 && Close(d.draft.Frame.Centres[0],2),"SV1 migration");
                d.SwitchPanel();
                d.fixture.SelectedIndex=1;Check(Close(d.draft.Frame.WallH,.05725),"UK11");
                d.fixture.SelectedIndex=2;Check(Close(d.draft.Frame.WallH,.0285),"UK12");
                d.fixture.SelectedIndex=0;d.mode.SelectedIndex=7;d.showObject.Checked=false;
                d.ClientSize=new Size(552,844);
                d.body.Parent=null;
                d.body.CreateControl();
                Snap(d.body,"desk");
                using(var img=new Bitmap("build/desk.png"))Check(img.GetPixel(65,750).ToArgb()==Projection.Mint.ToArgb(),"control panel render");
                d.Present();d.SwitchPanel();d.countBox.Text="3";d.spacingMode.SelectedIndex=2;
                d.widthsBox.Text="0.4 0.5 0.6";d.gapsBox.Text="0.8 1.2";
                d.anchorMode.SelectedIndex=1;d.floorBox.Text="0.3";d.heightBox.Text="1.0 1.2 1.0";
                d.values[3].Text="10";
                Check(!d.values[0].Visible && d.gapsBox.Visible,"only layout controls");
                Snap(d.body,"layout");
                d.LoadRoom();d.SwitchPanel();d.mode.SelectedIndex=7;d.showObject.Checked=false;
                Check(d.values[0].Visible && !d.gapsBox.Visible,"only screen controls");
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
