using System;
using System.Windows.Media.Imaging;
using XiaoJiMaoDesktopPet.Kitchen;

namespace XiaoJiMaoDesktopPet.Catch
{
    // Shared route scenery and score digits. The pet uses the approved atlas.
    internal sealed class TrailArt : Pixels
    {
        const int Ink=0x382535, Fur=0xF4D19A, Dark=0xA66742, Cream=0xFFF2C9,
            Coral=0xFB6455, Gold=0xFFBC35, Mint=0xA6E45E, Grass=0x59B25A, Pine=0x226554;
        TrailArt(int w,int h):base(w,h) {}
        void Pebble(int x,int y,int w,int h,int r,int color)
        {
            Round(x,y,w,h,r,Ink);
            Round(x+1,y+1,w-2,h-2,Math.Max(0,r-1),color);
        }
        static BitmapSource Banner(int wave)
        {
            var p=new TrailArt(28,40);
            p.Pebble(3,2,4,37,1,Dark); p.Box(4,3,1,33,Fur);
            for(int x=0;x<21;x++)
            {
                int y=4+(int)Math.Round(Math.Sin(.26*x+wave*Math.PI/2));
                int cut=Math.Max(0,x-16);
                p.Box(6+x,y+cut,1,15-2*cut,Ink);
                if(x==20)continue;
                for(int j=1+cut;j<14-cut;j++)
                    p.Box(6+x,y+j,1,1,((x/4+(j-1)/4)%2==0)?Coral:Cream);
            }
            p.Pebble(2,0,6,6,2,Gold);p.Box(4,1,2,1,Cream);
            p.Pebble(0,36,11,4,1,0x807681);
            return p.Bitmap();
        }
        void Leaf(int x,int y)
        {
            Pebble(x,y,6,5,1,Grass);Box(x+1,y+1,3,1,Mint);
            Pebble(x+5,y-2,5,6,1,Grass);Box(x+7,y-1,2,1,Mint);
        }
        static BitmapSource Rock()
        {
            var p=new TrailArt(24,16);
            p.Pebble(1,4,22,12,4,0x615572);
            p.Pebble(5,1,13,11,3,0x817897);
            p.Round(4,6,16,7,2,0x948BA5);
            p.Round(7,3,9,5,2,0xC6BED1);
            p.Box(5,9,3,2,0xD7D1D8); p.Box(15,10,4,2,0x685D7F);
            p.Round(4,3,11,4,1,Pine);p.Round(6,2,10,4,1,Grass);
            p.Box(7,2,6,1,Mint);p.Box(10,4,3,4,Pine);p.Box(10,4,2,3,Grass);
            p.Box(2,14,4,2,Ink);p.Box(18,14,4,2,Ink);
            return p.Bitmap();
        }
        static BitmapSource Crate()
        {
            var p=new TrailArt(21,21);
            p.Pebble(0,0,21,21,2,0xB15932);
            for(int i=1;i<20;i+=5) {p.Box(i,1,4,18,0xDE8743);p.Box(i,1,1,18,0xFCA955);}
            p.Round(2,2,17,17,1,0x80402C);p.Box(3,3,15,15,0xBD6333);
            for(int i=0;i<15;i++)
            {
                int y=i+3;
                p.Box(y-1,y,3,1,0xFFB959);p.Box(19-y,y,3,1,0xFFB959);
            }
            p.Box(2,1,17,2,0xFFDE82);p.Box(2,18,17,2,0xE0873C);
            foreach(int x in new[]{2,17})foreach(int y in new[]{2,17})p.Box(x,y,2,2,Ink);
            return p.Bitmap();
        }
        static BitmapSource Stump()
        {
            var p=new TrailArt(26,22);
            p.Pebble(1,14,24,8,2,Dark);p.Pebble(4,6,18,16,1,0x9A5034);
            for(int x=5;x<21;x+=4)
            {
                p.Box(x,8,3,11+x%3,0xCE7439); p.Box(x,9,1,8,0xF9A955);
            }
            p.Pebble(3,3,20,8,2,0xFFCA70);
            p.Round(6,5,13,4,1,Dark); p.Box(7,6,11,2,0xFFDA88);p.Box(11,6,4,1,Dark);
            p.Leaf(1,3);p.Leaf(16,18);
            return p.Bitmap();
        }
        static BitmapSource Puddle()
        {
            var p=new TrailArt(40,6);
            p.Pebble(0,0,40,6,3,0x2679BD);p.Round(3,1,32,3,1,0x52D9F5);
            p.Box(7,1,8,1,Cream);p.Box(22,2,6,1,Cream);
            return p.Bitmap();
        }
        static BitmapSource[] Numerals()
        {
            int[,] rows={
                {14,27,27,27,27,27,14},{4,12,28,12,12,12,30},{14,27,3,6,12,24,31},
                {30,3,3,14,3,3,30},{6,14,22,22,31,6,6},{31,24,24,30,3,27,14},
                {14,24,24,30,27,27,14},{31,3,6,6,12,12,12},{14,27,27,14,27,27,14},
                {14,27,27,15,3,3,14}
            };
            var numbers=new BitmapSource[10];
            for(int d=0;d<10;d++)
            {
                var p=new TrailArt(5,7);
                for(int y=0;y<7;y++)for(int x=0;x<5;x++)if((rows[d,y]&(16>>x))!=0)p.Box(x,y,1,1,Ink);
                numbers[d]=p.Bitmap();
            }
            return numbers;
        }
        internal static readonly BitmapSource[] Digits=Numerals();
        internal static readonly BitmapSource[] Flag={Banner(0),Banner(1),Banner(2),Banner(3)};
        internal static readonly BitmapSource[] Blocks={Rock(),Crate(),Stump(),null,Puddle()};
    }
}
