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
    static byte[] WeatherPixels(int mode,int rain,int fog){
        using(var image=new Bitmap(240,135))
        using(var g=Graphics.FromImage(image))
        using(var bytes=new MemoryStream()){
            g.Clear(Color.DarkGreen);
            Atmosphere.Draw(g,new Room{Pattern=15,Weather=mode,RainIntensity=rain,FogIntensity=fog,Motion=1},240,135,1.25);
            image.Save(bytes,ImageFormat.Bmp);
            return bytes.ToArray();
        }
    }
    static void SheetSnap(Form form,string name){
        using(form){
            using(var panel=new Panel{BackColor=form.BackColor,Size=form.ClientSize,Font=form.Font,ForeColor=form.ForeColor}){
                foreach(var c in form.Controls.Cast<Control>().ToArray())panel.Controls.Add(c);
                panel.CreateControl();panel.PerformLayout();
                if(name.StartsWith("gallery")){
                    var tiles=panel.Controls.OfType<Button>().Where(b=>b.Tag is Bitmap).ToArray();
                    Check(tiles.Length==11 && tiles.All(b=>panel.ClientRectangle.Contains(b.Bounds)
                        && !panel.Controls.Cast<Control>().Any(c=>c!=b && c.Bounds.IntersectsWith(b.Bounds))),"gallery spacing "+name);
                }
                Snap(panel,name);
            }
        }
    }
    static void CheckUpgrade(Desk d,string temp){
        string report;
        Check(Desk.AlignmentResult(100,"98","102",out report),"alignment threshold");
        Check(!Desk.AlignmentResult(100,"103","100",out report) && !Desk.AlignmentResult(100,"","100",out report),"alignment rejects stretch and missing");
        Check(Desk.AlignmentResult(39.37008,"39.37","39.37",out report),"inch ruler");
        SheetSnap(d.AlignmentSheet(Room.Parse(new[]{"4","2.25","5","100","0","0","1000","1000","0","0"},0,0),new Rectangle(0,0,1920,1080),1,true),"alignment");
        SheetSnap(d.EnvironmentSheet(),"environment");
        SheetSnap(d.SceneGallery(0),"gallery");
        SheetSnap(d.SceneGallery(1),"gallery-morning");
        SheetSnap(d.SceneGallery(2),"gallery-night");
        SheetSnap(d.SupportSheet(),"tools");
        SheetSnap(d.TourSheet(),"tour");
        Check(!d.Report().Contains(temp) && d.Report().Contains("Main display"),"offline diagnostics");
        Check(Releases.Compare("v0.12.1").Contains("available") && Releases.Compare("v0.12.0").Contains("Up to date") && Releases.Compare("junk").Contains("Unknown"),"release check");
        var live=d.live;
        d.volume=24;d.drifting=true;d.SavePreset("Rain room");
        Check(d.Star("Rain room"),"favourite enabled");
        d.CopyNamed("Rain room","Evening",false);
        bool collision=false;
        try{d.CopyNamed("Evening","Rain room",true);}catch(IOException){collision=true;}
        Check(collision,"rename cannot replace existing preset");
        d.CopyNamed("Evening","Evening copy",true);
        var folder=Path.Combine(Path.GetDirectoryName(temp),"presets");
            foreach(var location in new[]{Path.Combine(folder,"recovery"),Recovery.Folder(temp)})
                if(Directory.Exists(location))Directory.Delete(location,true);
        Check(!File.Exists(Path.Combine(folder,"p-Evening.txt")) && File.Exists(Path.Combine(folder,"p-Evening copy.txt")),"rename");
        d.SavePreset("Rain room");
        Check(File.ReadAllLines(Path.Combine(folder,"p-Rain room.txt"))[32]=="1","favourite survives save");
        var old=File.ReadAllLines(Path.Combine(folder,"p-Rain room.txt")).Take(30).ToArray();
        old[0]="SV8";old[26]="Legacy";
        File.WriteAllLines(Path.Combine(folder,"p-Legacy.txt"),old);
        d.CopyNamed("Legacy","Migrated",false);
        var upgraded=File.ReadAllLines(Path.Combine(folder,"p-Migrated.txt"));
        Check(upgraded[0]=="SV9" && upgraded[25]==old[25] && upgraded[29]==old[29] && upgraded.Skip(30).SequenceEqual(new[]{"0","0","0"}),"SV8 weather migration");
        SheetSnap(d.Library(),"library");
        Check(d.live==live,"library private");
        d.volume=0;d.drifting=false;d.LoadPreset("Evening copy");
        Check(d.draft.Frame.Volume==24 && d.draft.Frame.ChangingLight,"environment saved");
        var bytes=BackgroundSound.Wave(d.draft.Frame);
        Check(bytes.Length==44+12*22050*2 && BitConverter.ToInt32(bytes,0)==0x46464952 && bytes.Skip(44).Any(b=>b!=0),"offline ambience");
        Check(Atmosphere.Shade(d.draft.Frame,0)!=Atmosphere.Shade(d.draft.Frame,4),"lighting moves");
        d.motion.SelectedIndex=2;Check(!d.draft.Frame.Moving,"still freezes clouds");d.motion.SelectedIndex=1;
        var path=temp+".spectre";
        try{
            d.ExportPreset("Rain room",path);
            Check(d.ImportPreset(path)=="Rain room (2)","non-destructive import");
            File.WriteAllText(path,"damaged");
            bool blocked=false;
            try{d.ImportPreset(path);}catch(InvalidDataException){blocked=true;}
            Check(blocked && d.live==live,"reject damaged archive");
        }finally{File.Delete(path);}
        bool gpu=WeatherVisual.Available;
        string score=Desk.Benchmark(gpu,new Size(1920,1080));
        d.performance=score;SheetSnap(d.EnvironmentSheet(),"environment-result");
        Check(score.Contains("ms/frame"),"startup test");
        using(var b=new Bitmap(640,360,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)){
            using(var g=Graphics.FromImage(b))Projection.Paint(g,b.Size,d.draft.Frame,false,0,1,null,false);
            var visual=new WeatherVisual(b,d.draft.Frame,new Rectangle(0,0,640,360),0,1);
            var output=new byte[2][];
            for(int i=0;i<2;i++){
                visual.Time=i;visual.InvalidateVisual();
                visual.Measure(new System.Windows.Size(640,360));visual.Arrange(new System.Windows.Rect(0,0,640,360));visual.UpdateLayout();
                var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(640,360,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                bitmap.Render(visual);output[i]=new byte[640*360*4];bitmap.CopyPixels(output[i],2560,0);
                var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
                encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
                using(var f=File.Create("build/composite"+i+".png"))encoder.Save(f);
            }
            Check(!output[0].SequenceEqual(output[1]),"retained weather moves");
        }
        using(var view=new Canvas{Size=new Size(640,360),AllowHardware=true,Frame=d.draft.Frame})
        using(var target=new Bitmap(640,360)){
            view.CreateControl();view.DrawToBitmap(target,view.ClientRectangle);
            File.WriteAllText("build/benchmark.txt",score+"\nHardware tier "+(System.Windows.Media.RenderCapability.Tier>>16)+" / host "+view.Composited);
            Check(view.Composited==gpu,"graphics host or fallback");
            view.Advance(1);view.Frame=null;Check(!view.Composited,"blank releases hardware layer");
        }
        d.LoadPreset("Hall A");
    }
    static void CheckTransfer(Desk d,string temp){
        var folder=Path.Combine(Path.GetDirectoryName(temp),"second");
        var path=temp+".spectre";
        try{
            d.SavePreset("Image");d.ExportPreset("Image",path);
            using(var next=new Desk(true,Path.Combine(folder,"test.txt"))){
                next.ImportPreset(path);next.LoadPreset("Image");
                var r=next.draft.Frame;
                Check(r.Fixture==5 && r.Artwork.GetPixel(5,5).ToArgb()==Color.Orange.ToArgb() && r.ObjectH==700 && next.live==null,"portable picture");
            }
        }finally{
            File.Delete(path);
            if(Directory.Exists(folder)){
                foreach(string child in Directory.GetDirectories(folder)){
                    foreach(string f in Directory.GetFiles(child))File.Delete(f);
                    Directory.Delete(child);
                }
                foreach(string f in Directory.GetFiles(folder))File.Delete(f);
                Directory.Delete(folder);
            }
        }
    }
    static void WeatherCost(Desk d){
        using(var view=new Canvas{Size=new Size(1920,1080)})
        using(var frame=new Bitmap(1920,1080)){
            view.CreateControl();
            foreach(int mode in new[]{1,0}){
                d.motion.SelectedIndex=mode;view.Frame=d.draft.Frame;
                view.DrawToBitmap(frame,view.ClientRectangle);
                int builds=view.Builds;
                var timer=System.Diagnostics.Stopwatch.StartNew();
                for(int i=1;i<=16;i++){
                    view.Time=i*.1;view.DrawToBitmap(frame,view.ClientRectangle);
                    if(i==1)frame.Save("build/rain-"+mode+".png",ImageFormat.Png);
                    if(i==1)timer.Restart();
                }
                timer.Stop();
                Check(view.Builds==builds && view.Frame.Moving,"weather cache reuse "+mode);
                view.Preview=!view.Preview;
                view.DrawToBitmap(frame,view.ClientRectangle);
                Check(view.Builds==builds+1,"rebuild weather on fullscreen switch "+mode);
                File.AppendAllText("build/cost.txt",(mode==0?"Eco":"Full")+" 1080p mixed weather ms/frame "+(timer.Elapsed.TotalMilliseconds/15).ToString("0.00")+Environment.NewLine);
            }
        }
    }
    static void LargeDisplay(Room r,string file){
        const int w=7680,h=4320;
        using(var src=new Bitmap(w,h)){
            using(var g=Graphics.FromImage(src))g.Clear(Color.DarkGreen);
            for(int x=w/2-16;x<w/2+16;x++)src.SetPixel(x,101,x%2==0?Color.Black:Color.White);
            src.Save(file,ImageFormat.Png);
        }
        try{
            using(var photo=Scenery.ReadPhoto(file)){
                r.Local=photo;r.Pattern=11;r.Visible=false;
                foreach(int count in new[]{1,2}){
                    using(var frame=new Bitmap(w/count,h))
                    using(var g=Graphics.FromImage(frame)){
                        for(int tile=0;tile<count;tile++){
                            Projection.Paint(g,frame.Size,r,false,tile,count);
                            for(int x=w/2-16;x<w/2+16;x++){
                                if(x/(w/count)!=tile)continue;
                                if(frame.GetPixel(x%(w/count),101)!=photo.GetPixel(x,101))throw new Exception("Native pixel mismatch");
                            }
                            Check(frame.GetPixel(0,0).ToArgb()==Color.DarkGreen.ToArgb(),"8K pixel edges");
                        }
                    }
                }
            }
        }finally{File.Delete(file);}
        r.Local=null;r.Visible=true;r.Pattern=9;
        foreach(int width in new[]{3840,7680}){
            using(var b=new Bitmap(width,width*9/16))
            using(var g=Graphics.FromImage(b)){
                Projection.Paint(g,b.Size,r,false,0,1);
                int pixels=0;
                for(int x=0;x<width;x++)if(b.GetPixel(x,b.Height/2).ToArgb()==Projection.Mint.ToArgb())pixels++;
                Check(Math.Abs(pixels-r.Bounds(width,b.Height).Width)<=1,"native figure width");
                var area=new Rectangle(width/2-200,b.Height/2-120,400,240);
                using(var crop=b.Clone(area,b.PixelFormat))crop.Save("build/detail"+width+".png",ImageFormat.Png);
            }
        }
    }
    public static int Run(){
        Directory.SetCurrentDirectory(AppDomain.CurrentDomain.BaseDirectory);
        Directory.CreateDirectory("build");
        string temp=Path.Combine(Path.GetTempPath(),"sv-"+Guid.NewGuid().ToString("N"),"test.txt");
        try{
            PerfChecks.Run();
            Check(Desk.Adapt(1,"Eco suggested",true)==0 && Desk.Adapt(0,"Still suggested",true)==2 &&
                Desk.Adapt(1,"Still suggested",false)==1 && Desk.Adapt(2,"Full motion suggested",true)==2,"automatic effects limits");
            RecoveryChecks.Run(Path.Combine(Path.GetDirectoryName(temp),"isolated","history.txt"));
            Directory.Delete(Path.Combine(Path.GetDirectoryName(temp),"isolated"));
            var size=Room.Diagonal(100,16,9,true);
            Check(Close(size[0],2.2138)&&Close(size[1],1.24526),"inches");
            Check(Close(Room.Diagonal(254,16,9,false)[0],size[0]),"cm");
            Invalid(()=>Room.Diagonal(0,16,9,true));Invalid(()=>Room.Diagonal(100,0,9,true));
            foreach(var name in new[]{"indoor","urban","outdoor","atrium","rainforest","waterfront","heritage","garden","courtyard","civic","coastal"}){
                foreach(string suffix in new[]{"-uhd.jpg","-morning.jpg","-night.jpg"})
                using(var stream=typeof(Room).Assembly.GetManifestResourceStream(name+suffix))
                using(var image=Image.FromStream(stream))
                    Check(image.Size==new Size(5376,3024),"native source "+name);
            }
            // Exercise each embedded variant through the normal projection and cache.
            foreach(int scene in new[]{9,8,10,17,18,19,20,21,22,23,24}){
                var room=Room.Parse(new[]{"4","2.25","5","100","0","0","455","1145","0","0"},scene,6);
                room.Arrange(new[]{"4","0","1","0.45","0","0","0"});
                room.Visible=false;
                using(var bmp=new Bitmap(1280,720))
                using(var g=Graphics.FromImage(bmp)){
                    var samples=new List<string>();
                    foreach(int period in new[]{0,1,2,0}){
                        room.Light=period;
                        Projection.Paint(g,bmp.Size,room,false,0,1);
                        samples.Add(string.Join(",",Enumerable.Range(1,9).Select(j=>bmp.GetPixel(128*j,72*j).ToArgb())));
                        if(samples.Count<=3)bmp.Save("build/lighting-"+scene+"-"+period+".png",ImageFormat.Png);
                    }
                    Check(samples.Distinct().Count()==3 && samples[0]==samples[3],"lighting cache "+scene);
                    if(scene==9){
                        room.Visible=true;
                        using(var art=new Bitmap(64,128)){
                            using(var ink=Graphics.FromImage(art))ink.Clear(Color.White);
                            room.Artwork=art;
                            var box=room.Bounds(bmp.Width,bmp.Height);
                            foreach(int period in new[]{1,2,0}){
                                room.Light=period;
                                Projection.Paint(g,bmp.Size,room,false,0,1);
                                var c=bmp.GetPixel((int)(box.Left+box.Width/2),(int)(box.Top+box.Height/2));
                                Check(period==1?c.R>c.B:period==2?c.B>c.R:c.R==255 && c.B==255,"stock lighting "+period);
                            }
                            room.Fixture=5;room.Light=2;
                            Projection.Paint(g,bmp.Size,room,false,0,1);
                            Check(bmp.GetPixel((int)(box.Left+box.Width/2),(int)(box.Top+box.Height/2)).R==255,"custom artwork keeps colour");
                        }
                    }
                }
            }
            foreach(int scene in new[]{9,8,10,17,18,19,20,21,22,23,24}){
                var room=Room.Parse(new[]{"4","2.25","2.94","100","0","0","455","1145","0","0"},scene,6);
                room.Arrange(new[]{"4","0","1","0.45","0","0","0"});
                room.Artwork=Desk.SheetFigure(0);
                room.Framing=3;
                if(scene==9)Check(AdaptiveScene.Frame(room,3840,2160).Width<3000,"original inset reproduced");
                var before=room.Bounds(3840,2160);
                room.Framing=0;
                Check(before==room.Bounds(3840,2160),"fill preserves scale");
                using(var bmp=new Bitmap(3840,2160))
                using(var g=Graphics.FromImage(bmp)){
                    Projection.Paint(g,bmp.Size,room,false,0,1);
                    Check(Photography.LoadedWidth>=3840,"UHD decode "+scene);
                    foreach(int x in new[]{1,3838})foreach(int y in new[]{1,2158})
                        Check(bmp.GetPixel(x,y).ToArgb()!=Projection.Ink.ToArgb(),"UHD edge "+scene);
                    if(scene==9)bmp.Save("build/fullscreen.png",ImageFormat.Png);
                }
                foreach(int mode in new[]{0,1,2})foreach(double height in new[]{2.25,3.0,1.8}){
                    room.Framing=mode;room.Height=height;room.X=.1;room.Y=-.06;
                    var crop=AdaptiveScene.Frame(room,3840,2160);
                    Check(crop.Left<=.01 && crop.Top<=.01 && crop.Right>=3839.99 && crop.Bottom>=2159.99,"off-axis cover "+scene);
                }
            }
            var cameraRows=new List<string>();
            foreach(int scene in new[]{8,9,10,17,18,19,20,21,22,23,24}){
                foreach(int distance in new[]{25,100,200,300}){
                    var r=Room.Parse(new[]{"4","2.25","5",distance.ToString(),"0","0","455","1145","0","0"},scene,6);
                    r.Arrange(new[]{"4","0","1","0.45","0","0","0"});
                    var b=r.Bounds(3840,2160);
                    foreach(var pose in new[]{new[]{5.0,0,0},new[]{6.25,.18,.09},new[]{4.8,-.14,-.08}}){
                        var testRoom=(Room)Room.Parse(new[]{"4","2.25","5",distance.ToString(),"0","0","455","1145","0","0"},scene,6);
                        testRoom.Eye=pose[0];testRoom.X=pose[1];testRoom.Y=pose[2];
                        testRoom.Arrange(new[]{"4","0","1","0.45","0","0","0"});
                        var box=testRoom.Bounds(3840,2160);var rect=AdaptiveScene.Frame(testRoom,3840,2160);
                        cameraRows.Add(string.Join(",",new double[]{scene,distance,pose[0],pose[1],pose[2],box.Left,box.Top,box.Width,box.Height,rect.X,rect.Y,rect.Width,rect.Height}.Select(k=>k.ToString("R",System.Globalization.CultureInfo.InvariantCulture))));
                        Check(Math.Abs(rect.Top+rect.Height*testRoom.Camera.Horizon-2160*(.5-testRoom.Y/2.25))<.002 &&
                            Math.Abs(rect.Left+rect.Width*.5-3840*(.5+testRoom.X/4))<.002,"vanishing point "+scene);
                    }
                    double focal=3840*5.0/4;
                    Check(Math.Abs(b.Height-1.145*focal/distance)<.001 &&
                        Math.Abs(b.Bottom-(1080+r.Camera.Elevation*focal/distance))<.001 &&
                        Math.Abs(AdaptiveScene.Zoom(r)*r.Camera.Lens*3840/36-focal)<.001,
                        "camera and ground projection "+scene+" at "+distance);
                    if(scene==9 && distance==100)Check(Math.Abs(b.Left+b.Width/2-1632)<.001 &&
                        Math.Abs(b.Bottom-1155.84)<.001,"100 m Blender reference");
                    r.Weather=1;r.RainIntensity=50;
                    Check(r.HasWeather==(scene==9 || scene==10 || scene==19 || scene==20 || scene==22 || scene==23),"weather exposure "+scene);
                }
            }
            File.WriteAllLines("build/camera.csv",cameraRows);
            foreach(double height in new[]{2.25,3.0}){
                var r=new Room{Width=4,Height=height,Eye=5,Pattern=8};
                Check(Math.Abs(AdaptiveScene.Zoom(r)*r.Camera.Lens*Math.Max(r.Width,r.Height*16/9)/36-5)<.001,
                    "lens cover for height "+height);
            }
            using(var demo=new Desk(true,temp+".demo")){
                demo.ClientSize=new Size(1366,768);demo.ResetScene();demo.SetSimple(true);demo.FitView();
                demo.body.Parent=null;demo.body.CreateControl();
                demo.periods[1].PerformClick();
                Check(demo.draft.Frame.Light==1 && demo.live==null,"morning private");
                Snap(demo.body,"console");
                demo.ClientSize=new Size(814,608);demo.FitView();demo.ApplyScene(3,2);
                Check(demo.periods[2].BackColor==UI.Pale && demo.periods[2].Right<=demo.periods[2].Parent.Width,"compact night");
                Snap(demo.body,"console-small");demo.SetSimple(false);demo.Go(0);Snap(demo.body,"advanced");demo.body.Dispose();
            }
            using(var easy=new Desk(true,temp+".guided")){
                easy.ConfirmGrid();Check(easy.RoomChecked,"grid saved");
                Check(easy.BeginAlignment() && !easy.RoomChecked && !File.Exists(temp+".guided.display"),"new alignment clears previous confirmation");
                easy.ConfirmGrid();
                string path=temp+".guided.spectre";
                easy.ExportRoom(path);
                easy.values[2].Text="7.5";
                Check(!easy.RoomChecked,"viewing change requires check");
                easy.ImportRoom(path);
                Check(!easy.RoomChecked && easy.values[2].Text!="7.5","import resets grid");
                File.WriteAllText(path,"SPECTRE-ROOM-1\\ninvalid\\n0\\n0");
                var snapshot=easy.draft.Frame;
                Invalid(()=>easy.ImportRoom(path));
                Check(snapshot==easy.draft.Frame,"invalid import atomic");
                easy.countBox.Text="3";easy.ResetScene();
                Check(easy.draft.Frame.Count==1 && Close(snapshot.Width,easy.draft.Frame.Width),"reset preserves calibration");
                easy.ConfirmGrid();easy.Save();
                if(Screen.AllScreens.Length<=2){
                    easy.StartQuick(false);
                    Check(easy.outputs.Single().Surface.Preview,"F5 preview");
                    easy.QuickFullscreen();
                    Check(!easy.outputs.Single().Surface.Preview && easy.outputs[0].Bounds==easy.AutoDisplay(),"F11 from preview");
                    easy.QuickFullscreen();Check(easy.live==null,"F11 return");
                }
                easy.StartQuick();
                if(Screen.AllScreens.Length<=2)Check(!easy.outputs.Single().Surface.Preview && easy.outputs[0].Surface.ClientSize==easy.AutoDisplay().Size,"Quick fullscreen");
                easy.ResetRoutes();
                Check(easy.Simple && easy.live==null && !easy.RoomChecked,"HDMI reset");
                foreach(int pattern in new[]{9,10,8,17,18,19,20,21,22,23,24})foreach(int distance in new[]{25,100,200,300})foreach(int figures in new[]{1,3,8}){
                    easy.mode.SelectedIndex=pattern;easy.values[3].Text=distance.ToString();easy.countBox.Text=figures.ToString();
                    var room=easy.draft.Frame;
                    Check(room!=null && room.Count==figures && Enumerable.Range(0,figures).All(i=>{
                        var b=room.Bounds(1,1,i);
                        return b.Left>=0 && b.Right<=1 && b.Top>=0 && Math.Abs(b.Bottom-room.GroundLine)<.0001;
                    }),"auto layout "+pattern+" "+distance+" "+figures);
                }
                foreach(var size2 in new[]{new Size(1366,768),new Size(1920,1080),new Size(3840,2160)}){
                    using(var output=new Output(false,0,1))
                    {
                        var handle=output.Handle;
                        Check(output.FitPixels(new Rectangle(Point.Empty,size2)),"fullscreen pixels "+size2+" actual "+output.Bounds+" panel "+output.Surface.ClientSize);
                    }
                    easy.mode.SelectedIndex=0;
                    using(var bmp=new Bitmap(size2.Width,size2.Height)){
                        using(var graphics=Graphics.FromImage(bmp))Projection.Paint(graphics,size2,easy.draft.Frame,false,0,1);
                        Check(Enumerable.Range(0,128).All(k=>bmp.GetPixel(size2.Width-144+k,24).R==(k%2==0?255:0)),"pixel grid "+size2);
                    }
                }
            }
            using(var reopened=new Desk(true,temp+".guided"))Check(reopened.RoomChecked && reopened.live==null,"private restart");
            using(var d=new Desk(true,temp)){
                Check(d.draft.Frame.Artwork!=null && d.fixture.SelectedIndex==6,"art default");
                Check(d.Simple && d.live==null && !d.RoomChecked,"guided start stays private");
                d.FitView();d.SetSimple(false);
                var originalRow=d.draft.Frame;
                float distant=AdaptiveScene.Zoom(originalRow);
                d.values[3].Text="25";
                float close=AdaptiveScene.Zoom(d.draft.Frame);
                Check(close==distant && close==1.25f,"fixed camera across distances");
                d.countBox.Text="6";
                Check(AdaptiveScene.Zoom(d.draft.Frame)==close,"fixed camera across counts");
                var rightmost=d.draft.Frame.Bounds(1366,768,5);
                d.framing.SelectedIndex=2;
                Check(d.draft.Frame.Bounds(1366,768,5)==rightmost,"camera preserves calibrated bounds");
                d.framing.SelectedIndex=3;d.SavePreset("Optical");d.framing.SelectedIndex=0;d.LoadPreset("Optical");
                Check(d.draft.Frame.Framing==3,"eye aligned preset");d.framing.SelectedIndex=2;
                d.SavePreset("Camera");d.framing.SelectedIndex=1;d.LoadPreset("Camera");
                Check(d.draft.Frame.Framing==2 && d.draft.Frame.Count==6,"recall camera");
                d.Save();
                var v6=File.ReadAllLines(temp).Take(28).ToArray();v6[0]="SV6";File.WriteAllLines(temp,v6);
                d.LoadRoom();Check(d.framing.SelectedIndex==0 && d.draft.Frame.Count==6,"SV6 auto camera");
                d.countBox.Text="1";d.values[3].Text="100";
                for(int i=6;i<=10;i++){
                    d.fixture.SelectedIndex=i;Check(d.draft.Frame.Artwork!=null && d.draft.Frame.Artwork.Height>=500,"redraw "+i);
                    Check(d.draft.Frame.ObjectW==new[]{455,455,325,255,655}[i-6] &&
                          d.draft.Frame.ObjectH==new[]{1145,560,405,285,560}[i-6],"reference dimensions "+i);
                }
                d.fixture.SelectedIndex=1;
                Check((d.fixture.HiddenIndex==4)==(Images.Reference==null),"unavailable reference hidden");
                var odd=Desk.Guide.FromLine(50,new Size(1001,600),1);
                Check(Close(odd[0],1.001) && Close(odd[1],.6),"odd output pixels");
                var spanSize=Desk.Guide.FromLine(150,new Size(1920,1080),2);
                Check(Close(spanSize[0],6) && Close(spanSize[1],1.6875),"span calibration");
                Invalid(()=>Desk.Guide.FromLine(0,new Size(800,600),1));
                using(var single=new Desk.Guide(d,true)){
                    single.measured.Text="120";single.Advance();
                    Check(single.method.SelectedIndex==2,"require measured display");
                    single.ProjectLine();single.measured.Text="120";single.Advance();
                    Check(single.method.SelectedIndex==0 && Close(double.Parse(single.width.Text,System.Globalization.CultureInfo.InvariantCulture),2.4) && d.values[0].Text=="4","editable private line result");
                    single.width.Text="3";single.Advance();
                    Check(d.values[0].Text=="3","manual override");
                    d.values[0].Text="4";d.values[1].Text="2.25";
                }
                Check(d.Icon!=null && d.Text.StartsWith("SPECTRE"),"desktop identity");
                var primary=new Rectangle(0,0,1920,1080);
                var external=new Rectangle(-1600,-100,1600,900);
                Check(Desk.FullBounds(primary,new Rectangle[0])==primary,"single display fallback");
                Check(Desk.FullBounds(primary,new[]{primary,external})==external,"extended display including negative origin");
                d.Present();
                var initial=d.live;
                int[] scenes={9,10,8,17,18,19,20,21,22,23,24,14,15,16};
                for(int i=0;i<Desk.Scenes.Length;i++){
                    d.ApplyScene(i);
                    var scene=d.draft.Frame;
                    Check(scene.Visible==(i<11) && scene.Pattern==scenes[i] && scene.Eye==initial.Eye && scene.Width==initial.Width &&
                          scene.Range==initial.Range && scene.ObjectH==initial.ObjectH && d.live==initial,"private local scene "+i);
                }
                Check(d.draft.Frame.Light==2,"night preset");
                d.ApplyScene(0,2);
                d.weather.SelectedIndex=1;
                d.ApplyScene(0,1);
                Check(d.draft.Frame.Light==1 && d.draft.Frame.Weather==1 && initial==d.live,"preview time retains weather");
                d.ApplyScene(0);
                Check(initial.Artwork!=null && initial.ObjectW==455 && initial.ObjectH==1145,"UK 11 embedded");
                d.fixture.SelectedIndex=2;
                Check(d.draft.Frame.Artwork!=null && d.draft.Frame.ObjectW==455 && d.draft.Frame.ObjectH==560,"UK 12 embedded");
                d.Stop();
                d.fixture.SelectedIndex=0;d.mode.SelectedIndex=9;d.Present();
                Check(!d.Visible && d.outputs.Count==1 && !d.outputs[0].Visible && d.outputs[0].Surface.Preview,"hidden windows");
                Directory.CreateDirectory(Path.GetDirectoryName(temp));
                LargeDisplay(d.RefreshDraft(),Path.ChangeExtension(temp,"png"));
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
                d.fixture.SelectedIndex=2;Check(Close(d.draft.Frame.WallH,.028),"UK12");
                d.fixture.SelectedIndex=0;d.mode.SelectedIndex=7;d.showObject.Checked=false;
                d.ClientSize=new Size(940,650);d.FitView();
                var previous=d.live;
                using(var guide=new Desk.Guide(d,false)){
                    guide.Blank();Check(d.dark && d.outputs[0].Surface.Frame==null,"blank during setup");
                    guide.Blank();Check(!d.dark && d.outputs[0].Surface.Frame==previous,"restore during setup");
                    guide.method.SelectedIndex=1;guide.diagonal.Text="100";guide.ratio.Text="16:9";guide.Advance();
                    Check(guide.step==1 && d.values[0].Text=="4","wizard private");
                    guide.distance.Text="-5";guide.Advance();Check(guide.step==1,"invalid distance");
                    guide.distance.Text="3";guide.Advance();guide.number.Text="2";guide.spacing.SelectedIndex=2;
                    guide.gap.Text="4";guide.Advance();Check(guide.step==2,"reject oversized row");
                    guide.gap.Text="0.8";guide.Advance();Check(guide.step==3,"ready for review");
                    guide.MoveTo(2);Check(guide.gap.Text=="0.8","guide back");
                    guide.Advance();
                    Check(guide.sample.Frame.Count==2 && Close(guide.sample.Frame.Centres[1]-guide.sample.Frame.Centres[0],1.25),"review diagram");
                    guide.Advance();
                    Check(d.live==previous && d.draft.Frame.Count==2 && Close(d.draft.Frame.Width,2.2138),"wizard commits draft only");
                }
                using(var guide=new Desk.Guide(d,false)){
                    guide.width.Text="9";guide.Advance();
                    guide.sheet.Parent=null;guide.sheet.CreateControl();
                    guide.MoveTo(0);Snap(guide.sheet,"guide");guide.method.SelectedIndex=2;Snap(guide.sheet,"line");guide.method.SelectedIndex=0;guide.Advance();guide.Advance();Snap(guide.sheet,"spacing");
                    guide.Advance();Snap(guide.sheet,"review");
                    guide.sheet.Dispose();
                }
                Check(Close(d.draft.Frame.Width,2.2138),"cancel keeps settings");
                d.LoadRoom();d.mode.SelectedIndex=9;d.showObject.Checked=false;
                d.Go(0);
                d.body.Parent=null;
                d.body.CreateControl();d.SetSimple(true);Snap(d.body,"quick");d.SetSimple(false);
                d.showObject.Checked=true;
                d.mode.SelectedIndex=15;d.fixture.SelectedIndex=Images.Reference==null?1:4;
                Snap(d.body,"desk");
                d.fixture.SelectedIndex=0;d.mode.SelectedIndex=9;
                d.ClientSize=new Size(814,608);d.FitView();
                Check(d.body.Height==608 && d.body.Width==814,"compact footprint");
                d.fixture.SelectedIndex=6;d.Go(3);Snap(d.body,"figures");d.fixture.SelectedIndex=0;d.Go(2);Snap(d.body,"compact");d.Go(0);
                d.ClientSize=new Size(940,650);d.FitView();
                Check(d.mode.Visible && !d.values[0].Visible,"scene focus");
                d.Go(2);Snap(d.body,"screen");Check(d.values[0].Visible && !d.mode.Visible && d.live==previous,"screen focus");
                d.Go(0);
                d.Present();d.SwitchPanel();d.countBox.Text="3";d.spacingMode.SelectedIndex=2;
                d.widthsBox.Text="0.4 0.5 0.6";d.gapsBox.Text="0.8 1.2";
                d.anchorMode.SelectedIndex=1;d.floorBox.Text="0.3";d.heightBox.Text="1.0 1.2 1.0";
                d.values[3].Text="25";d.mode.SelectedIndex=10;
                Check(!d.values[0].Visible && d.gapsBox.Visible,"only layout controls");
                Snap(d.body,"layout");
                var positions=d.draft.Frame;
                d.measureMode.SelectedIndex=1;
                Check(d.values[0].Text=="157.4803" && d.widthsBox.Text.StartsWith("15.748") && d.draft.Frame.Tops.SequenceEqual(positions.Tops),"inch layout");
                d.measureMode.SelectedIndex=0;
                Check(d.widthsBox.Text=="0.4 0.5 0.6" && d.draft.Frame.Centres.SequenceEqual(positions.Centres),"exact roundtrip");
                foreach(int scene in new[]{8,9,10,17,18,19,20,21,22,23,24}){
                    d.mode.SelectedIndex=scene;
                    var colours=new HashSet<Color>();
                    for(int t=0;t<3;t++){
                        d.light.SelectedIndex=t;
                        var room=d.draft.Frame;
                        using(var bmp=new Bitmap(800,450))
                        using(var g=Graphics.FromImage(bmp)){
                            Projection.Paint(g,bmp.Size,room,false,0,1);
                            colours.Add(bmp.GetPixel(50,50));
                            for(int j=0;j<3;j++){
                                var b=positions.Bounds(800,450,j);
                                Check(room.Bounds(800,450,j)==b && bmp.GetPixel((int)(b.Left+b.Width/2),(int)(b.Top+b.Height/2)).ToArgb()==Projection.Mint.ToArgb(),"scene alignment");
                            }
                            if(scene==8 && t==2 || scene==9 && t==1)bmp.Save("build/"+(scene==8?"night":"morning")+".png",ImageFormat.Png);
                        }
                    }
                    Check(colours.Count==3,"time of day");
                }
                d.light.SelectedIndex=0;
                d.LoadRoom();d.SwitchPanel();d.mode.SelectedIndex=7;d.showObject.Checked=false;
                Check(d.mode.Visible && !d.gapsBox.Visible,"only scene controls");
                d.Toggle();d.Go(1);d.Go(0);d.Full();
                Check(d.dark && d.outputs[0].Surface.Frame==null,"fullscreen preserves blank");
                d.Full();d.Toggle();
                d.Full();Check(d.fullscreen && !d.outputs[0].Surface.Preview && d.outputs[0].Bounds==d.AutoDisplay(),"fullscreen");
                d.Full();Check(!d.fullscreen && d.outputs[0].Surface.Preview,"window restored");
                var o=d.outputs[0];o.Surface.Size=new Size(800,450);
                foreach(int view in new[]{0,1,2,3,7,8,9,10,17,18,19,20,21,22,23,24,14,15,16}){
                    d.mode.SelectedIndex=view;d.Present();
                    Check(d.live.Pattern==view,"view "+view);
                    if(Room.PhotoOnly(view))Check(!d.live.Visible && !d.showObject.Enabled,"photo only "+view);
                    o.Surface.Size=new Size(800,450);Snap(o.Surface,"view"+view);
                }
                foreach(int retired in new[]{4,5,6,12,13})Check(Room.Names[retired].Length==0,"removed "+retired);
                foreach(int sceneId in new[]{9,10,8,17,18,19,20,21,22,23,24}){
                    var simulated=Room.Parse(new[]{"4","2.25","5","25","0","0","450","1100","0","0"},sceneId,6);
                    var lanes=new[]{"3","0","1","0.45","0","0","0"};
                    var nearBox=simulated.Arrange(lanes).Bounds(800,450);
                    simulated.Range=200;
                    var farBox=simulated.Arrange(lanes).Bounds(800,450);
                    Check(farBox.Left>nearBox.Left && farBox.Bottom<nearBox.Bottom,"automatic perspective "+sceneId);
                }
                float span=1000,baseY=450;
                for(int depthIndex=1;depthIndex<=3;depthIndex++){
                    var fields=new[]{"4","2.25","5","100","0","0","450","1100","0","0"};
                    fields[3]=(depthIndex*100).ToString();
                    var test=Room.Parse(fields,9,6).Arrange(new[]{"3","0","1","0.45","0","0","0"});
                    RectangleF left=test.Bounds(800,450),right=test.Bounds(800,450,2);
                    Check(test.DepthRow==depthIndex && right.Left-left.Left<span && left.Bottom<baseY,"outdoor row "+depthIndex);
                    span=right.Left-left.Left;baseY=left.Bottom;
                }
                d.mode.SelectedIndex=9;
                using(var all=new Bitmap(800,450))
                using(var half=new Bitmap(400,450)){
                    using(var g=Graphics.FromImage(all))Projection.Paint(g,all.Size,d.draft.Frame,false,0,1);
                    int maxError=0,changes=0;
                    for(int tile=0;tile<2;tile++){
                        using(var g=Graphics.FromImage(half))Projection.Paint(g,half.Size,d.draft.Frame,false,tile,2);
                        for(int x=0;x<400;x++)for(int y=0;y<450;y+=27)
                            {
                                var aPixel=all.GetPixel(tile*400+x,y);
                                var bPixel=half.GetPixel(x,y);
                                if(aPixel!=bPixel)changes++;
                                maxError=Math.Max(maxError,Math.Max(Math.Abs(aPixel.R-bPixel.R),Math.Max(Math.Abs(aPixel.G-bPixel.G),Math.Abs(aPixel.B-bPixel.B))));
                            }
                    }
                    // GDI+ rounds bicubic samples differently at tile clip boundaries.
                    Check(maxError<=1,"seam "+maxError+" changed "+changes);
                }
                d.fixture.SelectedIndex=4;
                if(Images.Reference!=null){
                    d.values[3].Text="10";d.showObject.Checked=true;d.Present();
                    Check(d.live.Fixture==4,"local only");Snap(o.Surface,"reference");
                }else Check(d.draft.Frame==null,"missing photo disabled");
                d.fixture.SelectedIndex=0;d.mode.SelectedIndex=8;
                using(var guide=new Desk.Guide(d,false)){
                    guide.roomUnits.SelectedIndex=1;guide.width.Text="160";guide.height.Text="90";guide.Advance();
                    guide.distance.Text="120";guide.Advance();guide.number.Text="2";
                    guide.spacing.SelectedIndex=2;guide.gap.Text="24";guide.shoulders.Text="16";guide.Advance();
                    Check(guide.step==3 && Close(guide.sample.Frame.Eye,3.048),"inch wizard");
                    guide.Advance();
                }
                Check(Close(d.draft.Frame.Width,4.064) && Close(d.draft.Frame.Centres[1]-d.draft.Frame.Centres[0],1.016),"inch gap");
                d.fixture.SelectedIndex=3;d.values[6].Text="18";d.values[7].Text="36";
                d.light.SelectedIndex=2;d.Save();d.measureMode.SelectedIndex=0;d.light.SelectedIndex=0;d.LoadRoom();
                Check(d.measureMode.SelectedIndex==1 && d.light.SelectedIndex==2 && Close(d.draft.Frame.ObjectW,457.2),"custom inches and lighting saved");
                var v2=File.ReadAllLines(temp).Take(21).ToArray();v2[0]="SV2";File.WriteAllLines(temp,v2);d.LoadRoom();
                Check(d.measureMode.SelectedIndex==0 && d.light.SelectedIndex==0 && Close(d.draft.Frame.ObjectH,914.4),"SV2 migration");
                d.mode.SelectedIndex=14;
                using(var display=new Bitmap(7680,4320))
                using(var gpu=Graphics.FromImage(display)){
                    Projection.Paint(gpu,display.Size,d.draft.Frame,false,0,1);
                    int decoded=Photography.LoadedWidth;
                    Check(decoded>=1024 && decoded<=8064 && display.GetPixel(9,15).A==255,"8K photograph output");
                    File.WriteAllText("build/photo-output.txt","7680 x 4320, Toa Payoh JPEG decoded width "+decoded);
                }
                var sourceSize=new Size(8064,6048);
                Check(Photography.Tier(sourceSize,900,500,4096)==1024 && Photography.Tier(sourceSize,1920,1080,4096)==2048,"preview tiers");
                Check(Photography.Tier(sourceSize,3840,2160,4096)==4096 && Photography.Tier(sourceSize,7680,4320,4096)==8064,"native tiers");
                Check(Photography.Tier(sourceSize,7680,4320,256)==4096 && Photography.Tier(sourceSize,7680,4320,850)==8064,"memory tiers");
                var sceneSize=new Size(5376,3024);
                foreach(ulong free in new ulong[]{192,200,256,512,1023,2048})
                    Check(Photography.Tier(sceneSize,3840,2160,free)>=3840,"UHD budget "+free);
                Check(Photography.Tier(sceneSize,3840,2160,128)==2048 && Photography.Tier(sceneSize,3840,2160,100)==1024,"low memory");
                d.mode.SelectedIndex=15;d.fixture.SelectedIndex=2;d.values[6].Text="480";d.values[7].Text="600";
                d.values[3].Text="20";d.showObject.Checked=true;
                d.Save();d.fixture.SelectedIndex=1;d.LoadRoom();
                Check(d.draft.Frame.Artwork.Width<d.draft.Frame.Artwork.Height && Close(d.draft.Frame.ObjectH,600),"chart size retained");
                Check(Close(d.draft.Frame.WallW,.48*3.048/20),"user figure scaling");
                var previousRect=d.draft.Frame.Bounds(1280,720);
                var results=new HashSet<Color>();
                for(int k=0;k<4;k++){
                    d.weather.SelectedIndex=k;
                    using(var pic=new Bitmap(1280,720))
                    using(var g=Graphics.FromImage(pic)){
                        Projection.Paint(g,pic.Size,d.draft.Frame,false,0,1);
                        Check(previousRect==d.draft.Frame.Bounds(1280,720),"weather placement");
                        results.Add(pic.GetPixel(212,111));
                        if(k==3)pic.Save("build/weather.png",ImageFormat.Png);
                    }
                }
                Check(results.Count>=3,"weather effects");
                d.Go(0);Snap(d.body,"motion");
                d.weather.SelectedIndex=2;
                Check(!d.draft.Frame.Moving && d.draft.Frame.HasWeather,"eco static fog");
                d.weather.SelectedIndex=3;Check(d.draft.Frame.Moving,"eco rain");
                File.WriteAllText("build/cost.txt","");
                WeatherCost(d);
                d.motion.SelectedIndex=2;d.SavePreset("No motion");d.motion.SelectedIndex=1;d.LoadPreset("No motion");
                Check(d.motion.SelectedIndex==2,"motion recall");
                d.motion.SelectedIndex=2;Check(!d.draft.Frame.Moving && d.draft.Frame.HasWeather,"still weather");
                d.motion.SelectedIndex=1;
                for(int effect=1;effect<=3;effect++){
                    d.weather.SelectedIndex=effect;
                    d.rain.Value=d.fog.Value=0;
                    Check(!d.draft.Frame.Moving,"zero intensity");
                    d.rain.Value=d.fog.Value=78;
                    using(var view=new Canvas{Size=new Size(640,360),Frame=d.draft.Frame})
                    using(var before=new Bitmap(640,360))
                    using(var after=new Bitmap(640,360)){
                        view.CreateControl();
                        view.Time=.25;view.DrawToBitmap(before,view.ClientRectangle);
                        view.Time=1.5;view.DrawToBitmap(after,view.ClientRectangle);
                        int changes=0;
                        for(int x=0;x<640;x+=7)for(int y=0;y<360;y+=7)
                            if(before.GetPixel(x,y)!=after.GetPixel(x,y))changes++;
                        Check(changes>20 && view.Builds==1 && view.Frame.Bounds(1280,720)==previousRect,"weather moves on fixed layer "+effect);
                    }
                }
                Check(Desk.FrameDelay(2000000,0,4)>=66 && Desk.FrameDelay(32000000,0,8)>=100 && Desk.FrameDelay(2000000,70,8)>=140,"weather throttling");
                Invalid(delegate{d.SavePreset("../escape");});
                var v4=File.ReadAllLines(temp).Take(25).ToArray();v4[0]="SV4";
                var v5=File.ReadAllLines(temp).Take(27).ToArray();v5[0]="SV5";
                File.WriteAllLines(temp,v5);
                using(var v5Desk=new Desk(true,temp))Check(v5Desk.motion.SelectedIndex==0,"legacy Eco default");
                File.WriteAllLines(temp,v4);
                using(var previousDesk=new Desk(true,temp))Check(previousDesk.rain.Value==55 && previousDesk.fog.Value==55 && Close(previousDesk.draft.Frame.Eye,3.048),"SV4 restart");
                var priorOutput=d.live;
                d.rain.Value=92;d.fog.Value=12;
                Snap(d.body,"mix");
                d.SavePreset("Hall A");
                var legacyMix=File.ReadAllLines(temp).Take(29).ToArray();legacyMix[0]="SV7";
                var oldFile=temp+".legacy";
                try{
                    File.WriteAllLines(oldFile,legacyMix);
                    using(var migrated=new Desk(true,oldFile))Check(migrated.rain.Value==92 && migrated.fog.Value==92,"legacy shared weather");
                }finally{File.Delete(oldFile);}
                using(var fresh=new Desk(true,temp))Check(fresh.rain.Value==92 && fresh.fog.Value==12,"restart after named save");
                Check(WeatherPixels(3,0,12).SequenceEqual(WeatherPixels(2,92,12)),"fog pixels only");
                Check(WeatherPixels(3,92,0).SequenceEqual(WeatherPixels(1,92,12)),"rain pixels only");
                Check(WeatherPixels(3,0,0).SequenceEqual(WeatherPixels(0,92,12)),"clear pixels");
                d.rain.Value=0;
                Check(d.draft.Frame.Rain==0 && d.draft.Frame.Fog==12 && d.draft.Frame.Moving,"full motion fog alone");
                d.motion.SelectedIndex=0;
                Check(!d.draft.Frame.Moving && d.draft.Frame.HasWeather,"eco fog without rain");
                d.fog.Value=0;d.rain.Value=65;
                Check(d.draft.Frame.Moving && d.draft.Frame.Fog==0,"combined rain without fog");
                d.weather.SelectedIndex=2;
                Check(!d.draft.Frame.HasWeather,"hidden rain inactive");
                d.weather.SelectedIndex=3;
                d.values[2].Text="4";d.SavePreset("Hall B");
                d.LoadPreset("Hall A");
                Check(d.draft.Frame.Rain==92 && d.draft.Frame.Fog==12,"independent preset levels");
                Check(Close(d.draft.Frame.Eye,3.048) && d.live==priorOutput,"private recall");
                d.values[2].Text="4.1";d.values[2].Text="";d.FlushResume();
                using(var restored=new Desk(true,temp)){
                    Check(Close(restored.draft.Frame.Eye,4.1) && restored.route.SelectedIndex==0 && restored.rain.Value==92 && restored.fog.Value==12 && restored.weather.SelectedIndex==3,"resume last valid setup");
                    restored.LoadPreset("Hall B");Check(Close(restored.draft.Frame.Eye,4),"second preset");
                    restored.LoadPreset("Hall A");Check(Close(restored.draft.Frame.Eye,3.048),"saved setup protected");
                }
                d.LoadPreset("Hall A");
                CheckUpgrade(d,temp);
                d.mode.SelectedIndex=8;Check(!d.weather.Enabled,"dry indoor");
                d.mode.SelectedIndex=14;d.Present();var applied=d.live;
                var input=Path.ChangeExtension(temp,"png");
                using(var image=new Bitmap(40,70)){
                    image.SetPixel(5,5,Color.Orange);
                    image.Save(input,ImageFormat.Png);
                }
                try{
                    d.ImportPicture(input);d.Present();
                    Check(d.draft.Frame==null && d.live==applied,"unsized art blocked");
                    d.values[6].Text="400";d.values[7].Text="700";
                    d.Save();d.fixture.SelectedIndex=0;d.fixture.SelectedIndex=5;
                    Check(d.draft.Frame!=null && Close(d.draft.Frame.ObjectW,400),"custom size survives selection");
                    d.weather.SelectedIndex=0;d.LoadRoom();
                    Check(d.draft.Frame.Fixture==5 && d.draft.Frame.Weather==3 && d.draft.Frame.Artwork.GetPixel(5,5).ToArgb()==Color.Orange.ToArgb() && d.draft.Frame.Artwork.GetPixel(0,0).A==0,"custom art saved with alpha");
                    Check(Close(d.draft.Frame.WallH,.7*3.048/20) && d.live==applied,"custom picture private and sized");
                    CheckTransfer(d,temp);
                }finally{
                    File.Delete(input);
                    string dir=Path.Combine(Path.GetDirectoryName(temp),"pictures");
                    if(Directory.Exists(dir)){
                        foreach(string art in Directory.GetFiles(dir,"*.img"))File.Delete(art);
                        Directory.Delete(dir);
                    }
                }
                d.Stop();
                if(Screen.AllScreens.Length>1){
                    var originalBounds=d.Bounds;
                    var overhang=Screen.PrimaryScreen.Bounds;
                    overhang.Inflate(8,8);d.Bounds=overhang;
                    var before=d.Bounds;
                    Check(d.PrepareDesk() && d.Bounds==before,"grid accepts primary resize border without moving desk");
                    d.Full();
                    Check(d.fullscreen && d.outputs.Count==1 && d.outputs[0].Bounds==d.AutoDisplay(),"maximized border auto fullscreen");
                    d.Stop();
                    d.Bounds=d.AutoDisplay();
                    Check(d.PrepareDesk() && Screen.FromRectangle(d.Bounds).Primary,"recover controls on external display");
                    d.Bounds=overhang;
                    d.route.SelectedIndex=1;d.Full();
                    d.Bounds=originalBounds;
                    Check(d.outputs.Count==1 && d.outputs[0].Bounds==d.AutoDisplay() && !d.outputs[0].Surface.Preview,"F11 explicit monitor");
                    d.Full();Check(d.live==null && d.outputs.Count==0,"F11 close external output");
                }
                d.ResetRoutes();d.body.Dispose();Check(d.live==null && d.outputs.Count==0 && d.route.SelectedIndex==0,"disconnect");
            }
            File.WriteAllText("build/checks.txt","PASS "+n+" checks. Hidden forms, no desktop input. Local reference: "+(Images.Reference!=null));
            return 0;
        }catch(Exception ex){File.WriteAllText("build/checks.txt","FAIL after "+n+" checks. "+ex);return 1;}
        finally{
            if(Directory.Exists(Path.GetDirectoryName(temp)))foreach(var f in Directory.GetFiles(Path.GetDirectoryName(temp),"test.txt.guided*"))File.Delete(f);
            var folder=Path.Combine(Path.GetDirectoryName(temp),"presets");
            foreach(var location in new[]{Path.Combine(folder,"recovery"),Recovery.Folder(temp)})
                if(Directory.Exists(location))Directory.Delete(location,true);
            if(Directory.Exists(folder)){
                foreach(var path in Directory.GetFiles(folder,"p-*.txt*"))File.Delete(path);
                Directory.Delete(folder);
            }
            if(File.Exists(temp))File.Delete(temp);if(File.Exists(temp+".bak"))File.Delete(temp+".bak");if(Directory.Exists(Path.GetDirectoryName(temp)))Directory.Delete(Path.GetDirectoryName(temp));}
    }
}
