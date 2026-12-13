using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace Vanta {
    internal sealed partial class StudioArt {
        public bool Fixing;
        public int Slot,Frame=1,Scrub=1;
        public Bitmap CorrectionFrame;
        public readonly Dictionary<int,float[]> Fixes=new Dictionary<int,float[]>();
        public float[][][] Paths;
        public int LastFrame {get{return Paths==null?1:Paths[0].Length-1;}}
        public void ClearFixes(){
            if(CorrectionFrame!=null){CorrectionFrame.Dispose();CorrectionFrame=null;}
            Slot=0;Frame=Scrub=1;Fixes.Clear();Paths=null;Fixing=false;
        }
        public void LoadPaths(string file){
            Paths=new JavaScriptSerializer{MaxJsonLength=4000000}.Deserialize<float[][][]>(File.ReadAllText(file));
        }
        public RectangleF BoxAt(int index,int frame){
            float[] row;
            if(Paths==null||index>=Paths.Length||frame>=Paths[index].Length)return RectangleF.Empty;
            if(Fixes.TryGetValue(frame*3+index,out row))return new RectangleF(row[2],row[3],row[4],row[5]);
            row=Paths[index][frame];
            if(row==null)return RectangleF.Empty;
            return new RectangleF(row[0],row[1],row[2],row[3]);
        }
        public int Lost(int slot) {
            if(Paths==null||slot>=Paths.Length)return 0;
            for(int i=1;i<Paths[slot].Length;i++)if(Paths[slot][i]==null)return i;
            return 0;
        }
        public void Fix(RectangleF region){
            Fixes[Frame*3+Slot]=new float[]{Frame,Slot,region.X,region.Y,region.Width,region.Height};
        }
        void CorrectionUI(Ink d){
            bool edit=!Busy;
            d.Line(782,88,782,611,Ink.Edge);
            d.Text("位置補正",800,97,18,Ink.White,Ink.Jp,0,true);
            d.Text("補正する枠を選びます。",800,133,14,Ink.Pale,Ink.Jp);
            for(int i=0;i<3;i++){
                var id=Tool.Slot0+i;
                int x=800+i*100;
                bool available=i<Regions.Count;
                Area(id,x,158,92,39,edit&&available);
                d.Round(x,158,92,39,6,Slot==i?Ink.C(0x334525):Hot(id)?Ink.Edge:Ink.Panel,Slot==i?Ink.A(Ink.Lime,108):Ink.Edge);
                d.Text("枠  0"+(i+1),x+46,177,14,Slot==i?Ink.Lime:available?Ink.Pale:Ink.C(0x545a63),Ink.Jb,1);
            }
            d.Text("下のバーでズレた場面に移動し、",800,228,14,Ink.Pale,Ink.Jp);
            d.Text("同じ BOT をもう一度囲んでください。",800,251,14,Ink.Pale,Ink.Jp);
            Button(d,Tool.ToLost,"枠が消えた位置へ",800,278,292,39,false,edit&&Lost(Slot)>0);
            d.Line(800,337,1092,337,Ink.Edge);
            d.Text("補正ポイント",800,365,15,Ink.White,Ink.Jb);
            d.Text(Fixes.Count+" か所",1092,365,14,Ink.Lime,Ink.Jb,2);
            d.Text("現在の位置",800,407,14,Ink.Muted,Ink.Jp);
            bool saved=Fixes.ContainsKey(Frame*3+Slot);
            d.Text(saved?"手動で補正":BoxAt(Slot,Frame).IsEmpty?"枠なし":"解析した位置",1092,407,14,saved?Ink.Lime:Ink.Pale,Ink.Jb,2);
            Button(d,Tool.Revert,"この位置の補正を外す",800,435,292,39,false,edit&&saved);
            d.Text("補正後は「補正して再作成」を押すと、",800,517,14,Ink.Muted,Ink.Jp);
            d.Text("指定した位置から追い直します。",800,542,14,Ink.Muted,Ink.Jp);
            d.Text("補正位置",28,571,14,Ink.Pale,Ink.Jb);
            d.Text(Time(Scrub/30.0),106,571,16,Ink.Lime,Ink.Mono,0,true);
            d.Text("  /  "+Time((LastFrame+1)/30.0),184,571,14,Ink.Muted,Ink.Mono);
            Button(d,Tool.Earlier,"−0.1秒",615,555,69,31,false,edit&&Frame>1);
            Button(d,Tool.Later,"+0.1秒",693,555,71,31,false,edit&&Frame<LastFrame);
            Track(d,Tool.Seek,30,606,730,(float)Scrub/Math.Max(1,LastFrame),edit);
            foreach(var pair in Fixes)if(pair.Key%3==Slot){
                float x=30+730f*(pair.Key/3)/Math.Max(1,LastFrame);
                d.Line(x,596,x,616,Ink.White,2);
            }
        }
    }
}
