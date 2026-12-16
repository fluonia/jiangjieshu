using System;
using System.Collections.Generic;
using System.Drawing;

// Extract pixels from a decoded GIF before fitting the complete pose to its cell.
// The three backgrounds have different palettes and amounts of GIF dithering.
public static class Matte
{
    public static void Extract(Bitmap raw, Bitmap cut, int source, int frame)
    {
        int w = raw.Width, h = raw.Height;
        int count = w * h;
        var input = new Color[count];
        var color = new Color[count];
        var mask = new bool[count];
        for (int i = 0; i < count; i++) input[i] = raw.GetPixel(i % w, i / w);
        int radius = source == 2 ? 2 : 1;
        for (int i = 0; i < count; i++)
        {
            int x = i % w, y = i / w;
            int r = 0, g = 0, b = 0, n = 0;
            for (int v = Math.Max(0,y-radius); v <= Math.Min(h-1,y+radius); v++)
            for (int u = Math.Max(0,x-radius); u <= Math.Min(w-1,x+radius); u++)
            {
                var c = input[v*w+u];
                int k = source == 2 ? (3-Math.Abs(v-y))*(3-Math.Abs(u-x)) : 1;
                r += c.R*k; g += c.G*k; b += c.B*k; n += k;
            }
            r /= n; g /= n; b /= n;
            int warm = r - b;
            switch (source)
            {
                case 1:
                    mask[i] = (warm >= 26 || (g < 155 && warm > 3) || g < 98) &&
                              x > 39 && x < 202 && y > 19 && y < 260;
                    break;
                case 2:
                    mask[i] = (warm > 23 && g < 162) || (warm > -3 && g < 124) || g < 87;
                    if (y < 85 && (x < 43 || x > 186)) mask[i] = false;
                    if (y > 182 && (x < 53 || x > 186)) mask[i] = false;
                    // Dithered close-ups have a much stronger orange cast.
                    r = (3*r+g)/4; b = (3*b+g)/4;
                    break;
                default:
                    mask[i] = warm >= 24 || (warm >= 5 && g < 145) ||
                              (warm >= -3 && g < 110) || (y < 338 && g < 94);
                    if (y > 160 && y < 280 && g > 161 && warm < 32) mask[i] = false;
                    // The pale side of the coat and the pink cloud overlap in color.
                    // Retain the interior of the torso at this height in each pose.
                    if (y > 148 && y < 300) {
                        if (frame <= 7 && x>=(y<217 ? 120 : 127) && x<=207) mask[i]=true;
                        if (frame == 16 && x>=133 && x<=212) mask[i]=true;
                        if (frame >=55 && frame <=57 && x>=103 && x<=174) mask[i]=true;
                    }
                    if (y > 378 && warm < 9) mask[i] = false;
                    if (y > 386 && x > 236) mask[i] = false;
                    if (x < 15 || x > 304) mask[i] = false;
                    break;
            }
            color[i] = Color.FromArgb(r,g,b);
        }
        // Eliminate one-pixel islands before finding the main silhouette.
        var filtered = new bool[count];
        for (int p = 0; p < count; p++)
            filtered[p] = Coverage(mask,p,w,h,1) >= 0.5;
        var largest = new List<int>();
        for (int i = 0; i < count; i++)
        {
            if (!filtered[i]) continue;
            var region = new List<int>{i};
            filtered[i] = false;
            for (int j=0; j<region.Count; j++)
            {
                int p = region[j];
                foreach (int q in new int[]{p-1,p+1,p-w,p+w})
                {
                    if (q < 0 || q >= count || !filtered[q] ||
                        Math.Abs(q%w - p%w) > 1) continue;
                    filtered[q] = false;
                    region.Add(q);
                }
            }
            if (region.Count > largest.Count) largest = region;
        }
        if (largest.Count < 5000) throw new InvalidOperationException("No usable pose");
        foreach (int p in largest) filtered[p] = true;
        // Fill tiny enclosed voids (teeth, eyes, and pale highlights), leaving
        // visible negative space between the arms and torso intact.
        var visited = new bool[count];
        for (int i=0;i<count;i++)
        {
            if (filtered[i] || visited[i]) continue;
            bool edge = false;
            var gap = new List<int>{i};
            visited[i] = true;
            for (int j=0;j<gap.Count;j++)
            {
                int p = gap[j];
                if (p%w == 0 || p%w == w-1 || p<w || p>=count-w) edge = true;
                foreach (int q in new int[]{p-1,p+1,p-w,p+w})
                {
                    if (q<0 || q>=count || filtered[q] || visited[q]) continue;
                    visited[q] = true;
                    gap.Add(q);
                }
            }
            if (!edge && (gap.Count<115 || i/w<h/3))
                foreach (int p in gap) filtered[p]=true;
        }
        for (int i=0;i<count;i++)
        {
            double frac = Coverage(filtered,i,w,h,source==3 ? 2 : 1);
            int alpha = Math.Clamp((int)(255*(frac-0.13)/0.74),0,255);
            if (alpha==0) continue;
            var rgb = color[i];
            if (source!=2)
            {
                var c = input[i];
                rgb = Color.FromArgb((c.R + rgb.R*2)/3,(c.G+rgb.G*2)/3,(c.B+rgb.B*2)/3);
            }
            cut.SetPixel(i%w,i/w,Color.FromArgb(alpha,rgb));
        }
    }

    static double Coverage(bool[] m, int p, int w, int h, int radius)
    {
        int n = 0, positive = 0;
        int x=p%w, y=p/w;
        for (int v=Math.Max(0,y-radius); v<=Math.Min(h-1,y+radius); v++)
        for (int u=Math.Max(0,x-radius); u<=Math.Min(w-1,x+radius); u++)
        {
            n++;
            if (m[v*w+u]) positive++;
        }
        return (double)positive/n;
    }
}
