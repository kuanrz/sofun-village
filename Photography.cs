using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;

// Windows Imaging Component decodes JPEGs at reduced resolution before allocating the display bitmap.
static class Photography {
    static readonly string[] names={"toa_payoh","bukit_timah","bishan","indoor","outdoor","urban"};
    static readonly Size[] sizes={new Size(8064,6048),new Size(8064,6048),new Size(10192,4352),new Size(1672,941),new Size(1672,941),new Size(1672,941)};
    static Bitmap cached;
    internal static int LoadedWidth {get{return cached==null?0:cached.Width;}}
    static int scene=-1;
    [StructLayout(LayoutKind.Sequential)]
    class Memory {public uint length=64,load; public ulong total,available,page,freePage,virtualSize,freeVirtual,extended;}
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In,Out]Memory info);
    public static ulong FreeMB(){
        var m=new Memory();return GlobalMemoryStatusEx(m)?m.available>>20:1024;
    }
    internal static int Tier(Size source,int w,int h,ulong free){
        double required=Math.Max(w,(double)h*source.Width/source.Height);
        int cap=free<512?1024:free<1024?2048:free<2048?4096:source.Width;
        int wanted=required<=1024?1024:required<=2048?2048:required<=4096?4096:source.Width;
        return Math.Min(source.Width,Math.Min(cap,wanted));
    }
    public static Bitmap Decode(string name,int width){
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)){
            var decoder=new BitmapImage();
            decoder.BeginInit();decoder.CacheOption=BitmapCacheOption.OnLoad;
            decoder.StreamSource=stream;decoder.DecodePixelWidth=width;decoder.EndInit();decoder.Freeze();
            var source=new FormatConvertedBitmap(decoder,System.Windows.Media.PixelFormats.Bgra32,null,0);
            int w=source.PixelWidth,h=source.PixelHeight;
            var bmp=new Bitmap(w,h,PixelFormat.Format32bppArgb);
            var bits=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,bmp.PixelFormat);
            try{source.CopyPixels(System.Windows.Int32Rect.Empty,bits.Scan0,h*bits.Stride,bits.Stride);}
            finally{bmp.UnlockBits(bits);}
            return bmp;
        }
    }
    static int Index(int pattern){return pattern>=14?pattern-14:pattern-5;}
    public static string Description(int pattern,int w,int h){
        var s=sizes[Index(pattern)];int tier=Tier(s,w,h,FreeMB());
        return s.Width+" px source"+(tier<Math.Max(w,h*(double)s.Width/s.Height)?" · upscaled":"");
    }
    public static void Draw(Graphics g,Room r,int w,int h){
        int n=Index(r.Pattern);
        int width=Tier(sizes[n],w,h,FreeMB());
        if(scene!=n || cached==null || cached.Width<width || (cached.Width>width && FreeMB()<512)){
            if(cached!=null){cached.Dispose();cached=null;}
            try{cached=Decode(names[n]+".jpg",width);}
            catch(OutOfMemoryException){cached=Decode(names[n]+".jpg",1024);}
            scene=n;
        }
        if(AdaptiveScene.Supports(r.Pattern))AdaptiveScene.Draw(g,cached,r,w,h);
        else Scenery.Cover(g,cached,w,h,.5f,.5f);
    }
}

