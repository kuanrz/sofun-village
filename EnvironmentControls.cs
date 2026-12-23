using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Media;
using System.Windows.Forms;

static class WeatherPerformance {
    internal static string Recommend(double milliseconds,bool hardware){
        if(milliseconds>=80)return "Still";
        if(milliseconds>=33 || !hardware)return "Eco";
        return "Full motion";
    }
    internal static string Suggested(string text){
        foreach(string mode in new[]{"Full motion","Still","Eco"})
            if(text!=null && text.StartsWith(mode+" suggested",StringComparison.Ordinal))return mode;
        return "Eco";
    }
    internal static double MeasureSoftware(int width,int height){
        if(width<2 || height<2 || width>3840 || height>2160)throw new ArgumentOutOfRangeException();
        var room=new Room{Pattern=9,Weather=3,Motion=1,RainIntensity=100,FogIntensity=100};
        using(var bitmap=new Bitmap(width,height))
        using(var graphics=Graphics.FromImage(bitmap)){
            try{
                for(int i=0;i<2;i++)Atmosphere.Draw(graphics,room,width,height,i);
                var timer=Stopwatch.StartNew();
                for(int i=2;i<5;i++){
                    graphics.Clear(Color.DarkGray);
                    Atmosphere.Draw(graphics,room,width,height,i);
                    graphics.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
                }
                return timer.Elapsed.TotalMilliseconds/3;
            }finally{Atmosphere.ClearFog();}
        }
    }
}

