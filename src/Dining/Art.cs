using System;
using System.Windows.Media.Imaging;
using XiaoJiMaoDesktopPet.Kitchen;

namespace XiaoJiMaoDesktopPet.Combined
{
    internal sealed class Tablecloth : Pixels
    {
        internal Tablecloth():base(122,66){}
        void Oval(int cx,int cy,int w,int h,int c)
        {
            for(int j=-h;j<=h;j++){
                int n=(int)Math.Round(w*Math.Sqrt(1.0-j*j/((h+.5)*(h+.5))));
                Box(cx-n,cy+j,2*n+1,1,c);
            }
        }
        void Flower(int x,int y)
        {
            Round(x-2,y-5,5,11,2,0xE7A367);Round(x-5,y-2,11,5,2,0xE7A367);
            Round(x-2,y-6,5,11,2,0xFFFFE8);Round(x-5,y-3,11,5,2,0xFFFFE8);
            Round(x-2,y-3,5,5,2,0xFFAD32);Box(x-1,y-2,2,2,0xFFEE6A);
        }
        internal BitmapSource Draw()
        {
            for(int i=0;i<16;i++)for(int j=0;j<9;j++)
                Box(i*8,j*8,8,8,new[]{0xFFF1CF,0xFFD4AE,0xF7AD86}[(i%2)+(j%2)]);
            Oval(61,36,33,26,0xEA9D79);Oval(61,34,33,26,0x8B5B43);
            Oval(61,33,32,26,0xCCAB7D);Oval(61,31,32,26,0xFFFEF1);
            Oval(61,31,29,23,0x75AD8D);Oval(61,31,28,22,0xFFFEF1);
            Oval(61,31,23,18,0xE6D4AB);Oval(61,32,23,17,0xFFF6DE);
            Oval(61,43,15,3,0xEEDBB3);
            for(int x=18;x<110;x+=86){
                Round(x-2,22,6,29,2,0x86513A);Round(x-1,25,4,24,1,0xF2AB50);
                Box(x,30,1,17,0xFFDB8E);Box(x,45,2,1,0xA96935);
                Round(x-3,15,8,13,2,0x86513A);Round(x-2,16,6,10,2,0xB6CED1);
                Box(x-1,17,2,6,0xF8FFFF);
            }
            for(int i=0;i<3;i++){Box(14+4*i,12,2,10,0x86513A);Box(14+4*i,12,1,9,0xE8FAF7);}
            for(int i=0;i<2;i++)Box(16+4*i,12,2,9,0xFFD4AE);
            Round(99,11,12,16,4,0x86513A);Round(100,12,10,14,3,0xA1BDC4);
            Round(101,12,8,11,3,0xD6E7DF);Box(102,15,2,5,0xFFFFFF);
            for(int i=0;i<6;i++){
                int x=2+i*4,y=2+i%2*4;
                Round(x-3,y-4,8,6,2,i%2==0?0x528757:0x9CBD53);
                Round(116-i*3,63-i%2*4,7,6,2,i%2==1?0x538758:0xA5C858);
            }
            Flower(7,7);Flower(114,57);
            return Bitmap();
        }
    }

