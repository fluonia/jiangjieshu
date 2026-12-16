using System.Drawing;
using System.Collections.Generic;
public class Matte {
    public static void Apply(Bitmap b){
        int w=b.Width,h=b.Height;
        // Color key tuned to this GIF. Keep only the largest connected silhouette.
        var mask=new bool[w*h];var best=new List<int>();
        for(int n=0;n<w*h;n++){
            int x=n%w,y=n/w,d=System.Math.Abs(x-96);
            var c=b.GetPixel(x,y);
            mask[n]=(d<22&&y>26)||(c.G<122||c.R-c.B>12 && c.G<174 || c.R-c.B>4 && c.G<149);
            if(y<90&&d>48||y>167&&d>44)mask[n]=false;
        }
        for(int n=0;n<w*h;n++){
            if(!mask[n])continue;
            var q=new List<int>{n};mask[n]=false;
            for(int i=0;i<q.Count;i++){
                int p=q[i];
                foreach(int a in new int[]{p-1,p+1,p-w,p+w}){
                    if(a<0||a>=w*h||!mask[a])continue;
                    mask[a]=false;q.Add(a);
            }}
            if(q.Count>best.Count)best=q;
        }
        foreach(int p in best)mask[p]=true;
        for(int n=0;n<w*h;n++){
            // Soften the boundary using neighboring coverage.
            int hits=0;
            for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){
                int a=n+dy*w+dx;if(a>=0&&a<w*h&&mask[a])hits++;
            }
            int alpha=System.Math.Clamp((hits+(mask[n]?3:0)-3)*43,0,255);
            b.SetPixel(n%w,n/w,alpha==0?Color.FromArgb(0):Color.FromArgb(alpha,b.GetPixel(n%w,n/w)));
        }
}}
