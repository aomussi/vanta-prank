using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows;
using System.Windows.Media.Imaging;
using PixelFormats=System.Windows.Media.PixelFormats;
using PointF=System.Drawing.PointF;

namespace Vanta {
    // Draw only over the local, pre-cut movie. All coordinates come from its saved frame list.
    internal sealed class ReplayLayer {
        internal readonly Options Options=new Options();
        internal readonly PanelUI Panel;
        internal readonly WriteableBitmap Frame,Menu;
        readonly float[][][] paths;
        readonly World world;
        internal readonly bool ShowIntro;
        int last=-1,edits=-1;
        internal int Shown{get;private set;}
        internal int Index{get{return last;}}
        internal double Duration{get{return paths[0].Length/30.0;}}
        internal ReplayLayer(StudioArt studio){
            paths=studio.Paths;
            int width=studio.Still.Width,height=studio.Still.Height;
            double scale=Math.Min(1920.0/width,1080.0/height);
            width=(int)Math.Round(width*scale);height=(int)Math.Round(height*scale);
            Frame=Surface(width,height);Menu=Surface(891,783);
            ShowIntro=studio.Flash;
            var v=Options.Values;
            v.Strip=studio.Brand;v.ShowCircle=studio.Circle;v.Angle=studio.Angle;
            v.BoxColor=new int[]{0,3,2}[studio.Style];v.Skeleton=v.Fill=v.LockLabel=false;
            v.Limit=paths.Length;
            Panel=new PanelUI(Options);
            world=new World(width,height,Options);
        }
        static WriteableBitmap Surface(int width,int height){
            return new WriteableBitmap(width,height,96,96,PixelFormats.Pbgra32,null);
        }
        static void Paint(WriteableBitmap buffer,Action<Ink> paint){
            buffer.Lock();
            try{
                int w=buffer.PixelWidth,h=buffer.PixelHeight;
                using(var b=new Bitmap(w,h,buffer.BackBufferStride,PixelFormat.Format32bppPArgb,buffer.BackBuffer))
                using(var graphics=Graphics.FromImage(b)){
                    graphics.Clear(Color.Transparent);
                    paint(new Ink(graphics));
                }
                buffer.AddDirtyRect(new Int32Rect(0,0,w,h));
            }finally{buffer.Unlock();}
        }
        internal void MenuFrame(){
            if(Panel.Dirty)Paint(Menu,d=>{
                d.G.ScaleTransform(1.5f,1.5f);d.G.TranslateTransform(14,14);Panel.Draw(d,"F7");
            });
        }
        internal void Draw(double seconds){
            int frame=Math.Max(0,Math.Min(paths[0].Length-1,(int)(seconds*30+.00001)));
            if(last==frame&&edits==Panel.Edits)return;
            last=frame;edits=Panel.Edits;
            Paint(Frame,d=>{
                var v=Options.Values;
                d.G.ScaleTransform(world.Scale,world.Scale);
                Hud.Fov(d,world.Width/2,world.MidY,v);
                Shown=0;
                int limit=v.Choice<0?v.Limit:v.Choice;
                for(int id=0;id<paths.Length&&Shown<limit;id++){
                    var rect=paths[id][frame];
                    if(rect==null)continue;
                    if(v.VisibleOnly&&(rect[0]<0||rect[1]<0||rect[0]+rect[2]>1||rect[1]+rect[3]>1))continue;
                    // Values in the nameplate are fictional. No game information is read.
                    int meters=32+id*21;
                    if(meters>v.Range)continue;
                    float x=(rect[0]+rect[2]/2)*world.Width,y=(rect[1]+rect[3])*world.Height;
                    float h=rect[3]*world.Height;
                    var a=new Actor{
                        X=x,Y=y,H=h,Body=h,HalfWidth=rect[2]*world.Width/2,Vital=1,
                        Phase=(float)(seconds*v.Speed*.044+id),Stride=v.Animate?.28f:0,
                        Name="DUMMY  0"+(id+1),Meters=meters,Distance=meters+"m",
                        Pulse=(float)(.5+.5*Math.Sin(seconds*19/(1+v.Smooth*.055))),
                        Lock=v.Aim&&id==0&&Math.Pow(x-world.Width/2,2)+Math.Pow(y-h/2-world.MidY,2)<=v.Radius*v.Radius
                    };
                    var state=d.G.Save();
                    d.G.TranslateTransform(x,y);Hud.Marker(d,a,v);d.G.Restore(state);
                    Shown++;
                }
                if(v.Strip){
                    PointF p=Hud.StripAt(world);d.G.TranslateTransform(p.X,p.Y);Hud.Strip(d,seconds,v);
                }
            });
        }
    }
}
