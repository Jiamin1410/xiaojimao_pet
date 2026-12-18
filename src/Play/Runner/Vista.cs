using System;
using System.Windows.Media.Imaging;
using XiaoJiMaoDesktopPet.Kitchen;

namespace XiaoJiMaoDesktopPet.Catch
{
    // All scenery is composed once on a 3-DIP pixel grid. No sky rectangle:
    // the desktop shows between the clouds, trees and peaks.
    internal sealed partial class Vista : Pixels
    {
        internal const int Width=512,Pixel=3;
        readonly Random rng;
        Vista(int w,int h,int seed=42):base(w,h){rng=new Random(seed);}

        void Oval(int x,int y,int rx,int ry,int c)
        {
            for(int j=-ry;j<=ry;j++)
            {
                int d=(int)Math.Round(rx*Math.Sqrt(1-j*j/((ry+.3)*(ry+.3))));
                Box(x-d,y+j,2*d+1,1,c);
            }
        }
        void Line(int x,int y,int a,int b,int c,int weight=1)
        {
            int n=Math.Max(1,Math.Max(Math.Abs(x-a),Math.Abs(y-b)));
            for(int i=0;i<=n;i++)Box(x+(a-x)*i/n,y+(b-y)*i/n,weight,weight,c);
        }
        // Stepped, hand-shaped ridges. Control points use absolute coordinates.
        void Ridge(int bottom,int color,params int[] xy)
        {
            for(int k=2;k<xy.Length;k+=2)
            {
                int x=xy[k-2],y=xy[k-1],w=xy[k]-x,h=xy[k+1]-y;
                for(int j=0;j<w;j++) { int top=y+h*j/w; Box(x+j,top,1,bottom-top,color); }
            }
        }
        void Cloud(int x,int y,int s,int light,int shade)
        {
            Round(x,y,14*s,2*s,s,shade);Round(x+s,y-s,11*s,2*s,s,light);
            Round(x+3*s,y-3*s,5*s,4*s,s,light);Round(x+7*s,y-2*s,3*s,2*s,s,light);
            Box(x+15*s,y+s,3*s,s,light);
        }
        internal static BitmapSource Sun()
        {
            var p=new Vista(28,28);
            p.Oval(14,14,12,12,0xFFB755);p.Oval(13,12,10,10,0xFFE67B);
            p.Box(-2,17,13,1,0xFFE67B);p.Box(17,21,17,1,0xFFE67B);
            return p.Bitmap();
        }
        void Haze(int y,int c1,int c2)
        {
            for(int k=0;k<2;k++)
                for(int i=0;i<Width;i++)
                {
                    double h=5*Math.Sin(i*Math.PI/64)+4*Math.Cos(i*Math.PI/32+k*3);
                    int top=y+k*10+(int)h;
                    Box(i,top,1,96-top,k==0?c1:c2);
                }
        }
        void DistantTrees(int y,int color,bool fir)
        {
            for(int x=1;x<Width;x+=rng.Next(4,10))
            {
                int h=rng.Next(4,15)+(int)(4*Math.Sin(x*.05));
                if(fir)Ridge(96,color,x-6,y+4,x,y-h,x+6,y+4);
                else {Oval(x,y+3,8,Math.Max(4,h),color);Box(x-5,y+4,12,15,color);}
            }
            Box(0,y+2,Width,32,color);
        }
        void Alpine(int x,int y,int span,int a,int b,int snow,int ice)
        {
            int high=88-y;
            for(int i=-span;i<=span;i++)
            {
                double f=i/(double)span;
                int rough=(int)(1.6*Math.Sin(i*.3)+1.3*Math.Cos(i*.65));
                int top=y+(int)(high*Math.Abs(f))+rough;
                bool shadow=i>0;
                int cap=8+(int)(6*Math.Cos(i*.29)+2*Math.Sin(i*.8));
                Box(x+i,top,1,96-top,shadow?b:a);
                if(Math.Abs(f)<.47 && i>-span*.33 || Math.Abs(f)<.36)
                    Box(x+i,top,1,cap+3,shadow?ice:snow);
            }
            Ridge(86,b,x-4,y+13,x+1,y+3,x+20,84);
            for(int j=0;j<high/2;j++)
            {
                Box(x-j/3,y+j,2+j/3,1,j<high/3?snow:a);
                if(j<high/3)Box(x+j/3,y+j,2+j/3,1,ice);
            }
            for(int i=0;i<6;i++)
            {
                int j=rng.Next(13,span*2/3);
                Line(x-j,y+high*j/span+15,x-j-6,y+high*j/span+22,b,2);
            }
        }
        void Mesa(int x,int y,int w,int color,int shade,int light)
        {
            Ridge(96,color,x-w,88,x-w/2,y+16,x-w/3,y,x+w/3,y,x+w/2,y+22,x+w,88);
            Ridge(96,shade,x,y+1,x+w/3,y,x+w/2,y+22,x+w,88);
            Box(x-w/3,y,w*2/3,3,light);
            Box(x-w/3,y+8,w/3+3,2,light);
            Box(x-w/3+3,y+17,w/3+5,2,light);
            Box(x+w/4,y+4,2,23,color);
        }
        void Eruption()
        {
            // A smoke plume leaning downwind, rim light and several lava channels.
            const int ash=0xAC849B,smoke=0xD1A1A7;
            for(int i=0;i<6;i++)
            {
                int x=280+i*i*2,y=32-i*4;
                Oval(x,y,6+3*i,4+i,ash);
                Oval(x+1,y-2,5+3*i,3+i,smoke);
            }
            Oval(350,7,8,4,0xE9B6A8);Oval(367,11,4,2,smoke);
            Ridge(96,0xA06C84,157,89,215,71,243,49,262,30,295,30,317,48,332,55,361,74,411,91);
            Ridge(96,0x765678,266,89,284,30,295,30,317,48,332,55,361,74,411,91);
            Ridge(96,0xC17B83,172,90,225,69,268,33,255,64,231,83);
            Ridge(96,0x8B5D79,279,91,291,38,302,47,310,67,326,78);
            Round(259,28,39,7,3,0xF78052);Round(261,29,35,3,1,0xFFE38A);
            for(int k=-1;k<=1;k++)
            {
                int x=276+k*12;
                for(int j=0;j<42;j++)
                {
                    x+=(j%6==0?rng.Next(-2,3):0)+k*(j%4==1?0:1);
                    int w=5-j/11;
                    Box(x,32+j,w,1,0xFF7850);
                    if(j<29 || j%4==0)Box(x+1,32+j,Math.Max(1,w-3),1,0xFFD568);
                }
            }
            for(int i=0;i<16;i++)Box(253+rng.Next(46),12+rng.Next(15),1,2,0xFFAE5B);
        }

