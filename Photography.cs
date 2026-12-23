using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;

// Windows Imaging Component decodes JPEGs at reduced resolution before allocating the display bitmap.
static class Photography {
    static readonly string[] names={"toa_payoh","bukit_timah","bishan","indoor","outdoor","urban","atrium","rainforest","waterfront","heritage","garden","courtyard","civic","coastal"};
    static readonly Size Uhd=new Size(5376,3024);
    static readonly Size[] sizes={new Size(8064,6048),new Size(8064,6048),new Size(10192,4352),Uhd,Uhd,Uhd,Uhd,Uhd,Uhd,Uhd,Uhd,Uhd,Uhd,Uhd};
    static Bitmap cached;
    static bool enhanced;
    static readonly string[] overrides=new string[names.Length];
    static Photography(){
        for(int i=3;i<names.Length;i++){
            string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"local-packs",names[i]+".png");
            if(!File.Exists(file))file=Path.ChangeExtension(file,".jpg");
            if(!File.Exists(file))continue;
            try{
                using(var stream=File.OpenRead(file)){
                    var decoder=BitmapDecoder.Create(stream,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
                    var frame=decoder.Frames[0];
                    if(frame.PixelWidth<1920 || frame.PixelWidth>16384 || frame.PixelHeight>16384 ||
                        (long)frame.PixelWidth*frame.PixelHeight>67000000 || Math.Abs(frame.PixelWidth/(double)frame.PixelHeight-16.0/9)>.01)continue;
                    sizes[i]=new Size(frame.PixelWidth,frame.PixelHeight);overrides[i]=file;
                }
            }catch(Exception){continue;}
        }
    }
    internal static bool Relit(Room r){
        return AdaptiveScene.Supports(r.Pattern) && overrides[Index(r.Pattern)]==null;
    }
    static string Resource(int index,int period){
        if(index>=3 && period!=0)return names[index]+(period==1?"-morning.jpg":"-night.jpg");
        return names[index]+(index>=3?"-uhd.jpg":".jpg");
    }
    static Bitmap Load(int index,int width,int period){
        if(overrides[index]!=null){
            try{using(var stream=File.OpenRead(overrides[index]))return DecodeStream(stream,width);}
            catch(Exception){overrides[index]=null;sizes[index]=Uhd;width=Math.Min(width,Uhd.Width);}
        }
        return Decode(Resource(index,period),width);
    }
    // A bounded luminance correction before interpolation keeps fine edges visible.
    // Do it once per decoded backdrop, never on the rain/fog animation loop.
    static void Detail(Bitmap image){
        int w=image.Width,h=image.Height;
        var bits=image.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadWrite,image.PixelFormat);
        try{
            int[] pixels=new int[w*h];
            byte[] luma=new byte[pixels.Length];
            Marshal.Copy(bits.Scan0,pixels,0,pixels.Length);
            for(int i=0;i<pixels.Length;i++){
                int p=pixels[i];luma[i]=(byte)((((p>>16)&255)+2*((p>>8)&255)+(p&255))>>2);
            }
            for(int y=1;y<h-1;y++)for(int i=y*w+1;i<(y+1)*w-1;i++){
                int d=(4*luma[i]-luma[i-1]-luma[i+1]-luma[i-w]-luma[i+w])/5;
                if(d==0)continue;
                d=Math.Max(-12,Math.Min(12,d));
                int p=pixels[i];
                pixels[i]=(p&unchecked((int)0xff000000))|(Clamp((p>>16&255)+d)<<16)|(Clamp((p>>8&255)+d)<<8)|Clamp((p&255)+d);
            }
            Marshal.Copy(pixels,0,bits.Scan0,pixels.Length);
        }finally{image.UnlockBits(bits);}
    }
    static int Clamp(int value){return Math.Max(0,Math.Min(255,value));}

    internal static int LoadedWidth {get{return cached==null?0:cached.Width;}}
    static int scene=-1,cachedPeriod=-1;
    static long retryDecodeAfter;
    [StructLayout(LayoutKind.Sequential)]
    class Memory {public uint length=64,load; public ulong total,available,page,freePage,virtualSize,freeVirtual,extended;}
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In,Out]Memory info);
    public static ulong FreeMB(){
        var m=new Memory();return GlobalMemoryStatusEx(m)?m.available>>20:1024;
    }
    internal static int Tier(Size source,int w,int h,ulong free){
        double required=Math.Max(w,(double)h*source.Width/source.Height);
        // A 4096 x 2304 BGRA buffer is 36 MiB. Reserve room for WIC,
        // the destination and the compositor even on shared-memory machines.
        double budget=Math.Max(0,(double)free-96)*1048576;
        Func<int,bool> fits=px=>12.0*px*px*source.Height/source.Width<=budget;
        int cap=fits(source.Width)?source.Width:fits(4096)?4096:fits(3840)?3840:fits(2048)?2048:1024;
        int wanted=required<=1024?1024:required<=2048?2048:required<=4096?4096:source.Width;
        return Math.Min(source.Width,Math.Min(cap,wanted));
    }
    public static Bitmap Decode(string name,int width){
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))return DecodeStream(stream,width);
    }
    static Bitmap DecodeStream(Stream stream,int width){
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
    static int Index(int pattern){return pattern>=17?pattern-11:pattern>=14?pattern-14:pattern-5;}
    static Size Required(Room r,int w,int h){
        if(!AdaptiveScene.Supports(r.Pattern))return new Size(w,h);
        var rect=AdaptiveScene.Frame(r,w,h);
        return new Size((int)Math.Ceiling(rect.Width),(int)Math.Ceiling(rect.Height));
    }
    static long EnvironmentTicks(){return System.Diagnostics.Stopwatch.GetTimestamp();}
    public static string Description(Room r,int w,int h){
        int n=Index(r.Pattern);
        var size=sizes[n];var need=Required(r,w,h);
        int tier=Tier(size,need.Width,need.Height,FreeMB());
        if(scene==n && cachedPeriod==(AdaptiveScene.Supports(r.Pattern)?r.Light:0) && cached!=null && (cached.Width>tier || EnvironmentTicks()<retryDecodeAfter))tier=cached.Width;
        return tier+" px decode"+(tier+.5<Math.Max(need.Width,need.Height*(double)size.Width/size.Height)?" · upscaled":"");
    }
    public static void Draw(Graphics g,Room r,int w,int h){
        int n=Index(r.Pattern);
        var need=Required(r,w,h);
        int width=Tier(sizes[n],need.Width,need.Height,FreeMB());
        int period=AdaptiveScene.Supports(r.Pattern)?r.Light:0;
        if(scene!=n || cachedPeriod!=period || cached==null || (cached.Width<width && EnvironmentTicks()>=retryDecodeAfter)){
            if(cached!=null){cached.Dispose();cached=null;}
            try{cached=Load(n,width,period);}
            catch(OutOfMemoryException){
                // Try the next smaller decode before a last-resort thumbnail.
                try{cached=Load(n,width>4096?4096:width>2048?2048:1024,period);}
                catch(OutOfMemoryException){cached=Decode(Resource(n,period),1024);}
            }
            // Keep a successful fallback during redraws instead of retrying every frame.
            retryDecodeAfter=cached.Width<width?EnvironmentTicks()+30L*System.Diagnostics.Stopwatch.Frequency:0;
            scene=n;cachedPeriod=period;enhanced=false;
        }
        if(!enhanced && w>cached.Width && cached.Width<=1800 && FreeMB()>384){
            Detail(cached);enhanced=true;
        }
        if(AdaptiveScene.Supports(r.Pattern))AdaptiveScene.Draw(g,cached,r,w,h);
        else Scenery.Cover(g,cached,w,h,.5f,.5f);
    }
}

