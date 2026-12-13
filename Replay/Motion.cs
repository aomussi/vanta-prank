using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Vanta {
    internal sealed class Options {
        public bool Menu=true,Right=false;
        public int Profile=0;
        public Population PreviewPlayers=new Population();
        public DisplaySettings[] Profiles={DisplaySettings.Preset(0),DisplaySettings.Preset(1),DisplaySettings.Preset(2)};
        public DisplaySettings Values { get{return Profiles[Profile];} }
        public bool Esp {get{return Values.Players;} set{Values.Players=value;}}
        public int SizeIndex=1;
        public float MenuScale {get{return SizeIndex==0?.82f:SizeIndex==2?1.23f:1;}}
        public Options Copy(){return (Options)MemberwiseClone();}
    }
    internal struct World {
        public float Scale,Width,Height;
        public readonly Options Opt;
        public World(int w,int h,Options opt){
            Opt=opt;
            Scale=Math.Min(w/1750f,h/1080f);
            Width=w/Scale; Height=h/Scale;
        }
        public float MidY {get{return Height*.50f;}}
        public float Spread {get{return Math.Min(Width,2250);}}
        public float PanelX {
            get{
                float room=Spread/2-Hud.MenuWidth*Opt.MenuScale;
                float offset=Math.Min(room*.47f,185);
                if(Opt.SizeIndex==2)offset=Math.Min(95,offset);
                return Opt.Right?Width/2+Spread/2-offset-Hud.MenuWidth*Opt.MenuScale:Width/2-Spread/2+offset;
            }
        }
        public float PanelY { get{return MidY-Hud.MenuHeight*Opt.MenuScale/2;} }
    }
    internal struct Actor {
        public float X,Y,H,HalfWidth,Phase,Turn,Vital,Stride,Bend,Body;
        public string Name,Distance;
        public int Meters;
        public float Pulse;
        public bool Lock;
        public Actor(World world,int k,double t) {
            HalfWidth=0;
            double a=t*.62;
            double travel=Math.Sin(a*1.21+.62)*.013+Math.Sin(a*.47)*.021;
            double lean=Math.Sin(a*1.18)*4;
            double x,y,h,speed,dist;
            if(k==0) {
                x=.068+.013*Math.Sin(1.8*a)+.010*Math.Sin(a*.66);
                y=137+lean+7*Math.Sin(.77*a);
                h=183+9*Math.Sin(a*.77);
                dist=37-2*Math.Sin(a*.77);
                speed=Math.Cos(1.8*a);
                Name="kuro_17"; Vital=.87f;
            }else if(k==1){
                x=.193+.033*Math.Sin(a*1.27+1.2);
                y=43+lean+6*Math.Sin(a+.6);
                h=102+7*Math.Sin(a+.6);
                dist=76-5*Math.Sin(a+.6);
                speed=Math.Cos(a*1.27+1.2);
                Name="sora_ttv"; Vital=.51f;
            }else{
                x=.333+.036*Math.Sin(a*1.48+2.6);
                y=103+lean+14*Math.Sin(a*.81+1);
                h=148+15*Math.Sin(a*.81+1);
                dist=48-4*Math.Sin(a*.81+1);
                speed=Math.Cos(a*1.48+2.6);
                Name="n1tro";Vital=1;
            }
            // All movement is scripted locally and depends only on elapsed time.
            double jump=(t+6.6)%9.1;
            double lift=k==2&&jump<.82?4*jump*(.82-jump)/(.82*.82):0;
            double duck=(t+5.1)%9.6;
            double crouch=k==0&&duck<1.45?Math.Min(1,Math.Min(duck,1.45-duck)*4):0;
            Bend=(float)(crouch*.74+lift*.52);
            Body=(float)h;
            H=Body*(1-.255f*Bend);
            Meters=(int)Math.Round(dist);
            Distance=Meters.ToString()+"m";
            X=world.Width/2+world.Spread*(float)(x+travel)*(world.Opt.Right?-1:1);
            Stride=(float)(.20+.8*Math.Abs(speed))*(1-Bend);
            Phase=(float)(t*(k==1?6.25:5.1)+k*4.7);
            Turn=(float)Math.Tanh(4*speed)*(world.Opt.Right?-1:1);
            Y=world.MidY+(float)(y-74*lift)+(float)Math.Cos(Phase*2)*1.3f*Stride;
            DisplaySettings v=world.Opt.Values;
            Pulse=(float)(.5+.5*Math.Sin(t*19/(1+v.Smooth*.055f)));
            // Only the closest drawn prop can show the LOCKED badge.
            double dx=X-world.Width/2,dy=Y-world.MidY-H*.55;
            Lock=v.Aim&&k==0&&dx*dx+dy*dy<=v.Radius*v.Radius;
        }
    }
    internal static partial class Hud {
        static void Skeleton(Ink d,Actor a,Color c,float t){
            float h=a.Body, sway=(float)Math.Sin(a.Phase), step=sway*h*.067f*a.Stride;
            float l=(float)Math.Max(0,Math.Cos(a.Phase))*.074f*h*a.Stride, r=(float)Math.Max(0,-Math.Cos(a.Phase))*.074f*h*a.Stride;
            float bias=a.Turn*h*(.041f+.033f*a.Bend),hip=-bias*.3f, shoulder=bias*.8f;
            float neck=-h*.80f, waist=-h*.463f;
            float drop=h-a.H;
            GraphicsState upper=d.G.Save();d.G.TranslateTransform(0,drop);
            d.Ring(bias*1.5f,-h*.877f,h*.054f,c,t);
            d.Path(c,t,bias*1.4f,-h*.82f,shoulder,neck,bias*.1f,-h*.641f,hip,waist);
            d.Path(c,t,shoulder-h*.108f,neck+h*.05f,shoulder,neck,shoulder+h*.108f,neck+h*.05f);
            d.Path(c,t,shoulder-h*.108f,neck+h*.05f,-h*.14f-step*.21f,-h*.583f,bias+h*.029f-step*.3f,-h*.690f);
            d.Path(c,t,shoulder+h*.108f,neck+h*.05f,h*.143f+step*.18f,-h*.612f,bias+h*.073f,-h*.72f);
            d.Path(c,t,hip-.049f*h,waist+.028f*h,hip,waist,hip+.049f*h,waist+.028f*h);
            d.G.Restore(upper);
            for(int k=-1;k<=1;k+=2){
                float lift=k<0?l:r;
                float footX=hip+k*(.104f*h+step)+bias*.25f;
                float kneeX=hip+k*(.081f*h+step*.54f+.070f*h*a.Bend)+bias*.8f;
                d.Path(c,t,hip+k*h*.049f,waist+h*.028f+drop,kneeX,-h*.232f-lift*.49f+drop*.30f,footX,-h*.057f-lift,footX+bias*.82f,-h*.041f-lift);
            }
        }
        static void Corners(Ink d,float w,float h,Color c,float stroke) {
            float l=w*.47f;
            for(int i=-1;i<=1;i+=2) for(int j=0;j<=1;j++) {
                float y=-h*j;
                d.Path(c,stroke,i*(w-l),y,i*w,y,i*w,y+(j==0?-l:l));
            }
        }
        public static void Marker(Ink d,Actor a,DisplaySettings v) {
            float h=a.H,w=a.HalfWidth>0?a.HalfWidth:a.Body*.235f;
            Color red=DisplaySettings.Colors[v.BoxColor],shadow=Ink.A(Ink.C(0x090910),198);
            if(v.Box){
                if(v.Fill)d.Box(-w,-h,2*w,h,Ink.A(red,v.Shade*255/100));
                if(v.BoxStyle!=1){
                    d.Round(-w,-h,2*w,h,0,Color.Transparent,Ink.A(Ink.Dark,175),3.2f);
                    d.Round(-w,-h,2*w,h,0,Color.Transparent,Ink.A(red,212),v.BoxStyle==0?1:1.8f);
                }
                if(v.BoxStyle!=2){Corners(d,w,h,shadow,3.6f);Corners(d,w,h,red,2.2f);}
            }
            if(v.Bars){
                float health=h*a.Vital;
                d.Box(-w-9,-h-1,5,h+2,shadow);
                d.Box(-w-8,-health,3,health,DisplaySettings.Colors[v.BarColor]);
                for(int j=1;j<4;j++) d.Line(-w-8,-h*j/4,-w-5,-h*j/4,Ink.A(Ink.Dark,174));
            }
            if(v.Skeleton) {
                Skeleton(d,a,Ink.A(Ink.C(0x1c0b16),172),3.8f);
                Skeleton(d,a,DisplaySettings.Colors[v.BonesColor],1.95f);
            }
            if(v.Tags){
                float labelWidth=d.Width(a.Name,14,Ink.Semi)+d.Width(a.Distance,14,Ink.Mono,true)+29;
                d.Round(-labelWidth/2,-h-27,labelWidth,22,3,Ink.A(Ink.C(0x0c0c11),226));
                d.Text(a.Name,8-labelWidth/2,-h-16.8f,14,Ink.White,Ink.Semi);
                d.Text(a.Distance,labelWidth/2-8,-h-16,14,Ink.C(0xff98a0),Ink.Mono,2,true);
            }
            if(a.Lock&&!v.Silent&&v.LockLabel){
                float bias=a.Turn*a.Body*(.041f+.033f*a.Bend);
                float jx=bias*(v.Bone==0?1.5f:v.Bone==1?.1f:-.3f);
                float jy=a.Body-h-a.Body*(v.Bone==0?.877f:v.Bone==1?.641f:.463f);
                d.Disc(jx,jy,4.5f,Ink.A(Ink.Dark,195));d.Disc(jx,jy,3.3f,red);
                d.Ring(jx,jy,6+a.Pulse*3,Ink.A(red,200),1.4f);
                d.Round(-43,6,86,20,3,Ink.A(Ink.C(0x19070c),224));
                d.Icon("aim",-30,16,13,red);
                d.Text("LOCKED",-18,16,13,Ink.C(0xff8991),Ink.Mono,0,true);
            }
        }
        public static void Render(Ink d,World w,double t,string key,PanelUI ui=null,double? motion=null) {
            GraphicsState st=d.G.Save();
            d.G.ScaleTransform(w.Scale,w.Scale);
            DisplaySettings v=w.Opt.Values;
            Fov(d,w.Width/2,w.MidY,v);
            GraphicsState part=d.G.Save();
            if(v.Strip){
                PointF loc=StripAt(w);d.G.TranslateTransform(loc.X,loc.Y);Strip(d,t,v);
            }
            d.G.Restore(part);
            Population group=w.Opt.PreviewPlayers;
            group.Update(v,t);
            if(v.Players)for(int k=0;k<3;k++){
                byte alpha=group.Opacity(k);
                if(alpha==0)continue;
                Actor a=new Actor(w,k,motion??(v.Animate?t*v.Speed/100:0));
                if(!v.DrawActor(k,a))continue;
                part=d.G.Save(); d.G.TranslateTransform(a.X,a.Y);Population.PaintMarker(d,a,v,alpha);d.G.Restore(part);
            }
            if(w.Opt.Menu) {
                d.G.TranslateTransform(w.PanelX,w.PanelY);d.G.ScaleTransform(w.Opt.MenuScale,w.Opt.MenuScale);
                (ui??new PanelUI(w.Opt)).Draw(d,key);
            }
            d.G.Restore(st);
        }
        public const double RevealTime=5.5;
        public static void Reveal(Ink d,double t) {
            float appear=(float)Math.Min(t/.37,1);
            float zoom=1+(float)(Math.Pow(appear-1,2)*(3.5*appear-1));
            float end=(float)Math.Max(0,1-(RevealTime-t)/.32);
            zoom*=1-end*end;
            Color[] colors={Ink.Lime,Ink.C(0xff6583),Ink.C(0x78e6ff),Ink.C(0xffd34c),Ink.C(0xbba5ff),Ink.White};
            Random rnd=new Random(688);
            for(int i=0;i<124;i++){
                double age=t-rnd.NextDouble()*.28;
                float start=(i%2==0?1:-1);
                double vx=(rnd.NextDouble()-.34)*430,vy=-rnd.NextDouble()*430-154;
                float x=start*(230+(float)(vx*age));
                float y=(float)(80+vy*age+158*age*age);
                if(age<0||Math.Abs(x)>634||Math.Abs(y)>370)continue;
                GraphicsState item=d.G.Save();d.G.TranslateTransform(x,y);
                d.G.RotateTransform(i*10+(float)t*277);d.Box(-3,-8,6,16,colors[i%colors.Length]);d.G.Restore(item);
            }
            if(zoom<.01f)return;
            GraphicsState st=d.G.Save(); d.G.ScaleTransform(zoom,zoom);
            for(int i=18;i>0;i-=2)d.Round(-380-i,-127-i,760+2*i,270+2*i,22+i,Ink.A(Color.Black,17));
            d.Round(-380,-135,760,270,20,Ink.C(0x101318),Ink.A(Ink.Lime,195),2);
            d.Round(-105,-109,210,32,16,Ink.Lime);
            d.Text("J U S T   A   P R A N K",0,-93,14,Ink.Dark,Ink.Mono,1,true);
            d.Text("ドッキリ大成功！",0,-16,78,Ink.White,Ink.Jp,1,true);
            d.Text("チートっぽい表示は、全部ニセモノです。",0,70,27,Ink.Lime,Ink.Jb,1);
            d.Round(-196,111,392,4,2,Ink.C(0x333a3d));
            d.Round(-196,111,392*(1-(float)(t/RevealTime)),4,2,Ink.Lime);
            d.G.Restore(st);
        }
    }
}
