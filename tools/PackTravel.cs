using System;
using System.Drawing;
using System.Drawing.Imaging;

// Compile with csc /r:System.Drawing.dll tools/PackTravel.cs and run from project root.
class PackTravel
{
    const int W=176, H=176, Offset=16, Top=32;
    const string Folder="art/expedition/";
    static readonly Color[] Swatches = {
        Color.Black,Color.FromArgb(255,228,192),Color.FromArgb(185,112,57),
        Color.FromArgb(90,120,87),Color.FromArgb(47,70,50),Color.FromArgb(158,188,122),
        Color.FromArgb(111,189,239),Color.FromArgb(210,210,210),Color.FromArgb(251,201,80)
    };

    static Color Nearest(Color input,bool bedroll)
    {
        Color match=Color.Black;
        int best=int.MaxValue;
        foreach(Color c in Swatches)
        {
            if(bedroll && c!=Color.Black && c!=Swatches[1] && c!=Swatches[2]) continue;
            int dr=input.R-c.R,dg=input.G-c.G,db=input.B-c.B;
            int error=dr*dr+dg*dg+db*db;
            if(error<best) {best=error;match=c;}
        }
        // The rear strap tips in the source pack use the same green as the front straps.
        return match==Swatches[5] ? Swatches[3] : match;
    }

    static Bitmap Dressed(Bitmap sheet,int frame,Bitmap bag,int bob)
    {
        Bitmap result=new Bitmap(W,H);
        // Keep the original frame verbatim. The extra margin accommodates the pack.
        for(int y=0;y<144;y++)
            for(int x=0;x<144;x++)
                result.SetPixel(x+Offset,y+Top,sheet.GetPixel(x+144*frame,y));
        // Sample the wearer-facing side into the transparent area behind the dog.
        const int width=156, height=134;
        for(int y=0;y<height;y++)
            for(int x=0;x<width;x++)
            {
                int bx=16+x, by=16+bob+y;
                Color pixel=bag.GetPixel(144+(x/2*2+1)*972/width,166+(y/2*2+1)*930/height);
                if(result.GetPixel(bx,by).A==0 && pixel.A>=128)
                    result.SetPixel(bx,by,Nearest(pixel,y<46));
            }
        // Shoulder straps pass under the collar and around the front paws.
        using(Graphics g=Graphics.FromImage(result))
        using(Brush trim=new SolidBrush(Color.FromArgb(22,33,21)))
        using(Brush strap=new SolidBrush(Swatches[3]))
        using(Brush buckle=new SolidBrush(Color.FromArgb(251,201,80)))
        {
            // Only bridge the gap between the pack and the original straps.
            // The three steps stop above the paws at the collar's lower edge.
            int yoke=Top+73+bob;
            for(int step=0;step<3;step++)
            {
                int row=yoke+step*3;
                int left=42+step*3, right=128-step*6;
                g.FillRectangle(trim,left-2,row,10,3);
                g.FillRectangle(strap,left,row,6,3);
                g.FillRectangle(trim,right-2,row,step==0?11:14,3);
                g.FillRectangle(strap,right,row,step==0?9:10,3);
            }
            foreach(int side in new int[]{-1,1})
            {
                int start=Offset+(side<0?34:93);
                for(int i=0;i<6;i++)
                {
                    int x=start+side*(i==0?3:i<4?0:i==4?3:7);
                    int y=Top+82+i*4+bob;
                    g.FillRectangle(trim,x,y,11,4);
                    if(i==5) continue;
                    g.FillRectangle(i==3?buckle:strap,x+2,y,7,4);
                }
            }
        }
        return result;
    }

    static void Main()
    {
        using(Bitmap bag=new Bitmap(Folder+"rucksack-back.png"))
        using(Bitmap idle=new Bitmap("art/animation/idle-sheet.png"))
        using(Bitmap walk=new Bitmap("art/animation/walk-sheet.png"))
        using(Bitmap dressed=Dressed(idle,0,bag,0))
        using(Bitmap proof=new Bitmap(W*6,H*3))
        using(Bitmap strip=new Bitmap(W*6,H))
        {
            dressed.Save(Folder+"standing.png",ImageFormat.Png);
            for(int y=0;y<proof.Height;y++)
                for(int x=0;x<proof.Width;x++)
                {
                    int u=x/3%W,v=y/3;
                    Color original=u<Offset||u>=Offset+144||v<Top?Color.Transparent:idle.GetPixel(u-Offset,v-Top);
                    Color equipped=dressed.GetPixel(u,v);
                    bool shoulder=v>=Top+73 && v<Top+82 && ((u>=40 && u<56)||(u>=114 && u<137));
                    if(original.A>0 && !shoulder && (v<Top+82||v>=Top+106||u<43||u>126||(u>60&&u<109))
                        && original.ToArgb()!=equipped.ToArgb())throw new Exception("Original pixels changed");
                    Color shown=x<W*3?original:equipped;
                    proof.SetPixel(x,y,shown.A==0?Color.FromArgb(255,250,239):shown);
                }
            proof.Save(Folder+"comparison.png",ImageFormat.Png);
            using(Graphics g=Graphics.FromImage(strip))
            {
                int[] bob={0,1,0,-2,-2,-1}; // Follow the collar in the six original frames.
                for(int i=0;i<6;i++)
                    using(Bitmap step=Dressed(walk,i,bag,bob[i]))
                        g.DrawImageUnscaled(step,i*W,0);
            }
            strip.Save(Folder+"walk.png",ImageFormat.Png);
        }
    }
}
