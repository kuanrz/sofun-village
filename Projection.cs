using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

public partial class Room {
    public double Width, Height, Eye, Range, X, Y, ObjectW, ObjectH, Position, Yaw;
    public bool Visible=true;
    public static bool PhotoOnly(int pattern){return pattern==7 || pattern==14 || pattern==15 || pattern==16;}
    public Bitmap Local,Artwork;
    public int Weather, Framing;
    public int Pattern, Fixture, Light;
    public static readonly string[] Names = { "Wall grid", "Size check", "Perspective", "Identify", "", "", "", "Bukit Panjang", "Indoor hall", "Outdoor range", "Urban blocks", "Local photo", "", "", "Toa Payoh", "Bukit Timah", "Bishan Park", "Bay Atrium","Rainforest Atrium","Waterfront Promenade","Heritage Arcade","Garden Conservatory","Tropical Courtyard","Civic Plaza","Coastal Pavilion" };
    public static readonly string[] Fixtures = { "1 m test square", "Fig 11 · UK chart", "Fig 12 · UK chart", "Custom rectangle", "Fig 11 · supplied", "Custom picture", "Fig 11 · redraw", "Fig 12 · redraw", "Fig 12c · redraw", "Fig 14 · redraw", "Fig 11 · triple" };
    public static double[] Diagonal(double diagonal,double aspectW,double aspectH,bool inches) {
        if(!(diagonal>0 && aspectW>0 && aspectH>0) || double.IsInfinity(diagonal+aspectW+aspectH)) throw new FormatException("Enter a positive diagonal and aspect ratio.");
        double unit=diagonal*(inches?.0254:.01)/Math.Sqrt(aspectW*aspectW+aspectH*aspectH);
        double w=unit*aspectW,h=unit*aspectH;
        if(!(w>=.1 && h>=.1 && w<=500 && h<=500))throw new FormatException("Check screen dimensions and units.");
        return new[]{w,h};
    }
    public static Room Parse(string[] fields, int pattern, int fixture) {
        if(fields.Length!=10 || pattern<0 || pattern>=Names.Length || Names[pattern].Length==0 || fixture<0 || fixture>=Fixtures.Length)
            throw new FormatException("Check profile format.");
        double[] a = new double[fields.Length];
        for(int i=0;i<a.Length;i++) {
            double n;
            if(!double.TryParse(fields[i].Trim().Replace(',','.'),NumberStyles.AllowLeadingSign|NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out n)
                || double.IsNaN(n) || double.IsInfinity(n) || Math.Abs(n)>100000)
                throw new FormatException("Enter numbers in the units shown.");
            a[i]=n;
        }
        if(a[0]<.1 || a[1]<.1 || a[0]>500 || a[1]>500 || a[2]<.1 || a[2]>500 || a[3]<.1)
            throw new FormatException("Wall and viewing distance: 0.1–500 m. Range: 0.1–100000 m.");
        if(Math.Abs(a[4])>a[0]/2 || Math.Abs(a[5])>a[1]/2 || Math.Abs(a[8])>50)
            throw new FormatException("Keep eye within the wall and position within ±50%.");
        if(a[6]<1 || a[7]<1 || a[6]>10000 || a[7]>10000)
            throw new FormatException("Reference width and height must be 1–10000 mm.");
        if(Math.Abs(a[9])>360)throw new FormatException("Pan must be between -360 and 360 degrees.");
        if(fixture==0) {
            a[6]=a[7]=1000;
        }
        Room r=new Room { Width=a[0],Height=a[1],Eye=a[2],Range=a[3],X=a[4],Y=a[5],ObjectW=a[6],ObjectH=a[7],Position=a[8],Yaw=a[9],Pattern=pattern,Fixture=fixture };
        if((pattern!=0 && pattern!=3) && (r.WallW>r.Width*(1-Math.Abs(r.Position)/50)+1e-9 || r.WallH>r.Height+1e-9))
            throw new FormatException("Object would clip. Adjust distance or position.");
        return r;
    }
    public double WallW {get{return ObjectW*.001*Eye/Range;}}
    public double WallH {get{return ObjectH*.001*Eye/Range;}}
    public RectangleF Bounds(double w,double h,int i=0) {
        double pw=w*WallW/Width,ph=h*WallH/Height;
        double cx=Centres==null?.5+Position/100:Centres[i]/Width;
        double top=Tops==null?(h-ph)/2:h*Tops[i]/Height;
        return new RectangleF((float)(w*cx-pw/2),(float)top,(float)pw,(float)ph);
    }
}
public static class Projection {
    public static readonly Color Ink=Color.FromArgb(12,20,28), Mint=Color.FromArgb(98,231,189);
    public static Rectangle Fit(Size s,Room r) {
        double f=Math.Min(s.Width/r.Width,s.Height/r.Height);
        int w=Math.Max(1,(int)Math.Round(r.Width*f)),h=Math.Max(1,(int)Math.Round(r.Height*f));
        return new Rectangle((s.Width-w)/2,(s.Height-h)/2,w,h);
    }
    public static void Paint(Graphics g,Size size,Room r,bool preview,int index,int count,Bitmap photo=null,bool weather=true) {
        g.Clear(Color.Black);
        if(r==null || size.Width<2 || size.Height<2)return;
        Rectangle v=preview?Fit(size,r):new Rectangle(Point.Empty,size);
        var state=g.Save();
        g.SetClip(v);
        g.TranslateTransform(v.Left-index*v.Width,v.Top);
        int w=v.Width*count,h=v.Height;
        float sx=(float)(w/r.Width), sy=(float)(h/r.Height);
        using(var bg=new SolidBrush(Ink))
        using(var fine=new Pen(Color.FromArgb(45,67,80)))
        using(var heavy=new Pen(Color.FromArgb(98,131,142)))
        using(var accent=new Pen(Mint,Math.Max(2,h/540f)))
        using(var mint=new SolidBrush(Mint))
        using(var font=new Font("Segoe UI",Math.Max(10,Math.Min(96,h/26)),FontStyle.Bold,GraphicsUnit.Pixel))
        using(var align=new StringFormat {Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}) {
            g.FillRectangle(bg,0,0,w,h);
            if(r.Pattern==0) {
                double step=.1;
                while(Math.Min(sx,sy)*step<8) step*=10;
                for(int i=0;i*step<=r.Width/2;i++)
                    foreach(int sign in new[]{-1,1}) {
                        float x=w*.5f+(float)(sign*i*step*sx);
                        g.DrawLine(i%10==0?heavy:fine,x,0,x,h);
                    }
                for(int i=0;i*step<=r.Height/2;i++)
                    foreach(int sign in new[]{-1,1}) {
                        float y=h*.5f+(float)(sign*i*step*sy);
                        g.DrawLine(i%10==0?heavy:fine,0,y,w,y);
                    }
                float len=r.Width>=1.2 && r.Height>=1.2?1:.1f;
                float x0=w*.5f-sx*len/2,y0=h*.5f-sy*len/2;
                g.DrawRectangle(accent,x0,y0,len*sx,len*sy);
                g.DrawString(len==1?"1 m × 1 m":"10 cm × 10 cm",font,mint,w*.5f,h*.5f,align);
                g.DrawString("GRID   "+(step*100).ToString("0")+" cm",font,Brushes.White,12,10);
                if(!preview && v.Width>=640 && h>=360){
                    for(int j=0;j<count;j++){
                        int left=j*v.Width;
                        g.DrawString(v.Width+" × "+h,font,Brushes.White,left+12,h-font.GetHeight(g)-14);
                        int x=left+v.Width-144;
                        g.FillRectangle(Brushes.Black,x,20,128,48);
                        for(int k=0;k<128;k+=2)g.FillRectangle(Brushes.White,x+k,20,1,48);
                    }
                }
                g.DrawRectangle(heavy,0,0,w-1,h-1);
            } else if(r.Pattern==3) {
                for(int i=0;i<count;i++) {
                    int a=i*v.Width;
                    g.DrawRectangle(accent,a+2,2,v.Width-5,h-5);
                    g.DrawString("←   "+(i+1)+"  /  "+count+"   →",font,mint,a+v.Width*.5f,h*.5f,align);
                }
                g.DrawString("LEFT",font,Brushes.White,10,10);
                g.DrawString("RIGHT",font,Brushes.White,w-10-g.MeasureString("RIGHT",font).Width,10);
            } else {
                if(r.Pattern>=14 || AdaptiveScene.Supports(r.Pattern))Photography.Draw(g,r,w,h);
                else if(r.Pattern==11 || r.Pattern==7)Scenery.Cover(g,r.Pattern==11?r.Local:Images.Singapore,w,h,.5f,.5f);

                else if(photo!=null)g.DrawImageUnscaled(photo,index*v.Width,0);
                else if(r.Pattern==2) {
                    float vx=w*.5f+(float)r.X*sx, vy=h*.5f-(float)r.Y*sy;
                    using(var sky=new LinearGradientBrush(new Rectangle(0,0,w,h),Color.FromArgb(26,57,78),Color.FromArgb(171,199,190),90f))
                        g.FillRectangle(sky,0,0,w,vy);
                    for(int j=-24;j<=24;j++)g.DrawLine(fine,vx,vy,vx+j*w/8f,h);
                    for(int j=1;j<=20;j++){
                        float y=vy+(h-vy)/j;
                        g.DrawLine(fine,0,y,w,y);
                    }
                }
                bool relit=Photography.Relit(r);
                bool lightScene=r.Pattern>=4 && r.Pattern!=16 && !relit;
                if(lightScene && r.Artwork==null)Scenery.Lighting(g,r,w,h);
                if(r.Visible || r.Pattern==1) {
                for(int i=0;i<r.Count;i++){
                RectangleF b=r.Bounds(w,h,i);
                if(r.Artwork!=null && r.Fixture!=0){
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode=PixelOffsetMode.Half;
                    var src=r.Fixture==4?new RectangleF(396,720,89,230):new RectangleF(0,0,r.Artwork.Width,r.Artwork.Height);
                    if(relit && r.Light!=0 && r.Fixture!=5){
                        // Match printed stock to the local lighting. Preserve custom colour charts.
                        bool warm=r.Light==1,inside=AdaptiveScene.Covered(r.Pattern);
                        var tint=new System.Drawing.Imaging.ColorMatrix();
                        tint.Matrix00=warm?1f:inside?.70f:.58f;
                        tint.Matrix11=warm?.88f:inside?.71f:.62f;
                        tint.Matrix22=warm?.72f:inside?.77f:.73f;
                        using(var attributes=new System.Drawing.Imaging.ImageAttributes()){
                            attributes.SetColorMatrix(tint);
                            attributes.SetWrapMode(WrapMode.TileFlipXY);
                            g.DrawImage(r.Artwork,new[]{new PointF(b.Left,b.Top),new PointF(b.Right,b.Top),new PointF(b.Left,b.Bottom)},src,GraphicsUnit.Pixel,attributes);
                        }
                    }else g.DrawImage(r.Artwork,b,src,GraphicsUnit.Pixel);
                }else g.FillRectangle(mint,b);
                }
                }
                if(lightScene && r.Artwork!=null)Scenery.Lighting(g,r,w,h);
                if(weather)Atmosphere.Draw(g,r,w,h,0);
                else if(r.Motion==0)Atmosphere.Draw(g,r,w,h,0,true);
            }
        }
        g.Restore(state);
    }
}
public partial class Canvas : Panel {
    Bitmap still;
    Room frame;
    bool fitted;
    public double Time;
    public int Builds;
    void ReleaseStill(){ReleaseLayer();if(still!=null){still.Dispose();still=null;}}
    public Room Frame {
        get{return frame;}
        set{if(frame!=value){ReleaseStill();frame=value;}}
    }
    public int Index,Count=1;
    bool preview=true;
    public bool Diagram;
    public bool Preview {get{return preview;}set{if(preview!=value){ReleaseStill();preview=value;Invalidate();}}}
    public Canvas(){ DoubleBuffered=true; ResizeRedraw=true; BackColor=Color.Black; }
    protected override void Dispose(bool disposing){if(disposing)ReleaseStill();base.Dispose(disposing);}
    protected override void OnPaint(PaintEventArgs e){
        if(Frame!=null && Frame.Moving && Width>1 && Height>1){
            if(still==null || still.Size!=ClientSize || fitted!=Preview){
                ReleaseStill();
                fitted=Preview;
                still=new Bitmap(Width,Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                using(var g=Graphics.FromImage(still))Projection.Paint(g,ClientSize,Frame,Preview,Index,Count,null,false);
                Builds++;
            }
            if(TryComposite())return;
            var state=e.Graphics.Save();
            e.Graphics.CompositingMode=CompositingMode.SourceCopy;
            e.Graphics.DrawImageUnscaled(still,0,0);
            e.Graphics.CompositingMode=CompositingMode.SourceOver;
            var area=Preview?Projection.Fit(ClientSize,Frame):ClientRectangle;
            e.Graphics.SetClip(area);
            e.Graphics.TranslateTransform(area.Left-Index*area.Width,area.Top);
            Atmosphere.Draw(e.Graphics,Frame,area.Width*Count,area.Height,Time,false,Frame.Motion==0);
            e.Graphics.Restore(state);
        }else Projection.Paint(e.Graphics,ClientSize,Frame,Preview,Index,Count,null);
        if(Diagram && Frame!=null){
            var v=Projection.Fit(ClientSize,Frame);
            using(var ring=new Pen(Projection.Mint,1.5f)){
                for(int i=0;i<Frame.Count;i++){
                    var b=Frame.Bounds(v.Width,v.Height,i);
                    e.Graphics.DrawEllipse(ring,v.Left+b.Left+b.Width/2-5,v.Top+b.Top+b.Height/2-5,10,10);
                }
            }
        }
    }
}
public class Output : Form {
    public Canvas Surface=new Canvas {Dock=DockStyle.Fill};
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int width,int height,uint flags);
    internal static void FitWindow(Form window,Rectangle area){
        // WinForms may clamp the window to the primary display's tracking limit.
        window.MaximumSize=area.Size;
        window.Bounds=area;
        if(window.Bounds!=area){
            const uint keepOrderAndFocus=0x0004 | 0x0010;
            SetWindowPos(window.Handle,IntPtr.Zero,area.X,area.Y,area.Width,area.Height,keepOrderAndFocus);
        }
        window.MaximumSize=Size.Empty;
        window.PerformLayout();
    }
    internal bool FitPixels(Rectangle area){
        FitWindow(this,area);
        return Bounds==area && Surface.ClientSize==area.Size;
    }
    public Output(bool preview,int index,int count) {
        Text="SPECTRE   /   Projection";
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition=FormStartPosition.Manual;
        BackColor=Color.Black;
        AutoScaleMode=AutoScaleMode.None;
        Surface.Preview=preview; Surface.Index=index; Surface.Count=count;
        Controls.Add(Surface);
        if(!preview){ FormBorderStyle=FormBorderStyle.None; TopMost=true; ShowInTaskbar=false; }
        KeyPreview=true;
    }
    protected override bool ShowWithoutActivation {get{return true;}}
}
