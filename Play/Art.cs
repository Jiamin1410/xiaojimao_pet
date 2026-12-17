using System.Windows.Media.Imaging;
using XiaoJiMaoDesktopPet.Kitchen;

namespace XiaoJiMaoDesktopPet.Catch
{
    // Pixel art for the game picker and trampoline.
    internal sealed class Art : Pixels
    {
        const int Ink=0x533042, Milk=0xFFFBE4, Gold=0xFFCC33, Orange=0xEF7824;
        Art(int width,int height) : base(width,height) {}

        static BitmapSource Star(bool rainbow)
        {
            var p=new Art(17,17);
            int[] rows={0,1,1,2,2,7,8,7,6,5,5,5,5,5,5,5};
            int[] stripes={0xFF8BA7,0xFF9A4B,0xFFE657,0x76E2AA,0x58D2FE,0xC396FF};
            for(int j=0;j<16;j++)
            {
                int gap=j<13 ? -1 : (j-13)*2-1;
                for(int x=-rows[j];x<=rows[j];x++)
                    if(System.Math.Abs(x)>gap) p.Box(8+x,j,1,1,Ink);
            }
            for(int j=2;j<15;j++)
            {
                int w=new[]{0,0,0,1,1,2,6,6,5,4,3,4,4,4,3}[j];
                for(int x=-w;x<=w;x++)
                {
                    if(j>=12 && System.Math.Abs(x)<=(j-12)*2-1) continue;
                    int c=rainbow ? stripes[(j-2)*6/13] : j>=12||x==w&&j>5 ? Orange : j<8 ? 0xFFF36B : Gold;
                    p.Box(8+x,j,1,1,c);
                }
            }
            p.Box(4,6,3,1,Milk); p.Box(7,4,1,2,Milk);
            p.Box(6,8,1,2,Ink); p.Box(10,8,1,2,Ink);
            return p.Bitmap();
        }
        static BitmapSource Heart(bool empty)
        {
            var p=new Art(15,14);
            for(int i=0;i<2;i++)
                p.Round(7*i,0,8,8,2,Ink);
            for(int i=0;i<8;i++) p.Box(i,i+6,15-2*i,1,Ink);
            int baseColor=empty ? 0xBEA5A5 : 0xDB3959;
            for(int i=0;i<2;i++)
                p.Round(1+6*i,1,7,7,2,baseColor);
            for(int i=0;i<7;i++) p.Box(i+1,i+5,13-2*i,1,baseColor);
            if(!empty)
            {
                p.Round(1,1,6,6,2,0xFF6877); p.Round(8,1,6,6,2,0xFF6877);
                p.Box(4,4,6,4,0xFF6877); p.Box(5,8,4,1,0xFF6877);
                p.Box(3,2,2,1,Milk); p.Box(2,3,1,2,Milk);
            }
            return p.Bitmap();
        }
        static BitmapSource Feather()
        {
            var p=new Art(17,17);
            for(int j=0;j<13;j++)
            {
                int x=10-j*2/3;
                p.Round(x,j,7,5,2,Ink);
            }
            for(int j=1;j<13;j++)
            {
                int x=11-j*2/3;
                p.Round(x,j,5,3,1,0x3AB7DA); p.Box(x,j+1,3,1,0xA4FAFF);
            }
            for(int i=0;i<13;i++) p.Box(1+i,16-i,2,1,i<4 ? Ink : Milk);
            p.Box(9,12,3,1,Ink); p.Box(11,9,3,1,Ink);
            return p.Bitmap();
        }
        // Side view facing right. Each wing pose shares the same shoulder and body.
        static BitmapSource Bird(int pose,bool startled)
        {
            const int dark=0x302A49, blue=0x258BE4, pale=0x84E6FF, teal=0x1858A8;
            var p=new Art(28,24);
            // Forked tail, tucked feet and the far wing.
            p.Round(0,9,9,4,1,dark); p.Round(1,12,8,4,1,dark);
            p.Box(2,10,5,2,blue); p.Box(3,13,5,2,teal);
            p.Round(10,18,5,4,1,dark); p.Box(11,19,3,2,Orange);
            if(pose<=1) { p.Round(11,2+pose*3,6,10,2,dark); p.Box(12,4+pose*3,4,6,teal); }
            // Bill and outline.
            p.Box(23,10,4,5,dark); p.Box(26,11,2,3,dark);
            p.Box(24,11,2,3,Orange); p.Box(24,11,3,2,Gold);
            p.Round(5,7,17,14,5,dark); p.Round(12,5,13,14,4,dark);
            p.Round(6,8,15,12,4,teal); p.Round(13,6,11,12,3,blue);
            p.Round(7,8,15,10,3,blue); p.Round(14,6,9,4,2,pale);
            p.Box(15,7,3,1,Milk);
            // Cream chest, rosy cheek and eye.
            p.Round(11,13,12,8,3,dark); p.Round(13,12,11,8,3,dark);
            p.Round(12,14,10,6,3,0xFFD68A); p.Round(14,13,9,6,2,Milk);
            p.Box(16,13,3,2,0xFF907C);
            if(startled) p.Box(19,11,4,1,dark);
            else { p.Box(20,9,3,4,dark); p.Box(21,9,1,1,0xFFFFFF); }
            // Each column describes the top and bottom of a flight feather.
            int slope=new[]{-6,-3,0,4}[pose];
            for(int i=0;i<12;i++)
            {
                int x=4+i, rise=11-i;
                int axis=13+rise*slope/6;
                int r=i==0 ? 1 : i<3 ? 2 : i<6 ? 3 : i<10 ? 4 : 2;
                int y=System.Math.Max(0,axis-r);
                p.Box(x,y,1,axis+r-y+1,dark);
                if(i==0 || i==11) continue;
                p.Box(x,y+1,1,axis+r-y-1,teal);
                p.Box(x,y+1,1,rise>3 ? r : r+1,blue);
                if(i<8) p.Box(x,y+1,1,1,pale);
                if(i==3 || i==6) p.Box(x,axis+r-1,1,1,dark);
            }
            return p.Bitmap();
        }
        internal static readonly BitmapSource[] Flight={Bird(0,false),Bird(1,false),Bird(2,false),Bird(3,false)};
        internal static readonly BitmapSource Surprised=Bird(0,true);

