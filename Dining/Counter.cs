using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XiaoJiMaoDesktopPet.Kitchen;

namespace XiaoJiMaoDesktopPet.Combined
{
    // A 122 x 74 pixel stage, displayed at exactly 3x. Only the desktop shows the pet.
    internal sealed class CounterArt : Pixels
    {
        const int Ink=0x4B2A23,Clay=0xBD4630,Red=0xE55434,Peach=0xFF9B62,Gold=0xFFBD43,
            Honey=0xE1914B,Oak=0x895135,Wood=0xC78149,Light=0xFFC481,Cream=0xFFF4CF,
            Leaf=0x407849,Mint=0x75A84C,Lime=0xBEDB62,White=0xFFFAE5,Blue=0x83BFCA;
        internal CounterArt(int w=122,int h=74):base(w,h) {}
        void Jar(int x,int bottom,int h,int color)
        {
            int y=bottom-h;
            Round(x,y,9,h,2,Oak);Round(x+1,y+1,7,h-2,1,Cream);
            Box(x+1,y+4,7,h-6,color);Box(x+2,y+3,1,h-6,White);
            Box(x+1,y-1,7,3,Oak);Box(x+2,y-1,5,2,Honey);
        }
        void Herb(int x,int y)
        {
            Round(x-6,y-9,12,9,2,Oak);Box(x-5,y-8,10,6,Clay);Box(x-5,y-8,8,6,Peach);
            Box(x-7,y-10,14,4,Oak);Box(x-6,y-9,12,2,Light);
            Box(x-1,y-21,2,12,Leaf);
            for(int i=0;i<5;i++){
                int u=x+(i%2==0?-6:6),v=y-20+i*2;
                Round(u-4,v,9,5,2,Leaf);Round(u-3,v-1,7,4,1,Mint);
                Box(u-2,v,3,1,Lime);Box(Math.Min(u,x),v+2,6,1,Leaf);
            }
            Round(x-3,y-25,7,9,3,Leaf);Round(x-2,y-25,5,6,2,Mint);Box(x-1,y-24,2,2,Lime);
        }
        void Shelf(int x,int y,int w)
        {
            Box(x,y,w,4,Oak);Box(x,y,w,2,Wood);Box(x,y,w,1,Light);
            Box(x+3,y+4,3,3,Oak);Box(x+w-6,y+4,3,3,Oak);
        }
        internal BitmapSource Kitchen()
        {
            Box(0,0,122,74,0xCDCEAA);
            for(int y=-2;y<50;y+=9)for(int x=-2;x<122;x+=9){
                Box(x,y,8,8,0xE7E6C7);Box(x,y,8,1,0xFFF4D7);Box(x,y,1,8,0xF7F2D4);
            }
            // Open window and two checked curtains, with a clear centre for the steam.
            Box(29,0,64,40,Oak);Box(30,0,62,39,Wood);Box(32,0,58,37,Light);
            Box(33,0,56,36,0x98D9EC);
            Round(39,12,17,4,2,White);Round(44,9,8,6,3,White);
            Round(72,7,12,3,1,White);Round(76,5,5,4,2,White);
            for(int i=0;i<56;i++){
                int y=22+(int)(3*Math.Sin(i*.115+4));
                Box(33+i,y,1,36-y,0x86BFA1);
                y=27+(int)(3*Math.Sin(i*.15-1));
                Box(33+i,y,1,36-y,0xB5D467);
            }
            for(int i=0;i<7;i++)Round(33+8*i,31+i%2,8,6,2,0x83AD54);
            for(int i=0;i<2;i++){
                int post=i==0?44:75;
                Box(post,0,3,36,Wood);Box(post,0,1,36,Light);
            }
            Box(32,18,58,3,Wood);Box(32,18,58,1,Light);
            Box(27,38,68,5,Oak);Box(27,38,68,3,Light);
            for(int i=0;i<12;i++){
                int x=25+i*6;
                Round(x,-3,6,11,2,Oak);Round(x,-4,6,11,2,i%2==0?Peach:White);
                Box(x,1,6,3,i%2==0?Red:0xFFCE9E);
            }
            for(int j=0;j<32;j++){
                int n=j<15?14-j/2:7+(j-15)/4;
                for(int i=0;i<n;i++){
                    int color=i==n-1?Wood:i%5<2?(j%6<3?0xFFD7A7:White):(j%6<3?Clay:Red);
                    Box(26+i,j,1,1,color);Box(95-i,j,1,1,color);
                }
            }
            Box(25,15,10,3,Oak);Box(87,15,10,3,Oak);Box(26,15,8,2,Gold);Box(88,15,8,2,Gold);
            Shelf(-2,15,26);Jar(1,15,10,Blue);Jar(12,15,12,Gold);
            Shelf(98,15,26);Jar(100,15,10,Red);Jar(111,15,12,Mint);
            // Hanging tools, a small skillet and a cutting board.
            Box(0,24,24,2,Oak);
            for(int i=0;i<2;i++){
                int x=i*10+6;
                Box(x,23,3,14,Oak);Box(x+1,24,1,9,Light);
                Round(x-2,32,7,8,2,Oak);Round(x-1,33,5,6,2,Honey);
                if(i==1){Box(x,34,1,5,Oak);Box(x+2,34,1,5,Oak);}
            }
            Box(101,24,21,2,Oak);Box(110,23,4,10,Ink);Box(111,25,2,5,Wood);
            Round(104,31,16,15,5,Ink);Round(105,32,14,13,4,0x829685);
            Round(107,33,11,11,3,0x455455);Box(109,33,5,1,0xCDE3BC);
            Round(16,39,15,15,3,Oak);Round(17,40,13,13,2,Wood);Box(21,35,5,7,Oak);Box(22,36,3,6,Light);
            Box(0,50,122,24,Oak);Box(0,51,122,19,Light);
            for(int i=0;i<3;i++){
                Box(0,54+i*6,122,1,0xE69C5E);
                for(int j=0;j<5;j++)Box((i*17+j*29)%119,52+i*6,7,1,0xF6B070);
            }
            Box(0,70,122,2,Honey);
            for(int y=54;y<74;y+=4)for(int x=94;x<122;x+=4)
                Box(x,y,4,4,(x+y)%8==0?Peach:Cream);
            Herb(94,55);Jar(1,59,13,Gold);Jar(11,60,10,Red);
            // A mixing cup with a couple of spoons.
            Box(23,42,2,13,Oak);Round(21,39,6,6,2,Oak);Round(22,40,4,4,1,Light);
            for(int j=0;j<12;j++)Box(30-j/3,41+j,2,1,Oak);
            Round(20,50,12,12,2,Oak);Round(21,51,10,10,1,Blue);Box(21,52,10,2,White);Box(22,55,1,4,Cream);
            Round(31,62,60,6,3,0xC88045);
            return Bitmap();
        }
        internal BitmapSource Pot()
        {
            // Burner and enamel saucepan. The opening is painted separately from the lid.
            Round(5,22,46,10,2,Ink);Round(7,23,42,7,1,0x47675F);
            Box(8,23,40,2,0x88AD91);Box(11,26,8,2,Ink);Box(38,25,6,4,Ink);Box(39,25,4,3,Gold);
            Round(0,5,56,8,2,Ink);Box(2,7,52,3,Gold);Box(2,7,52,1,Cream);
            Round(7,2,42,21,6,Ink);Round(9,3,38,18,5,0x9C352A);
            Round(9,3,36,16,4,Clay);Round(9,4,34,13,4,Red);
            Box(11,6,34,2,Peach);Box(12,9,3,6,Peach);Box(13,9,2,3,Cream);
            Box(40,10,2,5,Clay);Box(38,14,2,2,Clay);
            Round(6,0,44,7,2,Ink);Box(8,1,40,2,0x753426);Box(8,4,40,2,Peach);
            Box(10,4,12,1,White);Box(24,4,17,1,Gold);
            return Bitmap();
        }
        internal BitmapSource Lid()
        {
            Box(0,9,44,3,Ink);Box(3,7,38,3,Ink);Box(8,5,28,3,Ink);Box(13,4,18,2,Ink);
            Box(2,9,40,2,Clay);Box(5,8,34,2,Red);Box(10,6,24,3,Red);Box(15,5,14,2,Peach);
            Box(9,8,6,1,White);Box(14,6,3,1,White);
            Round(17,0,10,6,1,Ink);Box(19,1,6,3,Gold);Box(19,1,4,1,White);
            return Bitmap();
        }

