using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace Vanta {
    internal static partial class Hud {
        public const int MenuWidth=566, MenuHeight=490;
    }
    internal sealed partial class PanelUI {
        const int W=Hud.MenuWidth,H=Hud.MenuHeight;
        static readonly string[] tabs={"Overview","Aimbot","Visuals","Misc"};
        static readonly string[] icons={"grid","aim","eye","sliders"};
        static readonly string[] bones={"Head","Chest","Pelvis"};
        static readonly string[] strokes={"Solid","Dashed","Dotted"};
        static readonly string[] shapes={"Hybrid","Corners","Full"};
        static readonly string[] positions={"Top left","Top right","Bottom left","Bottom right"};
        static string Decimal(int n){return (n/10f).ToString("0.0",CultureInfo.InvariantCulture);}
        void Tint(string id,float x,float y,float w,float h) {
            if(Hot(id))pen.Round(x,y,w,h,5,Ink.A(Ink.Lime,down!=null&&down.Name==id?28:13));
        }
        void Toggle(float x,float y,bool on) {
            pen.Round(x-35,y-9,35,18,9,on?Ink.Lime:Ink.C(0x414757));
            pen.Disc(x-(on?9:26),y,6.2f,on?Ink.C(0x152409):Ink.White);
        }
        void Card(int x,string id,string text,string icon,bool on,Action change){
            pen.Round(x-16,124,260,308,8,Ink.C(0x191c22),Ink.C(0x2b2e36));
            Tint(id,x-10,130,248,40);
            pen.Icon(icon,x+10,150,19,on?Ink.Lime:Ink.Muted);
            pen.Text(text,x+28,149.5f,17,on?Ink.White:Ink.Muted,Ink.Semi);
            Toggle(x+228,150,on);pen.Line(x,175,x+228,175,Ink.Edge);
            Add(id,x-12,127,252,46,change);
        }
        void Check(int x,int y,string name,bool on,Action change,int sample=-1,Action<int> pick=null){
            Tint(name,x-9,y-16,246,32);
            pen.Text(name,x,y,15,Hot(name)?Ink.White:Ink.Pale,Ink.Semi);
            pen.Round(x+212,y-8,16,16,4,on?Ink.Lime:Ink.C(0x242832),on?Ink.Lime:Ink.C(0x505460));
            if(on)pen.Icon("check",x+220,y,15,Ink.Dark);
            Add(name,x-9,y-16,246,32,change);
            if(pick==null)return;
            string id=name+"-swatch";
            pen.Round(x+186,y-7,14,14,3,DisplaySettings.Colors[sample],Hot(id)?Ink.White:(Color?)null);
            Choices(id,x+180,y-14,26,28,x+74,y+17,154,DisplaySettings.ColorNames,sample,pick,true);
        }
        void Slider(int x,int y,string name,string value,int current,int min,int max,Action<int> set,int step=1){
            float fill=(float)(current-min)/(max-min);
            Tint(name,x-9,y-13,246,46);
            pen.Text(name,x,y,15,Hot(name)?Ink.White:Ink.Pale,Ink.Semi);pen.Text(value,x+228,y,14,Ink.Lime,Ink.Mono,2,true);
            pen.Round(x,y+20,228,4,2,Ink.C(0x3a404b));
            if(fill>0)pen.Round(x,y+20,228*fill,4,2,Ink.Lime);
            pen.Disc(x+228*fill,y+22,Hot(name)?10:8,Ink.A(Ink.Lime,Hot(name)?62:34));
            pen.Disc(x+228*fill,y+22,Hot(name)?6:5,Ink.Lime);
            Add(name,x-7,y-12,242,46,null,f=>set(min+(int)Math.Round((max-min)*f/step)*step));
        }
        void Button(int x,int y,string id,Action click){
            pen.Round(x,y-16,228,32,5,Hot(id)?Ink.C(0x354328):Ink.C(0x242830),Hot(id)?Ink.Lime:Ink.C(0x3b3f49));
            pen.Text(id,x+114,y-1,14,Hot(id)?Ink.Lime:Ink.White,Ink.Semi,1);Add(id,x,y-16,228,32,click);
        }
        void Choices(string id,float hitX,float hitY,float hitW,float hitH,float x,float y,float w,
                     string[] labels,int selected,Action<int> change,bool colors=false) {
            Add(id,hitX,hitY,hitW,hitH,delegate{drop=drop==id?"":id;});
            if(drop!=id)return;
            drawList=delegate{
                float h=labels.Length*30+8;
                float top=y+h>H-6?hitY-h-4:y;
                Add("dismiss",0,0,W,H,delegate{drop="";});
                pen.Round(x-3,top-2,w+6,h+7,8,Ink.A(Color.Black,133));
                pen.Round(x,top,w,h,6,Ink.C(0x22262f),Ink.C(0x474e5b));
                for(int i=0;i<labels.Length;i++){
                    int index=i;string key="item"+i;
                    float yp=top+19+30*i;
                    if(Hot(key)||i==selected)pen.Round(x+4,yp-14,w-8,28,4,Ink.A(Ink.Lime,Hot(key)?34:17));
                    if(colors)pen.Round(x+11,yp-6,12,12,3,DisplaySettings.Colors[i]);
                    pen.Text(labels[i],x+(colors?31:12),yp-.5f,14,i==selected?Ink.Lime:Ink.White,Ink.Semi);
                    if(i==selected)pen.Icon("check",x+w-17,yp,14,Ink.Lime);
                    Add(key,x+2,yp-15,w-4,30,delegate{drop="";change(index);});
                }
            };
        }
        void Select(int x,int y,string name,string[] items,int index,Action<int> set,bool colors=false){
            pen.Text(name,x,y,15,Ink.Pale,Ink.Semi);
            pen.Round(x+103,y-14,125,28,4,Ink.C(0x23272e),Hot(name)?Ink.Lime:Ink.C(0x3d434f));
            if(colors)pen.Round(x+112,y-6,12,12,3,DisplaySettings.Colors[index]);
            pen.Text(items[index],x+(colors?132:113),y-.5f,14,Ink.White,Ink.Semi);
            pen.Icon("down",x+213,y,13,Ink.Muted);
            Choices(name,x-7,y-16,242,32,x+83,y+17,145,items,index,set,colors);
        }
        void AimCard(DisplaySettings v){
            Card(32,"aim","Aimbot","aim",v.Aim,()=>v.Aim=!v.Aim);
            Check(32,198,"Silent aim",v.Silent,()=>v.Silent=!v.Silent);
            Check(32,233,"Visibility check",v.VisibleOnly,()=>v.VisibleOnly=!v.VisibleOnly);
            Select(32,268,"Target bone",bones,v.Bone,n=>v.Bone=n);
            if(Tab==0)Check(32,303,"Show FOV",v.ShowCircle,()=>v.ShowCircle=!v.ShowCircle);
            else Check(32,303,"Lock indicator",v.LockLabel,()=>v.LockLabel=!v.LockLabel);
            Slider(32,342,"Field of view",v.Angle+"°",v.Angle,5,180,n=>v.Angle=n);
            Slider(32,391,"Smoothing",Decimal(v.Smooth),v.Smooth,0,100,n=>v.Smooth=n);
        }
        void PlayersCard(int x,DisplaySettings v){
            Card(x,"players","Player ESP","eye",v.Players,()=>v.Players=!v.Players);
            Check(x,198,"Box ESP",v.Box,()=>v.Box=!v.Box,v.BoxColor,n=>v.BoxColor=n);
            Check(x,236,"Skeleton",v.Skeleton,()=>v.Skeleton=!v.Skeleton,v.BonesColor,n=>v.BonesColor=n);
            Check(x,274,"Health bar",v.Bars,()=>v.Bars=!v.Bars,v.BarColor,n=>v.BarColor=n);
            Check(x,312,"Name & distance",v.Tags,()=>v.Tags=!v.Tags);
            Check(x,350,"Filled box",v.Fill,()=>v.Fill=!v.Fill);
            Slider(x,391,"Max distance",v.Range+" m",v.Range,0,500,n=>v.Range=n,5);
        }
        void CircleCard(DisplaySettings v){
            Card(306,"circle","FOV circle","aim",v.ShowCircle,()=>v.ShowCircle=!v.ShowCircle);
            Select(306,201,"Line style",strokes,v.CircleStyle,n=>v.CircleStyle=n);
            Check(306,241,"Contrast outline",v.Edge,()=>v.Edge=!v.Edge);
            Slider(306,286,"Line width",Decimal(v.Stroke)+" px",v.Stroke,8,50,n=>v.Stroke=n);
            Slider(306,342,"Opacity",v.Opacity+"%",v.Opacity,10,100,n=>v.Opacity=n);
            Button(306,402,"Reset circle",delegate {
                v.ShowCircle=true;v.Aim=true;v.CircleStyle=0;v.Edge=true;v.Angle=92;v.Stroke=16;v.Opacity=95;
            });
        }
        void LimitButton(DisplaySettings v,int x,int delta){
            bool enabled=v.Limit+delta>=1&&v.Limit+delta<=3;
            string id="limit"+delta;
            pen.Round(x-11,238,22,22,4,Hot(id)?Ink.C(0x3a482b):Ink.C(0x242832),Ink.Edge);
            InkLimitSign(x,delta,enabled?Ink.Lime:Ink.C(0x515665));
            if(enabled)Add(id,x-14,236,28,26,delegate{v.LimitBy(delta);});
        }
        void InkLimitSign(int x,int delta,Color color){
            pen.Line(x-4,249,x+4,249,color,1.5f,true);
            if(delta>0)pen.Line(x,245,x,253,color,1.5f,true);
        }
        void StyleCard(DisplaySettings v){
            Card(306,"animate","Animation","sliders",v.Animate,()=>v.Animate=!v.Animate);
            Slider(306,201,"Movement speed",v.Speed+"%",v.Speed,25,200,n=>v.Speed=n,5);
            pen.Text("Player count",306,249,15,Ink.Pale,Ink.Semi);
            if(v.Choice<0){
                pen.Text("Max",424,249,13,Ink.Muted,Ink.Semi);
                LimitButton(v,466,-1);LimitButton(v,523,1);
                pen.Text(v.Limit.ToString(),494.5f,249,14,Ink.White,Ink.Mono,1,true);
            }else{
                pen.Text(v.Choice==0?"Off":"Fixed",534,249,14,Ink.Muted,Ink.Semi,2);
            }
            pen.Round(306,267,228,30,6,Ink.C(0x101319),Ink.Edge);
            for(int n=-1;n<4;n++){
                int selected=n;
                float x=n<0?308:368+n*41;
                float w=n<0?58:39;
                string id="count"+n;
                bool active=v.Choice==n;
                pen.Round(x,269,w,26,4,active?Ink.C(0x344528):Hot(id)?Ink.C(0x2c323a):Color.Transparent);
                pen.Text(n<0?"Auto":n.ToString(),x+w/2,281,14,active?Ink.Lime:Hot(id)?Ink.White:Ink.Pale,Ink.Semi,1);
                Add(id,x-1,267,w+2,30,()=>v.SetCount(selected));
            }
            Select(306,323,"Box style",shapes,v.BoxStyle,n=>v.BoxStyle=n);
            Slider(306,363,"Fill opacity",v.Shade+"%",v.Shade,0,45,n=>v.Shade=n);
            pen.Text("Click color squares to edit",306,411,13,Ink.Muted,Ink.Semi);
        }
        void MiscCards(DisplaySettings v) {
            Card(32,"strip","Watermark","bolt",v.Strip,()=>v.Strip=!v.Strip);
            Check(32,201,"Show FPS",v.Fps,()=>v.Fps=!v.Fps);
            Check(32,247,"Show ping",v.Ping,()=>v.Ping=!v.Ping);
            Check(32,293,"Live status",v.Status,()=>v.Status=!v.Status);
            Select(32,339,"Position",positions,v.Position,n=>v.Position=n);
            Button(32,399,"Reset watermark",delegate{v.Strip=v.Fps=v.Ping=v.Status=true;v.Position=0;});
            pen.Round(290,124,260,308,8,Ink.C(0x191c22),Ink.C(0x2b2e36));
            pen.Icon("folder",316,150,19,Ink.Lime);pen.Text("Profiles",334,149.5f,17,Ink.White,Ink.Semi);
            pen.Line(306,175,534,175,Ink.Edge);
            Select(306,201,"Current",DisplaySettings.ProfileNames,options.Profile,n=>options.Profile=n);
            pen.Text("Changes stay in this session.",306,238,14,Ink.Muted,Ink.Semi);
            Button(306,285,"Reset current profile",delegate{options.Profiles[options.Profile]=DisplaySettings.Preset(options.Profile);});
            if(ResetLocation!=null)Button(306,342,"Reset menu position",ResetLocation);
            else Button(306,342,"Next profile",delegate{options.Profile=(options.Profile+1)%3;});
            Button(306,399,Translate==null?"Done":"Hide menu",delegate{if(Close!=null)Close();});
        }
        public void Draw(Ink d,string key) {
            pen=d;areas.Clear();drawList=null;Dirty=false;
            for(int i=11;i>0;i--)d.Round(-i,3-i,W+2*i,H+2*i,12+i,Ink.A(Color.Black,8+i));
            d.Round(0,0,W,H,11,Ink.C(0x101217),Ink.C(0x494d54));
            GraphicsState st=d.G.Save(); d.Clip(0,0,W,H,11);
            d.Grad(0,0,W,62,Ink.C(0x191d22),Ink.C(0x14161c),0);
            d.Grad(0,0,268,2.6f,Ink.Lime,Ink.A(Ink.Lime,0),0);
            d.Mark(18,12,36,Ink.Lime);d.Text("VANTA",62,30,25,Ink.White,Ink.Heavy);
            d.Text("v3.9.1",168,32,13,Ink.Muted,Ink.Mono);
            d.Text("APEX LEGENDS",432,31,13,Ink.Pale,Ink.Semi,2);
            if(Translate!=null){
                Add("title",0,0,W,61,null);
                for(int i=0;i<3;i++)for(int j=0;j<2;j++)d.Disc(273+i*6,29+j*6,1.3f,Hot("title")?Ink.Pale:Ink.C(0x505660));
            }
            DisplaySettings v=options.Values;
            Color light=v.Aim||v.Players?Ink.Lime:Ink.Muted;
            d.Line(448,23,448,40,Ink.C(0x3b4048));d.Disc(468,31.5f,7,Ink.A(light,30));d.Disc(468,31.5f,3.6f,light);
            d.Text(v.Aim||v.Players?"ACTIVE":"IDLE",480,31,13,light,Ink.Mono,0,true);
            d.Line(0,61,W,61,Ink.Edge);d.Line(0,108,W,108,Ink.Edge);
            for(int i=0;i<4;i++) {
                int index=i;float x=80+135*i;
                bool selected=Tab==i;
                string id="tab"+i;
                Color c=selected?Ink.Lime:Hot(id)?Ink.White:Ink.Muted;
                if(selected){
                    d.Grad(x-64,63,128,45,Ink.A(Ink.Lime,0),Ink.A(Ink.Lime,18));
                    d.Round(x-64,106.5f,128,2.5f,1,Ink.Lime);
                }else Tint(id,x-64,65,128,39);
                float width=d.Width(tabs[i],15,Ink.Semi)+28;
                d.Icon(icons[i],x-width/2+9,85,17,c);d.Text(tabs[i],x-width/2+28,84,15,c,Ink.Semi);
                Add(id,x-67,62,134,46,delegate{Tab=index;});
            }
            if(Tab==0){AimCard(v);PlayersCard(306,v);}
            if(Tab==1){AimCard(v);CircleCard(v);}
            if(Tab==2){PlayersCard(32,v);StyleCard(v);}
            if(Tab==3)MiscCards(v);
            d.Line(0,447,W,447,Ink.Edge);
            Tint("profile",12,453,161,31);d.Icon("folder",28,468,17,Ink.Muted);
            d.Text(DisplaySettings.ProfileNames[options.Profile],46,468,13,Ink.Pale,Ink.Mono);d.Icon("down",155,468,13,Ink.Muted);
            Choices("profile",12,453,161,31,14,485,166,DisplaySettings.ProfileNames,options.Profile,n=>options.Profile=n);
            float kw=d.Width(key,13,Ink.Mono,true)+18;
            Tint("hide",441-kw,453,kw+111,31);d.Round(448-kw,457,kw,23,4,Ink.C(0x23262e),Ink.C(0x393c44));
            d.Text(key,448-kw/2,468,13,Ink.White,Ink.Mono,1,true);
            d.Text(key=="Esc"?"Done":"Toggle menu",459,468,13,Hot("hide")?Ink.Lime:Ink.Muted,Ink.Semi);
            Add("hide",441-kw,453,kw+111,31,delegate{if(Close!=null)Close();});
            if(drawList!=null)drawList();
            d.G.Restore(st); pen=null;
        }
    }
}
