using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Vanta {
    internal sealed partial class Layer {
        [StructLayout(LayoutKind.Sequential)]
        struct TrackInfo{public int Length,Flags;public IntPtr Window;public uint Time;}
        [DllImport("user32.dll")] static extern IntPtr SetCapture(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetCapture();
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr h,ref Point pt);
        [DllImport("user32.dll")] static extern bool TrackMouseEvent(ref TrackInfo info);
        [DllImport("user32.dll")] static extern IntPtr SetCursor(IntPtr c);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        readonly PanelUI controls;
        readonly float factor;
        public Action InputChanged;
        bool tracked;
        public void FocusMenu(){if(visible&&controls!=null)SetForegroundWindow(Handle);}
        void EndInput(){
            if(controls==null)return;
            controls.Cancel();tracked=false;
            if(GetCapture()==Handle)ReleaseCapture();
        }
        void RefreshInput(){
            if(visible&&InputChanged!=null)InputChanged();
        }
        bool HandleInput(ref Message m){
            long v=m.LParam.ToInt64();
            Point pt=new Point(unchecked((short)v),unchecked((short)(v>>16)));
            if(m.Msg==0x84)ScreenToClient(Handle,ref pt);
            float x=pt.X/factor-14,y=pt.Y/factor-14;
            switch(m.Msg){
                case 0x84: // WM_NCHITTEST: only the panel, never the shadow
                    m.Result=new IntPtr(x>=0&&x<Hud.MenuWidth&&y>=0&&y<Hud.MenuHeight?1:-1);return true;
                case 0x20: // WM_SETCURSOR
                    pt=Cursor.Position;ScreenToClient(Handle,ref pt);
                    SetCursor(controls.CursorAt(pt.X/factor-14,pt.Y/factor-14).Handle);
                    m.Result=new IntPtr(1);return true;
                case 0x200: // WM_MOUSEMOVE
                    if(!tracked){
                        TrackInfo req=new TrackInfo{Length=Marshal.SizeOf(typeof(TrackInfo)),Flags=2,Window=Handle};
                        tracked=TrackMouseEvent(ref req);
                    }
                    controls.Move(x,y);RefreshInput();return true;
                case 0x2a3: // WM_MOUSELEAVE
                    tracked=false;
                    if(!controls.Captured){controls.Move(-90,-90);RefreshInput();}return true;
                case 0x201: case 0x203:
                    controls.Press(x,y);
                    if(controls.Captured)SetCapture(Handle);
                    RefreshInput();return true;
                case 0x202:
                    controls.Release(x,y);
                    if(GetCapture()==Handle)ReleaseCapture();
                    RefreshInput();return true;
                case 0x205:
                    controls.Cancel();RefreshInput();return true;
                case 0x215: // WM_CAPTURECHANGED
                    if(controls.Captured){controls.Cancel();RefreshInput();}return true;
                case 0x100:
                    if((Keys)m.WParam.ToInt32()==Keys.Escape){controls.Escape();RefreshInput();return true;}
                    break;
                case 0x10: // the native window belongs to the stage
                    controls.Cancel(); if(controls.Close!=null)controls.Close();RefreshInput();return true;
            }
            return false;
        }
    }
}
