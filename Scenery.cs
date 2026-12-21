using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Drawing.Imaging;
using System.IO;

// Static views share one wall coordinate system, including across projector seams.
static class Scenery {
    static readonly Bitmap[] cache=new Bitmap[3];
    static Bitmap Background(int n){
        if(cache[n]==null){
            string file=new[]{"indoor.png","outdoor.png","urban.png"}[n];
            using(var source=Assembly.GetExecutingAssembly().GetManifestResourceStream(file))
            using(var img=Image.FromStream(source))cache[n]=new Bitmap(img);
        }
        return cache[n];
    }
    static Bitmap local;
    public static Bitmap Local(){
        if(local!=null)return local;
        string root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"local-packs");
        string file=Path.Combine(root,"scene.png");
        if(!File.Exists(file))file=Path.Combine(root,"scene.jpg");
        if(!File.Exists(file))throw new FormatException("Add scene.png or scene.jpg to local-packs beside the app.");
        return local=ReadPhoto(file);
    }
    internal static Bitmap ReadPhoto(string file){
        try{
            using(var stream=File.OpenRead(file))
            using(var img=Image.FromStream(stream)){
                if((img.RawFormat.Guid!=ImageFormat.Png.Guid && img.RawFormat.Guid!=ImageFormat.Jpeg.Guid) ||
                   img.Width>16384 || img.Height>16384 || (long)img.Width*img.Height>67000000)
                    throw new FormatException("Use a PNG or JPEG up to 67 MP and 16384 px per side.");
                return new Bitmap(img);
            }
        }catch(FormatException){throw;}
        catch(Exception){throw new FormatException("Cannot open the local scene. Check file format and memory.");}
    }
    public static void Cover(Graphics g,Bitmap img,int w,int h,float centre,float horizon){
        int height=(int)Math.Ceiling(Math.Max((double)w*img.Height/img.Width,Math.Max(centre*h/horizon,(1-centre)*h/(1-horizon))));
        int width=(int)Math.Round((double)height*img.Width/img.Height);
        int x=(w-width)/2,y=(int)Math.Round(centre*h-horizon*height);
        if(width==img.Width && height==img.Height){
            g.DrawImageUnscaled(img,x,y);
            return;
        }
        var state=g.Save();
        try{
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            using(var edges=new ImageAttributes()){
                edges.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(img,new Rectangle(x,y,width,height),0,0,img.Width,img.Height,GraphicsUnit.Pixel,edges);
            }
        }finally{g.Restore(state);}
    }
    public static void Draw(Graphics g,Room r,int w,int h){
        var img=Background(r.Pattern-8);
        float centre=0;
        for(int i=0;i<r.Count;i++){
            var b=r.Bounds(w,h,i);
            centre+=(b.Top+b.Height*.5f)/r.Count;
        }
        float horizon=r.Pattern==10?.51f:r.Pattern==9?.55f:.5f;
        Cover(g,img,w,h,centre/h,horizon);
        if(r.Pattern!=10)return;
        for(int i=0;i<r.Count;i++){
            var b=r.Bounds(w,h,i);
            float step=w;
            if(i>0)step=Math.Min(step,b.Left-r.Bounds(w,h,i-1).Left);
            if(i+1<r.Count)step=Math.Min(step,r.Bounds(w,h,i+1).Left-b.Left);
            float ww=Math.Max(b.Width,Math.Min(.84f*step,Math.Max(.175f*h,b.Width*1.45f)));
            float hh=Math.Max(h*.16f,b.Height*1.25f);
            Window(g,b.Left+(b.Width-ww)/2,b.Top+(b.Height-hh)/2,ww,hh);
        }
    }
    static void Window(Graphics g,float x,float y,float w,float h){
        float f=Math.Min(w,h)*.045f;
        using(var shade=new SolidBrush(Color.FromArgb(85,19,34,27)))
        using(var edge=new SolidBrush(Color.FromArgb(98,119,110)))
        using(var sill=new SolidBrush(Color.FromArgb(185,197,176)))
        using(var room=new LinearGradientBrush(new RectangleF(x,y,w,h),Color.FromArgb(14,22,21),Color.FromArgb(64,75,66),85f)){
            g.FillRectangle(shade,x+f,y+f,w,h+f*1.6f);
            g.FillRectangle(edge,x,y,w,h);
            g.FillRectangle(room,x+f,y+f,w-2*f,h-2*f);
            g.FillRectangle(shade,x+f,y+f,w-2*f,h*.12f);
            g.FillRectangle(sill,x-f,y+h-f,w+2*f,f);
            g.FillRectangle(edge,x-f,y+h,w+2*f,f*.65f);
            if(w>h*.8f){
                g.FillRectangle(edge,x+w*.22f,y,f*.6f,h);
                g.FillRectangle(edge,x+w*.78f,y,f*.6f,h);
            }
        }
    }
    public static void Lighting(Graphics g,Room r,int w,int h){
        if(r.Light==0)return;
        bool indoor=r.Pattern==8;
        Color a=r.Light==1?Color.FromArgb(indoor?62:103,255,202,125):Color.FromArgb(indoor?103:195,3,12,37);
        Color b=r.Light==1?Color.FromArgb(22,80,61,53):Color.FromArgb(indoor?145:222,1,8,21);
        using(var wash=new LinearGradientBrush(new Rectangle(0,0,w,h),a,b,40f))
            g.FillRectangle(wash,0,0,w,h);
    }
}
