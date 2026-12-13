using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Vanta {
    internal sealed class Shortcuts : IDisposable {
        [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint vk);
        [DllImport("user32.dll",SetLastError=true)] static extern bool UnregisterHotKey(IntPtr h,int id);
        public const int First=0x4170;
        public const int WmHotkey=0x312;
        IntPtr window;
        int count;
        public bool Active {get{return count==4;}}
        public int Arm(IntPtr handle,int mode) {
            Dispose();
            window=handle;
            uint mod=new uint[]{0,2,4,3}[mode];
            for(int i=0;i<4;i++) {
                uint vk=i==3?(uint)Keys.Q:(uint)Keys.F6+(uint)i;
                if(!RegisterHotKey(window,First+i,0x4000|(i==3?6u:mod),vk)){
                    Dispose();return i;
                }
                count++;
            }
            return -1;
        }
        public void Dispose() {
            for(int i=0;i<count;i++)UnregisterHotKey(window,First+i);
            window=IntPtr.Zero;count=0;
        }
    }
}
