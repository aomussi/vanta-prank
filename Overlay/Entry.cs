using System;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;
using System.Runtime.InteropServices;

[assembly:AssemblyTitle("VANTA")]
[assembly:AssemblyDescription("ドッキリ用の架空のオーバーレイ")]
[assembly:AssemblyProduct("VANTA Prank Overlay")]
[assembly:AssemblyVersion("2.1.0.0")]
[assembly:AssemblyFileVersion("2.1.0.0")]
[assembly:ComVisible(false)]

namespace Vanta {
    static class Entry {
        [STAThread]
        public static void Main(){
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            try{
                bool first;
                using(EventWaitHandle open=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\VantaPrankOpen_A73307C0",out first)){
                    if(!first){open.Set();return;}
                    using(Launcher win=new Launcher()){
                        IntPtr handle=win.Handle;
                        RegisteredWaitHandle reg=ThreadPool.RegisterWaitForSingleObject(open,delegate {
                            try {win.BeginInvoke(new Action(win.OpenSetup));}
                            catch(InvalidOperationException){}
                        },null,Timeout.Infinite,false);
                        try{Application.Run(win);}finally{reg.Unregister(null);}
                    }
                }
            }catch(Exception ex){
                MessageBox.Show("表示を終了しました。\n"+ex.Message,"VANTA",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
        }
    }
}