public partial class Room {
    public int Volume;
    public bool CloudsMoving;
    public bool ChangingLight {get{return CloudsMoving && Motion!=2 && Pattern>=4 && !AdaptiveScene.Covered(Pattern);}}
}
static class BackgroundSound {
    // Local 12 s mono loop. Rain hiss, filtered gusts, crickets and soft indoor ventilation.
    internal static byte[] Wave(Room r){
        const int rate=22050,n=rate*12;
        using(var data=new MemoryStream())
        using(var w=new BinaryWriter(data)){
            w.Write(0x46464952);w.Write(36+2*n);w.Write(0x45564157);w.Write(0x20746d66);
            w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(2*rate);
            w.Write((short)2);w.Write((short)16);w.Write(0x61746164);w.Write(2*n);
            bool inside=AdaptiveScene.Covered(r.Pattern),night=r.Light==2 || r.Pattern==16;
            double rain=r.HasWeather?r.Rain*.01:0,low=0,mid=0,drop=0;
            var rand=new Random(383+r.Pattern);
            for(int i=0;i<n;i++){
                double t=i/(double)rate,phase=2*Math.PI*t;
                double white=2*rand.NextDouble()-1;
                low+=.025*(white-low);mid+=.34*(white-mid);
                double wind=low*(.75+.2*Math.Sin(phase/6)+.1*Math.Sin(phase/3));
                if(rand.NextDouble()<.006*rain)drop=.11;
                drop*=.985;
                double sound=inside?.5*low+.013*Math.Sin(phase*100):wind+rain*(.22*mid+.065*white)+drop*white;
                if(night && !inside)sound+=.024*Math.Sin(phase*3320)*Math.Pow(Math.Max(0,Math.Sin(phase*4)),4)*Math.Max(0,Math.Sin(phase*.5));
                double fade=Math.Min(1,Math.Min(i,n-1-i)/300.0);
                w.Write((short)(Math.Max(-1,Math.Min(1,sound))*fade*27000*r.Volume/100));
            }
            return data.ToArray();
        }
    }
}
public partial class Desk {
    internal int volume;
    internal bool drifting;
    SoundPlayer ambient;
    internal string performance="Measuring weather performance…";
    void Quiet(){
        if(ambient==null)return;
        var stream=ambient.Stream;
        ambient.Stop();ambient.Dispose();ambient=null;
        if(stream!=null)stream.Dispose();
    }
    void Sound(){
        Quiet();
        if(testing || dark || live==null || live.Volume==0 || live.Pattern<4)return;
        try{
            ambient=new SoundPlayer(new MemoryStream(BackgroundSound.Wave(live),false));
            ambient.PlayLooping();
        }catch(Exception){Quiet();notice.Text="Sound unavailable";}
    }
    internal static string Benchmark(bool gpu,Size size){
        int w=Math.Max(2,Math.Min(3840,size.Width)),h=Math.Max(2,Math.Min(2160,size.Height));
        double ms=WeatherPerformance.MeasureSoftware(w,h);
        string suggested=WeatherPerformance.Recommend(ms,gpu);
        return suggested+" suggested   ·   "+(gpu?"GPU eligible":"Software")+"\n"+w+" × "+h+" CPU test   ·   "+ms.ToString("0.0")+" ms/frame";
    }
    bool autoQuality=true;
    int testGeneration;
    internal static int Adapt(int requested,string score,bool automatic){
        if(!automatic || requested==2)return requested;
        string mode=WeatherPerformance.Suggested(score);
        if(mode=="Still")return 2;
        return mode=="Eco"?0:requested;
    }
    internal void RunBenchmark(bool repeat){
        string path=file+".performance";
        bool gpu=WeatherVisual.Available;
        int generation=++testGeneration;
        autoQuality=!File.Exists(file+".manual");
        var selected=routes[route.SelectedIndex];
        var size=selected.Length==0?AutoDisplay().Size:selected[0].Bounds.Size;
        string key="v3 "+size+" "+Environment.ProcessorCount+" "+gpu;
        try{
            if(!repeat && File.Exists(path)){
                var a=File.ReadAllLines(path);
                if(a.Length==3 && a[0]==key){performance=a[1]+"\n"+a[2];RefreshDraft();return;}
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        performance="Measuring weather performance…";
        System.Threading.Tasks.Task.Factory.StartNew(()=>Benchmark(gpu,size)).ContinueWith(job=>{
            if(IsDisposed || generation!=testGeneration)return;
            if(job.IsFaulted){performance="Test unavailable. Try Eco.";return;}
            performance=job.Result;RefreshDraft();
            try{WriteProfile(path,new[]{key,performance});}catch(IOException){}catch(UnauthorizedAccessException){}
        },System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
    }
    internal Form EnvironmentSheet(){
        var form=Sheet("Sound, lighting and performance",552,532);
        form.AutoScaleMode=AutoScaleMode.None;
        var banner=UI.Add(form,new Panel{BackColor=UI.Surface},0,0,552,72);
        UI.Text(banner,"Environment",24,4,300,41,23,true);
        UI.Text(banner,"Sound, light and rendering quality",25,41,349,23,14);
        UI.Text(form,"Ambient sound",24,87,330,30,17,true);
        var level=UI.Text(form,"",419,87,104,30,16,true);
        level.ForeColor=UI.Green;level.TextAlign=ContentAlignment.MiddleRight;
        var slider=UI.Add(form,new TrackBar{AutoSize=false,BackColor=UI.PanelColor,Minimum=0,Maximum=100,
            TickStyle=TickStyle.None,Value=volume,AccessibleName="Ambient volume"},16,122,520,32);
        banner.Paint+=delegate(object o,PaintEventArgs e){
            for(int i=0;i<36;i++){
                int half=(int)(3+19*Math.Pow(Math.Sin(i*.24),2)*(.58+.42*Math.Cos(i*1.47)));
                using(var pen=new Pen(i*100<slider.Value*36?UI.Green:UI.Line,2))
                    e.Graphics.DrawLine(pen,384+i*4,36-half,384+i*4,36+half);
            }
        };
        Action update=delegate{level.Text=slider.Value==0?"Off":slider.Value+"%";banner.Invalidate();};
        update();slider.ValueChanged+=delegate{update();};
        UI.Text(form,"Audio plays during projection. Blank and Stop mute it.",24,154,504,24);
        UI.Add(form,new Panel{BackColor=UI.Line},24,192,504,1);
        var clouds=UI.Add(form,new CheckBox{Text="Slow cloud shadows",Checked=drifting,ForeColor=UI.Ink,Font=UI.Type(16,true)},24,201,500,32);
        UI.Text(form,"Outdoor scenes only. Still mode pauses lighting changes.",24,233,504,24);
        var card=UI.Add(form,new Panel{BackColor=UI.Surface},24,273,504,119);
        UI.Text(card,"WEATHER PERFORMANCE",16,6,325,28,13,true).ForeColor=UI.Green;
        var score=UI.Text(card,"",16,36,355,72,14,true);
        var test=UI.Action(card,"Test again",375,39,114,40,delegate{RunBenchmark(true);});
        Action sync=delegate{
            score.Text=performance.Replace("\r","").Replace("\n","\r\n");
            test.Enabled=!performance.StartsWith("Measuring") && live==null;
        };
        var timer=new Timer{Interval=350};
        timer.Tick+=delegate{sync();};form.Disposed+=delegate{timer.Dispose();};sync();timer.Start();
        var adapt=UI.Add(form,new CheckBox{Text="Automatically reduce effects on slower displays",Checked=autoQuality,
            Font=UI.Type(15),ForeColor=UI.Ink},24,400,506,36);
        UI.Add(form,new Panel{BackColor=UI.Line},24,447,504,1);
        form.CancelButton=UI.Action(form,"Cancel",211,467,122,42,delegate{form.Close();});
        form.AcceptButton=UI.Action(form,"Apply to preview",345,467,183,42,delegate{
            try{
                if(adapt.Checked)File.Delete(file+".manual");else WriteProfile(file+".manual",new[]{"manual"});
                autoQuality=adapt.Checked;
            }catch(Exception ex){MessageBox.Show(form,ex.Message);return;}
            volume=slider.Value;drifting=clouds.Checked;RefreshDraft();form.Close();
        },true);
        return form;
    }
}
