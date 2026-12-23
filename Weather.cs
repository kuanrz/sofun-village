using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;
using System.Runtime.InteropServices;

public partial class Room {
    public int RainIntensity=55,FogIntensity=55;
    public int Rain {get{return (Weather&1)!=0?RainIntensity:0;}}
    public int Fog {get{return (Weather&2)!=0?FogIntensity:0;}}
    public int Motion;
    public bool Moving {get{return ChangingLight || (HasWeather && (Motion==1 || (Motion==0 && Rain>0)));}}
    public bool HasWeather {get{return Pattern>=4 && !AdaptiveScene.Covered(Pattern) && (Rain>0 || Fog>0);}}
}

static class Atmosphere {
    // Periodic noise across the entire wall. Cache a small alpha map, not a screen-sized cloud layer.
    internal static Bitmap Clouds(int level,bool night){
        const int w=256,h=96;
        var result=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
        var data=new int[w*h];
        var random=new Random(118);
        double[] field=new double[data.Length];
        for(int n=4;n<=64;n*=2){
            int rows=n/2;
            double[] noise=new double[n*(rows+1)];
            for(int i=0;i<noise.Length;i++)noise[i]=random.NextDouble()-.5;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                double u=x*n/(double)w,v=y*rows/(double)h;
                int a=(int)u,b=(int)v*n,c=(a+1)%n;
                u-=a;v-=Math.Floor(v);u*=u*(3-2*u);v*=v*(3-2*v);
                field[y*w+x]+=((noise[b+a]*(1-u)+noise[b+c]*u)*(1-v)+(noise[b+a+n]*(1-u)+noise[b+c+n]*u)*v)*2/Math.Sqrt(n);
            }
        }
        for(int i=0;i<data.Length;i++){
            double y=(i/w)/(double)h;
            int a=(int)(Math.Max(0,Math.Min(236,115+78*Math.Sin(y*Math.PI)+field[i]*114-55*y))*level/100);
            data[i]=(a<<24)|((a*(night?39:192)/255)<<16)|((a*(night?57:204)/255)<<8)|(a*(night?76:207)/255);
        }
        var bits=result.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,result.PixelFormat);
        try{Marshal.Copy(data,0,bits.Scan0,data.Length);}finally{result.UnlockBits(bits);}
        return result;
    }
    sealed class Mist {
        public Bitmap Image,Scaled;
        public int Level;
    }
    [ThreadStatic] static Mist[] layers;
    internal static void ClearFog(){
        if(layers==null)return;
        foreach(var m in layers){if(m.Image!=null)m.Image.Dispose();if(m.Scaled!=null)m.Scaled.Dispose();}
        layers=null;
    }
    static void Fog(Graphics g,int w,int h,int level,double time,bool night){
        if(layers==null)layers=new[]{new Mist(),new Mist()};
        int key=night?-level:level;
        int period=Math.Min(w,2*h),height=(int)Math.Ceiling(h*1.06);
        long pixels=period*(long)height;
        bool cache=pixels<=2600000 || (pixels<=9000000 && Photography.FreeMB()>768);
        var layer=layers.FirstOrDefault(m=>m.Level==key && (!cache || (m.Scaled!=null && m.Scaled.Width==period && m.Scaled.Height==height))) ?? layers[1];
        if(layer!=layers[0]){layers[1]=layers[0];layers[0]=layer;}
        if(layer.Level!=key){
            if(layer.Image!=null)layer.Image.Dispose();
            if(layer.Scaled!=null){layer.Scaled.Dispose();layer.Scaled=null;}
            layer.Image=Clouds(level,night);layer.Level=key;
        }
        float drift=(float)((time*h*.037)%period);
        if(cache){
            if(layer.Scaled==null || layer.Scaled.Width!=period || layer.Scaled.Height!=height){
                if(layer.Scaled!=null)layer.Scaled.Dispose();
                layer.Scaled=new Bitmap(period,height,PixelFormat.Format32bppPArgb);
                using(var target=Graphics.FromImage(layer.Scaled))
                using(var tile=new TextureBrush(layer.Image,WrapMode.Tile)){
                    tile.ScaleTransform(period/256f,height/96f);
                    target.FillRectangle(tile,0,0,period,height);
                }
            }
            var clip=g.VisibleClipBounds;
            for(int x=(int)drift-period;x<clip.Right;x+=period)
                if(x+period>clip.Left)g.DrawImageUnscaled(layer.Scaled,x,(int)(h*(.017*Math.Sin(time*.24)-.03)));
            return;
        }
        using(var brush=new TextureBrush(layer.Image,WrapMode.Tile)){
            brush.TranslateTransform(drift,(float)(h*.017*Math.Sin(time*.24))-h*.03f);
            brush.ScaleTransform(period/256f,h*1.06f/96);
            g.FillRectangle(brush,0,0,w,h);
        }
    }
    static readonly float[] drops=Seeds();
    static float[] Seeds(){
        var random=new Random(384);
        return Enumerable.Range(0,32000).Select(i=>(float)random.NextDouble()).ToArray();
    }
    internal static int Shade(Room r,double time){
        return r.ChangingLight?(int)((r.Light==2?9:21)*(1+.65*Math.Sin(time*.31)+.35*Math.Sin(time*.73))):0;
    }
    public static void Draw(Graphics g,Room r,int w,int h,double time,bool baseOnly=false,bool rainOnly=false){
        int shade=baseOnly?0:Shade(r,time);
        if(shade>0)using(var shadow=new SolidBrush(Color.FromArgb(shade,21,35,54)))g.FillRectangle(shadow,0,0,w,h);
        if(!r.HasWeather)return;
        if(!rainOnly && r.Fog>0)Fog(g,w,h,r.Fog,time,r.Light==2 || r.Pattern==16);
        if(r.Rain==0)return;
        if(!rainOnly && r.Fog==0)using(var tint=new SolidBrush(Color.FromArgb(r.Rain*2/3,36,57,76)))g.FillRectangle(tint,0,0,w,h);
        if(baseOnly)return;
        int n=Math.Min(r.Motion==0?380:8000,Math.Max(1,(int)(r.Rain*(r.Motion==0?2.2:19.0)*w/h)));
        var bounds=g.VisibleClipBounds;
        int alpha=(r.Light==2 || r.Pattern==16)?16+r.Rain/4:36+r.Rain/2;
        using(var rain=new Pen(Color.FromArgb(alpha,211,228,240),Math.Max(.8f,h/1160f))){
            for(int i=0;i<n*4;i+=4){
                double fall=drops[i]+time*(.54+.64*drops[i+1]);
                float y=(float)((fall-Math.Floor(fall))*1.04-.04)*h;
                float x=drops[i+2]*w-y*.19f;
                x-=w*(float)Math.Floor(x/w);
                if(x<bounds.Left || x>bounds.Right+h*.01f)continue;
                float length=h*(.005f+.017f*drops[i+3]);
                g.DrawLine(rain,x,y,x-length*.19f,y+length);
            }
        }
    }
}

