using System;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet.Kitchen
{
    internal static class Sprites
    {
        internal static readonly BitmapSource[] Food=new BitmapSource[14], Meals=new BitmapSource[21];
        internal static readonly BitmapSource[] Idle=Sheet("Idle",144);
        internal static readonly BitmapSource Heart=Icon(27), Lid=Icon(26);
        static Sprites()
        {
            var raw=Sheet("Food",48);
            int[] ids={0,1,2,3,4,5,7,9,10};
            for(int i=0;i<14;i++) Food[i]=i<9?raw[ids[i]]:Icon(i+12);
            for(int i=0;i<21;i++) Meals[i]=Icon(i);
        }
        static BitmapSource Icon(int id) {return new Sprite().Draw(id);}
        static BitmapSource[] Sheet(string name,int size)
        {
            BitmapImage image=new BitmapImage();
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;
                image.StreamSource=stream;image.EndInit();image.Freeze();
            }
            int cols=image.PixelWidth/size;
            var tiles=new BitmapSource[cols*(image.PixelHeight/size)];
            for(int i=0;i<tiles.Length;i++)
            {
                tiles[i]=new CroppedBitmap(image,new Int32Rect(size*(i%cols),size*(i/cols),size,size));
                tiles[i].Freeze();
            }
            return tiles;
        }
    }

    // Pixel rectangles and stepped outlines. Colours are opaque RGB.
    internal class Pixels
    {
        readonly int width,height;
        readonly int[] data;
        protected Pixels(int w,int h){width=w;height=h;data=new int[w*h];}
        protected void Box(int x,int y,int w,int h,int rgb)
        {
            int end=Math.Min(width,x+w);
            for(int row=Math.Max(y,0);row<Math.Min(height,y+h);row++)
                for(int col=Math.Max(x,0);col<end;col++) data[row*width+col]=rgb|unchecked((int)0xff000000);
        }
        protected void Round(int x,int y,int w,int h,int cut,int c)
        {
            for(int j=0;j<h;j++){
                int n=Math.Max(0,cut-Math.Min(j,h-j-1));
                Box(x+n,y+j,w-2*n,1,c);
            }
        }
        protected BitmapSource Bitmap()
        {
            var image=BitmapSource.Create(width,height,96,96,PixelFormats.Bgra32,null,data,width*4);
            image.Freeze();return image;
        }
    }

    internal sealed class Sprite:Pixels
    {
        const int Ink=0x231719,White=0xFFFEED,Blue=0x76BFE7,Foam=0xC9E8EE,Gold=0xFFCC35,Sun=0xFFF18A,
            Toast=0xEB822F,Crust=0xAD431E,Red=0xEF3D38,Pink=0xFF9293,Green=0x71BE35,Leaf=0x307D41,Plum=0xAC69D1;
        internal Sprite():base(32,32){}
        void Slab(int x,int y,int w,int h,int c,int shade,int r=2)
        {
            Round(x,y,w,h,r,Ink);
            Round(x+1,y+1,w-2,h-2,r-1,shade);
            Round(x+1,y+1,w-3,h-4,r-1,c);
            Box(x+r+1,y+1,w/3,1,White);
        }
        void Gem(int x,int y,int c)
        {
            Round(x,y,6,6,2,Ink);Round(x+1,y+1,4,4,1,c);Box(x+2,y+1,1,2,White);
        }
        void Fish(bool raw)
        {
            int x=raw?3:5,y=raw?10:11,c=raw?Blue:Toast;
            Round(x+17,y,7,11,1,Ink);Box(x+18,y+2,5,7,c);
            Round(x+5,y-3,8,6,2,Ink);Box(x+7,y-2,4,4,c);
            Slab(x,y,19,12,c,raw?Foam:Crust,4);
            Box(x+3,y+4,4,4,White);Box(x+3,y+5,2,2,Ink);
            Box(x+8,y+4,1,5,Ink);
            for(int j=0;j<3;j++) Box(x+10+j*2,y+4-j%2,1,4,raw?Foam:Sun);
            if(raw) Box(x+6,y+9,8,1,White);
        }
        void Meat(int x,int y)
        {
            Slab(x+10,y,9,6,White,Foam); Slab(x,y+1,15,11,Toast,Crust,4);
            Box(x+3,y+4,6,2,Gold);Box(x+3,y+4,3,1,Sun);
            Box(x+9,y+7,3,2,Crust);Box(x+7,y+3,1,3,Crust);Box(x+10,y+4,1,3,Crust);
        }
        void Apple(int x,int y)
        {
            Slab(x,y,11,11,Red,Crust,3);Box(x+4,y-3,2,4,Ink);
            Box(x+6,y-3,5,2,Leaf); Box(x+6,y-3,3,1,Green);Box(x+2,y+4,1,3,White);
        }
        void Bowl(int c)
        {
            Slab(10,24,12,5,White,Blue,1);
            for(int j=0;j<10;j++)
            {
                int x=4+Math.Max(0,j-3);
                Box(x,16+j,32-2*x,1,Ink);
                if(j!=9) Box(x+2,16+j,28-2*x,1,j<7?c:Blue);
            }
            Box(8,20,4,2,White);Slab(2,14,28,5,White,Foam);
        }
        void Plate()
        {
            Slab(6,19,20,7,Blue,Foam);Slab(2,15,28,9,White,Foam,3);Box(6,19,20,2,Gold);
        }
        void Bread(int x,int y)
        {
            Slab(x+2,y+3,18,16,Toast,Crust);Slab(x,y,22,10,Toast,Crust,3);
            Round(x+3,y+2,16,6,2,Sun);Box(x+4,y+6,14,10,Sun);
            Box(x+6,y+4,4,1,White);Box(x+6,y+12,1,2,Gold);
        }
        internal BitmapSource Draw(int id)
        {
            switch(id)
            {
                case 21: // Egg
                    Slab(7,7,18,21,0xFFF2DB,0xDAA472,6);
                    Round(10,4,12,10,4,Ink);Round(11,5,10,10,3,0xFFF2DB);Box(12,9,3,6,White);Box(14,7,3,3,White);
                    Box(9,15,2,5,0xFFF3CD);Box(20,13,2,7,0xFFF3CD);Box(16,23,4,1,0xE3B68C);break;
                case 22:
                case 5:
                case 8:
                    Slab(5,8,22,12,White,Sun,4);Slab(9,5,14,10,White,Foam,3);
                    Round(7,10,18,5,1,id==8?Gold:White);
                    for(int j=0;j<6;j++) Box(7+3*j,10+j%3,2,2,id==22?Foam:new[]{Green,White,Red}[j%3]);
                    if(id==5) Meat(8,4);
                    if(id==8) {Round(11,6,11,6,2,White); Round(14,6,6,5,1,Gold);}
                    Bowl(id==5?Red:Blue);break;
                case 23:
                    Slab(4,9,24,17,0xE9A85A,0xAF652B,6);
                    Round(12,6,15,13,5,Ink); Round(13,7,13,14,4,0xE9A85A);
                    Box(15,8,5,2,0xFFDA8A);Box(8,13,4,2,0xFFDA8A);
                    Box(10,19,2,2,Crust);Box(20,12,2,2,Crust);Box(17,18,1,1,Crust);break;
                case 24: Fish(true);break;
                case 25:
                    Slab(4,14,24,12,Gold,Toast);
                    for(int j=0;j<11;j++){
                        int x=5+Math.Max(0,9-j)*2,width=27-x-Math.Max(0,8-j)/2;
                        Box(x-1,j+5,width+2,1,Ink); if(j>0) Box(x,j+5,width,1,Sun);
                    }
                    Box(7,15,18,1,Toast);Box(8,14,10,1,White);Round(10,18,5,5,1,Toast);Box(19,17,3,3,Toast);Box(18,10,4,2,Gold);break;
                case 26: // Covered plate for undiscovered dishes
                    Slab(13,6,6,6,Gold,Toast);Slab(5,10,22,14,White,Foam,6);
                    Box(9,15,2,4,Foam);Slab(2,21,28,5,White,Blue);break;
                case 27:
                    Round(2,5,13,12,3,Red);Round(17,5,13,12,3,Red);
                    for(int k=0;k<8;k++)Box(2+k*2,13+k*2,28-4*k,2,Red);
                    Box(6,8,5,3,White);break;
                case 0: case 7: case 11: case 18:
                    Slab(0,14,32,6,White,Ink);
                    Slab(4,11,24,17,id==0?0x533D68:id==7?Red:id==11?Blue:Green,id==0?Ink:id==18?Leaf:Crust,4);
                    Round(6,12,20,6,2,id==0?Plum:id==11?Sun:Toast);Box(8,20,2,3,White);
                    if(id==0){
                        for(int j=0;j<3;j++) Gem(7+j*6,7-j%2*4,Plum);
                        Box(12,20,2,2,White);Box(19,20,2,2,White);Box(14,23,5,1,Pink);
                    } else if(id==7) Meat(8,6);
                    else if(id==11){Box(10,14,11,2,White);Box(12,15,4,1,Green);Box(21,5,3,10,Ink);Box(22,6,1,8,Foam);}
                    else {Gem(7,10,Red);Gem(13,7,Gold);Gem(19,9,Green);}
                    break;
                case 1:
                    Slab(13,18,6,12,Toast,Crust,1);Slab(9,2,14,22,Gold,Toast,4);
                    for(int a=0;a<3;a++)for(int b=0;b<5;b++) Box(11+a*3,6+b*3,2,2,(a+b)%3==1?Crust:Sun);
                    for(int j=0;j<5;j++){Box(5+j*2,13+j*2,4,5,Leaf);Box(23-j*2,14+j*2,4,5,Green);}
                    break;
                case 2:
                    Slab(1,5,30,23,Red,Crust,3);Box(3,7,26,17,Ink);Box(4,8,12,15,White);
                    Box(17,8,11,8,Toast);Box(17,17,11,6,Green);Gem(7,12,Red);
                    Gem(17,17,Gold);Gem(22,17,Red);Box(19,10,7,2,Sun);Box(21,13,6,1,Crust);break;
                case 3:
                    Plate();Slab(17,5,10,15,Pink,Red);Box(24,2,2,9,Green);
                    Slab(5,12,14,10,Gold,Toast);Box(6,16,12,2,Red);Gem(8,8,Red);break;
                case 4: case 15:
                    Plate();Fish(false);
                    if(id==4){Slab(11,8,11,7,Sun,Gold);Box(12,12,2,5,Gold);Box(14,8,4,1,Green);}
                    else Gem(22,17,Green);
                    break;
                case 9: case 14:
                    for(int j=0;j<10;j++) Box(13-j,5+j*2,6+j*2,3,Ink);
                    for(int j=0;j<10;j++) Box(14-j,6+j*2,4+j*2,2,White);
                    Box(6,25,20,2,Ink);Box(8,21,2,2,Foam);Box(21,19,2,2,Foam);Box(11,16,10,10,Leaf);Box(13,17,6,9,Ink);
                    if(id==9){Round(9,11,14,6,2,Toast);Box(12,12,2,4,White);Box(17,12,2,4,White);}
                    else Gem(13,9,Red);
                    break;
                case 10: case 6: case 17:
                    if(id==17) Bread(8,4);
                    Bread(id==17?3:5,id==17?9:6);
                    if(id==10){Box(6,16,20,3,Green);Box(7,14,18,2,Red);Box(15,16,5,5,Gold);Box(8,11,14,1,White);}
                    if(id==6){
                        Box(9,10,14,12,White);Round(11,10,10,8,2,Ink);Round(12,12,8,7,2,Red);
                        Box(14,17,4,3,Red);Box(13,9,6,3,Leaf);Box(15,8,2,4,Green);
                        Box(13,13,1,2,White);Box(17,14,1,1,Sun);Box(15,16,1,1,Sun);
                    }
                    if(id==17){Round(9,14,10,8,1,Toast);Box(11,15,7,5,Gold);Box(11,15,5,1,White);}
                    break;
                case 12:
                    Slab(9,10,14,19,Pink,Red);Slab(7,7,18,6,White,Foam);
                    Box(20,3,2,9,Green);Box(20,2,6,2,Green);Gem(9,4,Red);
                    Box(12,14,2,9,White);Box(14,25,6,1,White);break;
                case 13: Plate();Apple(10,8);Box(11,10,9,2,Gold);Box(12,12,2,4,Gold);Box(17,12,2,3,Gold);break;
                case 16: Plate();Meat(6,8);Gem(20,15,Green);break;
                case 19: Plate();Apple(6,10);Gem(16,9,Green);Gem(19,13,Red);Gem(13,15,Plum);break;
                case 20: Plate();Slab(6,12,11,9,Gold,Toast);Slab(16,9,10,11,Gold,Toast);Gem(11,9,Red);break;
            }
            return Bitmap();
        }
    }
}
