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
        new Rectangle(56,3,35,78),new Rectangle(54,136,38,48),
        new Rectangle(53,188,41,51),new Rectangle(57,246,33,42),new Rectangle(45,83,57,49)
    };
    static Bitmap SheetFigure(int i){
        if(sheet[i]!=null)return sheet[i];
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("figures.png"))
        using(var source=new Bitmap(stream)){
            var pic=source.Clone(crops[i],System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            for(int y=0;y<pic.Height;y++)for(int x=0;x<pic.Width;x++){
                var c=pic.GetPixel(x,y);
                if(c.R>232 && c.G>232 && c.B>232)pic.SetPixel(x,y,Color.Transparent);
            }
            return sheet[i]=pic;
        }
    }
    Bitmap ArtworkFor(int n){
        if(n>=6)return SheetFigure(n-6);
        if(n==1 || n==2)return Chart(n);
        if(n==4)return Images.Reference;
        if(n==5)return userPicture;
        return null;
    }
}