public partial class Desk {
    readonly Timer animation=new Timer{Interval=40};
    readonly Stopwatch clock=Stopwatch.StartNew();
    void SetupAnimation(){
        animation.Tick+=delegate{
            double now=clock.Elapsed.TotalSeconds;
            bool eco=true;int screens=0;long pixels=0;
            foreach(var view in outputs.Select(o=>o.Surface).Concat(new[]{draft})){
                var window=view.FindForm();
                if(window==null || !view.Visible || view.Frame==null || !view.Frame.Moving || window.WindowState==FormWindowState.Minimized)continue;
                if(view==draft && view.Frame.Motion==0 && screens>0)continue;
                eco &= view.Frame.Motion==0;

                pixels+=(long)view.Width*view.Height;
                screens++;
                view.Advance(now);
            }
            if(screens==0){animation.Stop();return;}
            int cost=(int)((clock.Elapsed.TotalSeconds-now)*1000);
            int interval=FrameDelay(pixels,cost,Environment.ProcessorCount);
            if(eco)interval=Math.Max(90,interval);
            if(interval>animation.Interval || animation.Interval-interval>12)
                animation.Interval=Math.Max(interval,animation.Interval-8);
        };
        Resize+=delegate{SyncAnimation();};
        Disposed+=delegate{animation.Dispose();};
    }
    internal static int FrameDelay(long pixels,int cost,int cpus){
        int minimum=pixels>14000000?100:pixels>4500000 || cpus<=4?66:33;
        return Math.Min(250,Math.Max(minimum,cost*2));
    }
    void SyncAnimation(){
        if(testing || IsDisposed || Disposing)return;
        animation.Enabled=(draft.Frame!=null && draft.Frame.Moving) || (!dark && live!=null && live.Moving);
    }
}