    // Tiny palette-matched signs for stats, effects and navigation.
    internal sealed class Sign:Pixels
    {
        internal Sign():base(16,16){}
        internal BitmapSource Draw(int id)
        {
            const int ink=0x52322B,leaf=0x55924C,green=0x9AD651,sun=0xFFD35C,white=0xFFFFE0;
            switch(id){
                case 0: // rice bowl
                    Round(2,2,12,10,4,ink);Round(3,3,10,8,3,white);
                    Round(0,6,16,8,3,ink);Round(1,7,14,6,2,0xEA8736);
                    Box(2,7,12,2,sun);Box(5,13,6,2,ink);break;
                case 1: return Sprites.Heart;
                case 2:
                    Round(1,1,14,14,4,ink);Round(2,2,12,12,3,sun);
                    Box(5,5,1,3,ink);Box(10,5,1,3,ink);Box(5,9,1,1,ink);Box(10,9,1,1,ink);Box(6,10,4,1,ink);break;
                case 3:
                    for(int row=0;row<7;row++){
                        int start=7-row/2;
                        Box(start,row,6,1,ink);if(row>0)Box(start+1,row,4,1,0x85DBFF);
                    }
                    Box(3,6,11,2,ink);
                    for(int row=0;row<8;row++){
                        int start=6-row/3;
                        Box(start,8+row,8-row,1,ink);
                        if(row<6)Box(start+1,8+row,6-row,1,0x64BCEC);
                    }
                    Box(5,6,5,1,0x85DBFF);Box(6,7,6,1,0x64BCEC);break;
                case 4:
                    Round(1,1,11,11,3,ink);Round(2,2,9,9,3,0xB990D8);Round(3,3,7,7,2,0xE1D0F9);
                    Box(4,4,3,1,white);Box(4,5,1,2,white);for(int i=0;i<4;i++)Box(9+i,9+i,3,3,ink);break;
                case 5:
                    for(int j=0;j<10;j++)Round(5-j/3,1+j,10-j/3,2,1,j<1||j==9?ink:leaf);
                    for(int j=0;j<7;j++)Box(6-j/3,2+j,7-j/2,1,green);
                    for(int i=0;i<10;i++)Box(1+i,13-i,2,2,0x306241);break;
                case 6:
                    for(int j=0;j<8;j++){
                        double a=j*Math.PI/4;
                        Box(7+(int)Math.Round(7*Math.Cos(a)),7+(int)Math.Round(7*Math.Sin(a)),2,2,0xE88326);
                    }
                    Round(3,3,10,10,3,0xDC7722);Round(4,4,8,8,2,sun);Box(5,5,3,2,white);break;
                case 7:
                    for(int i=0;i<8;i++)Box(4-(i/2),4+i,8+i,2,ink);
                    Round(1,7,14,8,2,ink);Round(2,8,12,6,2,0xE49C48);Box(1,8,14,2,sun);
                    Box(5,4,6,2,white);Box(6,5,5,2,0x78AF57);break;
                case 8:
                    Round(1,3,14,12,2,ink);Box(2,4,6,8,0xD77841);Box(8,4,6,9,0xF0A85F);
                    Box(3,2,10,2,ink);Box(4,2,8,1,white);Box(5,6,6,2,white);break;
                case 9:
                    Round(3,1,6,6,2,ink);Round(7,1,6,6,2,ink);Box(4,3,2,2,sun);Box(10,3,2,2,sun);
                    Box(2,5,12,10,ink);Box(3,6,10,8,0xFFB54E);Box(1,5,14,4,ink);Box(2,6,12,2,0xFFDC65);
                    Box(7,5,2,9,0xE76146);break;
                case 10:
                    Round(1,1,14,14,5,ink);Round(2,2,12,12,4,sun);
                    Box(2,7,12,1,ink);Box(7,2,1,12,ink);Box(6,6,3,3,0x996342);
                    Box(3,4,2,1,white);break;
                case 11:
                    Round(1,1,14,14,2,ink);Round(2,2,12,12,2,0xFFFFE2);Box(5,0,6,4,ink);Box(6,1,4,2,0xF6C356);
                    for(int j=0;j<3;j++)Box(4,6+2*j,8-2*(j%2),1,0x57957B);break;
                case 12:
                    Box(5,1,6,3,ink);Box(6,2,4,1,white);Box(1,3,14,3,ink);Box(2,4,12,1,0xFA9672);
                    Round(3,5,10,10,1,ink);Box(4,6,8,7,0xF6A587);Box(4,13,8,1,0xD8755B);
                    Box(6,7,1,5,0xA65039);Box(9,7,1,5,0xA65039);break;
                case 13:
                    Round(1,1,14,14,5,ink);Round(2,2,12,12,4,sun);
                    Round(6,0,11,11,4,ink);Round(7,0,11,10,4,0xFFFDF4);
                    Box(11,3,1,5,0xDC8436);Box(9,5,5,1,0xDC8436);break;
                case 14: // the suitcase on the travel journal
                    Round(5,1,6,5,1,ink);Box(6,2,4,2,white);
                    Round(0,4,16,11,2,ink);Round(1,5,14,9,1,0xD87832);
                    Box(2,5,12,2,sun);Box(1,8,14,1,0x9B4926);
                    foreach(int x in new[]{3,11}){
                        Box(x,5,2,9,ink);Box(x,9,2,2,sun);
                    }
                    Box(6,9,4,3,white);Box(7,10,2,1,0xC44E37);break;
            }
            return Bitmap();
        }
    }
}
