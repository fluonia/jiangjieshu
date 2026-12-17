using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

[assembly: AssemblyTitle("讲解鼠桌宠")]
[assembly: AssemblyDescription("讲解鼠 · Windows 桌面宠物")]
[assembly: AssemblyProduct("讲解鼠")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace Jiangjieshu
{
    internal static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            bool test=args.Length==1 && args[0]=="--self-test";
            try
            {
                var app=new Application { ShutdownMode=ShutdownMode.OnExplicitShutdown };
                if(test) return Checks.Run();
                bool primary;
                using(var active=new EventWaitHandle(false,EventResetMode.AutoReset,
                    @"Local\Jiangjieshu.Desktop.Activate.1",out primary))
                {
                    if(!primary) { active.Set(); return 0; }
                    var pet=new DesktopPet(Preferences.Load(),false);
                    app.MainWindow=pet;
                    pet.Open();
                    var listener=ThreadPool.RegisterWaitForSingleObject(active,delegate {
                        if(!app.Dispatcher.HasShutdownStarted)
                            app.Dispatcher.BeginInvoke(new Action(pet.Recover));
                    },null,Timeout.Infinite,false);
                    try { app.Run(); }
                    finally { listener.Unregister(null); pet.Dispose(); }
                }
                return 0;
            }
            catch(Exception e)
            {
                if(test) File.WriteAllText("test-results.txt",e.ToString());
                else MessageBox.Show("启动或运行讲解鼠时遇到问题。\n"+e.GetBaseException().Message,
                    "讲解鼠",MessageBoxButton.OK,MessageBoxImage.Error);
                return 1;
            }
        }
    }

    public sealed class Preferences
    {
        static readonly string DirectoryPath=Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Jiangjieshu");
        static readonly string FilePath=Path.Combine(DirectoryPath,"desktop.ini");
        public static readonly double[] Scales={0.65,0.85,1.0,1.30,1.60};
        public int Size=1;
        public bool Roam=true, Pinned=true, Talk=true, Pass=false;
        public Point? Position=null;

        public static Preferences Parse(string data)
        {
            var p=new Preferences();
            string[] s=data.Trim().Split('|');
            int size, x, y;
            if(s.Length!=8 || s[0]!="1" || !int.TryParse(s[1],out size) ||
               size<0 || size>=Scales.Length || !int.TryParse(s[2],out x) ||
               !int.TryParse(s[3],out y) || Math.Abs((long)x)>100000 ||
               Math.Abs((long)y)>100000) return p;
            for(int i=4;i<8;i++) if(s[i]!="1" && s[i]!="0") return p;
            p.Size=size;
            p.Position=new Point(x,y);
            p.Roam=s[4]=="1"; p.Pinned=s[5]=="1"; p.Talk=s[6]=="1"; p.Pass=s[7]=="1";
            return p;
        }
        public string Serialize()
        {
            Point p=Position.GetValueOrDefault();
            return string.Format(CultureInfo.InvariantCulture,"1|{0}|{1}|{2}|{3}|{4}|{5}|{6}",
                Size,Math.Round(p.X),Math.Round(p.Y),Roam?1:0,Pinned?1:0,Talk?1:0,Pass?1:0);
        }
        public static Preferences Load()
        {
            try { if(File.Exists(FilePath)) return Parse(File.ReadAllText(FilePath)); }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
            return new Preferences();
        }
        public void Save()
        {
            try
            {
                Directory.CreateDirectory(DirectoryPath);
                File.WriteAllText(FilePath,Serialize());
            }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
        }
    }

    public sealed class DesktopPet : Window, IDisposable
    {
        const int GwlExStyle=-20, NoActivate=0x08000000, ToolWindow=0x80, PassMouse=0x20;
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")]
        static extern int GetWindowLong(IntPtr hwnd,int index);
        [DllImport("user32.dll",EntryPoint="SetWindowLongW")]
        static extern int SetWindowLong(IntPtr hwnd,int index,int value);

        public readonly Preferences Pref;
        public Move ActionNow { get; private set; }
        public bool Paused { get; private set; }
        internal Point Feet { get; private set; }
        internal Image Sprite { get; private set; }
        internal double Scale { get { return Preferences.Scales[Pref.Size]; } }
        readonly bool testing;
        readonly Canvas scene=new Canvas();
        readonly Border bubble=new Border();
        readonly TextBlock words=new TextBlock();
        readonly Stopwatch clock=Stopwatch.StartNew();
        readonly Random random=new Random();
        readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Normal);
        Forms.NotifyIcon tray;
        System.Drawing.Icon icon;
        MemoryStream iconBytes;
        PetPanel panel;
        bool pressed, dragged, doubleClick, disposed;
        long started, duration, nextTrick, speechUntil, frozenAt;
        double walkFrom, walkTo, dpi=1;
        Point grab, origin;
        Rect stage;
        IntPtr handle;
        public DesktopPet(Preferences pref,bool isTest)
        {
            Pref=pref; testing=isTest;
            Title="讲解鼠桌宠";
            WindowStyle=WindowStyle.None; AllowsTransparency=true;
            ResizeMode=ResizeMode.NoResize; ShowInTaskbar=false; ShowActivated=false;
            WindowStartupLocation=WindowStartupLocation.Manual;
            Background=Brushes.Transparent; Topmost=pref.Pinned;
            Content=scene;
            Sprite=new Image { Stretch=Stretch.Fill, Cursor=Cursors.Hand };
            RenderOptions.SetBitmapScalingMode(Sprite,BitmapScalingMode.HighQuality);
            scene.Children.Add(Sprite);
            words.FontSize=13.5;
            words.FontFamily=new FontFamily("Microsoft YaHei UI");
            words.Foreground=PetPanel.Ink;
            words.FontWeight=FontWeights.Medium;
            words.TextAlignment=TextAlignment.Center;
            bubble.Padding=new Thickness(13,7,13,8);
            bubble.Background=PetPanel.Paper;
            bubble.BorderBrush=PetPanel.Ink;
            bubble.BorderThickness=new Thickness(1.3);
            bubble.CornerRadius=new CornerRadius(15,15,15,3);
            bubble.Child=words;
            bubble.IsHitTestVisible=false; bubble.Visibility=Visibility.Collapsed;
            scene.Children.Add(bubble);
            MouseLeftButtonDown+=Grab;
            MouseMove+=Drag;
            MouseLeftButtonUp+=FinishDrag;
            LostMouseCapture+=delegate { if(pressed) { pressed=false; Play(Move.Idle,false); } };
            MouseRightButtonUp+=delegate { if(!pressed) ShowPanel(); };
            MouseWheel+=delegate(object sender,MouseWheelEventArgs e) {
                if(!pressed) ResizePet(Pref.Size+Math.Sign(e.Delta));
            };
            timer.Tick+=delegate { Step(); };
            Closed+=delegate { Dispose(); if(!testing) Application.Current.Shutdown(); };
        }

        internal void Open()
        {
            handle=new WindowInteropHelper(this).EnsureHandle();
            var source=HwndSource.FromHwnd(handle);
            dpi=source.CompositionTarget.TransformToDevice.M11;
            source.AddHook(OnMessage);
            UpdateMouseMode();
            stage=Pref.Position.HasValue ? Area(Pref.Position.Value) : WorkArea(Forms.Screen.PrimaryScreen);
            Feet=Pref.Position.HasValue ? Stage.Constrain(Pref.Position.Value,stage,Scale)
                                        : Stage.Home(stage,Scale);
            LayoutPet();
            if(!testing) InitTray();
            Play(Move.Wave,false);
            if(!testing) {
                Show();
                if(Pref.Talk) Say(Pref.Pass ? "点托盘里的我，打开菜单。" : "右键点我，来跳舞！",3900);
                timer.Start();
            }
        }

        void InitTray()
        {
            iconBytes=new MemoryStream();
            using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("pet.ico"))
                s.CopyTo(iconBytes);
            iconBytes.Position=0;
            icon=new System.Drawing.Icon(iconBytes,32,32);
            tray=new Forms.NotifyIcon { Text="讲解鼠 · 左键找回，右键菜单",Icon=icon };
            tray.MouseClick+=delegate(object sender,Forms.MouseEventArgs e) {
                Dispatcher.BeginInvoke(new Action(delegate {
                    if(disposed) return;
                    if(e.Button==Forms.MouseButtons.Right) ShowPanel();
                    if(e.Button==Forms.MouseButtons.Left) Recover();
                }));
            };
            tray.Visible=true;
        }

        IntPtr OnMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l,ref bool handled)
        {
            if(msg==0x007E || (msg==0x001A && w.ToInt32()==47))
                Dispatcher.BeginInvoke(new Action(delegate {
                    if(disposed) return;
                    stage=Area(Feet); Feet=Stage.Constrain(Feet,stage,Scale);
                    LayoutPet(); Play(Move.Idle,false);
                }));
            return IntPtr.Zero;
        }

        internal Rect WorkArea(Forms.Screen screen)
        {
            var r=screen.WorkingArea;
            return new Rect(r.Left/dpi,r.Top/dpi,r.Width/dpi,r.Height/dpi);
        }
        Rect Area(Point p) {
            return WorkArea(Forms.Screen.FromPoint(new System.Drawing.Point(
                (int)Math.Round(p.X*dpi),(int)Math.Round(p.Y*dpi))));
        }
        Point Pointer() {
            var p=Forms.Cursor.Position;
            return new Point(p.X/dpi,p.Y/dpi);
        }

        internal void UpdateMouseMode()
        {
            if(handle==IntPtr.Zero) return;
            int style=GetWindowLong(handle,GwlExStyle)|ToolWindow|NoActivate;
            SetWindowLong(handle,GwlExStyle,Pref.Pass ? style|PassMouse : style&~PassMouse);
        }
        internal bool MousePassed { get { return (GetWindowLong(handle,GwlExStyle)&PassMouse)!=0; } }
        internal void Remember()
        {
            Pref.Position=Feet;
            if(!testing) Pref.Save();
        }
        internal void ResizePet(int index)
        {
            Pref.Size=Math.Max(0,Math.Min(Preferences.Scales.Length-1,index));
            Feet=Stage.Constrain(Feet,stage,Scale);
            LayoutPet(); Play(Move.Idle,false); Remember();
        }
        void LayoutPet()
        {
            Width=Math.Max(216,192*Scale);
            Height=282*Scale+54;
            Sprite.Width=192*Scale; Sprite.Height=208*Scale;
            Canvas.SetLeft(Sprite,(Width-Sprite.Width)/2);
            Place();
        }
        void Place()
        {
            Left=Math.Round(Feet.X-Width/2); Top=Math.Round(Feet.Y-Height+6*Scale);
        }
        void Say(string text,int millis)
        {
            if(!Pref.Talk || !IsVisible) return;
            words.Text=text;
            bubble.Visibility=Visibility.Visible;
            bubble.Measure(new Size(216,70));
            speechUntil=clock.ElapsedMilliseconds+millis;
            PlaceBubble();
        }
        void PlaceBubble()
        {
            double w=bubble.DesiredSize.Width;
            double cx=Stage.Limit(Width/2-w/2,stage.Left+2-Left,stage.Right-Left-w-2);
            double y=Canvas.GetTop(Sprite)-bubble.DesiredSize.Height+5*Scale;
            if(Top+y < stage.Top) y=stage.Top+1-Top;
            Canvas.SetLeft(bubble,Math.Round(cx)); Canvas.SetTop(bubble,Math.Round(y));
        }

        internal void Play(Move move,bool speak)
        {
            started=clock.ElapsedMilliseconds;
            if(Paused) frozenAt=started;
            ActionNow=move;
            int loops=move==Move.Wave||move==Move.Clap ? 3 :
                      move==Move.Ask||move==Move.Explain ? 2 : 1;
            duration=Poses.Cycle[(int)move]*loops;
            if(move==Move.Right || move==Move.Left)
            {
                walkFrom=Feet.X;
                int sign=move==Move.Right ? 1 : -1;
                walkTo=Stage.Constrain(new Point(walkFrom+sign*165*Scale,Feet.Y),stage,Scale).X;
                duration=Poses.Cycle[(int)move]*3;
            }
            nextTrick=started+random.Next(11000,23000);
            bubble.Visibility=Visibility.Collapsed;
            timer.Interval=TimeSpan.FromMilliseconds(move==Move.Left || move==Move.Right ||
                move==Move.Jump ? 16 : (move==Move.Idle ? 48 : 30));
            Paint(0);
            if(speak && Pref.Talk) Say(Poses.Words[(int)move],2000);
        }

        internal void Paint(long elapsed)
        {
            int frame=Poses.Index(ActionNow,elapsed);
            var bmp=Poses.Frame(ActionNow,frame);
            if(Sprite.Source!=bmp) Sprite.Source=bmp;
            if(ActionNow==Move.Left || ActionNow==Move.Right)
            {
                Feet=new Point(Stage.Walk(walkFrom,walkTo,(double)elapsed/duration),Feet.Y);
                Place();
            }
            double lift=Stage.Lift(ActionNow,frame,elapsed,(Feet.Y-stage.Top)/Scale-181);
            Canvas.SetTop(Sprite,Height-208*Scale-lift*Scale);
            if(bubble.Visibility==Visibility.Visible) PlaceBubble();
        }

        void Step()
        {
            if(pressed || !IsVisible || Paused) return;
            long now=clock.ElapsedMilliseconds, elapsed=now-started;
            if(now>speechUntil || !Pref.Talk) bubble.Visibility=Visibility.Collapsed;
            if(ActionNow!=Move.Idle && elapsed>=duration)
            {
                if(ActionNow==Move.Left || ActionNow==Move.Right) Paint(duration);
                Play(Move.Idle,false);
            }
            else if(ActionNow==Move.Idle && now>=nextTrick && !IsMouseOver &&
                    (panel==null || !panel.IsVisible))
            {
                if(Pref.Roam && random.Next(100)<45) {
                    bool right=Feet.X<stage.Left+215*Scale || (Feet.X<stage.Right-215*Scale && random.Next(2)==0);
                    Play(right ? Move.Right : Move.Left,false);
                }
                else {
                    Move[] tricks={ Move.Wave,Move.Clap,Move.Explain,Move.Jump,Move.Ask,Move.Dance };
                    var choice=tricks[random.Next(tricks.Length)];
                    Play(choice,Pref.Talk && random.Next(5)==0);
                }
            }
            else Paint(elapsed);
        }
        void Grab(object sender,MouseButtonEventArgs e)
        {
            if(Pref.Pass) return;
            pressed=true; dragged=false; doubleClick=e.ClickCount==2;
            grab=Pointer(); origin=Feet;
            bubble.Visibility=Visibility.Collapsed;
            CaptureMouse();
        }
        void Drag(object sender,MouseEventArgs e)
        {
            if(!pressed) return;
            var here=Pointer();
            Vector delta=here-grab;
            if(!dragged && delta.Length<4) return;
            dragged=true; stage=Area(here);
            Feet=Stage.Constrain(origin+delta,stage,Scale);
            Place();
        }
        void FinishDrag(object sender,MouseButtonEventArgs e)
        {
            if(!pressed) return;
            pressed=false;
            ReleaseMouseCapture();
            if(dragged) {
                Play(Move.Idle,false);
                Remember();
            } else if(!Paused) Play(doubleClick ? Move.Jump : Move.Wave,true);
            else SetPaused(false);
        }

        internal void SetPaused(bool value)
        {
            if(value==Paused) return;
            long now=clock.ElapsedMilliseconds;
            Paused=value;
            if(value) {
                timer.Stop();
                frozenAt=now;
                bubble.Visibility=Visibility.Collapsed;
            } else {
                started+=now-frozenAt; nextTrick+=now-frozenAt;
                if(IsVisible && !testing) timer.Start();
            }
        }
        internal void RunAction(Move m)
        {
            if(!IsVisible && !testing) Show();
            SetPaused(false);
            Play(m,true);
            if(!testing) timer.Start();
        }
        public void Recover()
        {
            if(disposed) return;
            if(panel!=null) panel.Hide();
            Pref.Pass=false; UpdateMouseMode();
            stage=Area(Pointer());
            Feet=Stage.Home(stage,Scale); Place();
            if(!testing) {
                Show(); Topmost=true;
                if(!Pref.Pinned) Topmost=false;
            }
            RunAction(Move.Wave);
            Remember();
        }
        internal void ToggleVisible()
        {
            if(IsVisible) {
                timer.Stop(); Hide(); Remember();
            } else RunAction(Move.Idle);
        }
        internal void ApplyOptions()
        {
            UpdateMouseMode(); Topmost=Pref.Pinned;
            if(!Pref.Talk) bubble.Visibility=Visibility.Collapsed;
            if(!Pref.Roam && (ActionNow==Move.Left||ActionNow==Move.Right)) Play(Move.Idle,false);
            Remember();
        }
        void ShowPanel()
        {
            if(panel==null) panel=new PetPanel(this);
            var p=Pointer();
            panel.OpenAt(p,Area(p));
        }
        public void Dispose()
        {
            if(disposed) return;
            disposed=true;
            timer.Stop();
            Remember();
            if(panel!=null) panel.Close();
            if(tray!=null) { tray.Visible=false; tray.Dispose(); }
            if(icon!=null) icon.Dispose();
            if(iconBytes!=null) iconBytes.Dispose();
        }
    }
}
