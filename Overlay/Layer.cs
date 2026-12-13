using System;
using System.Drawing;
using System.Windows.Forms;
using System.Drawing.Imaging;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Vanta {
    // Each element is its own small, transparent window. All pixels come from
    // a private, top-down 32-bit DIB. No window or desktop contents are read.
    internal sealed partial class Layer:NativeWindow,IDisposable {
        [StructLayout(LayoutKind.Sequential)]
        struct DibInfo {
            public uint Size;
            public int Width,Height;
            public ushort Planes,Bits;
            public uint Compression,ImageSize;
            public int Xppm,Yppm;
            public uint Clrs,Important;
        }
        [StructLayout(LayoutKind.Sequential,Pack=1)]
        struct Blend {
            public byte Op,Flags,Alpha,Format;
        }
        [DllImport("gdi32.dll",SetLastError=true)] static extern IntPtr CreateCompatibleDC(IntPtr source);
        [DllImport("gdi32.dll",SetLastError=true)] static extern IntPtr CreateDIBSection(IntPtr dc,ref DibInfo info,uint usage,out IntPtr pixels,IntPtr section,uint offset);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("user32.dll",SetLastError=true)] static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dc,ref Point pt,ref Size size,IntPtr src,ref Point offset,uint key,ref Blend blend,uint flags);
        [DllImport("user32.dll",SetLastError=true)] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int width,int height,uint flags);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd,int cmd);
        const int Popup=unchecked((int)0x80000000),Layered=0x80000,Transparent=0x20,
            Topmost=0x8,NoActivate=0x8000000,Tool=0x80;
        IntPtr dc,old,dib;
        Bitmap backing;
        Graphics graphics;
        Ink ink;
        Size size;
        bool visible;
        public bool Visible {get{return visible;}}
        public Layer(float width,float height,float scale,PanelUI ui=null) {
            controls=ui; factor=scale;
            size=new Size((int)Math.Ceiling(width*scale),(int)Math.Ceiling(height*scale));
            try {
                CreateParams cp=new CreateParams();
                cp.Caption="VANTA / Overlay";
                cp.Style=Popup;cp.ExStyle=Layered|Topmost|Tool;
                if(ui==null)cp.ExStyle|=Transparent|NoActivate;
                else cp.Caption="VANTA / Menu";
                cp.Width=size.Width;cp.Height=size.Height;
                CreateHandle(cp);
                dc=CreateCompatibleDC(IntPtr.Zero);if(dc==IntPtr.Zero)Fail();
                DibInfo info=new DibInfo();
                info.Size=(uint)Marshal.SizeOf(info);info.Width=size.Width; info.Height=-size.Height;
                info.Bits=32; info.Planes=1;
                IntPtr pixels;
                dib=CreateDIBSection(dc,ref info,0,out pixels,IntPtr.Zero,0);
                if(dib==IntPtr.Zero||pixels==IntPtr.Zero)Fail();
                old=SelectObject(dc,dib);if(old==IntPtr.Zero)Fail();
                backing=new Bitmap(size.Width,size.Height,size.Width*4,PixelFormat.Format32bppPArgb,pixels);
                graphics=Graphics.FromImage(backing);ink=new Ink(graphics);
            }catch {Dispose();throw;}
        }
        static void Fail(){ throw new Win32Exception(Marshal.GetLastWin32Error()); }
        public Ink Begin(float scale,float offsetX,float offsetY){
            graphics.ResetTransform(); graphics.ResetClip(); graphics.Clear(Color.Transparent);
            graphics.ScaleTransform(scale,scale); graphics.TranslateTransform(offsetX,offsetY);return ink;
        }
        public void Present(Rectangle desktop,float x,float y,float scale,byte opacity=255) {
            Point p=new Point(desktop.X+(int)Math.Round(x*scale),desktop.Y+(int)Math.Round(y*scale));
            Point zero=Point.Empty;
            Blend blend=new Blend{Alpha=opacity,Format=1};
            graphics.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
            if(!UpdateLayeredWindow(Handle,IntPtr.Zero,ref p,ref size,dc,ref zero,0,ref blend,2))Fail();
            if(!visible) {
                // HWND_TOPMOST, SWP_NOACTIVATE | SWP_NOMOVE | SWP_NOSIZE | SWP_SHOWWINDOW.
                if(!SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x53))Fail();
                visible=true;
            }
        }
        public void Raise(){
            if(visible)SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x13);
        }
        public void Hide(){
            if(visible){EndInput();ShowWindow(Handle,0);visible=false;}
        }
        protected override void WndProc(ref Message m){
            if(controls!=null){
                if(HandleInput(ref m))return;
            }else{
                if(m.Msg==0x84){m.Result=new IntPtr(-1);return;}
                if(m.Msg==0x21){m.Result=new IntPtr(3);return;}
            }
            base.WndProc(ref m);
        }
        public void Dispose() {
            Hide();
            if(Handle!=IntPtr.Zero) DestroyHandle();
            if(graphics!=null){graphics.Dispose();graphics=null;}
            if(backing!=null){backing.Dispose();backing=null;}
            if(old!=IntPtr.Zero){SelectObject(dc,old);old=IntPtr.Zero;}
            if(dib!=IntPtr.Zero){DeleteObject(dib);dib=IntPtr.Zero;}
            if(dc!=IntPtr.Zero){DeleteDC(dc);dc=IntPtr.Zero;}
        }
    }

}
