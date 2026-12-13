using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Text;
using System.Reflection;
using System.Diagnostics;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Linq;

namespace Vanta {
    internal sealed class ClipJobs:IDisposable {
        public readonly string Root,Sample;
        readonly string python,ffmpeg,ffprobe;
        public string FilePath(string name){return Path.Combine(Root,name);}
        static readonly string Local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        public ClipJobs(){
            Root=Path.Combine(Path.GetTempPath(),"VANTA-Replay-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
            Sample=FilePath("Practice.mp4");
            using(var source=Resource("Practice.mp4"))using(var output=File.Create(Sample))source.CopyTo(output);
            python=FindPython();
            ffmpeg=FindEncoder("ffmpeg.exe");ffprobe=FindEncoder("ffprobe.exe");
        }
        public static Stream Resource(string name){return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);}
        static string OnPath(string file){
            foreach(string folder in (Environment.GetEnvironmentVariable("PATH")??"").Split(';')){
                string f=folder.Trim().Trim('"');if(f.Length<3||!Path.IsPathRooted(f))continue;
                if(f.IndexOf("WindowsApps",StringComparison.OrdinalIgnoreCase)>=0)continue;
                string path=Path.Combine(f,file);if(File.Exists(path))return path;
            }
            return null;
        }
        static string FindPython(){
            string baseFolder=Path.Combine(Local,@"Programs\Python");
            if(Directory.Exists(baseFolder)){
                string installed=Path.Combine(baseFolder,@"Python311\python.exe");
                if(File.Exists(installed))return installed;
                foreach(string d in Directory.GetDirectories(baseFolder,"Python3*")){
                    string p=Path.Combine(d,"python.exe");if(File.Exists(p))return p;
                }
            }
            return OnPath("python.exe");
        }
        static string FindEncoder(string file) {
            string p=OnPath(file);if(p!=null)return p;
            string packages=Path.Combine(Local,@"Microsoft\WinGet\Packages");
            if(Directory.Exists(packages))foreach(string pack in Directory.GetDirectories(packages,"Gyan.FFmpeg*"))
                foreach(string dir in Directory.GetDirectories(pack,"ffmpeg*")){
                    string exe=Path.Combine(dir,"bin",file);
                    if(File.Exists(exe))return exe;
                }
            return null;
        }
        public string Missing(){
            if(python==null)return "Python 3 が見つかりません。";
            if(ffmpeg==null||ffprobe==null)return "FFmpeg または FFprobe が見つかりません。";
            return null;
        }
        public void Assets(int width,int height,int tone,int angle,bool circle,bool brand=true,int count=3) {
            float factor=Math.Min(width/1750f,height/1080f);
            using(Bitmap b=Ink.Canvas((int)Math.Ceiling(308*factor),(int)Math.Ceiling(40*factor)))
            using(Graphics g=Graphics.FromImage(b)){
                var d=new Ink(g);g.ScaleTransform(factor,factor);g.TranslateTransform(3,3);
                Hud.Strip(d,1.3,new DisplaySettings());b.Save(FilePath("brand.png"),ImageFormat.Png);
            }
            using(Bitmap b=Ink.Canvas((int)Math.Ceiling(594*factor),(int)Math.Ceiling(522*factor)))
            using(Graphics g=Graphics.FromImage(b)){
                var d=new Ink(g);g.ScaleTransform(factor,factor);g.TranslateTransform(14,14);
                Options options=new Options();var v=options.Values;
                v.BoxColor=new int[]{0,3,2}[tone];v.Angle=angle;v.ShowCircle=circle;v.Skeleton=false;v.Fill=false;v.Strip=brand;v.Limit=count;
                var panel=new PanelUI(options);panel.Translate=delegate{};panel.Draw(d,"F7");
                b.Save(FilePath("menu.png"),ImageFormat.Png);
            }
        }
        public void Cancel(){File.WriteAllText(FilePath("cancel"),"1");}
        public void Reset(){string f=FilePath("cancel");if(File.Exists(f))File.Delete(f);}
        public string Run(Dictionary<string,object> config,Action<string[]> output){
            string problem=Missing();if(problem!=null)return problem;
            config["encoder"]=ffmpeg;config["probe"]=ffprobe;
            string data=new JavaScriptSerializer().Serialize(config);
            File.WriteAllText(FilePath("job.json"),data,new UTF8Encoding(false));
            ProcessStartInfo launch=new ProcessStartInfo(python,"-P -E -X utf8 -"){
                UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,
                RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
                StandardErrorEncoding=Encoding.UTF8,StandardOutputEncoding=Encoding.UTF8,WorkingDirectory=Root
            };
            StringBuilder errors=new StringBuilder();
            using(Process p=new Process{StartInfo=launch}){
                p.ErrorDataReceived+=delegate(object o,DataReceivedEventArgs e){
                    if(e.Data!=null&&errors.Length<4000)errors.AppendLine(e.Data);
                };
                p.Start();p.BeginErrorReadLine();
                using(Stream code=Resource("clip.py"))code.CopyTo(p.StandardInput.BaseStream);
                p.StandardInput.Close();string line,err="";
                while((line=p.StandardOutput.ReadLine())!=null){
                    string[] fields=line.Split('|');
                    if(fields[0]=="error")err=fields.Length>1?fields[1]:"処理を完了できませんでした。";
                    else if(fields[0]=="cancelled")err="cancel";
                    else output(fields);
                }
                p.WaitForExit();
                if(File.Exists(FilePath("cancel")))return "cancel";
                if(p.ExitCode==0)return "";
                if(err.Length>0)return err;
                string info=errors.ToString();
                if(info.Contains("ModuleNotFoundError"))return "Python から OpenCV と NumPy を読み込めませんでした。";
                return "動画を処理できませんでした。\n"+info.Substring(0,Math.Min(info.Length,450));
            }
        }
        public void Dispose(){
            if(!Directory.Exists(Root))return;
            foreach(string file in new[]{"Practice.mp4","job.json","render.mp4","playback.mp4","poster.jpg","still.png","menu.png","brand.png","cancel","positions.json"}){
                try{File.Delete(FilePath(file));}catch(IOException){}catch(UnauthorizedAccessException){}
            }
            try{Directory.Delete(Root,false);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
}