// Background framing never changes the calibrated screen coordinates in Room.Bounds.
static class AdaptiveScene {
    internal static bool Supports(int p){return (p>=8 && p<=10) || (p>=17 && p<=24);}
    internal static bool Covered(int p){return p==8 || p==17 || p==18 || p==21 || p==24;}
    internal static double RequiredZoom(Room r){
        return 36*r.Eye/Math.Max(r.Width,r.Height*16/9)/r.Camera.Lens;
    }
    internal static float Zoom(Room r){
        if(r.Framing==1)return 1;
        if(r.Framing==2)return 1.38f;
        // The focal length follows the physical viewing distance, independently of object depth.
        return (float)Math.Min(8,RequiredZoom(r));
    }
    internal static RectangleF OpticalFrame(Room r,int w,int h){
        double sw,sh;
        if(r.Framing==0 || r.Framing==3){
            // Convert each physical axis separately for non-square projector pixels.
            double f=Math.Min(36*r.Eye/r.Camera.Lens,8*Math.Max(r.Width,r.Height*16/9));
            sw=w*f/r.Width;sh=h*f*9/(16*r.Height);
        }else{
            sw=Math.Max(w,h*16.0/9)*Zoom(r);sh=sw*9/16;
        }
        return new RectangleF((float)(w*(.5+r.X/r.Width)-sw*.5),
            (float)(h*(.5-r.Y/r.Height)-sh*r.Camera.Horizon),(float)sw,(float)sh);
    }
    internal static RectangleF Frame(Room r,int w,int h){
        var rect=OpticalFrame(r,w,h);
        if(r.Framing==3)return rect;
        // Enlarge the background around its vanishing point just enough to
        // cover all four edges. Room.Bounds and the grid never scale with it.
        double horizon=r.Camera.Horizon;
        double x=w*(.5+r.X/r.Width),y=h*(.5-r.Y/r.Height);
        double coverX=2*Math.Max(x,w-x)/rect.Width;
        double coverY=Math.Max(y/horizon,(h-y)/(1-horizon))/rect.Height;
        double scale=Math.Max(1,Math.Max(coverX,coverY));
        if(scale<=1)return rect;
        double sw=rect.Width*scale,sh=rect.Height*scale;
        return new RectangleF((float)(x-sw*.5),(float)(y-sh*horizon),(float)sw,(float)sh);
    }
    internal static string Status(Room r){
        if(r.Framing==1 || r.Framing==2)return "Manual crop";
        var rect=Frame(r,1920,1080);
        if(rect.Width>OpticalFrame(r,1920,1080).Width+.01)return r.SpacingFitted?"Fill · spacing fitted":"Fill crop";
        if(r.SpacingFitted)return "Spacing fitted";
        if(Math.Abs(RequiredZoom(r)-Zoom(r))>.001 || r.Range>300 || r.GroundLine>=.995)return "Approx. perspective";
        if(rect.Left>.5 || rect.Top>.5 || rect.Right<1919.5 || rect.Bottom<1079.5)return "Limited coverage";
        return "Eye aligned";
    }
    public static void Draw(Graphics g,Bitmap photo,Room r,int w,int h){
        float gap=w;
        for(int i=0;i<r.Count;i++){
            var box=r.Bounds(w,h,i);
            if(i>0)gap=Math.Min(gap,box.Left-r.Bounds(w,h,i-1).Left);
        }
        var rect=Frame(r,w,h);
        float sw=rect.Width,sh=rect.Height,y=rect.Top;
        var camera=r.Camera;
        // Keep perspective fixed when count, height, distance or manual spacing changes.
        var state=g.Save();
        try{
            g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
            using(var attr=new ImageAttributes()){
                attr.SetWrapMode(System.Drawing.Drawing2D.WrapMode.TileFlipXY);
                // Clip before scaling so a tight crop does not allocate an oversized intermediate.
                var dest=Rectangle.Intersect(new Rectangle(0,0,w,h),Rectangle.Round(rect));
                if(dest.Width>0 && dest.Height>0)g.DrawImage(photo,dest,
                    (dest.X-rect.Left)*photo.Width/sw,(dest.Y-y)*photo.Height/sh,
                    dest.Width*photo.Width/sw,dest.Height*photo.Height/sh,GraphicsUnit.Pixel,attr);
            }
            if(!r.Visible || r.Fixture==0 || r.Fixture==3)return;
            g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            // Project the shadow edge away from the sun, using the direction in daylight.py.
            // Only the open, unobstructed range has a known sun path across the entire row.
            if(r.Pattern==9 && (r.Framing==0 || r.Framing==3) && r.Light!=2 && Photography.Relit(r)){
                bool early=r.Light==1;
                double height=r.ObjectH*.001;
                double ratio=r.Range/(r.Range+height*(early?.74/.25:.49/.94));
                double centre=w*(.5+r.X/r.Width),horizon=h*(.5-r.Y/r.Height);
                double shift=w*r.Eye*height*(early?.64/.25:-.78/.94)/(r.Range*r.Width);
                using(var shade=new SolidBrush(Color.FromArgb(r.HasWeather?40:78,15,25,34))){
                    for(int i=0;i<r.Count;i++){
                        var box=r.Bounds(w,h,i);
                        if(Math.Abs(box.Bottom-h*r.GroundLine)>.5)continue;
                        float farY=(float)(horizon+(box.Bottom-horizon)*ratio);
                        float farX=(float)(centre+(box.Left-centre+shift)*ratio);
                        if(box.Bottom-farY<.5)continue;
                        g.FillPolygon(shade,new[]{new PointF(box.Left,box.Bottom),new PointF(box.Right,box.Bottom),
                            new PointF(farX+box.Width*(float)ratio,farY),new PointF(farX,farY)});
                    }
                }
            }
            int row=r.DepthRow;
            float labelY=y+(float)(camera.Horizon-(5.4-camera.Elevation)*camera.Lens/(20.25*100*row))*sh;
            float fontSize=Math.Min(Math.Min(.0132f*sh/row,.068f*h),gap*.48f);
            using(var font=new Font("Arial",Math.Max(7,fontSize),FontStyle.Bold,GraphicsUnit.Pixel))
            using(var paint=new SolidBrush(Color.FromArgb(208,233,230,212)))
            using(var centre=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
            using(var shadow=new SolidBrush(Color.FromArgb(92,23,24,12)))
            using(var face=new SolidBrush(Color.FromArgb(47,46,36)))
            using(var top=new SolidBrush(Color.FromArgb(98,96,73))){
                for(int i=0;i<r.Count;i++){
                    var b=r.Bounds(w,h,i);
                    float x=b.Left+b.Width/2;
                    if(r.Pattern==9 && r.Range==row*100 && Math.Abs(x-rect.Left-sw/2)+fontSize*.65f<sw*.10f/row && fontSize>=7 && labelY>fontSize/2 && labelY+fontSize/2<b.Top && x>fontSize*.65f && w-x>fontSize*.65f)
                        g.DrawString((i+1).ToString(),font,paint,x,labelY,centre);
                    float width=Math.Min(Math.Min(gap*.85f,2*Math.Min(x,w-x)),b.Width*1.85f);
                    float depth=Math.Min(Math.Min(b.Height*.09f,width*.12f),h-b.Bottom);
                    if(depth<.6f || width<2)continue;
                    float l=x-width/2, t=b.Bottom;
                    if(Photography.Relit(r)){
                        // Soft contact falloff beneath each footplate. Rebuilt only on scene changes.
                        for(int k=4;k>=1;k--){
                            float spread=k*depth*.52f;
                            using(var contact=new SolidBrush(Color.FromArgb(12+5*(4-k),12,15,18)))
                                g.FillEllipse(contact,l-spread,t-spread*.18f,width+2*spread,depth+spread);
                        }
                    }
                    g.FillEllipse(shadow,l-width*.09f,t+depth*.25f,width*1.24f,depth*1.32f);
                    g.FillRectangle(face,l,t,width,depth);
                    g.FillRectangle(top,l,t,width,depth*.26f);
                }
            }
        }finally{g.Restore(state);}
    }
}
