using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using W=System.Windows;
using M=System.Windows.Media;
using B=System.Windows.Media.Imaging;

// Only full-motion output uses this compositor. Windows manages the Direct3D device.
// Store the fixed image once and translate small transparent textures in wall coordinates.
internal sealed class WeatherVisual : W.FrameworkElement {
    readonly B.BitmapSource background,mist,near,far;
    readonly Room frame;
    readonly int index,count;
    readonly Rectangle area;
    internal double Time;
    internal static bool Available {
        get{try{return M.RenderCapability.Tier>=0x10000 && !SystemInformation.TerminalServerSession;}
            catch(Exception){return false;}}
    }
    static B.BitmapSource Texture(Bitmap image){
        var data=image.LockBits(new Rectangle(0,0,image.Width,image.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
        try{
            var source=B.BitmapSource.Create(image.Width,image.Height,96,96,M.PixelFormats.Pbgra32,null,data.Scan0,data.Stride*image.Height,data.Stride);
            source.Freeze();return source;
        }finally{image.UnlockBits(data);}
    }
    static B.BitmapSource Rain(int level,bool close,bool night){
        using(var b=new Bitmap(768,768,PixelFormat.Format32bppPArgb))
        using(var g=Graphics.FromImage(b))
        using(var pen=new Pen(Color.FromArgb((night?14:28)+level*(night?1:2)/5,211,228,240),close?1.35f:1f)){
            var seed=new Random(close?361:417);
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            for(int i=0;i<level*(close?5:9);i++){
                float x=seed.Next(768),y=seed.Next(768),len=seed.Next(5,11)*(close?1.7f:1);
                g.DrawLine(pen,x,y,x-.19f*len,y+len);
                if(y+len>=768)g.DrawLine(pen,x,y-768,x-.19f*len,y-768+len);
                if(x<4)g.DrawLine(pen,x+768,y,x+768-.19f*len,y+len);
            }
            return Texture(b);
        }
    }
    internal WeatherVisual(Bitmap image,Room r,Rectangle rect,int tile,int tiles){
        frame=r;area=rect;index=tile;count=tiles;
        background=Texture(image);
        bool night=r.Light==2 || r.Pattern==16;
        if(r.Fog>0)using(var b=Atmosphere.Clouds(r.Fog,night))mist=Texture(b);
        if(r.Rain>0){near=Rain(r.Rain,true,night);far=Rain(r.Rain,false,night);}
        M.RenderOptions.SetBitmapScalingMode(this,M.BitmapScalingMode.Linear);
        IsHitTestVisible=false;
    }
    static void Tile(M.DrawingContext g,B.BitmapSource image,double x,double y,double w,double h,W.Rect bounds){
        var brush=new M.ImageBrush(image){TileMode=M.TileMode.Tile,ViewportUnits=M.BrushMappingMode.Absolute,Viewport=new W.Rect(x,y,w,h),Stretch=M.Stretch.Fill};
        brush.Freeze();g.DrawRectangle(brush,null,bounds);
    }
    protected override void OnRender(M.DrawingContext g){
        if(ActualWidth<=0 || ActualHeight<=0)return;
        g.PushTransform(new M.ScaleTransform(ActualWidth/background.PixelWidth,ActualHeight/background.PixelHeight));
        g.DrawImage(background,new W.Rect(0,0,background.PixelWidth,background.PixelHeight));
        var bounds=new W.Rect(area.Left,area.Top,area.Width,area.Height);
        double h=area.Height,x=area.Left-index*area.Width;
        if(mist!=null){
            double period=Math.Min(area.Width*count,2*h);
            Tile(g,mist,x+(Time*h*.037)%period,area.Top+h*(.017*Math.Sin(Time*.24)-.03),period,h*1.06,bounds);
        }else if(near!=null)g.DrawRectangle(new M.SolidColorBrush(M.Color.FromArgb((byte)(frame.Rain*2/3),36,57,76)),null,bounds);
        if(near!=null){
            Tile(g,far,x-(Time*.114%1)*h,area.Top+(Time*.6%1)*h,h,h,bounds);
            Tile(g,near,x-(Time*.19%1)*h,area.Top+(Time%1)*h,h,h,bounds);
        }
        int shade=Atmosphere.Shade(frame,Time);
        if(shade>0)g.DrawRectangle(new M.SolidColorBrush(M.Color.FromArgb((byte)shade,21,35,54)),null,bounds);
        g.Pop();
    }
}
public partial class Canvas {
    ElementHost host;
    WeatherVisual layer;
    internal bool AllowHardware;
    bool failed;
    internal bool Composited {get{return host!=null;}}
    void ReleaseLayer(){
        if(host==null)return;
        var old=host;host=null;layer=null;old.Child=null;old.Dispose();
    }
    protected override void OnSizeChanged(EventArgs e){
        ReleaseLayer();base.OnSizeChanged(e);
    }
    internal void Advance(double now){
        Time=now;
        if(layer!=null){layer.Time=now;layer.InvalidateVisual();}
        else Refresh();
    }
    bool TryComposite(){
        if(!AllowHardware || failed || Frame.Motion!=1 || !WeatherVisual.Available || Width>8192 || Height>8192)return false;
        if(host!=null)return true;
        try{
            layer=new WeatherVisual(still,Frame,Preview?Projection.Fit(ClientSize,Frame):ClientRectangle,Index,Count){Time=Time};
            host=new ElementHost{Dock=DockStyle.Fill,TabStop=false,Enabled=false,Child=layer};
            Controls.Add(host);
            return true;
        }catch(Exception){failed=true;ReleaseLayer();return false;}
    }
}
