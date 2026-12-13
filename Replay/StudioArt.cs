using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;

namespace Vanta {
    internal enum Tool {
        None, Minimize, Close, Sample, Open, Picture, Undo, Clear, Seek, Earlier, Later,
        Len5, Len10, Len15, Len30, Ring, Radius, Brand, Flash, Color0, Color1, Color2,
        Build, Cancel, Edit, Play, Export, Arm, Correct, Slot0, Slot1, Slot2, ToLost, Revert, Back, Rebuild
    }
    internal sealed partial class StudioArt:IDisposable {
        public const int W=1120,H=716;
        public static Rectangle Preview=new Rectangle(28,128,736,414);
        public static int[] Lengths={5,10,15,30};
        public static Color[] Hues={Ink.C(0xff4156),Ink.C(0x42f2ef),Ink.C(0xb0f161)};
        public readonly List<RectangleF> Regions=new List<RectangleF>();
        public Bitmap Still,Poster;
        public string PathName,Sample,Note="",ProgressText="";
        public double Duration=12,Start=0,SeekTo=0,Progress=0;
        public int LengthIndex=1,Style=0,Angle=92;
        public bool Circle=true,Brand=true,Flash=false,Ready,Busy,Armed,Warning,HasHistory;
        public Tool Hover,Press;
        public PointF Begin,Current;
        public int Selected=-1;
        readonly Dictionary<Tool,RectangleF> parts=new Dictionary<Tool,RectangleF>();
        public bool IsSample {get{return Sample==PathName;}}
        public double DurationSelected {get{return Math.Min(Lengths[LengthIndex],Duration-Start);}}
        public RectangleF Picture {get{
            if(Still==null)return Preview;
            float k=Math.Min(Preview.Width/(float)Still.Width,Preview.Height/(float)Still.Height);
            float w=Still.Width*k,h=Still.Height*k;
            return new RectangleF(Preview.Left+(Preview.Width-w)/2,Preview.Top+(Preview.Height-h)/2,w,h);
        }}
        public void SetStill(Bitmap b,string file,double start,double length){
            ClearFixes();
            if(Still!=null)Still.Dispose();Still=b;
            PathName=file;Start=SeekTo=start;Duration=length;
            Ready=false;Regions.Clear();Note="";Warning=false;Selected=-1;HasHistory=false;
        }
        public void LoadSample(){
            using(Stream stream=ClipJobs.Resource("Practice.png"))using(Bitmap b=new Bitmap(stream))SetStill(new Bitmap(b),Sample,0,12);
            Regions.Add(new RectangleF(628f/1280,351f/720,62f/1280,135f/720));
            Regions.Add(new RectangleF(951f/1280,321f/720,45f/1280,97f/720));
            LengthIndex=1;
        }
        public void Dispose(){ClearFixes();if(Still!=null)Still.Dispose();if(Poster!=null)Poster.Dispose();}
        public Tool Hit(PointF point){
            foreach(var it in parts)if(it.Value.Contains(point))return it.Key;
            return Tool.None;
        }
        public PointF Normalized(PointF p){
            var r=Picture;
            return new PointF(Math.Min(1,Math.Max(0,(p.X-r.Left)/r.Width)),Math.Min(1,Math.Max(0,(p.Y-r.Top)/r.Height)));
        }
        public RectangleF Rect(PointF p,PointF q){
            return RectangleF.FromLTRB(Math.Min(p.X,q.X),Math.Min(p.Y,q.Y),Math.Max(p.X,q.X),Math.Max(p.Y,q.Y));
        }
        public static string Time(double t){
            return string.Format("{0:00}:{1:00}.{2:0}",(int)t/60,(int)t%60,(int)(t*10)%10);
        }
        void Area(Tool id,float x,float y,float w,float h,bool enabled=true){
            if(enabled)parts[id]=new RectangleF(x,y,w,h);
        }
        bool Hot(Tool id){return id==Hover||id==Press;}
        void Button(Ink d,Tool id,string label,int x,int y,int w,int h,bool main=false,bool enabled=true){
            Area(id,x,y,w,h,enabled);
            var bg=!enabled?Ink.C(0x191c23):main?(Hot(id)?Ink.C(0xcfff87):Ink.Lime):Hot(id)?Ink.C(0x333a43):Ink.C(0x22262e);
            d.Round(x,y,w,h,7,bg,main&&enabled?bg:Ink.C(0x333842));
            d.Text(label,x+w*.5f,y+h*.5f-1,main?16:14,!enabled?Ink.C(0x626b76):main?Ink.Dark:Ink.White,main?Ink.Jp:Ink.Jb,1,main);
        }
        void Switch(Ink d,Tool id,string s,int y,bool on){
            Area(id,795,y-16,299,32,!Ready&&!Busy);
            d.Text(s,800,y,15,Hot(id)?Ink.White:Ink.Pale,Ink.Jb);
            d.Round(1055,y-9,37,19,10,on?Ink.Lime:Ink.C(0x373c47));
            d.Disc(on?1082:1065,y+.4f,6.3f,on?Ink.Dark:Ink.White);
        }
        void Timeline(Ink d){
            bool enabled=!Ready&&!Busy;
            d.Text("開始位置",28,571,14,Ink.Pale,Ink.Jb);
            d.Text(Time(SeekTo),108,571,16,Ink.Lime,Ink.Mono,0,true);
            d.Text("  /  "+Time(Duration),185,571,14,Ink.Muted,Ink.Mono);
            d.Text("開始位置を変えると枠はリセットされます",646,571,13,Ink.Muted,Ink.Jp,2);
            Button(d,Tool.Earlier,"−1秒",663,555,47,31,false,enabled&&SeekTo>0);
            Button(d,Tool.Later,"+1秒",717,555,47,31,false,enabled&&SeekTo<Duration-.31);
            Track(d,Tool.Seek,30,606,730,(float)(SeekTo/Math.Max(.01,Duration-.30)),enabled);
        }
        void Track(Ink d,Tool id,int x,int y,int w,float progress,bool enabled){
            Area(id,x-6,y-12,w+12,24,enabled);
            progress=Math.Max(0,Math.Min(1,progress));
            d.Round(x,y-2,w,4,2,Ink.Edge);
            if(progress>0)d.Round(x,y-2,w*progress,4,2,Ink.Lime);
            float px=x+progress*w;
            d.Disc(px,y,Hot(id)?10:8,Ink.A(Ink.Lime,41));d.Disc(px,y,5.1f,Ink.Lime);
        }
        void MarkRegion(Ink d,RectangleF rect,int n,bool ghost){
            var bounds=Picture;
            float x=bounds.Left+bounds.Width*rect.Left,y=bounds.Top+bounds.Height*rect.Top;
            float w=rect.Width*bounds.Width,h=rect.Height*bounds.Height;
            Color edge=ghost?Ink.White:Ink.Lime;
            d.Round(x,y,w,h,1,Ink.A(edge,30),Ink.A(Ink.Dark,188),3.7f);
            d.Round(x,y,w,h,1,Color.Transparent,edge,1.6f);
            foreach(float a in new[]{x,x+w})foreach(float b in new[]{y,y+h})d.Box(a-2,b-2,4,4,edge);
            float ty=Math.Max(bounds.Top+3,y-23);
            d.Round(x,ty,25,19,4,edge);d.Text((n+1).ToString("00"),x+12.5f,ty+9.5f,12,Ink.Dark,Ink.Mono,1,true);
        }
        void ImageArea(Ink d){
            string title=IsSample?"練習用サンプル":Path.GetFileName(PathName);
            while(d.Width(title,17,Ink.Jb)>410&&title.Length>4)title=title.Substring(0,title.Length-2)+"…";
            d.Icon("screen",39,98,19,Ink.Lime);d.Text(title,60,97,17,Ink.White,Ink.Jb);
            if(Still==null)return;
            d.Text(Still.Width+" × "+Still.Height+"    /    "+Time(Duration),763,99,14,Ink.Muted,Ink.Mono,2);
            d.Round(28,128,736,414,10,Color.Black);
            GraphicsState st=d.G.Save();d.Clip(28,128,736,414,10);
            d.G.DrawImage(Fixing&&CorrectionFrame!=null?CorrectionFrame:Ready&&Poster!=null?Poster:Still,Picture);
            if(Fixing){
                if(!Busy)parts[Tool.Picture]=Picture;
                for(int i=0;i<Regions.Count;i++){
                    RectangleF box=BoxAt(i,Frame);
                    if(i==Slot&&Press==Tool.Picture)MarkRegion(d,Rect(Begin,Current),Slot,true);
                    else if(!box.IsEmpty)MarkRegion(d,box,i,i!=Slot);
                }
            }else if(!Ready){
                if(!Busy)parts[Tool.Picture]=Picture;
                for(int i=0;i<Regions.Count;i++)if(!(Press==Tool.Picture&&i==Selected))
                    MarkRegion(d,Regions[i],i,false);
                if(Press==Tool.Picture)MarkRegion(d,Rect(Begin,Current),Selected<0?Regions.Count:Selected,true);
            }else{
                d.Round(42,502,115,27,5,Ink.A(Ink.Dark,231));d.Disc(55,515,3.5f,Ink.Lime);
                d.Text("完成イメージ",66,515,13,Ink.Lime,Ink.Jb);
            }
            d.G.Restore(st);
            d.Round(28,128,736,414,10,Color.Transparent,Ink.A(Ink.White,44));
        }
        void Controls(Ink d){
            bool edit=!Ready&&!Busy;
            d.Line(782,88,782,611,Ink.Edge);
            d.Text("BOT の選択",800,97,18,Ink.White,Ink.Jp,0,true);
            d.Text(Regions.Count+" / 3",1092,98,16,Ink.Lime,Ink.Mono,2,true);
            d.Text("全身を囲むようにドラッグします。",800,135,14,Ink.Pale,Ink.Jp);
            d.Text("枠を右クリックすると削除できます。",800,159,14,Ink.Muted,Ink.Jp);
            Button(d,Tool.Undo,"1つ戻す",800,184,140,36,false,edit&&(HasHistory||Regions.Count>0));
            Button(d,Tool.Clear,"すべて解除",952,184,140,36,false,edit&&Regions.Count>0);
            d.Line(800,242,1092,242,Ink.Edge);
            d.Text("動画の長さ",800,271,16,Ink.White,Ink.Jb);
            d.Text("約 "+DurationSelected.ToString("0.#")+" 秒",1092,272,14,Ink.Muted,Ink.Jb,2);
            d.Round(800,295,292,39,7,Ink.C(0x1c1f26),Ink.Edge);
            for(int i=0;i<4;i++){
                Tool id=Tool.Len5+i;int x=803+i*72;
                bool sel=LengthIndex==i;
                Area(id,x,296,71,37,edit);
                d.Round(x,298,70,33,6,sel?Ink.C(0x344327):Hot(id)?Ink.Edge:Color.Transparent);
                d.Text(Lengths[i]+"秒",x+35,314,14,sel?Ink.Lime:Ink.Pale,Ink.Jb,1);
            }
            d.Line(800,357,1092,357,Ink.Edge);
            d.Text("演出",800,384,17,Ink.White,Ink.Jp,0,true);
            d.Text("枠の色",800,426,15,Ink.Pale,Ink.Jb);
            for(int i=0;i<3;i++){
                int x=998+i*36;
                d.Round(x,416,20,20,5,Hues[i]);
                if(Style==i||Hot(Tool.Color0+i))d.Round(x-3,413,26,26,7,Color.Transparent,Style==i?Ink.White:Ink.Muted,1.6f);
                Area(Tool.Color0+i,x-6,410,32,32,edit);
            }
            Switch(d,Tool.Ring,"白い FOV 円",467,Circle);
            Track(d,Tool.Radius,802,504,219,(Angle-5)/175f,edit);
            d.Text(Angle+"°",1092,504,14,Ink.Lime,Ink.Mono,2,true);
            Switch(d,Tool.Brand,"左上のステータス",551,Brand);
            Switch(d,Tool.Flash,"冒頭にメニューを表示",595,Flash);
            if(Ready||Busy)d.Box(791,81,316,539,Ink.A(Ink.Dark,70));
        }
        void Footer(Ink d){
            d.Box(0,635,W,81,Ink.C(0x16191f));d.Line(0,635,W,635,Ink.Edge);
            if(Busy){
                d.Text(ProgressText,28,661,15,Ink.White,Ink.Jb);
                d.Text((int)(Progress*100)+"%",900,662,14,Ink.Lime,Ink.Mono,2,true);
                d.Round(28,687,872,5,2,Ink.Edge);
                if(Progress>.001)d.Round(28,687,872*(float)Progress,5,2,Ink.Lime);
                Button(d,Tool.Cancel,"中止する",931,654,161,42);return;
            }
            string text=Note;
            if(text.Length==0&&!Fixing)text=IsSample?"サンプルで動作を試せます。自分の録画は「録画を開く」から選びます。":"BOT を最大3体まで囲み、動画を作成してください。";
            if(Ready&&Armed)text="待機中です。F9 で全画面再生 / 終了。";
            if(Fixing){
                Button(d,Tool.Back,"編集に戻る",750,653,145,44);
                Button(d,Tool.Rebuild,"補正して再作成",908,653,184,44,true);
                if(text.Length==0)text="選んだ枠の BOT を囲み直してください。";
            }else if(Ready){
                Button(d,Tool.Correct,"位置補正",415,653,112,44);
                Button(d,Tool.Edit,"再編集",539,653,109,44);
                Button(d,Tool.Play,"試写",660,653,105,44);
                Button(d,Tool.Export,"MP4 保存",777,653,128,44);
                Button(d,Tool.Arm,Armed?"待機を解除":"F9 で待機",917,653,175,44,true);
            }else{
                Button(d,Tool.Build,"動画を作成",880,653,212,44,true,Regions.Count>0);
            }
            float w=Fixing?675:Ready?354:814;
            while(d.Width(text,14,Ink.Jb)>w&&text.Length>5)text=text.Substring(0,text.Length-2)+"…";
            d.Disc(34,675,4,Warning?Ink.C(0xffba68):Ink.Lime);
            d.Text(text,47,674,14,Warning?Ink.C(0xffcf93):Ink.Pale,Ink.Jb);
        }
        public void Draw(Ink d){
            parts.Clear();d.Box(0,0,W,H,Ink.C(0x111319));d.Box(0,0,W,66,Ink.C(0x171a20));d.Line(0,66,W,66,Ink.Edge);
            d.Mark(26,13,36,Ink.Lime);d.Text("VANTA",70,32,24,Ink.White,Ink.Heavy);
            d.Text("REPLAY",170,34,17,Ink.Lime,Ink.Mono,0,true);
            d.Line(249,22,249,45,Ink.C(0x383e48));d.Text("録画エディター",267,32,15,Ink.Pale,Ink.Jb);
            Button(d,Tool.Sample,"サンプルに戻す",722,14,147,38,false,!Busy);
            Button(d,Tool.Open,"録画を開く",881,14,126,38,false,!Busy);
            if(Hot(Tool.Minimize))d.Round(1021,12,41,42,5,Ink.Edge);
            if(Hot(Tool.Close))d.Round(1068,12,41,42,5,Ink.C(0xb73347));
            d.Icon("min",1041,33,19,Ink.White);d.Icon("close",1089,33,19,Ink.White);
            Area(Tool.Minimize,1021,12,41,42);Area(Tool.Close,1068,12,41,42);
            ImageArea(d);
            if(Fixing){CorrectionUI(d);Footer(d);return;}
            Controls(d);
            if(!Ready)Timeline(d);
            else{
                d.Text("再生中の操作",28,574,15,Ink.White,Ink.Jb);
                d.Text("F6   表示切替　　 F7   メニュー　　 F8   ネタばらし　　 Space   一時停止　　 Esc   閉じる",28,605,14,Ink.Pale,Ink.Jb);
                d.Text("このモニターで全画面再生　·　待機中は F9 で再生 / 終了",764,574,13,Ink.Muted,Ink.Jp,2);
            }
            Footer(d);d.Round(.5f,.5f,W-1,H-1,0,Color.Transparent,Ink.Edge);
        }
    }
}
