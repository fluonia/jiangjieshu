using System;
using System.Drawing;

// The two close-up clips end at the waist. Register the upper silhouette
// against the neutral stance in dance.gif, then blend only the overlap.
public static class Underlay
{
    static int Side(Bitmap image, int y, int step)
    {
        int x=96;
        while (x>40 && x<152 && image.GetPixel(x+step,y).A>=110) x+=step;
        return x;
    }

    public static void Join(Bitmap upper, Bitmap stance)
    {
        int x0=Side(upper,97,-1), x1=Side(upper,97,1);
        int x2=Side(stance,128,-1), x3=Side(stance,128,1);
        for (int y=98; y<208; y++)
        {
            if (y>=128)
            {
                for (int x=0; x<192; x++)
                {
                    var original=stance.GetPixel(x,y);
                    if (y<133 && (x<73 || x>120)) original=Color.FromArgb(0);
                    upper.SetPixel(x,y,original);
                }
                continue;
            }
            double t=(y-97)/31.0;
            t=t*t*(3-2*t);
            double l=x0+(x2-x0)*t, r=x1+(x3-x1)*t;
            int ax=Side(upper,y,-1), bx=Side(upper,y,1);
            int cx=Side(stance,y,-1), dx=Side(stance,y,1);
            // Composite into a separate row, since the input is also the output.
            var scan=new Color[192];
            for (int x=0; x<192; x++)
            {
                double coverage=Math.Clamp(Math.Min(x-l+1,r-x+1),0,1);
                if (coverage<=0) continue;
                var a=upper.GetPixel(Math.Clamp(x,ax,bx),y);
                var b=stance.GetPixel(Math.Clamp(x,cx,dx),y);
                double mix = Math.Clamp((y-98.0)/21,0,1);
                mix=mix*mix*(3-2*mix);
                if (a.A==0) mix=1;
                scan[x]=Color.FromArgb((int)Math.Round(coverage*255),
                    (int)Math.Round(a.R+(b.R-a.R)*mix),
                    (int)Math.Round(a.G+(b.G-a.G)*mix),
                    (int)Math.Round(a.B+(b.B-a.B)*mix));
            }
            for (int x=0; x<192; x++) upper.SetPixel(x,y,scan[x]);
        }
    }
}
