using System;
using System.Drawing;

namespace Vanta {
    internal sealed class Stage : IDisposable {
        readonly Rectangle area;
        readonly World world;
        readonly string menuKey;
        readonly PanelUI ui;
        Layer strip,menu,reveal,circle;
        readonly Layer[] marks=new Layer[3];
        readonly Population group=new Population();
        readonly byte[] markerAlpha=new byte[3];
        int last=-1,previous=-1,ringKey=-1;
        double seconds=-1,motion,visibleTime;
        float panelX,panelY;
        bool moving,rendering;
        public Action RequestFrame;
        public Stage(Rectangle area,Options options,string menuKey){
            this.area=area;world=new World(area.Width,area.Height,options);this.menuKey=menuKey;
            ui=new PanelUI(options);
            ui.Close=delegate{world.Opt.Menu=false;};
            ui.Translate=delegate(float dx,float dy){
                float k=world.Opt.MenuScale;
                panelX=Math.Max(3,Math.Min(world.Width-Hud.MenuWidth*k-3,panelX+dx*k));
                panelY=Math.Max(3,Math.Min(world.Height-Hud.MenuHeight*k-3,panelY+dy*k));
                moving=true;
            };
            ui.ResetLocation=delegate{panelX=world.PanelX;panelY=world.PanelY;moving=true;};
            ui.ResetLocation();
        }
        public void FocusMenu(){
            if(menu!=null&&System.Windows.Forms.SystemInformation.VirtualScreen.IntersectsWith(area))
                menu.FocusMenu();
        }
        void Refresh(){
            if(rendering||(!ui.Dirty&&!moving))return;
            if(RequestFrame!=null)RequestFrame();
            else Frame(Math.Max(0,seconds));
        }
        public void Frame(double t){
            if(rendering)return;
            rendering=true;
            try{Paint(t);}finally{rendering=false;}
        }
        void Paint(double t) {
            float s=world.Scale;
            DisplaySettings v=world.Opt.Values;
            bool edited=previous!=ui.Edits;
            bool reorder=false;
            // F6 pauses the scene. Resuming keeps the same group and positions.
            double delta=seconds<0||t<seconds?t:t-seconds;
            visibleTime+=delta;
            if(v.Animate)motion+=delta*v.Speed/100.0;
            seconds=t;
            previous=ui.Edits;
            if(reveal!=null)reveal.Hide();
            if(v.CircleOn) {
                int key=((((v.Angle*101+v.Opacity)*51+v.Stroke)*3+v.CircleStyle)*2)+(v.Edge?1:0);
                if(circle==null)circle=new Layer(736,736,s);
                if(!circle.Visible||key!=ringKey){
                    reorder|=!circle.Visible;ringKey=key;
                    Hud.Fov(circle.Begin(s,368,368),0,0,v);
                    circle.Present(area,world.Width/2-368,world.MidY-368,s);
                }
            }else if(circle!=null)circle.Hide();
            if(v.Strip){
                if(strip==null)strip=new Layer(308,40,s);
                if(!strip.Visible||last!=(int)(t*1.7)||edited){
                    reorder|=!strip.Visible;
                    PointF at=Hud.StripAt(world);
                    Hud.Strip(strip.Begin(s,3,3),t,v);
                    strip.Present(area,at.X-3,at.Y-3,s);
                    last=(int)(t*1.7);
                }
            }else if(strip!=null)strip.Hide();
            group.Update(v,visibleTime);
            for(int i=0;i<3;i++){
                byte alpha=group.Opacity(i);
                Actor a=new Actor(world,i,motion);
                if(alpha==0||!v.DrawActor(i,a)){
                    if(marks[i]!=null)marks[i].Hide();
                    continue;
                }
                if(marks[i]==null)marks[i]=new Layer(164,262,s);
                reorder|=!marks[i].Visible;
                if(v.Animate||!marks[i].Visible||edited||markerAlpha[i]!=alpha){
                    Hud.Marker(marks[i].Begin(s,82,231),a,v);
                    marks[i].Present(area,a.X-82,a.Y-231,s,alpha);
                    markerAlpha[i]=alpha;
                }
            }
            if(world.Opt.Menu){
                float k=world.Opt.MenuScale;
                if(menu==null){
                    menu=new Layer(Hud.MenuWidth+28,Hud.MenuHeight+32,s*k,ui);
                    menu.InputChanged=Refresh;
                }
                bool paint=ui.Dirty||!menu.Visible;
                if(paint)ui.Draw(menu.Begin(s*k,14,14),menuKey);
                if(paint||moving)menu.Present(area,panelX-14*k,panelY-14*k,s);
                moving=false;
                if(reorder)menu.Raise();
            }else if(menu!=null)menu.Hide();
        }
        public void Party(double t){
            if(reveal==null)reveal=new Layer(1300,770,world.Scale);
            Hud.Reveal(reveal.Begin(world.Scale,650,385),t);
            reveal.Present(area,world.Width/2-650,world.MidY-385,world.Scale);
        }
        public void Hide(){
            if(strip!=null)strip.Hide(); if(menu!=null)menu.Hide();if(reveal!=null)reveal.Hide();
            if(circle!=null)circle.Hide();
            foreach(Layer layer in marks)if(layer!=null)layer.Hide();
        }
        public void Dispose(){
            RequestFrame=null;
            if(strip!=null)strip.Dispose();
            if(menu!=null){menu.InputChanged=null;menu.Dispose();}
            if(reveal!=null)reveal.Dispose();if(circle!=null)circle.Dispose();
            foreach(Layer layer in marks)if(layer!=null)layer.Dispose();
        }
    }
}
