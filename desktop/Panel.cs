using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Jiangjieshu
{
    // All controls, including the recovery actions, are reachable from the tray.
    public sealed class PetPanel : Window
    {
        internal static SolidColorBrush ColorBrush(string s)
        {
            var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));
            b.Freeze();
            return b;
        }
        internal static readonly Brush Ink=ColorBrush("#153E3B"),Paper=ColorBrush("#FFF9EB");
        static readonly Brush Muted=ColorBrush("#4C7168"), Tomato=ColorBrush("#BE4022"),
            Sea=ColorBrush("#DFF1DF"), Light=ColorBrush("#F3EFDF"), Line=ColorBrush("#D9DCC6");
        readonly DesktopPet pet;
        readonly StackPanel body=new StackPanel();
        readonly TextBlock state;
        readonly Button[] sizes=new Button[5], toggles=new Button[4], actions=new Button[9];
        readonly Button pause,hide;
        readonly Border shell;
        internal readonly Button Dance;
        internal Button ActionButton(int index) { return actions[index]; }
        internal Button ToggleButton(int index) { return toggles[index]; }
        internal Button SizeButton(int index) { return sizes[index]; }

        static TextBlock Text(string s,double size,Brush brush, bool bold)
        {
            return new TextBlock {
                Text=s, FontSize=size, Foreground=brush,
                FontWeight=bold ? FontWeights.SemiBold : FontWeights.Normal,
                VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.NoWrap
            };
        }
        static StackPanel Row() {
            return new StackPanel {Orientation=Orientation.Horizontal, VerticalAlignment=VerticalAlignment.Center};
        }
        static Button ButtonFor(string label,Action handler)
        {
            var b=new Button {
                Content=label,Background=Light,Foreground=Ink, BorderBrush=Brushes.Transparent,
                FontSize=13,FontWeight=FontWeights.SemiBold,Cursor=Cursors.Hand,
                Height=34,Margin=new Thickness(3), MinWidth=27
            };
            System.Windows.Automation.AutomationProperties.SetName(b,label);
            var border=new FrameworkElementFactory(typeof(Border),"Surface");
            border.SetValue(Border.CornerRadiusProperty,new CornerRadius(9));
            border.SetValue(Border.BorderThicknessProperty,new Thickness(1.5));
            border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));
            var host=new FrameworkElementFactory(typeof(ContentPresenter));
            host.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);
            host.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
            border.AppendChild(host);
            var tpl=new ControlTemplate(typeof(Button)) { VisualTree=border };
            foreach(var property in new[]{UIElement.IsMouseOverProperty,UIElement.IsKeyboardFocusedProperty})
            {
                var active=new Trigger {Property=property,Value=true};
                active.Setters.Add(new Setter(Border.BorderBrushProperty,ColorBrush("#D98843"),"Surface"));
                tpl.Triggers.Add(active);
            }
            var down=new Trigger {Property=ButtonBase.IsPressedProperty,Value=true};
            down.Setters.Add(new Setter(UIElement.OpacityProperty,0.72,"Surface"));
            tpl.Triggers.Add(down);
            b.Template=tpl;
            b.Click+=delegate { handler(); };
            return b;
        }
        void Divider()
        {
            body.Children.Add(new Border { Height=1,Background=Line,Margin=new Thickness(4,10,4,10) });
        }
        public PetPanel(DesktopPet owner)
        {
            pet=owner;
            Title="讲解鼠 · 控制面板";
            ShowInTaskbar=false; WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize;
            AllowsTransparency=true; Background=Brushes.Transparent; Topmost=true;
            WindowStartupLocation=WindowStartupLocation.Manual;
            FontFamily=new FontFamily("Microsoft YaHei UI");
            UseLayoutRounding=true;
            TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
            shell=new Border {
                CornerRadius=new CornerRadius(20),Background=Paper,BorderBrush=Ink,
                BorderThickness=new Thickness(1.25), Padding=new Thickness(13,14,13,11), Child=body,Width=354
            };
            Content=new Viewbox { Stretch=Stretch.Uniform, Child=shell };
            var head=new DockPanel { Margin=new Thickness(4,1,2,0) };
            var avatar=new Grid { Width=51,Height=51,Clip=new EllipseGeometry(new Point(25.5,25.5),25.5,25.5) };
            avatar.Children.Add(new Ellipse { Fill=ColorBrush("#9DD9C8") });
            avatar.Children.Add(new Image {
                Source=new CroppedBitmap(Poses.Frame(Move.Idle,0),new Int32Rect(62,14,64,64)),
                Width=51, Height=51,Stretch=Stretch.Uniform
            });
            head.Children.Add(avatar);
            Dance=ButtonFor("跳支舞",delegate { Act(Move.Dance); });
            Dance.Width=78; Dance.Background=Tomato; Dance.Foreground=Brushes.White;
            DockPanel.SetDock(Dance,Dock.Right); head.Children.Add(Dance);
            var name=new StackPanel { Margin=new Thickness(11,0,0,0), VerticalAlignment=VerticalAlignment.Center };
            name.Children.Add(Text("讲解鼠",20,Ink,true));
            state=Text("",12,Muted,false);
            name.Children.Add(state); head.Children.Add(name);
            body.Children.Add(head);
            Divider();

            var grid=new UniformGrid { Rows=3,Columns=3 };
            int[] thumbnails={0,2,2,1,2,3,0,2,3};
            for(int i=0;i<9;i++)
            {
                var k=i;
                Button b=ButtonFor(Poses.Labels[i],delegate { Act((Move)k); });
                var row=Row();
                var pose=Poses.Frame((Move)i,thumbnails[i]);
                var thumb=new Image { Width=34,Height=42,Stretch=Stretch.Uniform,
                    Source=new CroppedBitmap(pose,new Int32Rect(31,0,132,208)) };
                RenderOptions.SetBitmapScalingMode(thumb,BitmapScalingMode.HighQuality);
                row.Children.Add(thumb);
                var text=Text(Poses.Labels[i],13,Ink,true);
                text.Margin=new Thickness(2,0,4,0);
                row.Children.Add(text);
                b.Content=row; b.Height=51;
                grid.Children.Add(b); actions[i]=b;
            }
            body.Children.Add(grid);
            var label=Text("体型",13,Muted,true);
            label.Margin=new Thickness(5,0,9,0);
            var scaleBox=new DockPanel {Margin=new Thickness(0,8,0,0)};
            scaleBox.Children.Add(label);
            var scaleGrid=new UniformGrid { Columns=5 };
            string[] marks={"65%","85%","100%","130%","160%"};
            for(int i=0;i<5;i++) {
                int k=i;
                var b=ButtonFor(marks[i],delegate { pet.ResizePet(k); Refresh(); });
                b.Height=30; b.FontSize=12;
                scaleGrid.Children.Add(b); sizes[i]=b;
            }
            scaleBox.Children.Add(scaleGrid);
            body.Children.Add(scaleBox);
            Divider();
            var settings=new UniformGrid { Columns=2 };
            string[] optionNames={"自由走动","始终置顶","偶尔说话","鼠标穿透"};
            for(int i=0;i<4;i++)
            {
                int k=i;
                var b=ButtonFor(optionNames[i],delegate {
                    var p=pet.Pref;
                    switch(k) {
                        case 0: p.Roam=!p.Roam; break;
                        case 1: p.Pinned=!p.Pinned; break;
                        case 2: p.Talk=!p.Talk; break;
                        case 3: p.Pass=!p.Pass; break;
                    }
                    pet.ApplyOptions(); Refresh();
                });
                b.Height=31; b.Margin=new Thickness(2,1,2,1);
                b.Tag=optionNames[i]; settings.Children.Add(b);
                toggles[i]=b;
            }
            body.Children.Add(settings);
            var help=Text("托盘左键找回  ·  右键打开面板",12,Muted,false);
            help.HorizontalAlignment=HorizontalAlignment.Center;
            help.Margin=new Thickness(0,8,0,0);
            body.Children.Add(help);
            Divider();
            var tools=new UniformGrid { Columns=4 };
            pause=ButtonFor("暂停",delegate { pet.SetPaused(!pet.Paused); Refresh(); });
            hide=ButtonFor("隐藏",delegate { pet.ToggleVisible(); Hide(); });
            var home=ButtonFor("找回",delegate { Hide(); pet.Recover(); });
            var exit=ButtonFor("退出",delegate { Hide(); pet.Close(); });
            exit.Foreground=Tomato;
            foreach(var b in new[]{pause,hide,home,exit}) tools.Children.Add(b);
            body.Children.Add(tools);
            Deactivated+=delegate { if(IsVisible) Hide(); };
            PreviewKeyDown+=delegate(object s,KeyEventArgs e) { if(e.Key==Key.Escape) Hide(); };
            Refresh();
        }
        void Act(Move m) { Hide(); pet.RunAction(m); }
        internal void Refresh()
        {
            var p=pet.Pref;
            state.Text=(!pet.IsVisible ? "已隐藏" : (pet.Paused ? "已暂停" : "正在"+Poses.Labels[(int)pet.ActionNow]))
                +(p.Pass ? "  ·  穿透中" : "");
            for(int i=0;i<sizes.Length;i++) {
                sizes[i].Background=p.Size==i ? Ink : Light;
                sizes[i].Foreground=p.Size==i ? Brushes.White : Ink;
            }
            for(int i=0;i<9;i++) actions[i].Background=i==(int)pet.ActionNow ? Sea : Light;
            bool[] flags={p.Roam,p.Pinned,p.Talk,p.Pass};
            for(int i=0;i<4;i++) {
                var line=Row();
                var label=Text((string)toggles[i].Tag,13,Ink,false);
                label.Width=92;
                line.Children.Add(label);
                var track=new Border {Background=flags[i]?Ink:ColorBrush("#ABAFA4"),Width=32,Height=18,
                    Padding=new Thickness(2),CornerRadius=new CornerRadius(9)};
                track.Child=new Ellipse {Width=14, Height=14,Fill=Brushes.White,
                    HorizontalAlignment=flags[i] ? HorizontalAlignment.Right : HorizontalAlignment.Left};
                line.Children.Add(track);
                toggles[i].Content=line;
                toggles[i].Background=Brushes.Transparent;
                System.Windows.Automation.AutomationProperties.SetName(toggles[i],
                    toggles[i].Tag.ToString()+(flags[i] ? "已开启" : "已关闭"));
            }
            pause.Content=pet.Paused ? "继续" : "暂停";
            hide.Content=pet.IsVisible ? "隐藏" : "显示";
        }

        internal void PositionPanel(Point point,Rect work)
        {
            Refresh();
            shell.Measure(new Size(354,double.PositiveInfinity));
            double factor=Math.Min(1,Math.Min((work.Height-12)/shell.DesiredSize.Height,(work.Width-12)/354));
            Width=354*factor; Height=Math.Ceiling(shell.DesiredSize.Height*factor);
            Left=Stage.Limit(point.X>work.Left+work.Width/2 ? point.X-Width-12 : point.X+12,
                             work.Left+4,work.Right-Width-4);
            Top=Stage.Limit(point.Y-Height+65,work.Top+4,work.Bottom-Height-4);
        }
        internal void OpenAt(Point point,Rect work)
        {
            PositionPanel(point,work);
            Show(); Activate(); Focus();
        }
    }
}
