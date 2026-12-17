using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Jiangjieshu
{
    // Offline checks use the embedded assets and a private in-memory state.
    // No user settings, startup shortcuts or notification icons are created.
    internal static class Checks
    {
        static int count;
        static void Require(bool check,string label)
        {
            if(!check) throw new InvalidDataException(label);
            count++;
        }
        static void Press(Button b) { b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,b)); }

        static void Snapshot(FrameworkElement element,int w,int h,string file)
        {
            element.Measure(new Size(w,h));
            element.Arrange(new Rect(0,0,w,h));
            element.UpdateLayout();
            var image=new RenderTargetBitmap(w*2,h*2,192,192,PixelFormats.Pbgra32);
            image.Render(element);
            var enc=new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(image));
            using(var output=File.Create(file)) enc.Save(output);
        }
        public static int Run()
        {
            var prefs=new Preferences { Size=4, Roam=false, Talk=false, Pass=true,
                Pinned=false, Position=new Point(-80,350) };
            var saved=Preferences.Parse(prefs.Serialize());
            Require(saved.Size==4 && !saved.Roam && saved.Pass && !saved.Talk &&
                    !saved.Pinned && saved.Position==prefs.Position,"settings roundtrip");
            Require(!Preferences.Parse("1|9|999|0|0|0|0|1").Pass,"invalid preferences");
            var left=new Rect(-1600,0,1600,850);
            var tiny=new Rect(10,30,730,430);
            foreach(var area in new[]{left,tiny,new Rect(0,0,1920,1040)})
            foreach(double scale in Preferences.Scales)
            {
                foreach(var test in new[]{Stage.Home(area,scale), Stage.Constrain(new Point(8000,-100),area,scale),
                                           Stage.Constrain(new Point(-5000,8000),area,scale)})
                {
                    Require(test.X-76*scale>=area.Left && test.X+76*scale<=area.Right &&
                            test.Y<=area.Bottom && test.Y-200*scale>=area.Top,"work area");
                }
            }
            int frames=0;
            foreach(Move move in Enum.GetValues(typeof(Move)))
            {
                int elapsed=0;
                for(int i=0;i<Poses.Holds[(int)move].Length;i++)
                {
                    Require(Poses.Index(move,elapsed)==i,"frame start");
                    elapsed+=Poses.Holds[(int)move][i];
                    Require(Poses.Index(move,elapsed-1)==i,"frame end");
                    var bp=Poses.Frame(move,i);
                    Require(bp.PixelWidth==192 && bp.PixelHeight==208,"shape");
                    var bgra=new FormatConvertedBitmap(bp,PixelFormats.Bgra32,null,0);
                    byte[] bytes=new byte[192*208*4];
                    bgra.CopyPixels(bytes,192*4,0);
                    int opaque=0;
                    for(int k=3;k<bytes.Length;k+=4) if(bytes[k]>128) opaque++;
                    Require(opaque>2500 && opaque<28000,"empty or unmasked frame "+move+" "+i);
                    frames++;
                }
                Require(Poses.Index(move,elapsed)==0,"loop");
            }
            Require(frames==177 && Poses.Cycle[9]==9600,"source frame count");
            Require(Stage.Walk(0,100,0.5)==50 && Stage.Walk(0,100,2)==100,"walking");
            Require(Stage.Lift(Move.Jump,2,325,65)==40 && Stage.Lift(Move.Jump,0,0,65)==0,"jump");
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("pet.ico"))
            using(var icon=new System.Drawing.Icon(stream,32,32))
                Require(icon.Width==32 && icon.Height==32,"tray icon");
            var pet=new DesktopPet(new Preferences(),true);
            pet.Open();
            // Exercise native window lifetime without putting an opaque test window on screen.
            pet.Opacity=0;
            pet.Show();
            Require(pet.IsVisible && !pet.ShowInTaskbar && pet.Topmost,"desktop window");
            var panel=new PetPanel(pet);
            panel.PositionPanel(new Point(700,410),tiny);
            Require(panel.Top>=tiny.Top && panel.Top+panel.Height<=tiny.Bottom,"small display");
            for(int i=0;i<9;i++) {
                Press(panel.ActionButton(i));
                Require(pet.ActionNow==(Move)i,"action selection");
            }
            Press(panel.Dance);
            Require(pet.ActionNow==Move.Dance,"dance button");
            for(int i=0;i<120;i++) {
                pet.Paint(i*80);
                Require(pet.Sprite.Source==Poses.Frame(Move.Dance,i),"dance timeline");
            }
            for(int n=0;n<5;n++) { Press(panel.SizeButton(n)); Require(pet.Pref.Size==n,"resize"); }
            for(int n=0;n<4;n++) {
                Press(panel.ToggleButton(n)); Press(panel.ToggleButton(n));
            }
            Press(panel.ToggleButton(3));
            Require(pet.MousePassed,"mouse pass");
            pet.Recover();
            Require(!pet.Pref.Pass && !pet.MousePassed,"recover");
            pet.SetPaused(true); Require(pet.Paused,"pause");
            pet.SetPaused(false); Require(!pet.Paused,"resume");
            Press(panel.SizeButton(1)); pet.Play(Move.Idle,false);
            panel.PositionPanel(new Point(960,720),new Rect(0,0,1920,1080));
            Snapshot((FrameworkElement)panel.Content,(int)panel.Width,(int)panel.Height,"panel.png");
            pet.ToggleVisible();
            Require(!pet.IsVisible,"hide");
            panel.Close();
            pet.Close();
            File.WriteAllText("test-results.txt",count+" checks passed; "+frames+" frames decoded.");
            return 0;
        }
    }
}
