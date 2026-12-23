using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Forms;

public partial class Desk {
    string artId="",customWidth="",customHeight="";
    Bitmap userPicture;
    static Bitmap[] charts=new Bitmap[3];
    static Bitmap Chart(int n){
        if(charts[n]==null){
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("uk1"+n+".png"))
            using(var image=Image.FromStream(stream)){
                charts[n]=new Bitmap(image);
                charts[n].RotateFlip(RotateFlipType.Rotate90FlipNone);
            }
        }
        return charts[n];
    }
    string ArtPath(string id){
        if(!System.Text.RegularExpressions.Regex.IsMatch(id,@"\A[A-F0-9]{64}\z"))throw new FormatException("Choose a picture first.");
        return Path.Combine(Path.GetDirectoryName(file),"pictures",id+".img");
    }
    void PickPicture(){
        using(var dialog=new OpenFileDialog{Title="Choose a tightly cropped figure",Filter="Pictures|*.png;*.jpg;*.jpeg",RestoreDirectory=true}){
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            try{ImportPicture(dialog.FileName);}
            catch(Exception){Error("Choose a readable PNG or JPEG up to 32 MB and 16 megapixels.");}
        }
    }
    static Bitmap FigureImage(string path){
        using(var stream=File.OpenRead(path))
        using(var img=Image.FromStream(stream)){
            if((long)img.Width*img.Height>16000000 || (img.RawFormat.Guid!=System.Drawing.Imaging.ImageFormat.Png.Guid && img.RawFormat.Guid!=System.Drawing.Imaging.ImageFormat.Jpeg.Guid))
                throw new FormatException("Invalid picture.");
            return new Bitmap(img);
        }
    }
    internal void ImportPicture(string path){
        if(new FileInfo(path).Length>32*1024*1024)throw new FormatException();
        var bytes=File.ReadAllBytes(path);
        string id;
        using(var hash=SHA256.Create())id=BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","");
        string dest=ArtPath(id);
        var picture=FigureImage(path);
        Directory.CreateDirectory(Path.GetDirectoryName(dest));
        if(!File.Exists(dest))File.WriteAllBytes(dest,bytes);
        artId=id;userPicture=picture;customWidth=customHeight="";
        if(fixture.SelectedIndex==5)UpdateFixture();else fixture.SelectedIndex=5;
    }
    static readonly Bitmap[] sheet=new Bitmap[5];
    static readonly Rectangle[] crops={
        new Rectangle(190,19,250,590),new Rectangle(721,54,432,524),
        new Rectangle(95,682,431,522),new Rectangle(705,675,446,534)
    };
    internal static Bitmap SheetFigure(int i){
        if(sheet[i]!=null)return sheet[i];
        if(i==4){
            var single=SheetFigure(0);
            var triple=new Bitmap(single.Width*3,single.Height);
            using(var g=Graphics.FromImage(triple))
                for(int j=0;j<3;j++)g.DrawImageUnscaled(single,j*single.Width,0);
            return sheet[i]=triple;
        }
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("redraw.png"))
        using(var source=new Bitmap(stream))
            return sheet[i]=source.Clone(crops[i],System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
    }
    Bitmap ArtworkFor(int n){
        if(n>=6)return SheetFigure(n-6);
        if(n==1 || n==2)return Chart(n);
        if(n==4)return Images.Reference;
        if(n==5)return userPicture;
        return null;
    }
}
