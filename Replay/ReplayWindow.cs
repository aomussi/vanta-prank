using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Interop;
using Gdi=System.Drawing;
using GdiImaging=System.Drawing.Imaging;

namespace Vanta {
    internal sealed class ReplayWindow:Window {
        readonly MediaElement movie;
        readonly Image poster,marks;
        readonly ReplayLayer layer;
        bool manual,hidden,placed;
        double menuX,menuY,unit=1;
        readonly Image popup;
        readonly Image ending;
        readonly DispatcherTimer timer;
        readonly Stopwatch clock=new Stopwatch();
        readonly Stopwatch load=new Stopwatch();
        readonly Gdi.Rectangle area;
        WriteableBitmap reveal;
        Gdi.Bitmap pixels;
        bool closed,paused,ended,opened;
        public string Failure{get;private set;}
        [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr pos,int x,int y,int w,int ht,int flags);
        public ReplayWindow(string path,StudioArt studio,Gdi.Rectangle screen){
            area=screen;
            Title="VANTA Replay";
            WindowStartupLocation=WindowStartupLocation.Manual;
            WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;
            Background=Brushes.Black;Cursor=Cursors.None;
            Left=screen.Left;Top=screen.Top;Width=screen.Width;Height=screen.Height;
            var root=new Grid{Background=Brushes.Black,ClipToBounds=true};
            movie=new MediaElement{LoadedBehavior=MediaState.Manual,UnloadedBehavior=MediaState.Close,Stretch=Stretch.Uniform,Volume=1};
            layer=new ReplayLayer(studio);
            marks=new Image{Source=layer.Frame,Stretch=Stretch.Uniform,IsHitTestVisible=false};
            popup=new Image{Source=layer.Menu,Stretch=Stretch.Uniform,Visibility=Visibility.Collapsed,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top};
            layer.Panel.Translate=(dx,dy)=>PlaceMenu(menuX+dx*unit,menuY+dy*unit);
            layer.Panel.Close=delegate{ToggleMenu(false);};
            layer.Panel.ResetLocation=ResetMenu;
            poster=new Image{Stretch=Stretch.Uniform,Visibility=Visibility.Collapsed};
            string preview=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path),"poster.jpg");
            if(System.IO.File.Exists(preview)){
                var shot=new BitmapImage();shot.BeginInit();shot.CacheOption=BitmapCacheOption.OnLoad;
                shot.CreateOptions=BitmapCreateOptions.IgnoreImageCache;
                shot.UriSource=new Uri(preview);shot.EndInit();shot.Freeze();
                poster.Source=shot;poster.Visibility=Visibility.Visible;
            }
            ending=new Image{Visibility=Visibility.Collapsed,Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Center};
            root.Children.Add(movie);root.Children.Add(marks);root.Children.Add(poster);root.Children.Add(popup);root.Children.Add(ending);
            Content=root;
            timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(15)};timer.Tick+=Tick;
            SourceInitialized+=delegate{Place();};
            SizeChanged+=delegate{LayoutEffects();};
            movie.MediaOpened+=delegate{opened=true;LayoutEffects();};
            movie.MediaFailed+=delegate(object sender,ExceptionRoutedEventArgs args){
                if(!closed){Failure="再生に失敗しました。MP4 保存から外部プレーヤーでも再生できます。";Close();}
            };
            movie.MediaEnded+=delegate{ended=true;if(!clock.IsRunning)Close();};
            Loaded+=delegate{
                Place();LayoutEffects();Focus();load.Start();timer.Start();
                movie.Source=new Uri(path);movie.Play();
            };
            PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
                if(!e.IsRepeat)Command(e.Key);
                if(e.Key==Key.Space||e.Key==Key.F6||e.Key==Key.F7||e.Key==Key.F8||e.Key==Key.Escape)e.Handled=true;
            };
            PreviewMouseDown+=delegate(object sender,MouseButtonEventArgs e){
                if(e.ChangedButton!=MouseButton.Left||!popup.IsVisible)return;
                manual=true;e.Handled=true;CaptureMouse();HandlePointer(e.GetPosition(this),0);
            };
            PreviewMouseMove+=delegate(object sender,MouseEventArgs e){
                if(popup.IsVisible)HandlePointer(e.GetPosition(this),1);
            };
            PreviewMouseUp+=delegate(object sender,MouseButtonEventArgs e){
                if(e.ChangedButton!=MouseButton.Left||!popup.IsVisible)return;
                HandlePointer(e.GetPosition(this),2);ReleaseMouseCapture();e.Handled=true;
            };
            LostMouseCapture+=delegate{if(layer.Panel.Captured)layer.Panel.Cancel();};
            MouseDoubleClick+=delegate{if(!popup.IsVisible)Close();};
            System.Windows.Forms.Integration.ElementHost.EnableModelessKeyboardInterop(this);
        }
        void Place(){
            IntPtr h=new WindowInteropHelper(this).Handle;
            if(h!=IntPtr.Zero)SetWindowPos(h,IntPtr.Zero,area.Left,area.Top,area.Width,area.Height,0x14);
        }
        void LayoutEffects(){
            if(popup==null||ActualWidth<=0||ActualHeight<=0)return;
            double width=ActualWidth,height=ActualHeight;
            unit=Math.Min(width/1750.0,height/1080.0);
            popup.Width=594*unit;popup.Height=522*unit;ending.Width=1300*unit;
            if(!placed)ResetMenu();else PlaceMenu(menuX,menuY);
        }
        void ResetMenu(){PlaceMenu(56*unit,(ActualHeight-522*unit)/2);}
        void PlaceMenu(double x,double y){
            if(ActualWidth<=0||ActualHeight<=0)return;
            placed=true;
            menuX=Math.Max(0,Math.Min(x,ActualWidth-594*unit));
            menuY=Math.Max(0,Math.Min(y,ActualHeight-522*unit));
            popup.Margin=new Thickness(menuX,menuY,0,0);
        }
        void ToggleMenu(bool visible){
            if(visible){
                hidden=false;marks.Visibility=Visibility.Visible;
                layer.MenuFrame();popup.Visibility=Visibility.Visible;Cursor=Cursors.Arrow;
            }else{
                layer.Panel.Cancel();ReleaseMouseCapture();
                popup.Visibility=Visibility.Collapsed;Cursor=Cursors.None;
            }
        }
        internal void HandlePointer(Point p,int action){
            float x=(float)((p.X-menuX)/unit-14),y=(float)((p.Y-menuY)/unit-14);
            var panel=layer.Panel;
            if(action==0)panel.Press(x,y);
            else if(action==1)panel.Move(x,y);
            else panel.Release(x,y);
            if(!popup.IsVisible||closed)return;
            var shape=panel.CursorAt(x,y);
            Cursor=shape==System.Windows.Forms.Cursors.Hand?Cursors.Hand:
                shape==System.Windows.Forms.Cursors.SizeWE?Cursors.SizeWE:
                shape==System.Windows.Forms.Cursors.SizeAll?Cursors.SizeAll:Cursors.Arrow;
            layer.MenuFrame();
            layer.Draw(movie.Position.TotalSeconds);
        }
        internal void Command(Key key){
            if(closed)return;
            if(key==Key.Escape){Close();return;}
            if(key==Key.F7&&!clock.IsRunning){manual=true;ToggleMenu(!popup.IsVisible);}
            if(key==Key.F6&&!clock.IsRunning){
                manual=true;hidden=!hidden;ToggleMenu(false);marks.Visibility=hidden?Visibility.Collapsed:Visibility.Visible;
            }
            if(key==Key.Space&&!ended){
                if(paused)movie.Play();else movie.Pause();paused=!paused;
            }
            if(key==Key.F8){
                if(clock.IsRunning){clock.Reset();ending.Visibility=Visibility.Collapsed;if(ended)Close();return;}
                manual=true;ToggleMenu(false);
                if(pixels==null){
                    pixels=Ink.Canvas(1300,770);reveal=new WriteableBitmap(1300,770,96,96,PixelFormats.Pbgra32,null);
                    ending.Source=reveal;
                }
                ending.Visibility=Visibility.Visible;clock.Restart();
            }
        }
        void Tick(object sender,EventArgs e){
            if(!opened&&load.Elapsed.TotalSeconds>10){Failure="再生を開始できませんでした。MP4 保存をお試しください。";Close();return;}
            if(opened){
                double now=movie.Position.TotalSeconds;
                if(!hidden)layer.Draw(now);
                if(poster.Visibility==Visibility.Visible&&now>.03)poster.Visibility=Visibility.Collapsed;
                if(!manual&&layer.ShowIntro){
                    bool show=now>=.8&&now<Math.Min(3.1,layer.Duration-.15);
                    if(popup.IsVisible!=show)ToggleMenu(show);
                }
            }
            if(!clock.IsRunning)return;
            double t=clock.Elapsed.TotalSeconds;
            if(t>=Hud.RevealTime){clock.Reset();ending.Visibility=Visibility.Collapsed;if(ended)Close();return;}
            using(Gdi.Graphics g=Gdi.Graphics.FromImage(pixels)){
                Ink d=new Ink(g);g.Clear(Gdi.Color.Transparent);g.TranslateTransform(650,385);Hud.Reveal(d,t);
            }
            GdiImaging.BitmapData b=pixels.LockBits(new Gdi.Rectangle(0,0,1300,770),GdiImaging.ImageLockMode.ReadOnly,GdiImaging.PixelFormat.Format32bppPArgb);
            try{reveal.WritePixels(new Int32Rect(0,0,1300,770),b.Scan0,b.Stride*770,b.Stride);}
            finally{pixels.UnlockBits(b);}
        }
        protected override void OnClosed(EventArgs e){
            closed=true;ReleaseMouseCapture();timer.Stop();timer.Tick-=Tick;
            movie.Stop();movie.Close();movie.Source=null;if(pixels!=null)pixels.Dispose();base.OnClosed(e);
        }
    }
}
