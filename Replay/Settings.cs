using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Vanta {
    // Only the appearance of the fictional overlay is configurable.
    internal sealed class DisplaySettings {
        public bool Aim=true, Silent=false, VisibleOnly=false, ShowCircle=true, Edge=true;
        public bool Players=true, Box=true, Skeleton=true, Bars=true, Tags=true, Fill=true;
        public bool Strip=true, Fps=true, Ping=true, Status=true, Animate=true, LockLabel=true;
        public int Bone=0,Angle=92,Smooth=34,Opacity=95,Stroke=16,CircleStyle=0;
        public int Range=320,BoxStyle=0,BoxColor=0,BonesColor=1,BarColor=2,Shade=7;
        public int Position=0,Count=-1,Limit=3,Speed=100;
        // Negative selects automatic population. Zero is the ESP off state.
        public int Choice {get{return Players?Count:0;}}
        public void SetCount(int choice){
            if(choice==0){Players=false;return;}
            Players=true;Count=choice<0?-1:Math.Min(choice,3);
        }
        public void LimitBy(int delta){Limit=Math.Max(1,Math.Min(3,Limit+delta));}
        public float Radius{get{return Angle*2f;}}
        public bool CircleOn{get{return Aim&&ShowCircle;}}
        public static readonly Color[] Colors={Ink.C(0xff4056),Ink.C(0xfffcfa),Ink.C(0x4aff83),Ink.C(0x4fecff),Ink.C(0xffc44c),Ink.C(0xe689ff)};
        public static readonly string[] ColorNames={"Coral","White","Green","Cyan","Gold","Violet"};
        public static readonly string[] ProfileNames={"ranked.cfg","clean.cfg","neon.cfg"};
        public static DisplaySettings Preset(int n){
            DisplaySettings v=new DisplaySettings();
            if(n==1){
                v.Angle=57;v.Stroke=12;v.Opacity=78;v.BoxStyle=1;v.BoxColor=1;
                v.Fill=false;v.Skeleton=false;v.Bars=false;v.Strip=false;v.Silent=true;v.Count=2;
            }
            if(n==2){
                v.Angle=118;v.Stroke=22;v.CircleStyle=1;v.BoxColor=3;v.BonesColor=4;
                v.BarColor=5;v.Shade=15;v.Position=1;v.Speed=135;
            }
            return v;
        }
        public bool DrawActor(int i,Actor a){
            return Players&&(!VisibleOnly||i!=1)&&a.Meters<=Range;
        }
    }
    internal static partial class Hud {
        public static void Fov(Ink d,float x,float y,DisplaySettings settings){
            if(!settings.CircleOn)return;
            int alpha=(int)(255*settings.Opacity/100f);
            float width=settings.Stroke/10f,r=settings.Radius;
            for(int i=settings.Edge?0:1;i<=1;i++){
                float stroke=i==0?width+1.8f:width;
                using(Pen p=new Pen(Ink.A(i==0?Color.Black:Color.White,i==0?(int)(alpha*.48f):alpha),stroke)){
                    if(settings.CircleStyle!=0) {
                        float len=settings.CircleStyle==1?11:1, gap=settings.CircleStyle==1?7:8;
                        p.DashPattern=new float[]{len/stroke,gap/stroke};
                        if(settings.CircleStyle==2)p.DashCap=DashCap.Round;
                    }
                    d.G.DrawEllipse(p,x-r,y-r,2*r,2*r);
                }
            }
        }
        public static float StripWidth(DisplaySettings v){
            return 104+(v.Fps?68:0)+(v.Ping?54:0)+(v.Status?76:0);
        }
        public static PointF StripAt(World w){
            int pos=w.Opt.Values.Position;
            return new PointF((pos%2==0)?19:w.Width-StripWidth(w.Opt.Values)-19,pos<2?17:w.Height-51);
        }
        public static void Strip(Ink d,double t,DisplaySettings v){
            int tick=(int)(t*1.7);
            string fps=(183+(int)(Math.Sin(tick*.317)*6+Math.Cos(tick*1.36)*3)).ToString();
            string ping=(23+(int)(Math.Sin(tick*.6)*3)).ToString();
            d.Round(0,0,StripWidth(v),34,5,Ink.A(Ink.C(0x101217),242),Ink.A(Ink.White,60));
            d.Mark(9,5,23,Ink.Lime);d.Text("VANTA",38,16.5f,15,Ink.White,Ink.Heavy);
            float x=100;
            if(v.Fps||v.Ping)d.Line(x,9,x,25,Ink.C(0x42454d));
            if(v.Fps){
                d.Text(fps,x+13,17,14,Ink.White,Ink.Mono,0,true);d.Text("FPS",x+41,17,13,Ink.Muted,Ink.Mono);x+=68;
            }
            if(v.Ping){
                d.Text(ping,x+10,17,14,Ink.White,Ink.Mono,0,true);d.Text("MS",x+30,17,13,Ink.Muted,Ink.Mono);x+=54;
            }
            if(v.Status){
                d.Line(x,9,x,25,Ink.C(0x42454d));d.Disc(x+16,17,3,Ink.Lime);
                d.Text("LIVE",x+26,17,13,Ink.Lime,Ink.Mono,0,true);
            }
        }
    }
}
