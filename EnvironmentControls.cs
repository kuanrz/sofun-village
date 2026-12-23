using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Media;
using System.Windows.Forms;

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
    string performance="Measuring weather performance…";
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
        int w=Math.Max(2,Math.Min(960,size.Width)),h=Math.Max(2,Math.Min(540,size.Height));
        var r=new Room{Pattern=9,Weather=3,Motion=1};
        using(var b=new Bitmap(w,h))
        using(var g=Graphics.FromImage(b)){
            try{
                var timer=new Stopwatch();
                for(int i=0;i<6;i++){
                    g.Clear(Color.DarkGray);
                    Atmosphere.Draw(g,r,w,h,i);g.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
                    if(i==0)timer.Start();
                }
                double ms=timer.Elapsed.TotalMilliseconds/5;
                double estimate=ms*size.Width*size.Height/(w*h);
                string suggested=estimate>180?"Still":gpu && Environment.ProcessorCount>4 && estimate<45?"Full motion":"Eco";
                return suggested+" suggested   ·   "+(gpu?"GPU eligible":"Software")+"\n"+w+" × "+h+" CPU test   ·   "+ms.ToString("0.0")+" ms/frame";
            }finally{Atmosphere.ClearFog();}
        }
    }
    internal void RunBenchmark(bool repeat){
        string path=file+".performance";
        bool gpu=WeatherVisual.Available;
        var size=AutoDisplay().Size;
        string key="v2 "+size+" "+Environment.ProcessorCount+" "+gpu;
        try{
            if(!repeat && File.Exists(path)){
                var a=File.ReadAllLines(path);
                if(a.Length==3 && a[0]==key){performance=a[1]+"\n"+a[2];return;}
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        performance="Measuring weather performance…";
        System.Threading.Tasks.Task.Factory.StartNew(()=>Benchmark(gpu,size)).ContinueWith(job=>{
            if(job.IsFaulted){performance="Test unavailable. Try Eco.";return;}
            performance=job.Result;
            try{WriteProfile(path,new[]{key,performance});}catch(IOException){}catch(UnauthorizedAccessException){}
        },System.Threading.Tasks.TaskScheduler.FromCurrentSynchronizationContext());
    }
    internal Form EnvironmentSheet(){
        var form=Sheet("Sound, lighting and performance",446,392);
        UI.Text(form,"Ambient sound",22,16,330,32,18,true);
        var level=UI.Text(form,"",350,16,74,32,15,true);
        var slider=UI.Add(form,new TrackBar{BackColor=UI.PanelColor,Minimum=0,Maximum=100,TickStyle=TickStyle.None,Value=volume,AccessibleName="Ambient volume"},18,56,408,40);
        Action update=delegate{level.Text=slider.Value==0?"Off":slider.Value+"%";};update();
        slider.ValueChanged+=delegate{update();};
        UI.Text(form,"Plays on output only. Blank or Stop silences audio.",22,95,400,26);
        var clouds=UI.Add(form,new CheckBox{Text="Slow cloud shadows",Checked=drifting,ForeColor=UI.Ink,Font=UI.Type(15,true)},22,137,390,30);
        UI.Text(form,"Outdoor scenes only. Still pauses lighting changes.",22,168,400,25);
        var score=UI.Text(form,performance,22,212,400,51,14,true);
        var timer=new Timer{Interval=300};
        timer.Tick+=delegate{score.Text=performance;if(!performance.StartsWith("Measuring"))timer.Stop();};
        form.Disposed+=delegate{timer.Dispose();};timer.Start();
        UI.Action(form,"Run performance test",22,267,202,36,delegate{if(!performance.StartsWith("Measuring")){RunBenchmark(true);timer.Start();}});
        form.CancelButton=UI.Action(form,"Cancel",132,329,112,40,delegate{form.Close();});
        form.AcceptButton=UI.Action(form,"Apply to preview",254,329,170,40,delegate{volume=slider.Value;drifting=clouds.Checked;RefreshDraft();form.Close();},true);
        return form;
    }
}
