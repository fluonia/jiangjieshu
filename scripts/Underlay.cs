using System.Drawing;
using System;
public class Underlay{
    public static void Layer(Bitmap sheet,Bitmap gif,int r,int j,int lift,Bitmap b){
        const int W=192,H=208;
        int[,] a=new int[W,H];
        for(int x=0;x<W;x++)for(int y=0;y<H;y++) a[x,y]=sheet.GetPixel(x+W*j,y+H*r).A;
        for(int x=5;x<W-5;x++)for(int y=17;y<207;y++){
            if(a[x,y]==255)continue;
            int fx=(int)Math.Round((x+.5)*300/192-.5),fy=(int)Math.Round((y-16+lift+.5)*301/192-.5);
            if(fy<1||fy>299)continue;
            int rr=0,gg=0,bb=0;
            for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++){
                Color c=gif.GetPixel(fx+dx,fy+dy);
                rr+=c.R;gg+=c.G;bb+=c.B;
            }
            rr/=9;gg/=9;bb/=9;
            // Recover missing highlights from the matching source frame for video only.
            bool inner=y<108&&Math.Abs(x-96)<40;
            bool warm=rr-bb>=8&&rr-gg>=5&&gg<193;
            bool skin=rr-bb>=15&&rr-gg>7&&gg<197;
            if(!warm&&!inner)continue;
            int bound=inner?18:(skin?15:10);
            int num=0;
            for(int k=0;k<4;k++){
                int dx=k==1?0:1,dy=k==0?0:(k==3?-1:1);
                int reach=0;
                for(int sign=-1;sign<=1;sign+=2){
                    int d=1;
                    while(d<=bound){
                        int u=x+sign*dx*d,v=y+sign*dy*d;
                        if(u<0||u>=W||v<0||v>=H){d=bound+1;break;}
                        if(a[u,v]>188)break;
                        d++;
                    }
                    reach+=d;
                }
                if(reach<=bound)num++;
            }
            if(y>108&&x<70&&gg>151&&rr-bb<30)continue;
            if(num>0&&(inner||skin||num>=2))b.SetPixel(x,y,Color.FromArgb(255,rr,gg,bb));
        }
    }
}