        internal static BitmapSource Horizon(Zone zone)
        {
            var p=new Vista(Width,96,167+(int)zone);
            switch(zone)
            {
                case Zone.Grove:
                    p.Cloud(179,36,2,0xFFFAE0,0xF7E4BB);
                    p.Cloud(64,22,2,0xFFFDE8,0xD0EAE4);p.Cloud(429,32,3,0xFFFAE6,0xD0EAE4);
                    p.Ridge(96,0xB2DECD,0,63,45,47,62,50,91,39,137,55,169,47,222,60,258,42,287,40,322,52,390,39,439,57,482,52,512,63);
                    p.Haze(61,0x8DCBB9,0x72B3A6);
                    p.DistantTrees(78,0x69A99B,true);
                    p.DistantTrees(87,0x96C897,false);
                    break;
                case Zone.Maple:
                    p.Cloud(236,41,2,0xFFE3A2,0xF5BA7C);
                    p.Cloud(113,33,2,0xFFEDC4,0xF4BF8B);p.Cloud(374,23,3,0xFFEAC2,0xF7C392);
                    p.Ridge(96,0xF5C393,0,57,28,45,69,44,148,58,211,45,254,57,278,54,325,41,374,50,405,47,462,65,512,57);
                    p.Haze(60,0xEBA184,0xD5826F);
                    p.DistantTrees(79,0xC97B60,false);p.DistantTrees(88,0xF1AA61,false);
                    break;
                case Zone.Snow:
                    p.Cloud(156,44,2,0xFBFFFE,0xD7EDF4);p.Cloud(373,31,2,0xF4FEFE,0xC4E7EE);
                    p.Haze(60,0xD4E8FA,0x98B9D6);
                    foreach(int x in new[]{47,125,223,355,461})
                        p.Alpine(x,x%11+26,70,0xB7D6EE,0x98BADA,0xF3FDFF,0xD8EAFD);
                    p.Alpine(285,9,91,0x8CBBDA,0x6684B2,0xFEFFFF,0xC8EBFA);
                    p.Alpine(72,18,79,0x91BADB,0x7495BF,0xF5FFFF,0xCEE9FE);
                    p.DistantTrees(78,0x789BC1,true);p.DistantTrees(87,0xABCBE2,true);
                    break;
                case Zone.Dune:
                    p.Cloud(322,39,2,0xFFE4AC,0xFFC68C);p.Cloud(63,23,2,0xFFF0B9,0xFFDBA0);
                    p.Haze(63,0xF8C48E,0xEDB080);
                    p.Mesa(97,39,64,0xE49A75,0xBF7770,0xFFBC80);
                    p.Mesa(148,49,32,0xEFAB7A,0xC17A67,0xFFCE86);
                    p.Mesa(436,28,53,0xEA9764,0xC77554,0xFFBD6F);
                    p.Mesa(386,41,30,0xD98053,0xA96157,0xFFB35F);
                    p.Ridge(96,0xFFD585,0,65,55,69,134,74,251,43,328,69,404,76,460,61,512,65);
                    p.Ridge(96,0xEBA45F,135,74,251,43,201,65,173,81);
                    p.Haze(76,0xF4B360,0xF9D481);
                    break;
                default:
                    p.Cloud(54,44,2,0xFFC087,0xE8937D);p.Cloud(407,26,2,0xFFC799,0xEA9481);
                    p.Ridge(96,0xDE9081,0,55,32,37,77,64,134,45,156,50,199,39,278,70,375,45,420,40,440,57,480,33,512,55);
                    p.Haze(62,0xBB7680,0x9F697B);
                    p.Eruption();
                    p.Haze(78,0x805878,0xA67187);
                    break;
            }
            return p.Bitmap();
        }
    }
}