        void Oval(int x,int y,int rx,int ry,int color)
        {
            for(int j=-ry;j<=ry;j++){
                int n=(int)Math.Round(rx*Math.Sqrt(1.0-j*j/((ry+.5)*(ry+.5))));
                Box(x-n,y+j,n*2+1,1,color);
            }
        }
        internal BitmapSource Reveal(bool bad)
        {
            // Pixel sunburst, runner and an empty pedestal. The actual recipe icon floats above it.
            for(int y=0;y<59;y++)for(int x=0;x<122;x++){
                int dx=x-61,dy=y-32;
                bool ray=Math.Cos(16*Math.Atan2(dy,dx))>0;
                int d=dx*dx+dy*dy;
                int c=bad?(ray?0xDBCDE8:0xCBB7DC):(ray?0xFFE7A4:0xFFD687);
                if(d<1050)c=bad?(ray?0xEBDFF1:0xE5D3EC):(ray?0xFFF1BD:0xFFE7A4);
                if(d<570)c=bad?0xF2E6F5:0xFFF6D4;
                Box(x,y,1,1,c);
            }
            Box(0,58,122,16,Oak);Box(0,59,122,15,Light);
            for(int i=0;i<4;i++)Box(0,61+i*4,122,1,Honey);
            for(int y=58;y<74;y+=4)for(int x=21;x<101;x+=4)
                Box(x,y,4,4,(x+y-79)%8==0?(bad?0xA290BF:0xF59464):Cream);
            Oval(61,65,34,6,bad?0xAF8AA9:0xD5885C);
            Oval(61,63,32,6,Oak);Oval(61,62,31,6,0xCAB893);Oval(61,61,31,5,White);
            Oval(61,61,27,4,bad?0xA490C2:Leaf);Oval(61,61,25,3,Cream);Oval(61,61,15,2,bad?0xD6BCD7:0xECCC91);
            return Bitmap();
        }
    }