// Background framing never changes the calibrated screen coordinates in Room.Bounds.
static class AdaptiveScene {
    internal static bool Supports(int pattern){return pattern>=8 && pattern<=10;}
    internal static float Zoom(Room r){
        if(r.Framing==1)return 1;
        if(r.Framing==2)return 1.38f;
        var first=r.Bounds(1,1);
        var last=r.Bounds(1,1,r.Count-1);
        double spread=Math.Max(.5-first.Left,last.Right-.5)*2;
        return 1+(float)(.45/(1+Math.Pow(r.Range/45,1.6))*(1-.65*spread));
    }
    public static void Draw(Graphics g,Bitmap photo,Room r,int w,int h){
        // Locate the floor just behind the highest base. Keep the full viewport covered.
        float floor=h, gap=w;
        for(int i=0;i<r.Count;i++){
            var box=r.Bounds(w,h,i);
            floor=Math.Min(floor,box.Bottom);
            if(i>0)gap=Math.Min(gap,box.Left-r.Bounds(w,h,i-1).Left);
        }
        float horizon=Math.Max(.12f*h,Math.Min(.68f*h,floor-h*(.025f+Math.Min(.12f,(float)(2/r.Range)))));
        if(r.AutoRow)horizon=Math.Max(.12f*h,Math.Min(.68f*h,floor-h*((float)r.GroundLine-.445f)));
        float scale=Math.Max(w/(float)photo.Width,h/(float)photo.Height)*Zoom(r);
        // Source floor lines measured from the indoor, outdoor and urban plates.
        float floorLine=r.Pattern==10?.635f:.48f;
        if(r.Pattern==8){
            // The indoor wall meets the floor lower at the edges than in the centre.
            float extent=Math.Max(.5f-r.Bounds(1,1).Left,r.Bounds(1,1,r.Count-1).Right-.5f);
            floorLine=.525f+.105f*Math.Max(0,(extent-.105f)/.395f);
        }
        float sh=Math.Max(photo.Height*scale,Math.Max(horizon/floorLine,(h-horizon)/(1-floorLine)));
        float sw=sh*photo.Width/photo.Height;
        float y=horizon-floorLine*sh;
        var state=g.Save();
        try{
            g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
            using(var attr=new ImageAttributes()){
                attr.SetWrapMode(System.Drawing.Drawing2D.WrapMode.TileFlipXY);
                g.DrawImage(photo,Rectangle.Round(new RectangleF((w-sw)/2,y,sw,sh)),0,0,photo.Width,photo.Height,GraphicsUnit.Pixel,attr);
            }
            if(!r.Visible || r.Fixture==0 || r.Fixture==3)return;
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int row=r.DepthRow;
            float labelY=y+(row==1?.218f:row==2?.369f:.412f)*sh;
            float fontSize=Math.Min(Math.Min((row==1?.056f:row==2?.025f:.016f)*sh,.068f*h),gap*.48f);
            using(var font=new Font("Arial",Math.Max(7,fontSize),FontStyle.Bold,GraphicsUnit.Pixel))
            using(var paint=new SolidBrush(Color.FromArgb(208,233,230,212)))
            using(var centre=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
            using(var shadow=new SolidBrush(Color.FromArgb(92,23,24,12)))
            using(var face=new SolidBrush(Color.FromArgb(47,46,36)))
            using(var top=new SolidBrush(Color.FromArgb(98,96,73))){
                for(int i=0;i<r.Count;i++){
                    var b=r.Bounds(w,h,i);
                    float x=b.Left+b.Width/2;
                    if(r.Pattern==9 && Math.Abs(x-w/2)+fontSize*.65f<sw*r.LaneSpan/2 && fontSize>=7 && labelY>fontSize/2 && labelY+fontSize/2<b.Top && x>fontSize*.65f && w-x>fontSize*.65f)
                        g.DrawString((i+1).ToString(),font,paint,x,labelY,centre);
                    float width=Math.Min(Math.Min(gap*.85f,2*Math.Min(x,w-x)),b.Width*1.85f);
                    float depth=Math.Min(Math.Min(b.Height*.09f,width*.12f),h-b.Bottom);
                    if(depth<.6f || width<2)continue;
                    float l=x-width/2, t=b.Bottom;
                    g.FillEllipse(shadow,l-width*.09f,t+depth*.25f,width*1.24f,depth*1.32f);
                    g.FillRectangle(face,l,t,width,depth);
                    g.FillRectangle(top,l,t,width,depth*.26f);
                }
            }
        }finally{g.Restore(state);}
    }
}
