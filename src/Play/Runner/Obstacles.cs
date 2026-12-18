using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XiaoJiMaoDesktopPet.Kitchen;

namespace XiaoJiMaoDesktopPet.Catch
{
    // Keep the original five collision envelopes. The same dark outline is
    // reserved for solid hazards so the much paler scenery never reads as one.
    internal sealed class Obstacles : Pixels
    {
        const int Ink=0x382535,White=0xFFFFED,Ice=0x9CE9FB,Teal=0x367B9E,
            Gold=0xFFBE3E,Fire=0xFF5730,Hot=0xFFE371,Wood=0x98442C;
        internal static readonly BitmapSource[,] Blocks=new BitmapSource[World.Count,5];
        internal static readonly BitmapSource[,] Fliers=new BitmapSource[World.Count,4];
        Obstacles(int w,int h):base(w,h){}
        static Obstacles()
        {
            for(int z=0;z<World.Count;z++)
            {
                for(int i=0;i<5;i++)
                {
                    if(i==(int)Hazard.Bird)continue;
                    var original=TrailArt.Blocks[i];
                    var p=new Obstacles(original.PixelWidth,original.PixelHeight);
                    Blocks[z,i]=p.Make((Zone)z,(Hazard)i)??original;
                }
                for(int i=0;i<4;i++)Fliers[z,i]=Flying((Zone)z,i);
            }
        }
        void Rim(int x,int y,int w,int h,int r,int c)
        {
            Round(x,y,w,h,r,Ink);Round(x+1,y+1,w-2,h-2,Math.Max(0,r-1),c);
        }
        void Pool(Zone z)
        {
            int edge=z==Zone.Maple?0x723142:z==Zone.Snow?0x2A5378:z==Zone.Dune?0x923F29:0xB42630;
            int c=z==Zone.Maple?0xCE6638:z==Zone.Snow?0x4BAFDD:z==Zone.Dune?0xE69438:Fire;
            int glint=z==Zone.Snow?White:Hot;
            Rim(0,0,40,6,3,edge);
            Round(3,1,34,3,1,c);Box(5,1,8,1,glint);Box(27,3,7,1,glint);
            if(z==Zone.Maple){Round(10,2,4,2,1,Gold);Box(15,1,3,1,Fire);Box(24,1,4,2,Gold);}
            if(z==Zone.Snow){Box(4,2,9,1,Ink);Box(12,3,5,1,Ink);Box(16,2,6,1,Ink);Box(21,1,6,1,Ink);}
            if(z==Zone.Dune){Box(8,2,20,1,edge);Box(13,3,8,1,Hot);Box(21,1,10,1,Hot);}
            if(z==Zone.Crater){Round(9,1,5,3,1,Hot);Box(15,2,7,1,Gold);Box(24,1,3,2,White);}
        }
        void Rock(Zone z)
        {
            if(z==Zone.Maple)
            {
                Rim(0,9,24,7,2,Wood);Rim(3,5,18,8,2,0xD65121);Rim(7,2,9,7,2,0xF68C2A);
                for(int i=0;i<9;i++)
                {
                    int x=2+i*2,y=5+Math.Abs(4-i)+i%3;
                    Round(x,y,4,3,1,i%3==1?Fire:Gold);
                    Box(x+1,y,2,1,Hot);Box(x+1,y+3,2,1,Wood);
                }
                Box(11,1,3,2,Ink);Box(8,4,3,2,Hot);Box(3,13,4,1,0xEE7532);
            }
            if(z==Zone.Snow)
            {
                Rim(1,6,22,10,3,Teal);Round(2,7,18,6,2,0x62BEEB);
                Rim(2,2,20,8,3,Ice);Round(4,3,15,4,1,White);
                Round(6,6,3,6,1,White);Box(15,7,2,3,Ice);Box(12,11,3,1,Ice);
            }
            if(z==Zone.Dune)
            {
                Rim(2,3,20,13,4,Wood);Round(3,4,16,10,3,0xE67A35);
                Rim(4,1,16,5,1,0xFFA442);Box(6,2,10,1,Wood);Box(3,8,17,3,0x8C3B3B);
                for(int i=4;i<18;i+=5){Box(i,8,3,1,Hot);Box(i+1,9,1,1,Gold);Box(i+3,10,2,1,Hot);}
                Box(5,6,2,2,Hot);Box(6,12,3,1,Gold);
            }
            if(z==Zone.Crater)
            {
                Rim(1,6,22,10,3,0x4C3758);Rim(4,2,14,10,3,0x835570);
                Round(3,8,16,5,2,0x563B60);Box(7,3,6,1,0xC88981);
                for(int i=0;i<12;i++){int x=12-i/3+(i%6)/2;Box(x,3+i,3,1,Fire);Box(x+1,3+i,1,1,Hot);}
                Box(5,9,6,1,Fire);Box(4,10,3,1,Gold);Box(17,12,3,1,Fire);
            }
        }
        void Tall(Zone z)
        {
            if(z==Zone.Grove)
            {
                Rim(5,9,11,12,3,0xDE9253);Round(6,12,7,7,2,0xFFF0B4);
                Rim(0,3,21,11,4,0xBD3843);Rim(4,0,13,10,3,Fire);
                Round(2,5,16,6,2,0xFF6240);Round(5,2,10,7,2,0xFF6240);
                Round(4,6,5,4,1,White);Round(11,2,4,4,1,White);Box(15,8,3,2,Hot);
                Box(8,15,1,3,Wood);Box(11,15,1,3,Wood);
            }
            if(z==Zone.Maple)
            {
                Rim(9,1,4,7,1,0x598346);Rim(4,1,7,4,1,0x8EC840);
                Rim(0,5,21,16,5,Wood);Round(1,6,18,13,4,0xF57722);
                Round(4,5,13,15,4,0xC84624);Round(5,6,11,13,3,0xFF9D11);
                Round(8,6,5,13,2,0xFFD244);Box(3,9,2,4,Hot);Box(15,12,2,3,0xEB6823);
            }
            if(z==Zone.Snow)
            {
                Rim(2,10,17,11,4,0x66BADD);Round(3,11,13,8,3,White);
                Rim(4,2,13,11,4,Ice);Round(5,3,10,8,3,White);
                Rim(5,0,11,5,1,0x395782);Box(3,3,15,2,Ink);Box(6,2,9,1,Fire);
                Box(7,6,2,2,Ink);Box(12,6,2,2,Ink);Box(8,8,3,2,0xFF862B);Box(6,9,2,1,Fire);
                Rim(3,10,15,4,1,Fire);Box(14,12,3,5,0xCF3248);Box(10,15,2,2,Ink);
            }
            if(z==Zone.Dune)
            {
                const int green=0x389756;
                Rim(0,6,6,10,2,green);Rim(15,4,6,10,2,green);
                Rim(2,11,16,5,1,green);Rim(6,1,9,20,3,0x1B7052);
                Round(7,3,5,16,1,0x65BE51);Box(8,4,1,13,0xC9EB62);
                Box(1,8,2,5,0x9BDC55);Box(16,6,2,6,0x9CDC5A);
                Round(9,0,6,4,1,Ink);Box(10,1,4,2,0xFF5864);Box(11,1,1,1,Hot);
                Box(7,10,2,1,White);Box(11,14,2,1,Hot);
            }
            if(z==Zone.Crater)
            {
                Rim(2,10,17,11,3,0x584061);Rim(1,9,19,5,1,0x956273);Box(4,11,13,1,Gold);
                for(int x=3;x<=17;x++)
                {
                    int y=1+Math.Abs(x-11)+((x<8)?-3:0);
                    Box(x,y,1,11-y,Ink);if(x>3&&x<17)Box(x,y+1,1,10-y,Fire);
                    if(x>=6&&x<=14)Box(x,y+3,1,8-y,Gold);
                }
                Box(9,7,3,4,White);Box(6,15,3,2,Fire);Box(12,15,3,2,Fire);
            }
        }
        void Wide(Zone z)
        {
            if(z==Zone.Maple)
            {
                for(int i=0;i<3;i++)
                {
                    int x=new[]{0,12,6}[i],y=i==2?2:10;
                    Rim(x,y,14,12,3,Wood);Round(x+2,y+1,10,9,3,Gold);
                    Round(x+4,y+3,6,5,1,0xCD6A33);Box(x+5,y+4,4,2,Hot);
                }
            }
            if(z==Zone.Snow || z==Zone.Crater)
            {
                bool hot=z==Zone.Crater;
                Rim(0,16,26,6,2,hot?0x694061:Teal);
                for(int i=0;i<3;i++)
                {
                    int x=new[]{5,20,12}[i],top=new[]{7,5,1}[i];
                    for(int y=top;y<21;y++)
                    {
                        int w=Math.Min(5,(y-top)/2+1),skew=(i==0?-1:i==1?1:0)*(20-y)/5;
                        int a=x+skew;
                        Box(a-w,y,2*w+1,1,Ink);if(y==top)continue;
                        Box(a-w+1,y,2*w-1,1,hot?0x944383:0x51A6DD);
                        Box(a-w+1,y,w,1,hot?0xF85C62:Ice);
                        if(y<top+9)Box(a-w+1,y,1,1,hot?Hot:White);
                    }
                }
            }
            if(z==Zone.Dune)
            {
                for(int i=0;i<2;i++)
                {
                    int x=1+12*i,y=i==0?3:9;
                    Rim(x+1,y+1,10,21-y,1,Wood);Box(x+2,y+3,6,17-y,0xE99F43);
                    Rim(x,y,12,5,1,0xFFCA60);Box(x+2,y+1,6,1,Hot);
                    Box(x+4,y+7,2,4,Wood);
                }
                Rim(0,18,26,4,1,0xDB8442);
            }
        }
        BitmapSource Make(Zone z,Hazard h)
        {
            if(z==Zone.Grove && h!=Hazard.Crate)return null;
            if(h==Hazard.Pool)Pool(z);
            if(h==Hazard.Stump)Wide(z);
            if(h==Hazard.Rock)Rock(z);
            if(h==Hazard.Crate)Tall(z);
            return Bitmap();
        }
        static BitmapSource Flying(Zone zone,int wing)
        {
            if(zone==Zone.Grove)return Art.Flight[wing];
            if(zone==Zone.Crater)
            {
                var p=new Obstacles(28,24);
                for(int i=0;i<17;i++)
                {
                    int y=9+(wing*4-7)*(16-i)/16,h=2+Math.Min(i,7)-i%4;
                    p.Box(i,y,1,h+3,Ink);
                    if(i!=0){p.Box(i,y+1,1,h,0xAC6BD1);p.Box(i,y+1,1,1,0xFFA880);}
                }
                p.Rim(12,8,14,12,4,0x5B477F);
                p.Rim(12,5,5,7,1,0x824AA5);p.Rim(21,5,5,7,1,0x824AA5);
                p.Box(16,12,2,3,Gold);p.Box(22,12,2,3,Gold);p.Box(18,16,1,2,White);p.Box(21,16,1,2,White);
                return p.Bitmap();
            }
            var source=Art.Flight[wing];int w=source.PixelWidth,hgt=source.PixelHeight;
            int[] data=new int[w*hgt];source.CopyPixels(data,w*4,0);
            int[] colors=zone==Zone.Maple?new[]{0xCE3C28,0xFF7134,0xFBC14D}:
                zone==Zone.Snow?new[]{0x4464A5,0xAECAF2,0xFFFFFF}:new[]{0x6E3952,0xA9613D,0xFFCC65};
            for(int i=0;i<data.Length;i++)
            {
                int c=data[i]&0xffffff;
                int index=c==0x1858A8?0:c==0x258BE4?1:c==0x84E6FF?2:-1;
                if(index>=0)data[i]=unchecked((int)0xff000000)|colors[index];
            }
            var result=BitmapSource.Create(w,hgt,96,96,PixelFormats.Bgra32,null,data,w*4);
            result.Freeze();return result;
        }
    }
}
