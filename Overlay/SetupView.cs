using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Vanta {
    internal enum ButtonId { None, Edit, Done, Fov, Demo, Display, Both, Menu, Esp, Auto, Zero, One, Two, Three, Less, More, Left, Right, Small, Medium, Large, Shortcuts, Wait, Start, Minimize, Quit }
    internal struct Hit {
        public ButtonId Id; public Rectangle R;
        public Hit(ButtonId id,int x,int y,int w,int h) {Id=id;R=new Rectangle(x,y,w,h);}
    }
    internal sealed class SetupView : IDisposable {
        public const int W=1040,H=620;
        public static readonly Rectangle Preview = new Rectangle(28,124,624,351);
        public static readonly Hit[] Buttons = {
            new Hit(ButtonId.Edit,297,79,167,35),new Hit(ButtonId.Fov,912,155,100,34),
            new Hit(ButtonId.Demo,474,79,178,35),new Hit(ButtonId.Display,685,108,327,42),
            new Hit(ButtonId.Both,688,192,107,36), new Hit(ButtonId.Menu,795,192,107,36), new Hit(ButtonId.Esp,902,192,107,36),
            new Hit(ButtonId.Auto,688,273,81,36),new Hit(ButtonId.Zero,769,273,60,36),
            new Hit(ButtonId.One,829,273,60,36),new Hit(ButtonId.Two,889,273,60,36),new Hit(ButtonId.Three,949,273,60,36),
            new Hit(ButtonId.Less,912,236,33,32),new Hit(ButtonId.More,979,236,33,32),
            new Hit(ButtonId.Left,688,353,65,36),new Hit(ButtonId.Right,753,353,65,36),
            new Hit(ButtonId.Small,840,353,56,36),new Hit(ButtonId.Medium,896,353,57,36),new Hit(ButtonId.Large,953,353,56,36),
            new Hit(ButtonId.Shortcuts,685,430,327,43),
            new Hit(ButtonId.Wait,685,549,138,48), new Hit(ButtonId.Start,835,549,177,48),
            new Hit(ButtonId.Minimize,947,9,38,42), new Hit(ButtonId.Quit,989,9,40,42)
        };
        public readonly Options O;
        public readonly PanelUI Editor;
        public bool Editing;
        public static readonly Rectangle Done=new Rectangle(622,531,390,48);
        public const int EditX=28, EditY=89;
        public string MonitorText="";
        public bool Single;
        public ButtonId Hover,Press,Focus;
        public double PreviewTime,PartyTime=-1;
        public bool Playing {get{return PartyTime>=0;}}
        Bitmap landscape;
        public SetupView(Options options) {
            O=options;
            Editor=new PanelUI(O);
            Editor.Close=delegate{Editing=false;};
        }
        public void ReleaseImage(){if(landscape!=null){landscape.Dispose();landscape=null;}}
        public void Dispose(){ReleaseImage();}
        public static Rectangle Region(ButtonId id){
            foreach(Hit h in Buttons) if(h.Id==id)return h.R;
            return Rectangle.Empty;
        }
        public bool Available(ButtonId id){
            if(id==ButtonId.Display)return !Single;
            if(id==ButtonId.Less)return O.Values.Choice<0&&O.Values.Limit>1;
            if(id==ButtonId.More)return O.Values.Choice<0&&O.Values.Limit<3;
            return true;
        }
        public ButtonId At(int x,int y) {
            if(Editing){
                if(Done.Contains(x,y))return ButtonId.Done;
                if(y>61)return ButtonId.None;
            }
            if(Preview.Contains(x,y)&&!Playing)return ButtonId.Edit;
            foreach(Hit h in Buttons) if(h.R.Contains(x,y)&&Available(h.Id))return h.Id;
            return ButtonId.None;
        }
        public static string Key(int mode,int slot){
            if(slot==3)return "Ctrl+Shift+Q";
            string prefix=new string[]{"","Ctrl+","Shift+","Ctrl+Alt+"}[mode];
            return prefix+"F"+(6+slot);
        }
        public static string Group(int mode){
            return new string[]{"F6  /  F7  /  F8","Ctrl  +  F6  /  F7  /  F8","Shift  +  F6  /  F7  /  F8","Ctrl + Alt  +  F6  /  F7  /  F8"}[mode];
        }
        void PreviewImage(Ink d) {
            Rectangle r=Editing?new Rectangle(622,134,390,219):Preview;
            if(landscape==null) landscape=Scenery.Make(1248,702);
            GraphicsState st=d.G.Save();
            d.Clip(r.X,r.Y,r.Width,r.Height,10);
            d.G.DrawImage(landscape,r);
            d.G.TranslateTransform(r.X,r.Y);d.G.ScaleTransform(r.Width/1920f,r.Height/1080f);
            if(Playing) {
                d.G.TranslateTransform(960,540);Hud.Reveal(d,PartyTime);
            }else{
                Options opt=O;
                if(Editing){opt=O.Copy();opt.Menu=false;}
                Hud.Render(d,new World(1920,1080,opt),PreviewTime,Key(O.Keys,1));
            }
            d.G.Restore(st);
            d.Round(r.X,r.Y,r.Width,r.Height,10,Color.Transparent,Ink.A(Ink.White,38));
        }
        bool Hot(ButtonId id) {return id==Hover||id==Press;}
        void Segment(Ink d,ButtonId id,string text,bool active) {
            Rectangle r=Region(id);
            Color fill=Press==id?Ink.C(0x373e46):active?Ink.C(0x303a26):Hot(id)?Ink.C(0x282c34):Color.Transparent;
            d.Round(r.X,r.Y,r.Width,r.Height,6,fill,active?Ink.A(Ink.Lime,86):(Color?)null);
            d.Text(text,r.X+r.Width*.5f,r.Y+r.Height*.5f-1,15,active?Ink.Lime:Hot(id)?Ink.White:Ink.Pale,Ink.Jb,1);
        }
        void Drop(Ink d,ButtonId id,string text,bool screen,bool single) {
            Rectangle r=Region(id);float y=r.Y+.5f*r.Height;
            d.Round(r.X,r.Y,r.Width,r.Height,8,Hot(id)&&!single?Ink.C(0x242832):Ink.C(0x1b1e25),Hot(id)&&!single?Ink.Muted:Ink.Edge);
            if(screen)d.Icon("screen",r.X+23,y,18,Ink.Pale);
            d.Text(text,r.X+(screen?44:16),y-1,screen?14:15,Ink.White,screen?Ink.Jb:Ink.Semi);
            if(!single)d.Icon("down",r.Right-21,y,16,Ink.Muted);
        }
        void CountControl(Ink d) {
            DisplaySettings v=O.Values;
            d.Text("敵の数",685,252,14,Ink.Pale,Ink.Jb);
            if(v.Choice<0) {
                d.Text("自動の上限",900,252,13,Ink.Muted,Ink.Jb,2);
                d.Text(v.Limit+"体",962,252,14,Ink.White,Ink.Jb,1);
                foreach(ButtonId id in new[]{ButtonId.Less,ButtonId.More}){
                    Rectangle r=Region(id);bool enabled=Available(id);
                    d.Round(r.X+2,r.Y+3,r.Width-4,r.Height-6,6,Hot(id)?Ink.C(0x354328):Ink.C(0x1c1f26),Ink.Edge);
                    float x=r.X+r.Width*.5f; Color color=enabled?Ink.Lime:Ink.C(0x525965);
                    d.Line(x-5,252,x+5,252,color,1.65f,true);
                    if(id==ButtonId.More)d.Line(x,247,x,257,color,1.65f,true);
                }
            }else{
                d.Text(v.Choice==0?"敵の枠を非表示":v.Choice+"体に固定",1012,252,13,Ink.Muted,Ink.Jb,2);
            }
            d.Round(685,270,327,42,8,Ink.C(0x1a1d24),Ink.Edge);
            Segment(d,ButtonId.Auto,"自動",v.Choice<0);
            for(int n=0;n<4;n++)Segment(d,ButtonId.Zero+n,n.ToString(),v.Choice==n);
        }
        void ActionButton(Ink d,ButtonId id,string icon,string text,bool accent){
            Rectangle r=Region(id);
            Color fg=accent?Ink.C(0x18240d):Ink.White;
            Color fill=accent?(id==Press?Ink.C(0x95d345):Hot(id)?Ink.C(0xcbff85):Ink.Lime):(id==Press?Ink.C(0x17191e):Hot(id)?Ink.C(0x31363e):Ink.C(0x21252d));
            d.Round(r.X,r.Y,r.Width,r.Height,8,fill,accent?fill:Ink.C(0x3a3f47));
            float x=r.X+(r.Width-d.Width(text,16,Ink.Jp,true)-28)/2;
            d.Icon(icon,x+10,r.Y+24,19,fg);
            d.Text(text,x+28,r.Y+23,16,fg,Ink.Jp,0,true);
        }
        void Shortcuts(Ink d){
            float x=28;
            string[] labels={"表示切替","メニュー","ネタばらし","終了"};
            float gap=O.Keys==0?28:O.Keys==3?9:16;
            float keySize=O.Keys==3?12:13;
            float labelSize=O.Keys==3?13:14;
            for(int i=0;i<4;i++){
                string k=Key(O.Keys,i);
                float w=d.Width(k,keySize,Ink.Mono,true)+(O.Keys==3?12:17);
                d.Round(x,559,w,28,5,Ink.C(0x22262d),Ink.C(0x3a3f48));
                d.Text(k,x+w/2,573,keySize,Ink.White,Ink.Mono,1,true);x+=w+8;
                d.Text(labels[i],x,572,labelSize,Ink.Pale,Ink.Jb);x+=d.Width(labels[i],labelSize,Ink.Jb)+gap;
            }
        }
        void DrawEditor(Ink d){
            GraphicsState st=d.G.Save();
            d.G.TranslateTransform(EditX,EditY);
            Editor.Draw(d,"Esc");d.G.Restore(st);
            d.Text("表示プレビュー",622,101,19,Ink.White,Ink.Jp,0,true);
            PreviewImage(d);
            d.Text("設定はプレビューにすぐ反映されます。",622,381,16,Ink.White,Ink.Jb);
            d.Text(Editor.Tab==2?"「Player count」で0～3体に固定できます。":"白い円の大きさは「Field of view」で調整できます。",622,421,15,Ink.Pale,Ink.Jp);
            d.Text(Editor.Tab==2?"「Auto」では「Max」を上限に敵の数が変わります。":"円の太さと透明度は「Aimbot」タブで変更します。",622,449,15,Ink.Pale,Ink.Jp);
            d.Text("すべて演出用です。ゲームには接続しません。",622,490,14,Ink.Muted,Ink.Jp);
            d.Round(Done.X,Done.Y,Done.Width,Done.Height,8,Hot(ButtonId.Done)?Ink.C(0xcfff8f):Ink.Lime);
            d.Icon("check",750,555,18,Ink.Dark);
            d.Text("完了して戻る",772,554,16,Ink.Dark,Ink.Jp,0,true);
        }
        public void Draw(Ink d,bool previewOnly=false){
            if(previewOnly){PreviewImage(d);return;}
            d.Box(0,0,W,H,Ink.C(0x111319));d.Box(0,0,W,61,Ink.C(0x15181e));
            d.Mark(27,11,36,Ink.Lime);d.Text("VANTA",71,29,24,Ink.White,Ink.Heavy);
            d.Line(176,20,176,41,Ink.C(0x3a3f48));
            d.Text(Editing?"メニューの編集":"ドッキリ用オーバーレイ",195,29,16,Ink.Pale,Ink.Jb);
            d.Line(0,61,W,61,Ink.Edge);
            if(Hot(ButtonId.Minimize))d.Round(947,9,38,42,6,Ink.Edge);
            if(Hot(ButtonId.Quit))d.Round(989,9,40,42,6,Ink.C(0xc63843));
            d.Icon("min",966,30,19,Ink.White);d.Icon("close",1009,30,20,Ink.White);
            if(Editing){DrawEditor(d);return;}
            d.Round(297,79,167,35,7,Ink.A(Ink.Lime,Hot(ButtonId.Edit)?35:15),Ink.A(Ink.Lime,65));
            d.Icon("sliders",321,96,15,Ink.Lime);d.Text("メニューを編集",341,95,14,Ink.Lime,Ink.Jb);
            d.Text("プレビュー",28,95,19,Ink.White,Ink.Jp,0,true);
            if(Hot(ButtonId.Demo))d.Round(474,79,178,35,7,Ink.A(Ink.Lime,20));
            d.Icon(Playing?"close":"start",498,96,14,Ink.Lime);
            d.Text(Playing?"プレビューに戻る":"ネタばらしを試す",515,95,14,Ink.Lime,Ink.Jb);
            PreviewImage(d);
            d.Text(O.Values.Choice<0?"自動では0～"+O.Values.Limit+"体の範囲で、架空の敵が1体ずつ現れたり消えたりします。":"表示中も「Visuals」の「Player count」で敵の数を変更できます。",28,499,14,Ink.Muted,Ink.Jp);
            d.Line(668,85,668,503,Ink.C(0x2a2e36));
            d.Text("モニター",685,88,14,Ink.Pale,Ink.Jb);
            Drop(d,ButtonId.Display,MonitorText,true,Single);
            d.Text("表示するもの",685,172,14,Ink.Pale,Ink.Jb);
            d.Text("FOV 円",961,172,14,Hot(ButtonId.Fov)?Ink.Lime:Ink.Pale,Ink.Jb,2);
            bool enabled=O.Values.CircleOn;
            d.Round(975,163,36,19,9.5f,enabled?Ink.Lime:Ink.C(0x424757));
            d.Disc(enabled?1001:985,172.5f,6.5f,enabled?Ink.Dark:Ink.White);
            d.Round(685,189,327,42,8,Ink.C(0x1a1d24),Ink.Edge);
            Segment(d,ButtonId.Both,"両方",O.Menu&&O.Esp);
            Segment(d,ButtonId.Menu,"メニュー",O.Menu&&!O.Esp);
            Segment(d,ButtonId.Esp,"敵の枠",!O.Menu&&O.Esp);
            CountControl(d);
            d.Text("メニューの位置",685,332,14,Ink.Pale,Ink.Jb);
            d.Text("メニューの大きさ",837,332,14,Ink.Pale,Ink.Jb);
            d.Round(685,350,136,42,8,Ink.C(0x1a1d24),Ink.Edge); d.Round(837,350,175,42,8,Ink.C(0x1a1d24),Ink.Edge);
            Segment(d,ButtonId.Left,"左",!O.Right);Segment(d,ButtonId.Right,"右",O.Right);
            Segment(d,ButtonId.Small,"小",O.SizeIndex==0);Segment(d,ButtonId.Medium,"標準",O.SizeIndex==1);
            Segment(d,ButtonId.Large,"大",O.SizeIndex==2);
            d.Text("ショートカット",685,412,14,Ink.Pale,Ink.Jb);
            Drop(d,ButtonId.Shortcuts,Group(O.Keys),false,false);
            d.Text("待機中は "+Key(O.Keys,0)+" で表示を開始します。",685,499,14,Ink.Muted,Ink.Jp);
            d.Box(0,526,W,94,Ink.C(0x15181e));d.Line(0,526,W,526,Ink.Edge);
            Shortcuts(d);
            ActionButton(d,ButtonId.Wait,"clock","待機する",false);
            ActionButton(d,ButtonId.Start,"start","今すぐ表示",true);
            if(Focus!=ButtonId.None){
                Rectangle r=Region(Focus);d.Round(r.X-2,r.Y-2,r.Width+4,r.Height+4,8,Color.Transparent,Ink.White,1.4f);
            }
            d.Round(.5f,.5f,W-1,H-1,0,Color.Transparent,Ink.Edge);
        }
    }
}
