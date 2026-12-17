using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace XiaoJiMaoDesktopPet
{
    // A pixel-art basket for the supply panel. Contents follow the sample parcel.
    internal static class Picnic
    {
        static SolidColorBrush Color(string value)
        {
            return (SolidColorBrush)new BrushConverter().ConvertFromString(value);
        }

        internal static FrameworkElement Draw(BitmapSource[] icons,int[] counts)
        {
            const int scale=4;
            var scene=new Canvas {Width=416,Height=164,Background=Color("#FFF1CE")};
            scene.Clip=new RectangleGeometry(new Rect(0,0,416,164),14,14);
            Action<int,int,int,int,Brush> block=(x,y,w,h,paint)=>{
                var part=new Rectangle {Width=w*scale,Height=h*scale,Fill=paint};
                Canvas.SetLeft(part,x*scale);Canvas.SetTop(part,y*scale);
                scene.Children.Add(part);
            };
            var hill=Color("#D4DEA6");var grass=Color("#B6CA83");
            var sun=Color("#FED079");var cloud=Color("#FFFDF0");
            block(14,7,8,6,sun);block(15,6,6,8,sun);block(16,5,4,10,sun);block(13,8,10,4,sun);
            Action<int,int> puff=(x,y)=>{
                block(x,y,14,2,cloud);block(x+2,y-2,9,2,cloud);block(x+5,y-3,4,2,cloud);
            };
            puff(16,13);puff(76,9);
            block(0,26,104,15,hill);
            for(int i=0;i<6;i++)
            {
                block(0,20+i,6+i*5,7-i,hill);
                block(98-i*5,20+i,6+i*5,7-i,hill);
            }
            block(0,31,104,10,grass);
            block(0,29,28,2,grass);block(81,29,23,2,grass);
            var moss=Color("#95AD63"); var gold=Color("#F6A137");
            Action<int,int> daisy=(x,y)=>{
                block(x,y,1,4,moss); block(x+1,y+2,1,1,moss);
                block(x-1,y,3,1,cloud);block(x,y-1,1,3,cloud);block(x,y,1,1,gold);
            };
            daisy(9,27);daisy(24,32);daisy(78,27);daisy(94,33);
            block(16,35,2,1,moss);block(18,34,1,1,moss);block(70,37,2,1,moss);
            block(86,31,2,1,moss);block(88,30,1,1,moss);
            Action<int,int> shine=(x,y)=>{
                block(x,y-2,1,5,gold);block(x-1,y,3,1,gold);block(x,y,1,1,cloud);
            };
            shine(32,12);shine(71,9);shine(76,16);
            var dark=Color("#5D351D"); var bark=Color("#A9612A");var tan=Color("#D89344");var light=Color("#FFCD75");
            block(35,36,34,2,moss); block(31,35,42,1,moss);
            // Handle behind the three food sprites.
            block(47,3,10,4,dark);block(47,4,10,2,tan);
            for(int side=0;side<2;side++)
            {
                int x=side==0?43:57;
                block(x,5,4,4,dark);block(x+1,6,3,2,tan);
                x=side==0?40:60;
                block(x,8,4,5,dark);block(x+1,9,2,4,tan);
                x=side==0?39:61;
                block(x,12,4,10,dark);block(x+1,12,2,10,tan);
            }
            var contents=Enumerable.Range(0,counts.Length).Where(i=>counts[i]>0).Take(3).ToArray();
            for(int i=0;i<contents.Length;i++)
            {
                int j=contents.Length==3?new[]{0,2,1}[i]:i;
                var icon=FoodBook.Picture(icons[contents[j]],72);
                Canvas.SetLeft(icon,172+(j-(contents.Length-1)*0.5)*47);
                Canvas.SetTop(icon,j==1?40:29);
                scene.Children.Add(icon);
            }
            // Basket rim, alternating wicker bands and folded gingham cloth.
            block(33,20,38,5,dark);block(34,21,36,2,light);block(34,23,36,1,tan);
            block(35,25,34,5,dark);block(36,30,32,4,dark);block(38,34,28,2,dark);
            for(int row=0;row<3;row++)
            {
                int x=36+row,y=25+row*3;
                block(x,y,32-row*2,3,bark);
                for(int u=x;u<68-row;u+=4)
                    block(u,y,Math.Min(4,68-row-u),2,((u-x)/4+row)%2==0?tan:light);
            }
            var red=Color("#CD5142");var pink=Color("#FF9981");
            block(40,19,12,9,dark);block(41,28,10,2,dark);
            for(int col=0;col<5;col++)
            for(int row=0;row<4;row++)
                block(41+col*2,20+row*2,2,2,col%2+row%2==0?red:col%2+row%2==1?pink:cloud);
            var view=new Viewbox {Child=scene,Stretch=Stretch.Uniform};
            return view;
        }
    }
}
