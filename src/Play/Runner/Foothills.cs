using System;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet.Catch
{
    internal sealed partial class Vista
    {
        void Crown(int x,int y,int r,int c,int shade,int hi)
        {
            Oval(x,y,r,r-1,shade);Oval(x-1,y-2,r-1,r-3,c);
            for(int i=0;i<7;i++)
            {
                int dx=rng.Next(2*r)-r,d=rng.Next(3,7);
                int ty=y-r+4+dx*dx/(2*r);
                Oval(x+dx,ty,d,d,c);
                Oval(x+dx-1,ty-2,d-1,d-2,hi);
            }
            for(int i=0;i<8;i++)
                Box(x+rng.Next(2*r-3)-r,y+rng.Next(r)-r,2,1,hi);
        }
        void Oak(int x,int h,bool fall,bool bare)
        {
            int y=72-h,trunk=fall?0xAD674B:0x699379;
            int light=fall?0xDA8954:0x87B077;
            Box(x-3,y+5,7,h,trunk);Box(x-3,y+6,3,h,light);
            for(int k=-1;k<=1;k+=2)
            {
                Line(x,y+28,x+12*k,y+16,trunk,3);Line(x+12*k,y+17,x+14*k,y+5,trunk,2);
                Line(x+12*k,y+16,x+22*k,y+11,trunk,2);
                Line(x+19*k,y+12,x+19*k,y+8,trunk);
                Line(x,y+11,x+6*k,y+4,trunk,2);
                if(bare) {Box(x+18*k,y+7,3,2,0xF58C36);Box(x+13*k,y+3,3,2,0xE8633C);}
            }
            if(bare)return;
            bool red=fall && (x%3!=0);
            int body=fall?(red?0xEF8541:0xFFAF37):0x62B383;
            int dark=fall?(red?0xCA5740:0xEA7634):0x419582;
            int sun=fall?(red?0xFFB740:0xFFDC62):0xB1DC70;
            Crown(x-12,y+17,11,body,dark,sun);
            Crown(x+12,y+14,13,body,dark,sun);
            Crown(x-2,y+6,14,body,dark,sun);
            Line(x,y+31,x+7,y+24,trunk,2);
        }
        void Spruce(int x,int h,bool snow)
        {
            int dark=snow?0x4C759D:0x498E78,mid=snow?0x69A4BE:0x64A67B;
            int light=snow?0xE8FCFF:0xA4CE77;
            Box(x-2,60,5,12,dark);
            for(int k=0;k<3;k++)
            {
                int y=72-h+(2-k)*h/5,w=h/(4+k);
                int rows=h/(k==2?3:2);
                for(int i=0;i<rows;i++)
                {
                    int n=i*w/rows;
                    Box(x-n,y+i,2*n+1,1,dark);
                    Box(x-n,y+i,n+1,1,mid);
                    if(snow && i<rows-4)Box(x-n,y+i,2*n+1,1,light);
                    if(i<rows-3)Box(x-n,y+i,Math.Min(n+1,snow?5:2),1,light);
                }
            }
        }
        void Lodge(int x,int y)
        {
            Box(x-17,y,35,21,0xA57872);Box(x-17,y,19,21,0xD69D76);
            for(int i=0;i<4;i++)Box(x-17,y+4+i*4,19,1,0xBA8769);
            Box(x+10,y-12,5,12,0x8B6B72);Box(x+9,y-13,7,2,0xF1FFFF);
            for(int i=0;i<3;i++)Round(x+11+i*3,y-18-i*5,5+i*2,3+i,1,0xE1F4FF);
            for(int i=0;i<13;i++)
            {
                Box(x-10-i,y-10+i,22+i*2,1,0x666A91);
                if(i<10)Box(x-10-i,y-10+i,22+i*2,1,0xF6FFFF);
                Box(x-10-i,y-10+i,2*i+1,1,0xAC7867);
                Box(x-11-i,y-10+i,4,1,0xF7FFFF);Box(x-10+i,y-10+i,3,1,0xDAF6FF);
            }
            for(int i=-1;i<=1;i++)
            {
                Box(x+i*11-4,y+5,8,8,0x866274);Box(x+i*11-3,y+6,6,6,0xFFE285);
                Box(x+i*11-1,y+6,1,6,0xE69D60);Box(x+i*11-3,y+8,6,1,0xE69D60);
            }
        }
        void Palm(int x,int y)
        {
            Line(x-5,69,x,y,0xB47653,4);
            for(int i=0;i<6;i++)Box(x-2-i/2,y+i*4+4,4,2,0xDD924B);
            foreach(int k in new[]{-1,1})
                for(int j=0;j<3;j++)
                    for(int i=0;i<17-j*3;i++)
                    {
                        int top=y-2-i*(j+2)/2+i*i/12;
                        Box(x+k*i,top,2,Math.Max(1,5-i/4),j==0?0x559587:0x72AC83);
                        Box(x+k*i,top,2,1,0xA2BE68);
                    }
            Box(x,y,3,3,0x95684C);
        }
        void Spire(int x,int y)
        {
            Ridge(72,0x745476,x-15,72,x-5,y+3,x+4,y,x+12,72);
            Ridge(72,0xAA6C80,x-14,72,x-5,y+3,x,y+2,x-3,y+21,x-4,72);
            Line(x-5,y+3,x+3,y,0xFF9962,2);
            Line(x-6,y+5,x-9,Math.Min(68,y+17),0xD67E6D);
        }
        internal static BitmapSource Foothills(Zone z)
        {
            var p=new Vista(Width,72,512+(int)z);
            int ground,shade,glint;
            switch(z)
            {
                case Zone.Grove:
                    p.Spruce(58,47,false);p.Spruce(154,40,false);p.Spruce(371,48,false);p.Spruce(353,32,false);
                    p.Oak(27,59,false,false);p.Oak(117,44,false,false);p.Oak(187,61,false,false);
                    p.Oak(326,49,false,false);p.Oak(443,60,false,false);p.Oak(478,40,false,false);
                    ground=0xC5E399;shade=0x8CC477;glint=0xE7F5B2;break;
                case Zone.Maple:
                    p.Oak(32,56,true,false);p.Oak(80,49,true,true);
                    p.Oak(120,53,true,false);p.Oak(151,42,true,false);
                    p.Oak(294,46,true,true);p.Oak(342,47,true,false);p.Oak(379,60,true,false);
                    p.Oak(465,56,true,true);
                    ground=0xFFCB82;shade=0xF09749;glint=0xFFE7A4;break;
                case Zone.Snow:
                    foreach(int x in new[]{21,43,73,168,186,339,364,393,477})
                        p.Spruce(x,p.rng.Next(30,57),true);
                    p.Lodge(135,50);
                    ground=0xD8F2FF;shade=0x9CC9EC;glint=0xFDFFFF;break;
                case Zone.Dune:
                    p.Ridge(72,0xEB9B4B,0,60,37,50,91,63,174,53,220,62,358,42,423,58,478,51,512,60);
                    p.Ridge(72,0xFFCF76,219,61,358,42,295,61,262,68);
                    p.Oval(173,61,67,4,0x75C5C1);p.Box(146,59,32,1,0xDBF1CA);
                    p.Palm(123,35);p.Palm(144,46);p.Palm(381,29);p.Palm(450,44);
                    ground=0xFFE09B;shade=0xECAA58;glint=0xFFF2B2;break;
                default:
                    p.Box(0,58,Width,14,0xFF825F);
                    for(int i=0;i<30;i++)p.Box(p.rng.Next(Width),p.rng.Next(58,66),p.rng.Next(5,18),1,0xFFD47C);
                    foreach(int x in new[]{18,34,62,165,185,198,368,381,408,479})
                        p.Spire(x,p.rng.Next(20,51));
                    ground=0xC9989D;shade=0x9B748C;glint=0xE3B1A5;break;
            }
            for(int i=0;i<Width;i++)
            {
                int y=62+(int)(2*Math.Sin(i*Math.PI/32)+2*Math.Cos(i*Math.PI/64));
                p.Box(i,y,1,72-y,shade);p.Box(i,y+3,1,72-y,ground);
            }
            for(int i=0;i<32;i++)p.Box(p.rng.Next(Width),p.rng.Next(67,72),p.rng.Next(2,6),1,glint);
            return p.Bitmap();
        }

        internal static BitmapSource Mote(Zone z)
        {
            var p=new Vista(6,6);
            if(z==Zone.Snow)
            {
                p.Box(2,0,1,5,0xB9E0FC);p.Box(0,2,5,1,0xB9E0FC);p.Round(1,1,3,3,1,0xFFFFFF);
            }
            else if(z==Zone.Dune)p.Box(0,2,5,1,0xFFF0B0);
            else if(z==Zone.Crater){p.Box(1,1,2,4,0xFF8352);p.Box(1,2,2,2,0xFFDA66);}
            else
            {
                p.Round(1,1,4,3,1,z==Zone.Grove?0x81B74C:0xE55C27);
                p.Line(0,4,4,0,z==Zone.Grove?0xCEED67:0xFFAD36);
            }
            return p.Bitmap();
        }
        internal static BitmapSource Emblem(Zone z)
        {
            var p=new Vista(15,15);
            const int ink=0x523143;
            if(z==Zone.Grove || z==Zone.Maple)
            {
                p.Box(6,8,3,6,ink);p.Box(7,9,1,4,0xDCA262);
                p.Round(1,4,13,7,2,ink);p.Round(3,1,9,8,2,ink);
                int c=z==Zone.Grove?0x52B76D:0xF37136;
                p.Round(2,5,11,5,1,c);p.Round(4,2,7,5,1,c);p.Round(4,2,5,4,1,z==Zone.Grove?0xBCEF6B:0xFFBA40);
            }
            else if(z==Zone.Dune)
            {
                p.Oval(8,6,5,5,ink);p.Oval(8,6,4,4,0xFFC539);p.Box(6,4,3,1,0xFFF786);
                p.Ridge(14,ink,0,10,4,7,10,10,15,8);
                p.Ridge(13,0xEE9638,1,11,4,8,10,11,14,10);
            }
            else
            {
                bool snow=z==Zone.Snow;
                p.Ridge(14,ink,0,13,6,2,9,2,15,13);
                p.Ridge(13,snow?0x68ADD8:0x95607A,1,13,6,4,9,4,14,13);
                p.Round(5,3,5,4,1,snow?0xFFFFFF:0xFC703D);
                p.Line(7,5,5,9,snow?0xE4FFFF:0xFFBC4C);
            }
            return p.Bitmap();
        }
    }
}
