using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace Vanta {
    internal enum Mode { Setup, Waiting, Active, Revealing }
    internal sealed partial class Launcher : Form {
        readonly Options config=new Options();
        readonly Shortcuts shortcuts=new Shortcuts();
        readonly Timer timer=new Timer();
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly SetupView view;
        readonly NotifyIcon tray;
        readonly ContextMenuStrip trayMenu;
        readonly Icon logo;
        Screen[] monitors;
        Stage stage;
        Options actual;
        double lastPreview;
        internal Mode State {get;private set;}
        bool finishing,ready;
        public Launcher() {
            Text="VANTA  ·  ドッキリ用オーバーレイ";
            logo=Icon.ExtractAssociatedIcon(Application.ExecutablePath)??(Icon)SystemIcons.Application.Clone();
            Icon=logo;
            StartPosition=FormStartPosition.Manual;
            FormBorderStyle=FormBorderStyle.None;AutoScaleMode=AutoScaleMode.None;MaximizeBox=false;
            SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
            BackColor=Ink.Dark;
            view=new SetupView(config);
            RefreshMonitors(true);
            ScaleWindow(Screen.PrimaryScreen.WorkingArea,InitialDpi(),true);
            trayMenu=NewMenu();
            tray=new NotifyIcon{Icon=logo,ContextMenuStrip=trayMenu,Text="VANTA"};
            tray.DoubleClick+=delegate{OpenSetup();};
            trayMenu.Opening+=delegate(object sender,System.ComponentModel.CancelEventArgs args) {
                FillTrayMenu();args.Cancel=false;
            };
            timer.Interval=64;timer.Tick+=delegate{Step();};
            ready=true;
        }
        protected override void OnShown(EventArgs e){
            base.OnShown(e);
            if(State==Mode.Setup)timer.Start();
        }
        string ScreenName(int i){
            Screen m=monitors[i]; return "ディスプレイ "+(i+1)+"    ·    "+m.Bounds.Width+" × "+m.Bounds.Height+(m.Primary?"    (メイン)":"");
        }
        void RefreshMonitors(bool primary) {
            monitors=Screen.AllScreens;
            if(primary||config.ScreenIndex>=monitors.Length){
                config.ScreenIndex=0;
                for(int i=0;i<monitors.Length;i++)if(monitors[i].Primary)config.ScreenIndex=i;
            }
            view.MonitorText=ScreenName(config.ScreenIndex);view.Single=monitors.Length<=1;
        }
        string Shortcut(int i){return SetupView.Key(config.Keys,i);}
        void FillTrayMenu(){
            ClearItems(trayMenu);
            AddRow(trayMenu,"設定画面に戻る",delegate{OpenSetup();});
            trayMenu.Items.Add(new ToolStripSeparator());
            AddRow(trayMenu,(State==Mode.Waiting?"表示する":"非表示にする")+"    "+Shortcut(0),delegate{Command(0);});
            AddRow(trayMenu,"メニューの切替    "+Shortcut(1),delegate{Command(1);}).Enabled=State==Mode.Active;
            AddRow(trayMenu,(State==Mode.Revealing?"ネタばらしを閉じる":"ネタばらし")+"    "+Shortcut(2),delegate{Command(2);});
            trayMenu.Items.Add(new ToolStripSeparator());
            AddRow(trayMenu,"終了    "+Shortcut(3),delegate{Close();});
        }
        void Tip(string text){
            tray.Text="VANTA · "+text+"  |  "+Shortcut(0)+" 表示切替  |  ダブルクリックで設定";
        }
        void Problem(string detail) {
            MessageBox.Show(this,detail,"VANTA",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
        internal void BeginShow(bool visible) {
            if(State!=Mode.Setup||finishing)return;
            RefreshMonitors(false);
            int used=shortcuts.Arm(Handle,config.Keys);
            if(used>=0){
                string hint=used==3?"このキーを使用しているアプリの設定をご確認ください。":"「ショートカット」から、使用中と表示されていない組み合わせを選んでください。";
                Problem(Shortcut(used)+" を登録できませんでした。\n"+hint);
                return;
            }
            actual=config.Copy();
            stage=new Stage(monitors[config.ScreenIndex].Bounds,actual,Shortcut(1));
            stage.RequestFrame=Step;
            timer.Stop();view.PartyTime=-1;
            view.Focus=view.Hover=view.Press=ButtonId.None;
            view.ReleaseImage();
            tray.Visible=true;
            Standby();
            Hide();
            if(visible)Play();
        }
        void Standby(){
            timer.Stop(); if(stage!=null)stage.Hide();State=Mode.Waiting;
            Tip("待機中");
        }
        void Play(){
            State=Mode.Active; clock.Restart();Tip("表示中");
            timer.Interval=32;timer.Start();Step();
            if(stage!=null&&actual.Menu)stage.FocusMenu();
        }
        void Party(){
            stage.Hide(); State=Mode.Revealing;clock.Restart();Tip("ネタばらし");
            timer.Interval=32;timer.Start(); Step();
        }
        internal void Command(int index){
            if(finishing||State==Mode.Setup)return;
            switch(index){
                case 0:if(State==Mode.Waiting)Play();else Standby();break;
                case 1:
                    if(State==Mode.Active){
                        actual.Menu=!actual.Menu;Step();
                        if(stage!=null&&actual.Menu)stage.FocusMenu();
                    }
                    break;
                case 2:if(State==Mode.Revealing)Standby();else Party();break;
                case 3:Close();break;
            }
        }
        void Step(){
            if(finishing)return;
            double t=clock.Elapsed.TotalSeconds;
            if(State==Mode.Setup){
                if(!Visible||WindowState==FormWindowState.Minimized)return;
                view.PreviewTime=t;
                if(view.Playing){
                    view.PartyTime=t-lastPreview;
                    if(view.PartyTime>=Hud.RevealTime){view.PartyTime=-1;Invalidate();return;}
                }
                Rectangle r=Pixels(view.Editing?new Rectangle(622,134,390,219):SetupView.Preview);r.Inflate(2,2);Invalidate(r);return;
            }
            try{
                if(State==Mode.Active)stage.Frame(t);
                if(State==Mode.Revealing){
                    if(t>=Hud.RevealTime)Standby();else stage.Party(t);
                }
            }catch(Exception e){
                OpenSetup(); Problem("表示を停止しました。モニターの設定をご確認ください。\n"+e.Message);
            }
        }
        void EndShow(){
            timer.Stop();shortcuts.Dispose();tray.Visible=false;
            if(stage!=null){
                config.Profile=actual.Profile;
                stage.Dispose();stage=null;
            }
            actual=null; State=Mode.Setup;
        }
        internal void OpenSetup(){
            if(finishing||IsDisposed)return;
            EndShow(); RefreshMonitors(false);
            clock.Restart();view.PartyTime=-1;view.Hover=view.Press=ButtonId.None;
            timer.Interval=64;timer.Start();
            if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
            if(!Visible)Show();
            Activate();Invalidate();
        }
        void Reconfigure(){
            if(finishing||IsDisposed)return;
            RefreshMonitors(true);
            if(State!=Mode.Setup)OpenSetup();
            if(WindowState==FormWindowState.Normal)ScaleWindow(Screen.FromControl(this).WorkingArea,WindowDpi(),true);
            Invalidate();
        }
        protected override void OnFormClosing(FormClosingEventArgs e){
            finishing=true; EndShow();base.OnFormClosing(e);
        }
        protected override void Dispose(bool disposing){
            if(disposing&&!IsDisposed&&ready) {
                finishing=true;ready=false;EndShow();timer.Dispose();tray.Dispose();trayMenu.Dispose();
                if(popup!=null)popup.Dispose();
                view.Dispose();logo.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
