using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Reflection;
using System.Security.Cryptography;

public static class Images {
    static Bitmap singapore,reference;
    public static Bitmap Singapore {
        get{
            if(singapore==null){
                using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("singapore.jpg"))
                using(var b=new Bitmap(s))singapore=new Bitmap(b);
            }
            return singapore;
        }
    }
    public static Bitmap Reference {
        get{
            if(reference!=null)return reference;
            string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"local-packs","figure11-reference.jpg");
            try{
                if(!File.Exists(path) || new FileInfo(path).Length!=190654)return null;
                var data=File.ReadAllBytes(path);
                using(var sha=SHA256.Create()){
                    if(BitConverter.ToString(sha.ComputeHash(data)).Replace("-","")!="44EDB2D88C19087A8CAF10A8E156C3FBCBF4661AE848ACDDAFC112B337BC2D08")return null;
                }
                using(var s=new MemoryStream(data))
                using(var b=new Bitmap(s))reference=new Bitmap(b);
            }catch(IOException){}catch(UnauthorizedAccessException){}
            return reference;
        }
    }
}
static class Program {
    [STAThread] static int Main(string[] args){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if(args.Length==1 && args[0]=="--self-test")return Checks.Run();
        Application.Run(new Desk(false,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SOFUN Village","room.txt")));
        return 0;
    }
}
