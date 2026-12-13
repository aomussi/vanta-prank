using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Drawing.Imaging;

namespace Vanta {
    internal sealed class Ink {
        public readonly Graphics G;
        public const string Normal="Segoe UI", Semi="Segoe UI Semibold", Heavy="Segoe UI Black",
            Mono="Consolas", Jp="Yu Gothic UI", Jb="Yu Gothic UI Semibold", Wide="Bahnschrift";
        public static readonly Color Lime=C(0xb6fa56), White=C(0xf3f6f9), Pale=C(0xc2c7cf), Muted=C(0x959ca8),
            Edge=C(0x30343c), Dark=C(0x0e1015), Panel=C(0x191c23), Pink=C(0xff5063);
        static readonly Dictionary<string,Font> Fonts=new Dictionary<string,Font>();
        static readonly StringFormat[] Aligns=new StringFormat[3];
        static Ink(){
            for(int i=0;i<3;i++){
                StringFormat sf=(StringFormat)StringFormat.GenericTypographic.Clone();
                sf.Alignment=(StringAlignment)i; sf.LineAlignment=StringAlignment.Center;
                sf.FormatFlags |= StringFormatFlags.NoWrap | StringFormatFlags.NoClip;
                Aligns[i]=sf;
            }
        }
        public Ink(Graphics g){
            G=g; G.PageUnit=GraphicsUnit.Pixel;
            G.SmoothingMode=SmoothingMode.AntiAlias;
            G.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            G.CompositingQuality=CompositingQuality.HighSpeed;
            G.InterpolationMode=InterpolationMode.HighQualityBicubic;
        }
        public static Color C(int n){ return Color.FromArgb(255,(n>>16)&255,(n>>8)&255,n&255); }
        public static Color A(Color c,int a){ return Color.FromArgb(Math.Max(0,Math.Min(255,a)),c); }
        public static Font FontOf(string family,float size,bool bold=false){
            string k=family+"#"+size.ToString(System.Globalization.CultureInfo.InvariantCulture)+(bold?"b":"");
            Font f;
            if(!Fonts.TryGetValue(k,out f)) {
                f=new Font(family,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel); Fonts.Add(k,f);
            }
            return f;
        }
        public void Text(string s,float x,float y,float size,Color color,string face=Normal,int align=0,bool bold=false){
            using(Brush b=new SolidBrush(color)) G.DrawString(s,FontOf(face,size,bold),b,new PointF(x,y),Aligns[align]);
        }
        public float Width(string s,float size,string face=Normal,bool bold=false) {
            return G.MeasureString(s,FontOf(face,size,bold),new PointF(0,0),Aligns[0]).Width;
        }
        public void Box(float x,float y,float w,float h,Color c){
            using(Brush b=new SolidBrush(c)) G.FillRectangle(b,x,y,w,h);
        }
        public void Grad(float x,float y,float w,float h,Color a,Color b,float angle=90) {
            using(Brush p=new LinearGradientBrush(new RectangleF(x-1,y-1,w+2,h+2),a,b,angle)) G.FillRectangle(p,x,y,w,h);
        }
        public void Line(float x,float y,float u,float v,Color c,float t=1,bool soft=false){
            using(Pen p=new Pen(c,t)){ if(soft) p.StartCap=p.EndCap=LineCap.Round; G.DrawLine(p,x,y,u,v); }
        }
        public void Disc(float x,float y,float r,Color c){
            using(Brush b=new SolidBrush(c)) G.FillEllipse(b,x-r,y-r,r*2,r*2);
        }
        public void Ring(float x,float y,float r,Color c,float thick=1){
            using(Pen p=new Pen(c,thick)) G.DrawEllipse(p,x-r,y-r,r*2,r*2);
        }
        public void Arc(float x,float y,float r,float start,float span,Color c,float thick=1){
            using(Pen p=new Pen(c,thick)){p.StartCap=p.EndCap=LineCap.Round;G.DrawArc(p,x-r,y-r,r*2,r*2,start,span);}
        }
        static GraphicsPath Rounded(float x,float y,float w,float h,float r){
            GraphicsPath p=new GraphicsPath();
            float z=Math.Min(Math.Min(w,h),2*r);
            if(z<=0) p.AddRectangle(new RectangleF(x,y,w,h));
            else {
                p.AddArc(x,y,z,z,180,90); p.AddArc(x+w-z,y,z,z,270,90);
                p.AddArc(x+w-z,y+h-z,z,z,0,90); p.AddArc(x,y+h-z,z,z,90,90);
            }
            p.CloseFigure();return p;
        }
        public void Round(float x,float y,float w,float h,float r,Color color,Color? edge=null,float thick=1){
            using(GraphicsPath p=Rounded(x,y,w,h,r)){
                if(color.A>0) using(Brush b=new SolidBrush(color)) G.FillPath(b,p);
                if(edge.HasValue) using(Pen b=new Pen(edge.Value,thick)) G.DrawPath(b,p);
            }
        }
        public void Clip(float x,float y,float w,float h,float r) {
            using(GraphicsPath p=Rounded(x,y,w,h,r)) G.SetClip(p,CombineMode.Intersect);
        }
        static PointF[] Points(float[] a) {
            PointF[] pts=new PointF[a.Length/2];
            for(int i=0;i<pts.Length;i++) pts[i]=new PointF(a[2*i],a[2*i+1]);
            return pts;
        }
        public void Poly(Color c,params float[] a){ using(Brush b=new SolidBrush(c)) G.FillPolygon(b,Points(a)); }
        public void Path(Color c,float t,params float[] a){
            using(Pen p=new Pen(c,t)){
                p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
                G.DrawLines(p,Points(a));
            }
        }
        public void Mark(float x,float y,float size,Color c) {
            GraphicsState st=G.Save();G.TranslateTransform(x,y);G.ScaleTransform(size/36,size/36);
            Poly(c,0,5,9,5,18,21,27,5,36,5,20,33,16,33);
            Poly(c,13,5,23,5,18,14); G.Restore(st);
        }
        public void Icon(string kind,float x,float y,float size,Color c) {
            GraphicsState st=G.Save(); G.TranslateTransform(x,y);G.ScaleTransform(size/20,size/20);
            const float w=1.65f; Color clear=Color.Transparent;
            switch(kind) {
                case "grid":
                    for(int i=-1;i<=1;i+=2) for(int j=-1;j<=1;j+=2)
                        Round(5*i-3.2f,5*j-3.2f,6.4f,6.4f,1.4f,c);
                    break;
                case "aim":
                    Ring(0,0,7,c,w); Disc(0,0,1.7f,c);
                    Line(0,-10,0,-5,c,w);Line(-10,0,-5,0,c,w);Line(5,0,10,0,c,w);Line(0,5,0,10,c,w);break;
                case "eye":
                    using(Pen p=new Pen(c,w)){G.DrawBezier(p,-9.4f,0,-4,-8.7f,4,-8.7f,9.4f,0);
                        G.DrawBezier(p,-9.4f,0,-4,8.7f,4,8.7f,9.4f,0);}
                    Ring(0,0,2.6f,c,w);break;
                case "sliders":
                    for(int i=-1;i<=1;i++){int a=i==0?4:-3;
                        Line(-8,i*6,a-2,i*6,c,w,true);Line(a+2,i*6,8,i*6,c,w,true);Ring(a,i*6,2,c,w);}
                    break;
                case "folder":
                    Path(c,w,-8,-6,-2,-6,0,-4,8,-4,8,6,-8,6,-8,-6);Line(-8,-1,8,-1,c,w);break;
                case "screen":
                    Round(-9,-7.5f,18,12.5f,2,clear,c,w);Line(-4,8.5f,4,8.5f,c,w,true);Line(0,5,0,8,c,w);break;
                case "down":Path(c,2,-5,-2,0,3,5,-2);break;
                case "check":Path(c,2.6f,-6,0,-2,4,6,-5);break;
                case "close":Path(c,w,-5,-5,5,5);Path(c,w,5,-5,-5,5);break;
                case "min":Line(-6,0,6,0,c,w);break;
                case "start":Poly(c,-5,-8,8,0,-5,8);break;
                case "clock":Ring(0,0,8,c,w);Path(c,w,0,-4,0,0,4,2);break;
                case "bolt":Poly(c,2,-10,-7,1,-1,1,-2,10,7,-2,1,-2);break;
            }
            G.Restore(st);
        }
        public static Bitmap Canvas(int w,int h){return new Bitmap(w,h,PixelFormat.Format32bppPArgb);}
    }
}
