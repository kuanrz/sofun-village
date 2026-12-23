using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;

// Windows Imaging Component decodes JPEGs at reduced resolution before allocating the display bitmap.
static class Photography {
    static readonly string[] names={"indoor_photo","tyneham","toa_payoh","bukit_timah","bishan","indoor","outdoor","urban"};
    static readonly Size[] sizes={new Size(4815,2793),new Size(8160,4590),new Size(8064,6048),new Size(8064,6048),new Size(10192,4352),new Size(3840,2160),new Size(3840,2160),new Size(3840,2160)};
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
    static int Index(int pattern){return pattern>=12?pattern-12:pattern-3;}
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
        Scenery.Cover(g,cached,w,h,.5f,.5f);
    }
}
