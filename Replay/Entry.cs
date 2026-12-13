using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

[assembly:AssemblyTitle("VANTA Replay")]
[assembly:AssemblyDescription("訓練場の録画を使うドッキリ動画エディター")]
[assembly:AssemblyProduct("VANTA Replay")]
[assembly:AssemblyVersion("1.0.0.0")]
[assembly:AssemblyFileVersion("1.0.0.0")]
[assembly:ComVisible(false)]

namespace Vanta {
    static class Entry {
        [STAThread]
        static void Main(){
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
            try {using(Studio studio=new Studio())Application.Run(studio);}
            catch(Exception ex){MessageBox.Show(ex.Message,"VANTA Replay",MessageBoxButtons.OK,MessageBoxIcon.Error);}
        }
    }
}
