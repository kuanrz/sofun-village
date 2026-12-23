using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Drawing.Imaging;
using System.IO;

// Static views share one wall coordinate system, including across projector seams.
static class Scenery {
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
    public static void Lighting(Graphics g,Room r,int w,int h){
        if(r.Light==0)return;
        bool indoor=AdaptiveScene.Covered(r.Pattern);
        Color a=r.Light==1?Color.FromArgb(indoor?62:103,255,202,125):Color.FromArgb(indoor?103:177,3,12,37);
        Color b=r.Light==1?Color.FromArgb(22,80,61,53):Color.FromArgb(indoor?145:201,1,8,21);
        using(var wash=new LinearGradientBrush(new Rectangle(0,0,w,h),a,b,40f))
            g.FillRectangle(wash,0,0,w,h);
    }
}