        // The tubular legs stay planted while the centre of the net flexes.
        static BitmapSource Bed(int sag)
        {
            var p=new Art(89,30);
            const int steel=0x414061,blue=0x1965B5,sky=0x4BC5FC,mesh=0x343053;
            for(int k=0;k<2;k++)
            {
                int x=k==0 ? 8 : 61;
                p.Round(x,25,20,4,1,Ink);
                for(int i=0;i<2;i++)
                {
                    int leg=x+i*15;
                    p.Box(leg,13,5,14,Ink);
                    p.Box(leg+1,16,3,10,0x9CB6D0);
                    p.Box(leg+1,17,1,8,0xF5FFFF);
                    p.Box(leg+1,17,3,2,steel);
                    p.Round(leg-1,26,7,4,1,Ink);
                    p.Box(leg,27,5,1,0x697CA0);
                }
                p.Box(x+4,26,12,2,0xABBFD4); p.Box(x+4,26,12,1,Milk);
            }
            for(int x=-44;x<=44;x++)
            {
                int col=44+x;
                double arc=System.Math.Sqrt(1-x*x/1980.0);
                int top=8-(int)(arc*8.1),bottom=9+(int)(arc*8);
                int d=(int)System.Math.Round(sag*arc*arc);
                bool stripe=System.Math.Abs(x)>=27 && System.Math.Abs(x)<=31;
                p.Box(col,top,1,bottom+4+d-top,Ink);
                if(System.Math.Abs(x)==44) continue;
                p.Box(col,top+1,1,bottom+2+d-top,stripe ? Orange : blue);
                p.Box(col,top+1,1,bottom+d-top,stripe ? Gold : sky);
                p.Box(col,top+1,1,1,stripe ? Milk : 0xC2F4FF);
                if(System.Math.Abs(x)<=37)
                {
                    int r=(int)(5.1*System.Math.Sqrt(1-x*x/1400.0));
                    p.Box(col,8-r,1,2*r+1+d,mesh);
                    p.Box(col,9-r+d,1,2*r,0x534B76);
                    if(x%4==0) p.Box(col,9-r+d,1,2*r,steel);
                    p.Box(col,9+r+d,1,1,0x151F4B);
                    p.Box(col,10+r+d,1,1,stripe ? Milk : 0x9DF5FF);
                }
                if(System.Math.Abs(x)<10)
                {
                    int r=System.Math.Abs(x)<8 ? 1 : 0;
                    p.Box(col,8-r+d,1,2*r+1,Gold);
                    if(r>0) p.Box(col,8+d,1,1,mesh);
                }
            }
            return p.Bitmap();
        }
        internal static readonly BitmapSource[] Beds={Bed(0),Bed(1),Bed(2),Bed(3),Bed(4),Bed(5)};
        internal static readonly BitmapSource Empty=Heart(true);
        internal static readonly BitmapSource[] Items={Star(false),Star(true),Feather(),Beds[0],Heart(false)};
    }
}