    internal sealed class Counter : FrameworkElement
    {
        internal const double Duration=2.15;
        static readonly BitmapSource room=new CounterArt().Kitchen(),pot=new CounterArt(56,32).Pot(),
            lid=new CounterArt(44,12).Lid(),gold=new CounterArt().Reveal(false),purple=new CounterArt().Reveal(true);
        static readonly Brush cream=Paint(0xFFFDF1),orange=Paint(0xFE7033),yellow=Paint(0xFFCD28),
            amber=Paint(0xEB8824),violet=Paint(0x9257AE),shadow=Paint(0x548576);
        internal int[] Active;
        internal Recipe Result;
        internal double Time,Elapsed;
        internal Counter()
        {
            Width=366;Height=222;
            Clip=new RectangleGeometry(new Rect(0,0,Width,Height),12,12);
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.NearestNeighbor);
            RenderOptions.SetEdgeMode(this,EdgeMode.Aliased);
        }
        static Brush Paint(int c)
        {
            var b=new SolidColorBrush(Color.FromRgb((byte)(c>>16),(byte)(c>>8),(byte)c));b.Freeze();return b;
        }
        static void Dot(DrawingContext dc,int x,int y,int w,int h,Brush b)
        {
            dc.DrawRectangle(b,null,new Rect(3*x,3*y,3*w,3*h));
        }
        static void Pic(DrawingContext dc,BitmapSource bmp,int x,int y,int w,int h)
        {
            dc.DrawImage(bmp,new Rect(3*x,3*y,3*w,3*h));
        }
        void Cook(DrawingContext dc)
        {
            for(int i=0;i<Active.Length;i++){
                double u=(Elapsed-i*.22)/.64;
                if(u<0||u>1)continue;
                int dx=(int)Math.Round((i%2==0?-39:39)*(1-u));
                int y=(int)Math.Round(13+23*u-19*Math.Sin(u*Math.PI));
                Pic(dc,Sprites.Food[Active[i]],51+dx,y,20,20);
            }
        }
        void Present(DrawingContext dc)
        {
            Pic(dc,Result.Bad?purple:gold,0,0,122,74);
            int lift=(int)(Math.Max(0,1-Elapsed*3)*15+Math.Sin(Time*3.8));
            for(int i=0;i<12;i++){
                double a=i*Math.PI/6+Time*.23;
                int x=61+(int)(35*Math.Cos(a)),y=33+(int)(26*Math.Sin(a));
                int d=1+(int)((Time*5+i)%3);
                Brush b=i%2==0?cream:Result.Bad?violet:amber;
                Dot(dc,x-d,y,d*2+1,1,b);Dot(dc,x,y-d,1,d*2+1,b);
                if(d==3)Dot(dc,x-1,y-1,3,3,b);
            }
            Pic(dc,Sprites.Meals[Result.Id],33,3+lift,56,56);
        }
        protected override void OnRender(DrawingContext dc)
        {
            if(Result!=null){Present(dc);return;}
            Pic(dc,room,0,0,122,74);
            Pic(dc,Sprites.Food[2],102,44,20,20);
            Pic(dc,Sprites.Food[11],96,53,14,14);
            if(Active!=null)Cook(dc);
            Pic(dc,pot,33,35,56,32);
            if(Active==null||Elapsed>1.3)
                Pic(dc,lid,39,25+(Active==null?0:(int)(Math.Sin(Elapsed*34)*2)-1),44,12);
            for(int j=0;j<3;j++){
                double u=(Time*(Active==null?.64:1.36)+j/3.0)%1;
                int x=49+j*11+(int)(Math.Sin(6*u+j)*2),y=25-(int)(u*17);
                Dot(dc,x,y,2,3,cream);Dot(dc,x+1,y-2,2,2,cream);
            }
            if(Active!=null){
                Dot(dc,45,56,32,3,shadow);
                for(int j=0;j<6;j++){
                    int x=46+5*j,h=3+(int)((Elapsed*24+3*j)%5);
                    Dot(dc,x,59-h,5,h,orange);Dot(dc,x+1,61-h,3,h-2,yellow);
                }
            }
        }
    }
}
