using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace Vanta {
    internal sealed partial class Launcher {
        [DllImport("user32.dll")] static extern uint GetDpiForSystem();
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
        [StructLayout(LayoutKind.Sequential)]
        struct Rect {public int L,T,R,B;}
        float scale=1;
        ContextMenuStrip popup;
        static uint InitialDpi(){
            try{return GetDpiForSystem();}catch(EntryPointNotFoundException){return 96;}
        }
        uint WindowDpi(){
            try{return GetDpiForWindow(Handle);}catch(EntryPointNotFoundException){return InitialDpi();}
        }
        void ScaleWindow(Rectangle area,uint dpi,bool center) {
            float fit=Math.Min((area.Width-16f)/SetupView.W,(area.Height-16f)/SetupView.H);
            scale=Math.Max(.25f,Math.Min(fit,Math.Max(1,dpi/96f)));
            Size size=new Size((int)Math.Round(SetupView.W*scale),(int)Math.Round(SetupView.H*scale));
            int x=center?area.Left+(area.Width-size.Width)/2:Math.Max(area.Left,Math.Min(Left,area.Right-size.Width));
            int y=center?area.Top+(area.Height-size.Height)/2:Math.Max(area.Top,Math.Min(Top,area.Bottom-size.Height));
            Bounds=new Rectangle(new Point(x,y),size);
        }
        Rectangle Pixels(Rectangle r){
            return new Rectangle((int)(r.Left*scale),(int)(r.Top*scale),(int)Math.Ceiling(r.Width*scale),(int)Math.Ceiling(r.Height*scale));
        }
        protected override void OnPaintBackground(PaintEventArgs e){}
        protected override void OnPaint(PaintEventArgs e){
            if(view==null||WindowState==FormWindowState.Minimized)return;
            Rectangle r=Pixels(SetupView.Preview);r.Inflate(3,3);
            bool partial=!view.Editing&&r.Contains(e.ClipRectangle);
            Ink d=new Ink(e.Graphics); d.G.ScaleTransform(scale,scale);
            if(partial)d.Box(22,118,636,363,Ink.C(0x111319));
            view.Draw(d,partial);
        }
        ButtonId ButtonAt(Point p){
            ButtonId id=view.At((int)(p.X/scale),(int)(p.Y/scale));
            return id==ButtonId.Display&&view.Single?ButtonId.None:id;
        }
        PointF EditPoint(Point p){
            return new PointF(p.X/scale-SetupView.EditX,p.Y/scale-SetupView.EditY);
        }
        static bool OnPanel(PointF p){
            return p.X>=0&&p.Y>=0&&p.X<Hud.MenuWidth&&p.Y<Hud.MenuHeight;
        }
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);ButtonId id=ButtonAt(e.Location);
            if(view.Editing) {
                PointF p=EditPoint(e.Location);
                view.Editor.Move(p.X,p.Y);view.Hover=id;
                Cursor=id!=ButtonId.None?Cursors.Hand:view.Editor.CursorAt(p.X,p.Y);
                Invalidate();return;
            }
            if(view.Hover==id)return;
            view.Hover=id;Cursor=id==ButtonId.None?Cursors.Default:Cursors.Hand;Invalidate();
        }
        protected override void OnMouseLeave(EventArgs e){
            base.OnMouseLeave(e);view.Hover=ButtonId.None; Cursor=Cursors.Default;Invalidate();
        }
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);
            if(e.Button!=MouseButtons.Left)return;
            view.Press=ButtonAt(e.Location);view.Focus=ButtonId.None;
            if(view.Editing){
                PointF p=EditPoint(e.Location);
                if(OnPanel(p))view.Editor.Press(p.X,p.Y);
                else view.Editor.Cancel();
            }
            Invalidate();
        }
        protected override void OnMouseUp(MouseEventArgs e){
            base.OnMouseUp(e);
            if(e.Button!=MouseButtons.Left)return;
            if(view.Editing&&view.Editor.Captured){
                PointF p=EditPoint(e.Location);
                view.Editor.Release(p.X,p.Y);view.Press=ButtonId.None;Invalidate();return;
            }
            ButtonId id=ButtonAt(e.Location);bool activate=id==view.Press;
            view.Press=ButtonId.None;Invalidate();if(activate&&id!=ButtonId.None)SelectItem(id);
        }
        protected override void OnDeactivate(EventArgs e){
            base.OnDeactivate(e);
            if(view!=null){view.Press=view.Hover=ButtonId.None;view.Editor.Cancel();Invalidate();}
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys keyData){
            if(State!=Mode.Setup)return base.ProcessCmdKey(ref msg,keyData);
            Keys k=keyData&Keys.KeyCode;
            if(view.Editing&&keyData!=(Keys.Control|Keys.Shift|Keys.Q)){
                if(keyData==Keys.Escape){view.Editor.Escape();Invalidate();return true;}
                if(keyData==Keys.Enter||keyData==Keys.F7){SelectItem(ButtonId.Done);return true;}
                return base.ProcessCmdKey(ref msg,keyData);
            }
            if(keyData==Keys.Escape||keyData==(Keys.Control|Keys.Shift|Keys.Q)){
                if(view.Playing&&keyData==Keys.Escape){view.PartyTime=-1;Invalidate();}
                else Close();
                return true;
            }
            if(k==Keys.Tab||k==Keys.Right||k==Keys.Left||k==Keys.Down||k==Keys.Up){
                int step=(keyData&Keys.Shift)!=0||k==Keys.Left||k==Keys.Up?-1:1;
                Hit[] b=SetupView.Buttons; int i=Array.FindIndex(b,h=>h.Id==view.Focus);
                if(i<0&&step==-1)i=0;
                do{i=(i+b.Length+step)%b.Length;}while(!view.Available(b[i].Id));
                view.Focus=b[i].Id;Invalidate();return true;
            }
            if(keyData==Keys.Enter||keyData==Keys.Space){
                if(view.Focus!=ButtonId.None)SelectItem(view.Focus);
                else if(keyData==Keys.Enter)SelectItem(ButtonId.Start);
                return true;
            }
            return base.ProcessCmdKey(ref msg,keyData);
        }
        protected override void WndProc(ref Message m){
            if(ready&&!finishing) {
                if(m.Msg==Shortcuts.WmHotkey&&shortcuts.Active) {
                    Command(m.WParam.ToInt32()-Shortcuts.First);m.Result=IntPtr.Zero;return;
                }
                if(m.Msg==0x84&&State==Mode.Setup){
                    long xy=m.LParam.ToInt64();
                    Point p=PointToClient(new Point(unchecked((short)xy),unchecked((short)(xy>>16))));
                    if(p.Y<60*scale&&p.X<938*scale){m.Result=new IntPtr(2);return;}
                }
                if(m.Msg==0x2E0&&m.LParam!=IntPtr.Zero){
                    Rect r=(Rect)Marshal.PtrToStructure(m.LParam,typeof(Rect));
                    Rectangle safe=Screen.FromRectangle(Rectangle.FromLTRB(r.L,r.T,r.R,r.B)).WorkingArea;
                    Location=new Point(r.L,r.T);
                    ScaleWindow(safe,(uint)(m.WParam.ToInt64()&65535),false);Invalidate();
                    m.Result=IntPtr.Zero;return;
                }
                if(m.Msg==0x7E)BeginInvoke(new Action(Reconfigure));
            }
            base.WndProc(ref m);
        }
        internal void SelectItem(ButtonId id){
            if(State!=Mode.Setup)return;
            if(id!=ButtonId.Demo)view.PartyTime=-1;
            switch(id) {
                case ButtonId.Edit:view.Editor.Cancel();view.Editing=true;view.Hover=view.Focus=ButtonId.None;break;
                case ButtonId.Done:view.Editor.Cancel();view.Editing=false;view.Hover=ButtonId.None;break;
                case ButtonId.Fov:
                    if(config.Values.CircleOn)config.Values.ShowCircle=false;
                    else config.Values.Aim=config.Values.ShowCircle=true;
                    break;
                case ButtonId.Demo:
                    lastPreview=clock.Elapsed.TotalSeconds;view.PartyTime=view.Playing?-1:0;break;
                case ButtonId.Auto:config.Values.SetCount(-1);break;
                case ButtonId.Zero:case ButtonId.One:case ButtonId.Two:case ButtonId.Three:
                    config.Values.SetCount((int)id-(int)ButtonId.Zero);break;
                case ButtonId.Less:case ButtonId.More:
                    config.Values.LimitBy(id==ButtonId.Less?-1:1);
                    if(!view.Available(id)){view.Focus=ButtonId.None;view.Hover=ButtonId.None;}
                    break;
                case ButtonId.Both:config.Menu=true;config.Esp=true;break;
                case ButtonId.Menu:config.Menu=true;config.Esp=false;break;
                case ButtonId.Esp:config.Menu=false;config.Esp=true;break;
                case ButtonId.Left:case ButtonId.Right:config.Right=id==ButtonId.Right;break;
                case ButtonId.Small:case ButtonId.Medium:case ButtonId.Large:
                    config.SizeIndex=(int)id-(int)ButtonId.Small;break;
                case ButtonId.Shortcuts:case ButtonId.Display:DropMenu(id);break;
                case ButtonId.Minimize:WindowState=FormWindowState.Minimized;break;
                case ButtonId.Quit:Close();return;
                case ButtonId.Wait:case ButtonId.Start:BeginShow(id==ButtonId.Start);return;
            }
            Invalidate();
        }
        sealed class DarkRenderer : ToolStripProfessionalRenderer {
            public DarkRenderer(){RoundedEdges=false;}
            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
                using(Brush b=new SolidBrush(e.Item.Selected?Ink.C(0x344127):Ink.Panel))
                    e.Graphics.FillRectangle(b,new Rectangle(Point.Empty,e.Item.Size));
            }
            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
                e.TextColor=e.Item.Enabled?(e.Item.Selected?Ink.Lime:Ink.White):Ink.Muted;base.OnRenderItemText(e);
            }
            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
                using(Pen p=new Pen(Ink.Edge)) e.Graphics.DrawRectangle(p,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
            }
            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
                using(Pen p=new Pen(Ink.Edge))e.Graphics.DrawLine(p,5,2,e.Item.Width-5,2);
            }
        }
        ContextMenuStrip NewMenu() {
            return new ContextMenuStrip {
                BackColor=Ink.Panel, ForeColor=Ink.White, ShowImageMargin=false, Renderer=new DarkRenderer(),
                Font=Ink.FontOf(Ink.Jb,Math.Max(13,14*scale)), Padding=new Padding(3)
            };
        }
        static void ClearItems(ContextMenuStrip m){
            while(m.Items.Count>0)m.Items[0].Dispose();
        }
        static ToolStripMenuItem AddRow(ContextMenuStrip m,string label,EventHandler handler) {
            ToolStripMenuItem it=new ToolStripMenuItem(label,null,handler);
            it.Padding=new Padding(11,7,11,7);it.TextAlign=ContentAlignment.MiddleLeft;m.Items.Add(it);return it;
        }
        void DropMenu(ButtonId id){
            if(popup!=null)popup.Dispose();
            popup=NewMenu();
            bool screen=id==ButtonId.Display;
            int num=screen?monitors.Length:4;
            for(int j=0;j<num;j++){
                int i=j; bool selected=(screen?config.ScreenIndex:config.Keys)==i;
                string label=screen?ScreenName(i):SetupView.Group(i);
                bool available=true;
                if(!screen){
                    using(Shortcuts check=new Shortcuts())available=check.Arm(Handle,i)<0;
                    if(!available)label+="  （使用中）";
                }
                AddRow(popup,(selected?"✓  ":"     ")+label,delegate {
                    if(screen){config.ScreenIndex=i;RefreshMonitors(false);}else config.Keys=i;
                    Invalidate();
                }).Enabled=available;
            }
            Rectangle px=Pixels(SetupView.Region(id));popup.MinimumSize=new Size(px.Width,1);
            popup.Show(this,new Point(px.Left,px.Bottom+2));
        }
    }
}
