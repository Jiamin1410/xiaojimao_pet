using System;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet
{
    // Same 48px frame as the original atlas, drawn on a 24px grid.
    internal sealed class TravelSprite : Kitchen.Pixels
    {
        const int Brown=0x683624, Ink=0x40304c, White=0xfffbed, Cream=0xffde98,
            Gold=0xffba2e, Orange=0xe87823, Pink=0xff9da9, Rose=0xb73652,
            Leaf=0x8cc44b, Pine=0x366547, Sky=0x87e0f4, Sea=0x3779a3, Blue=0x354c87;
        internal TravelSprite():base(48,48) {}

        void R(int x,int y,int w,int h,int c,int cut=0)
        {
            for(int j=0;j<h;j++)
            {
                int n=Math.Max(0,cut-Math.Min(j,h-j-1));
                Box(2*(x+n),2*(y+j),2*(w-2*n),2,c);
            }
        }
        void Tile(int x,int y,int w,int h,int cut,int edge,int fill)
        {
            R(x,y,w,h,edge,cut);
            R(x+1,y+1,w-2,h-2,fill,Math.Max(0,cut-1));
        }
        void Spark(int x,int y,int c)
        {
            R(x-2,y,5,1,c); R(x,y-2,1,5,c); R(x,y,1,1,White);
        }
        void Flower(int x,int y,int petal,int line)
        {
            R(x-2,y-5,5,5,line,1);
            R(x-5,y-2,11,5,line,1);
            R(x-4,y+1,9,4,line,1);
            R(x-1,y-4,3,4,petal); R(x-4,y-1,9,3,petal);
            R(x-3,y+1,3,3,petal); R(x+1,y+1,3,3,petal);
            R(x-1,y-1,3,3,Gold,1); R(x,y,1,1,White);
            R(x-3,y-1,2,1,White); R(x-1,y-3,1,1,White);
        }
        void StringLoop(int x,int y)
        {
            Tile(x,y,7,7,2,Brown,Gold); R(x+2,y+2,3,3,Brown,1);
            R(x+1,y+1,3,1,White); R(x+3,y+5,2,4,Brown);
        }
        void Bottle(int shade,int liquid)
        {
            Tile(8,1,8,6,1,Brown,0xc8814a); R(10,2,2,2,Cream);
            Tile(7,4,10,3,1,Blue,Sky); R(8,6,8,5,Blue); R(9,6,6,6,0xc7f6ff);
            Tile(3,8,18,15,4,Blue,shade); R(9,7,6,3,shade);
            R(5,12,14,9,liquid,3); R(5,11,2,5,White,1);
            R(7,10,2,1,White); R(16,18,2,1,White);
        }
        void Autumn(int x,int y)
        {
            R(x,y,1,7,Brown);
            R(x-2,y-4,5,8,Rose,2); R(x-5,y-2,11,5,Rose,2);
            R(x-4,y+1,9,3,Rose,1);
            R(x-1,y-3,3,6,Orange,1); R(x-4,y-1,9,3,Orange,1);
            R(x-2,y-1,1,1,Gold); R(x,y-2,1,4,Gold);
        }
        void Star(int x,int y,int fill,int edge)
        {
            R(x-2,y-5,5,8,edge,2); R(x-5,y-2,11,5,edge,2);
            R(x-3,y+1,3,4,edge,1); R(x+1,y+1,3,4,edge,1);
            R(x-1,y-4,3,7,fill,1); R(x-4,y-1,9,3,fill,1);
            R(x-2,y+1,1,3,fill); R(x+2,y+1,1,3,fill); R(x-1,y-1,2,1,White);
        }
        void Tangerine(int y)
        {
            Tile(4,y,16,13,4,Brown,Orange);
            R(5,y+1,13,9,0xffac26,3); R(7,y+3,3,2,Cream,1); R(8,y+2,2,1,Cream);
            R(7,y+7,1,1,Orange);R(14,y+8,1,1,Orange);R(16,y+6,1,1,Orange);
            R(11,y-1,3,3,Brown);
            Tile(12,y-3,8,5,2,Pine,Leaf);R(13,y,3,1,Pine);
        }

        internal BitmapSource Souvenir(int id)
        {
            switch(id)
            {
                case 11: // pressed blossom bookmark
                    Tile(6,2,12,18,1,Brown,Cream);
                    R(8,4,8,13,White); R(8,16,8,1,0xd79255);
                    R(10,18,4,3,Rose); R(9,20,6,3,Rose,1); R(11,18,1,4,Pink);
                    Flower(12,10,Pink,Rose); break;
                case 12:
                    Bottle(0x79c1c5,0x285068);
                    Spark(10,16,0xfffa5e); Spark(15,12,Gold);
                    R(15,18,1,1,Cream);R(8,12,1,1,Gold);break;
                case 13:
                    Tile(3,5,18,17,6,Rose,0xffd9d1);
                    R(5,7,14,13,White,4);R(7,16,6,3,Leaf,1);
                    Flower(12,12,Pink,Rose); Spark(19,6,Gold);Spark(5,4,Gold);break;
                case 14:
                    Bottle(0xbafaff,0x53c7d1);
                    R(7,14,10,1,White); R(14,11,4,3,White,1);R(15,12,2,1,Sea);
                    R(9,16,6,1,White);R(12,17,4,2,White,1);
                    R(16,6,5,3,Leaf,1);R(17,7,2,1,Pine);break;
                case 15:
                    Tile(3,7,14,14,4,0x17576a,0x19b9ae);
                    R(5,8,10,9,0x73e2c6,3);R(6,11,2,4,White,1);R(8,9,3,2,White,1);
                    Tile(12,13,10,8,3,Sea,Sky);R(15,14,3,1,White);Spark(18,5,0x31ccd4);break;
                case 16:
                    Tile(3,3,16,12,2,Brown,Gold);R(5,5,12,8,0xee8072);
                    R(8,6,6,6,Cream,2);R(5,10,12,3,Sea); R(9,10,4,1,White);
                    Tile(2,13,18,9,2,Brown,0xb34c32); R(3,14,16,2,Gold);
                    Tile(9,15,4,5,1,Brown,Gold);R(20,16,2,2,Brown);R(21,13,2,4,Orange);break;
                case 17:
                    Tile(3,2,18,20,2,Brown,0xba7644);R(5,4,14,16,Cream);
                    R(6,5,12,14,White);Autumn(12,10);R(9,17,6,1,0xbf9c74);break;
                case 18:
                    StringLoop(9,1);Tile(5,8,14,15,5,Brown,0xab5d34);
                    for(int j=0;j<4;j++)
                        for(int i=0;i<(j%2==0?3:2);i++)
                        {
                            int x=7+i*4+(j%2)*2,y=10+j*3;
                            R(x,y,3,3,Brown,1);R(x,y,3,1,0xf1b962);
                        }
                    R(5,6,7,4,Pine,1);R(6,7,4,1,Leaf);break;
                case 19:
                    Tile(2,3,20,18,6,Brown,Orange);R(4,4,16,14,Gold,4);
                    R(5,7,14,11,0xffd454,3);Autumn(12,11);
                    R(5,8,1,5,White);R(6,6,3,2,White,1);R(16,16,2,1,Cream);break;
                case 20:
                    for(int x=6;x<20;x+=5){R(x,2,2,3,0x90bccc);R(x-1,5,2,3,0x90bccc);}
                    Tile(2,13,20,8,3,Ink,0x778196);R(4,15,16,3,0xbcd3db,1);
                    Tile(6,9,13,7,3,Ink,0x698293);R(8,10,8,2,0xd1e9ef,1);
                    R(4,11,6,3,Leaf,1);break;
                case 21:
                    Tile(3,2,18,20,6,Blue,Sea);R(5,4,14,15,Sky,5);
                    for(int i=-5;i<=5;i++){R(11+i,11+i,2,2,White);R(11+i,11-i,2,2,White);}
                    R(11,4,2,16,White);R(5,11,14,2,White);R(11,11,2,2,Sky);break;
                case 22:
                    Tile(4,12,16,11,4,Blue,Sky);R(6,13,12,8,White,3);
                    Tile(5,4,14,11,4,Blue,White);R(8,8,2,2,Ink);R(14,8,2,2,Ink);R(11,10,3,1,Orange);
                    Tile(8,1,9,5,1,Rose,0xff6140);R(6,5,12,1,Rose);
                    R(5,13,14,3,Rose,1);R(15,15,2,4,Rose);R(11,17,2,2,Ink);break;
                case 23:
                    Bottle(0xbab8fa,0x6856a4);R(6,16,12,5,0xe09dfc,2);
                    Spark(10,13,White);Spark(15,17,Cream);R(8,18,2,1,White);break;
                case 24:
                    Tile(4,3,16,18,1,Ink,Blue);
                    for(int i=0;i<6;i++){R(7+i,10+i/2,1,1,Sky);R(12+i,13-i,1,1,Sky);}
                    Spark(8,10,Gold);Spark(12,14,White);Spark(16,9,Gold);
                    Tile(2,2,20,4,1,Brown,Cream);Tile(2,18,20,4,1,Brown,Cream);break;
                case 25:
                    R(11,8,2,15,Pine);Tile(4,15,8,5,2,Pine,Leaf);Tile(12,13,9,5,2,Pine,Leaf);
                    Flower(8,10,0xffe650,0xc5750c);Flower(15,7,0xffed68,0xc5750c);break;
                case 26: StringLoop(8,1);Tangerine(9);break;
                case 27:
                    Tile(2,2,20,21,1,Brown,White);
                    R(4,4,16,14,Sky);R(4,11,16,7,Sea);R(4,15,16,3,Leaf);
                    for(int j=0;j<2;j++){
                        int x=4+j*8,c=j==0?White:Cream;
                        R(x,9,8,8,Ink,1);R(x+1,10,6,6,c,1);
                        R(x,9,2,3,c);R(x+6,9,2,3,c);R(x+2,12,1,1,Ink);R(x+5,12,1,1,Ink);
                        R(x+3,13,2,1,Ink);
                    }
                    R(10,19,4,2,Rose,1);R(6,6,4,1,White);break;
                default: throw new ArgumentOutOfRangeException("id");
            }
            return Bitmap();
        }

        internal BitmapSource Snack(int id)
        {
            switch(id)
            {
                case 17:
                    R(11,4,2,19,Brown);R(12,5,1,17,0xedb36c);
                    for(int i=2;i>=0;i--){
                        Tile(7,1+5*i,10,8,3,Brown,i==0?Pink:i==1?White:Leaf);
                        R(9,3+5*i,3,1,White);R(10,7+5*i,4,1,i==0?Rose:i==1?Cream:Pine);
                    }
                    break;
                case 18:
                    for(int i=0;i<6;i++){
                        R(6+i,11+i*2,12-2*i,2,Brown);
                        R(7+i,11+i*2,10-2*i,2,i%2==0?Orange:Cream);
                    }
                    Tile(4,7,16,7,2,Brown,Cream);Tile(6,4,13,6,2,Brown,White);
                    Tile(9,1,8,5,2,Brown,White);R(7,11,9,1,White);break;
                case 19:
                    Tile(13,2,7,8,2,Rose,0xfe7852);Tile(17,6,6,6,1,Rose,0xff9f64);
                    for(int i=0;i<6;i++) R(2+2*i,12-i,10,10,Brown,3);
                    for(int i=0;i<6;i++) R(3+2*i,13-i,8,8,Gold,2);
                    for(int i=0;i<4;i++){
                        R(6+3*i,15-2*i,2,2,Cream);R(8+3*i,18-2*i,2,1,Orange);
                    }
                    break;
                case 20:
                    for(int i=0;i<3;i++){
                        int x=i==0?7:i==1?2:12,y=i==0?3:11;
                        Tile(x,y,11,11,4,Brown,0xb95724);R(x+4,y-1,3,2,Brown);
                        R(x+2,y+3,3,2,Cream,1);R(x+2,y+7,7,3,0xefaa4e,1);
                    }
                    break;
                case 21:
                    Tile(3,5,18,16,6,Blue,Sky);R(4,6,16,11,White,4);
                    Tile(7,7,10,9,3,Orange,Gold);R(9,9,4,2,Cream,1);
                    R(6,17,12,1,Sea);R(9,19,6,1,Sea);break;
                case 22:
                    Star(8,9,0xb9a1ff,0x67409b); Star(16,8,Sky,Sea);Star(12,16,Pink,Rose);break;
                case 23: Tangerine(7);R(5,12,2,2,White,1);break;
                default: throw new ArgumentOutOfRangeException("id");
            }
            return Bitmap();
        }
    }
}
