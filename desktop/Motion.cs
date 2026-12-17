using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Jiangjieshu
{
    public enum Move { Idle, Right, Left, Wave, Jump, Oops, Ask, Clap, Explain, Dance }

    public static class Poses
    {
        public static readonly string[] Labels =
            { "摆尾", "向右走", "向左走", "打招呼", "跳一下", "捂脸", "摊手", "拍手", "讲解", "跳支舞" };
        public static readonly string[] Words =
            { "我就在这儿。", "这边走！", "换个方向！", "嗨，见到你真好！", "看我跳多高！",
              "哎呀，重来一次。", "有什么好主意？", "干得漂亮！", "这题我会！", "来跳支舞吧！" };
        public static readonly int[][] Holds = {
            new[] {210,125,115,145,120,255}, new[] {100,95,90,95,100,95,90,95},
            new[] {100,95,90,95,100,95,90,95}, new[] {130,120,130,180},
            new[] {95,130,200,130,95}, new[] {125,120,125,150,210,140,110,125},
            new[] {160,130,130,130,190,160}, new[] {90,90,80,105,95,110},
            new[] {130,110,100,160,165,145}, new int[120]
        };
        public static readonly int[] Cycle = new int[10];
        static readonly BitmapSource[][] images = new BitmapSource[10][];

        static Poses()
        {
            for (int i=0; i<120; i++) Holds[9][i]=80;
            var normal=Read("poses.png",1536,1872);
            var dancing=Read("dance.png",1920,2496);
            for(int r=0;r<10;r++)
            {
                images[r]=new BitmapSource[Holds[r].Length];
                for(int n=0;n<Holds[r].Length;n++)
                {
                    var rect=r<9 ? new Int32Rect(n*192,r*208,192,208)
                                 : new Int32Rect(n%10*192,n/10*208,192,208);
                    var frame=new CroppedBitmap(r<9 ? normal : dancing, rect);
                    frame.Freeze();
                    images[r][n]=frame;
                    Cycle[r]+=Holds[r][n];
                }
            }
        }
        static BitmapSource Read(string name,int w,int h)
        {
            using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                var sheet=new PngBitmapDecoder(input,BitmapCreateOptions.PreservePixelFormat,
                                              BitmapCacheOption.OnLoad).Frames[0];
                if(sheet.PixelWidth!=w || sheet.PixelHeight!=h) throw new InvalidDataException(name);
                sheet.Freeze();
                return sheet;
            }
        }
        public static BitmapSource Frame(Move move,int frame) { return images[(int)move][frame]; }
        public static int Index(Move move,long elapsed)
        {
            int row=(int)move;
            long remaining=Math.Max(0L,elapsed)%Cycle[row];
            for(int i=0;i<Holds[row].Length;i++)
            {
                remaining-=Holds[row][i];
                if(remaining<0) return i;
            }
            return 0;
        }
    }

    // Positions are expressed at the centre of the feet, in WPF device-independent units.
    public static class Stage
    {
        public static double Limit(double n,double lo,double hi)
        {
            return hi<lo ? (lo+hi)/2 : Math.Max(lo,Math.Min(hi,n));
        }

        public static Point Constrain(Point p,Rect area,double scale)
        {
            return new Point(Limit(p.X,area.Left+79*scale,area.Right-79*scale),
                             Limit(p.Y,area.Top+205*scale,area.Bottom-2));
        }

        public static Point Home(Rect area,double scale)
        {
            return Constrain(new Point(area.Right-132*scale,area.Bottom-12),area,scale);
        }

        public static double Walk(double start,double end,double progress)
        {
            double t=Limit(progress,0,1);
            return start+(end-start)*t*t*(3-2*t);
        }

        public static double Lift(Move move,int frame,long elapsed,double room)
        {
            if(move!=Move.Jump) return 0;
            // The original jump already has offsets. Subtract these before applying a
            // parabolic path, so the feet do not snap when the sprite frame changes.
            double t=Limit((elapsed-55.0)/(Poses.Cycle[(int)Move.Jump]-110.0),0,1);
            double embedded=frame==2 ? 25 : ((frame==1||frame==3) ? 12 : 0);
            return 4*t*(1-t)*Limit(room,0,65)-embedded;
        }
    }
}
