using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

// Pinhole projection onto a sphere. Rays share a single eye across all spans.
public static class Panorama {
    static string[] files={"lythwood_field.jpg","rainforest_trail.jpg","overcast_industrial_courtyard.jpg"};
    static int current=-1, cols, rows;
    static int[] samples;
    static void Load(int id,int width) {
        if(id==current && cols>=width)return;
        using(var img=Photography.Decode(files[id],width)) {
            var b=img.LockBits(new Rectangle(0,0,img.Width,img.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            try{
                if(samples==null || samples.Length!=img.Width*img.Height)samples=new int[img.Width*img.Height];
                Marshal.Copy(b.Scan0,samples,0,samples.Length);
                cols=img.Width;rows=img.Height;current=id;
            }finally{img.UnlockBits(b);}
        }
    }
    static int Mix(int a,int b,int fraction) {
        unchecked {
            int c=256-fraction;
            return (int)0xff000000 | ((((a&0xff00ff)*c+(b&0xff00ff)*fraction)>>8)&0xff00ff)
                | ((((a&0xff00)*c+(b&0xff00)*fraction)>>8)&0xff00);
        }
    }
    public static Bitmap Render(Room r,int w,int h,int tile,int count) {
        Load(r.Pattern-4,Photography.Tier(new Size(8192,4096),Math.Min(8192,w*count*4),Math.Min(4096,h*4),Photography.FreeMB()));
        var frame=new Bitmap(w,h,PixelFormat.Format32bppArgb);
        var pixels=frame.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
        var xs=new int[w];var weights=new int[w];var depth=new double[w];
        for(int x=0;x<w;x++){
            double dx=((x+tile*w+.5)/(count*w)-.5)*r.Width-r.X;
            double u=(.5+r.Yaw/360+Math.Atan2(dx,r.Eye)/(2*Math.PI));
            u=(u-Math.Floor(u))*cols;
            xs[x]=(int)u%cols;weights[x]=(int)((u-Math.Floor(u))*256);
            depth[x]=Math.Sqrt(dx*dx+r.Eye*r.Eye);
        }
        try{
            Parallel.For(0,h,new ParallelOptions {MaxDegreeOfParallelism=Math.Min(6,Environment.ProcessorCount)},y=>{
                int[] line=new int[w];
                double dy=(.5-(y+.5)/h)*r.Height-r.Y;
                for(int x=0;x<w;x++){
                    double v=Math.Min(rows-1.001,(.5-Math.Atan2(dy,depth[x])/Math.PI)*rows);
                    int a=(int)v*cols+xs[x],b=xs[x]==cols-1?a+1-cols:a+1;
                    line[x]=Mix(Mix(samples[a],samples[b],weights[x]),Mix(samples[a+cols],samples[b+cols],weights[x]),(int)((v-(int)v)*256));
                }
                Marshal.Copy(line,0,IntPtr.Add(pixels.Scan0,y*pixels.Stride),w);
            });
        }finally{frame.UnlockBits(pixels);}
        return frame;
    }
}
