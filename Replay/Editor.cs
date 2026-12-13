using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;

namespace Vanta {
    internal sealed class Studio : Form {
        const int Hotkey=0x57a1;
        [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mods,uint key);
        [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr hwnd,int id);
        [DllImport("user32.dll")]static extern uint GetDpiForSystem();
        readonly ClipJobs jobs=new ClipJobs();
        readonly StudioArt ui=new StudioArt();
        readonly Icon logo;
        float scale=1;
        string coverage="";
        bool exitWanted,cleaned;
        ReplayWindow player;
        Rectangle monitor;
        readonly Stack<RectangleF[]> history=new Stack<RectangleF[]>();

        public Studio(){
            Text="VANTA Replay  ·  録画エディター";AutoScaleMode=AutoScaleMode.None;
            FormBorderStyle=FormBorderStyle.None;MaximizeBox=false;StartPosition=FormStartPosition.Manual;
            logo=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Icon=logo;
            AllowDrop=true;
            SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
            BackColor=Ink.Dark;
            ui.Sample=jobs.Sample;ui.LoadSample();
            uint dpi=96;try{dpi=GetDpiForSystem();}catch(EntryPointNotFoundException){}
            ResizeFor(Screen.PrimaryScreen.WorkingArea,dpi);
        }
        void ResizeFor(Rectangle r,uint dpi){
            scale=Math.Min(Math.Max(1,dpi/96f),Math.Min((r.Width-12f)/StudioArt.W,(r.Height-12f)/StudioArt.H));
            var s=new Size((int)(StudioArt.W*scale),(int)(StudioArt.H*scale));
            Bounds=new Rectangle(new Point(r.Left+(r.Width-s.Width)/2,r.Top+(r.Height-s.Height)/2),s);
        }
        protected override void OnPaintBackground(PaintEventArgs e){}
        protected override void OnPaint(PaintEventArgs e){
            Ink d=new Ink(e.Graphics);d.G.ScaleTransform(scale,scale);ui.Draw(d);
        }
        PointF Local(Point p){return new PointF(p.X/scale,p.Y/scale);}
        protected override void OnMouseMove(MouseEventArgs e){
            var p=Local(e.Location);Tool id=ui.Hit(p);
            if(ui.Press==Tool.Picture||ui.Press==Tool.Seek||ui.Press==Tool.Radius)DragValue(p);
            else if(id!=ui.Hover){
                ui.Hover=id;
                Cursor=id==Tool.Picture?Cursors.Cross:id==Tool.Seek||id==Tool.Radius?Cursors.SizeWE:id==Tool.None?Cursors.Default:Cursors.Hand;
                Invalidate();
            }
        }
        void DragValue(PointF p){
            if(ui.Press==Tool.Picture)ui.Current=ui.Normalized(p);
            if(ui.Press==Tool.Seek){
                double portion=Math.Max(0,Math.Min(1,(p.X-30)/730));
                if(ui.Fixing)ui.Scrub=Math.Max(1,(int)Math.Round(portion*ui.LastFrame));
                else ui.SeekTo=portion*(ui.Duration-.3);
            }
            if(ui.Press==Tool.Radius)ui.Angle=5+(int)Math.Round(Math.Max(0,Math.Min(1,(p.X-802)/219))*175);
            Invalidate();
        }
        void Remember(){ui.ClearFixes();history.Push(ui.Regions.ToArray());ui.HasHistory=true;}
        protected override void OnMouseDown(MouseEventArgs e){
            var p=Local(e.Location);Tool id=ui.Hit(p);
            if(e.Button==MouseButtons.Right&&id==Tool.Picture){
                if(ui.Fixing){Action(Tool.Revert);return;}
                var point=ui.Normalized(p);
                int k=ui.Regions.FindLastIndex(r=>r.Contains(point));
                if(k>=0){Remember();ui.Regions.RemoveAt(k);Note("");}
                return;
            }
            if(e.Button!=MouseButtons.Left)return;
            if(id==Tool.Picture){
                ui.Current=ui.Begin=ui.Normalized(p);
                ui.Selected=ui.Fixing?ui.Slot:ui.Regions.FindLastIndex(r=>r.Contains(ui.Begin));
                if(ui.Selected<0&&ui.Regions.Count>=3){Note("枠は3つまでです。不要な枠を右クリックで削除できます。",true);return;}
            }
            ui.Press=id;DragValue(p);
        }
        protected override void OnMouseUp(MouseEventArgs e){
            if(e.Button!=MouseButtons.Left)return;
            var p=Local(e.Location);Tool hit=ui.Hit(p),original=ui.Press;
            DragValue(p);ui.Press=Tool.None;ui.Hover=hit;
            if(original==Tool.Picture){
                var r=ui.Rect(ui.Begin,ui.Current);
                if(r.Width*ui.Picture.Width>=6&&r.Height*ui.Picture.Height>=11){
                    if(ui.Fixing){
                        ui.Fix(r);Note("枠 0"+(ui.Slot+1)+" の補正位置を指定しました。再作成すると反映されます。");
                    }else{
                        Remember();if(ui.Selected<0)ui.Regions.Add(r);else ui.Regions[ui.Selected]=r;
                        Note("BOT の外側に余白が少ないほど、枠が安定します。");
                    }
                }else Note("ドラッグして、BOT の全身が入るように囲んでください。",true);
                ui.Selected=-1;
            }else if(original==Tool.Seek){if(ui.Fixing)FixFrame(ui.Scrub);else Seek(ui.SeekTo);}
            else if(hit==original&&hit!=Tool.None)Action(hit);
            Invalidate();
        }
        protected override void OnMouseLeave(EventArgs e){ui.Hover=Tool.None;Invalidate();}
        protected override void OnDeactivate(EventArgs e){
            ui.Press=Tool.None;ui.Hover=Tool.None;ui.Selected=-1;
            if(!ui.Busy)ui.SeekTo=ui.Start;
            Invalidate();base.OnDeactivate(e);
        }
        protected override void OnDragEnter(DragEventArgs e){e.Effect=!ui.Busy&&e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;}
        protected override void OnDragDrop(DragEventArgs e){
            string[] paths=e.Data.GetData(DataFormats.FileDrop) as string[];
            if(!ui.Busy&&paths!=null&&paths.Length>0)LoadFile(paths[0]);
        }
        void Note(string message,bool warning=false){ui.Note=message;ui.Warning=warning;Invalidate();}
        void Seek(double pos){
            pos=Math.Max(0,Math.Min(pos,ui.Duration-.3));
            if(Math.Abs(pos-ui.Start)<.015){ui.SeekTo=ui.Start;return;}
            Disarm();Run(false,ui.PathName,pos);
        }
        void FixFrame(int index){
            index=Math.Min(ui.LastFrame,Math.Max(1,index));
            Run(false,ui.PathName,ui.Start+index/30.0,index);
        }
        internal void LoadFile(string path){
            if(!File.Exists(path)||ui.Busy)return;
            Disarm();Run(false,Path.GetFullPath(path),0);
        }
        void Open(){
            using(OpenFileDialog dlg=new OpenFileDialog{Title="訓練場の録画を選択",Filter="ローカル動画|*.mp4;*.mkv;*.mov;*.m4v;*.webm;*.avi",CheckFileExists=true}){
                if(dlg.ShowDialog(this)==DialogResult.OK)LoadFile(dlg.FileName);
            }
        }
        void SaveMovie(){
            using(SaveFileDialog dlg=new SaveFileDialog{Title="完成動画を保存",FileName="VANTA-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".mp4",Filter="MP4 動画|*.mp4",DefaultExt="mp4",OverwritePrompt=true}){
                if(dlg.ShowDialog(this)!=DialogResult.OK)return;
                if(string.Equals(Path.GetFullPath(dlg.FileName),Path.GetFullPath(ui.PathName),StringComparison.OrdinalIgnoreCase)){
                    Note("元の録画と別の名前を指定してください。",true);return;
                }
                try{File.Copy(jobs.FilePath("render.mp4"),dlg.FileName,true);Note("保存しました  ·  "+Path.GetFileName(dlg.FileName));}
                catch(Exception ex){Note(ex.Message,true);}
            }
        }
        internal void Action(Tool id){
            if(id==Tool.Close){Close();return;}
            if(id==Tool.Minimize){WindowState=FormWindowState.Minimized;return;}
            if(id==Tool.Cancel&&ui.Busy){jobs.Cancel();ui.ProgressText="中止しています…";Invalidate();return;}
            if(ui.Busy)return;
            switch(id){
                case Tool.Open:Open();break;
                case Tool.Sample:Disarm();history.Clear();ui.LoadSample();break;
                case Tool.Undo:
                    ui.ClearFixes();
                    if(history.Count!=0){ui.Regions.Clear();ui.Regions.AddRange(history.Pop());}
                    else if(ui.Regions.Count>0)ui.Regions.RemoveAt(ui.Regions.Count-1);
                    ui.HasHistory=history.Count>0;
                    Note("");break;
                case Tool.Clear:Remember();ui.Regions.Clear();Note("");break;
                case Tool.Earlier:if(ui.Fixing)FixFrame(ui.Frame-3);else Seek(ui.Start-1);break;
                case Tool.Later:if(ui.Fixing)FixFrame(ui.Frame+3);else Seek(ui.Start+1);break;
                case Tool.Correct:
                    Disarm();ui.Slot=0;
                    for(int n=0;n<ui.Regions.Count;n++)if(ui.Lost(n)>0){ui.Slot=n;break;}
                    int lost=ui.Lost(ui.Slot);
                    FixFrame(lost>0?lost:ui.LastFrame/2);break;
                case Tool.Slot0:case Tool.Slot1:case Tool.Slot2:ui.Slot=id-Tool.Slot0;Note("");break;
                case Tool.ToLost:FixFrame(ui.Lost(ui.Slot));break;
                case Tool.Revert:ui.Fixes.Remove(3*ui.Frame+ui.Slot);Note("");break;
                case Tool.Back:ui.Fixing=false;ui.Ready=false;Note("補正ポイントは枠や開始位置を変更するとリセットされます。");break;
                case Tool.Rebuild:Run(true,ui.PathName,ui.Start);break;
                case Tool.Len5:case Tool.Len10:case Tool.Len15:case Tool.Len30:ui.LengthIndex=id-Tool.Len5;break;
                case Tool.Ring:ui.Circle=!ui.Circle;break;
                case Tool.Brand:ui.Brand=!ui.Brand;break;
                case Tool.Flash:ui.Flash=!ui.Flash;break;
                case Tool.Color0:case Tool.Color1:case Tool.Color2:ui.Style=id-Tool.Color0;break;
                case Tool.Build:if(ui.Regions.Count>0)Run(true,ui.PathName,ui.Start);break;
                case Tool.Edit:Disarm();ui.Ready=false;Note("");break;
                case Tool.Play:ShowClip();break;
                case Tool.Export:SaveMovie();break;
                case Tool.Arm:
                    if(ui.Armed){Disarm();Note("待機を解除しました。");}
                    else if(RegisterHotKey(Handle,Hotkey,0x4000,0x78)){
                        monitor=Screen.FromControl(this).Bounds;ui.Armed=true;
                        WindowState=FormWindowState.Minimized;
                    }else Note("F9 は使用中です。試写または MP4 保存をご利用ください。",true);
                    break;
            }
            Invalidate();
        }
        void Disarm(){if(ui.Armed){UnregisterHotKey(Handle,Hotkey);ui.Armed=false;}}
        void ShowClip(){
            if(!ui.Ready||ui.Busy)return;
            if(player!=null){player.Close();return;}
            if(!ui.Armed)monitor=Screen.FromControl(this).Bounds;
            try{
                player=new ReplayWindow(jobs.FilePath("playback.mp4"),ui,monitor);
                player.Closed+=delegate{
                    string failure=player.Failure;
                    player=null;
                    if(cleaned)return;
                    if(!String.IsNullOrEmpty(failure)){
                        Disarm();WindowState=FormWindowState.Normal;Activate();Note(failure,true);
                    }else if(!ui.Armed){Show();Activate();}
                };
                bool visible=SystemInformation.VirtualScreen.IntersectsWith(monitor);
                player.ShowActivated=visible;player.ShowInTaskbar=visible;
                player.Show();if(visible)player.Activate();
            }catch(Exception ex){
                player=null;Disarm();WindowState=FormWindowState.Normal;Note(ex.Message,true);
            }
        }
        void Progress(string[] row){
            if(row.Length<2||!ui.Busy)return;
            if(row[0]=="track"||row[0]=="render"){
                bool track=row[0]=="track";
                ui.Progress=(track?0:.5)+.5*int.Parse(row[1])/Math.Max(1,int.Parse(row[2]));
                ui.ProgressText=(track?"動きを解析中":"動画を作成中")+"    "+row[1]+" / "+row[2]+" フレーム";
            }
            if(row[0]=="coverage"){
                int frames=int.Parse(row[1]);
                coverage=string.Join("  /  ",row.Skip(2).Select((n,i)=>"枠"+(i+1)+"  "+Math.Round(int.Parse(n)*100.0/frames)+"%"));
            }
            Invalidate();
        }
        internal async void Run(bool build,string file,double start,int correction=0){
            if(ui.Busy)return;
            ui.Busy=true;ui.Progress=0;ui.ProgressText=build?"録画を準備中…":"映像を読み込み中…";
            ui.Press=ui.Hover=Tool.None;ui.Selected=-1;Invalidate();
            try{
                jobs.Reset();if(build)jobs.Assets(ui.Still.Width,ui.Still.Height,ui.Style,ui.Angle,ui.Circle,ui.Brand,ui.Regions.Count);
                var job=new Dictionary<string,object>{
                    {"file",file},{"start",start},{"length",ui.DurationSelected},{"menu",ui.Flash},{"circle",ui.Circle},
                    {"angle",ui.Angle},{"strip",ui.Brand},{"style",ui.Style},{"action",build?"build":"still"},
                    {"regions",ui.Regions.Select(r=>new[]{r.X,r.Y,r.Width,r.Height}).ToArray()},
                    {"fix",correction>0},{"corrections",ui.Fixes.Values.ToArray()}
                };
                double length=0;
                string status=await Task.Run(()=>jobs.Run(job,fields=>{
                    if(fields[0]=="meta")length=long.Parse(fields[3])/1000.0;
                    if(!exitWanted&&!IsDisposed)BeginInvoke(new System.Action(()=>Progress(fields)));
                }));
                if(status=="cancel"){Note("処理を中止しました。");}
                else if(status!=""){Note(status,true);}
                else if(build){
                    if(ui.Poster!=null)ui.Poster.Dispose();
                    using(var b=new Bitmap(jobs.FilePath("poster.jpg")))ui.Poster=new Bitmap(b);
                    ui.LoadPaths(jobs.FilePath("positions.json"));
                    ui.Fixing=false;ui.Ready=true;Note("枠の表示率　"+coverage);
                }else if(correction>0){
                    using(var b=new Bitmap(jobs.FilePath("still.png"))){
                        if(ui.CorrectionFrame!=null)ui.CorrectionFrame.Dispose();ui.CorrectionFrame=new Bitmap(b);
                    }
                    ui.Frame=correction;ui.Fixing=true;ui.Ready=false;Note("");
                }else{
                    using(var b=new Bitmap(jobs.FilePath("still.png")))ui.SetStill(new Bitmap(b),file,start,length);
                    history.Clear();
                }
            }catch(Exception ex){Note("処理を完了できませんでした。"+ex.Message,true);}
            finally{
                ui.Busy=false;ui.SeekTo=ui.Start;ui.Scrub=ui.Frame;Invalidate();
                if(exitWanted)Close();
            }
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
            if(keyData==Keys.Escape){
                if(ui.Busy)Action(Tool.Cancel);else if(ui.Fixing)Action(Tool.Back);else if(ui.Armed)Action(Tool.Arm);else if(ui.Ready)Action(Tool.Edit);
                return true;
            }
            if(keyData==(Keys.Control|Keys.Z)&&!ui.Ready){Action(ui.Fixing?Tool.Revert:Tool.Undo);return true;}
            if(keyData==Keys.Space&&ui.Ready){ShowClip();return true;}
            return base.ProcessCmdKey(ref msg,keyData);
        }
        protected override void WndProc(ref Message m){
            if(!cleaned&&ui!=null){
                if(m.Msg==0x312&&m.WParam.ToInt32()==Hotkey&&ui.Armed){ShowClip();return;}
                if(m.Msg==0x84){
                    long xy=m.LParam.ToInt64();
                    var pt=PointToClient(new Point(unchecked((short)xy),unchecked((short)(xy>>16))));
                    if(pt.Y<65*scale&&pt.X<707*scale){m.Result=(IntPtr)2;return;}
                }
                if(m.Msg==0x2e0&&m.LParam!=IntPtr.Zero){
                    var pt=new Point(Marshal.ReadInt32(m.LParam),Marshal.ReadInt32(m.LParam,4));
                    ResizeFor(Screen.FromPoint(pt).WorkingArea,(uint)(m.WParam.ToInt64()&65535));Invalidate();return;
                }
            }
            base.WndProc(ref m);
        }
        protected override void OnFormClosing(FormClosingEventArgs e){
            if(ui.Busy&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;exitWanted=true;jobs.Cancel();ui.ProgressText="終了しています…";Invalidate();return;}
            Cleanup();base.OnFormClosing(e);
        }
        void Cleanup(){
            if(cleaned)return;cleaned=true;Disarm();if(player!=null)player.Close();
            ui.Dispose();jobs.Dispose();if(logo!=null)logo.Dispose();
        }
        protected override void Dispose(bool disposing){if(disposing)Cleanup();base.Dispose(disposing);}
    }
}
