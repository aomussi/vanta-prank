using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Vanta {
    // Every clickable rectangle is registered during the same layout pass that
    // paints it. Input always uses the virtual coordinates of the drawn panel.
    internal sealed partial class PanelUI {
        sealed class Area {
            public string Name;
            public RectangleF Rect;
            public Action Click;
            public Action<float> Slide;
        }
        readonly Options options;
        readonly List<Area> areas=new List<Area>();
        Area down;
        float grabX,grabY;
        string over="",drop="";
        Action drawList;
        Ink pen;
        public int Tab {get;private set;}
        public bool Dirty=true;
        public int Edits {get;private set;}
        public Action<float,float> Translate;
        public Action ResetLocation=null;
        public Action Close=null;
        public bool Captured {get{return down!=null;}}
        public bool IsMoving {get{return down!=null&&down.Name=="title";}}
        public bool Popup {get{return drop.Length>0;}}
        public PanelUI(Options opt){options=opt;}
        void Add(string name,float x,float y,float w,float h,Action click,Action<float> slide=null){
            areas.Add(new Area{Name=name,Rect=new RectangleF(x,y,w,h),Click=click,Slide=slide});
        }
        Area Find(float x,float y){
            for(int i=areas.Count-1;i>=0;i--)if(areas[i].Rect.Contains(x,y))return areas[i];
            return null;
        }
        public Cursor CursorAt(float x,float y){
            Area a=down??Find(x,y);
            if(a==null||a.Name=="dismiss")return Cursors.Default;
            if(a.Name=="title")return Cursors.SizeAll;
            return a.Slide==null?Cursors.Hand:Cursors.SizeWE;
        }
        void Adjust(float x){
            if(down==null||down.Slide==null)return;
            float fraction=(x-down.Rect.Left-7)/(down.Rect.Width-14);
            down.Slide(Math.Max(0,Math.Min(1,fraction)));Edits++;Dirty=true;
        }
        public void Press(float x,float y){
            down=Find(x,y);grabX=x;grabY=y;
            over=down==null?"":down.Name;
            Adjust(x);Dirty=true;
        }
        public void Move(float x,float y) {
            if(IsMoving&&Translate!=null) {
                Translate(x-grabX,y-grabY);return;
            }
            if(down!=null&&down.Slide!=null){Adjust(x);return;}
            Area a=Find(x,y);string id=a==null?"":a.Name;
            if(over!=id){over=id;Dirty=true;}
        }
        public void Release(float x,float y){
            Area here=Find(x,y);
            Area original=down;
            if(original==null)return;
            if(original.Slide!=null)Adjust(x);
            down=null;Dirty=true;
            if(here!=null&&here.Name==original.Name&&original.Click!=null){
                original.Click();Edits++;
            }
            Move(x,y);
        }
        public void Cancel(){
            down=null;over="";drop="";Dirty=true;
        }
        public void Escape(){
            bool open=Popup;Cancel();if(!open&&Close!=null)Close();
        }
        public void ResetPage(){
            Tab=0;Cancel();
        }
        bool Hot(string id){return over==id||(down!=null&&down.Name==id)||drop==id;}
    }
}
