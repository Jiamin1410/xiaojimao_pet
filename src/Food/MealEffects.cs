using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace XiaoJiMaoDesktopPet
{
    internal static class MealEffects
    {
        static readonly Dictionary<string,Brush> inks=new Dictionary<string,Brush>();
        static readonly string[] crumbs={"FDB334","CA763B","F48327","D94241","FEF9DD","EE4661","C88542",
            "BA6126","FC8190","ED982B","9555D0","F3B43C","FFE4AF","FFF8E8","ECAB64","80C7DC","E8B13F",
            "FF9DA9","FFF1CF","FFBA2E","B95724","FFE28A","B9A1FF","FFAC26"};
        internal static Brush Ink(string rgb)
        {
            Brush paint;
            if(!inks.TryGetValue(rgb,out paint))
            {
                paint=(Brush)new BrushConverter().ConvertFromString("#"+rgb);
                paint.Freeze();inks.Add(rgb,paint);
            }
            return paint;
        }
        internal static void Block(DrawingContext dc,string color,double x,double y,double w,double h)
        {
            dc.DrawRectangle(Ink(color),null,new Rect(Math.Round(x),Math.Round(y),w,h));
        }
        static void Star(DrawingContext dc,double x,double y,int n)
        {
            Block(dc,"EB9A34",x-n*2,y-n/2,n*5,n);
            Block(dc,"EB9A34",x,y-n*2-n/2,n,n*5);
            Block(dc,"FFDA4E",x-n,y-n-n/2,n*3,n*3);
            Block(dc,"FFFECD",x,y-n/2,n,n);
        }
        static void Heart(DrawingContext dc,double x,double y,int n)
        {
            string[] rows={"0110110","1222221","1232221","1222221","0122210","0012100","0001000"};
            string[] colors={"","C85553","FB858A","FFF0D4"};
            for(int j=0;j<7;j++) for(int i=0;i<7;i++)
                if(rows[j][i]!='0') Block(dc,colors[rows[j][i]-'0'],x+(i-3)*n,y+(j-3)*n,n,n);
        }
        static void Burst(DrawingContext dc,MealMotion m,double age,int side)
        {
            if(age<0 || age>=.44) return;
            double t=age/.44;
            for(int i=0;i<6;i++)
            {
                double sign=i%2==0?side:-side;
                double x=MealMotion.Mouth.X+sign*(10+t*(28+i*4));
                double y=MealMotion.Mouth.Y+10-(34+i*9)*t+106*t*t;
                int n=(t>.72?2:4)+i%2;
                Block(dc,i==2||i==5?"FFF1B9":m.Food<crumbs.Length?crumbs[m.Food]:m.Food==FoodCatalog.Count?"9358AE":"F2AE47",x,y,n,n);
                if(m.Drink) Block(dc,"FFFEEC",x+1,y-2,n-2,2);
            }
        }
        internal static void Draw(DrawingContext dc,MealMotion m)
        {
            if(m.Near)
            {
                for(int i=0;i<2;i++)
                {
                    int x=i==0?79:281;
                    int y=(int)(130+3*Math.Sin(m.Time*6));
                    Star(dc,x,y,3); Star(dc,x+(i==0?-15:15),y+23,2);
                }
            }
            if(!m.Eating) return;
            Burst(dc,m,m.Time-MealMotion.FirstBite,1);
            Burst(dc,m,m.Time-MealMotion.LastBite,-1);
            double t=m.Time-m.FollowAt;
            if(m.Follow=="Jump" && t>.24 && t<.96)
            {
                double u=(t-.24)/.72;
                int size=u<.17 || u>.8?2:3;
                for(int side=-1;side<=1;side+=2)
                {
                    Heart(dc,180+side*(82+24*u),118-48*u,size);
                    Star(dc,180+side*(106+25*u),145-32*u,size);
                    Star(dc,180+side*(98+13*u),220-28*u,2);
                }
            }
            if(m.Food==11 && m.Time>MealMotion.LastBite && t<.3)
            {
                double p=(m.Time-MealMotion.LastBite)/.98;
                for(int i=0;i<8;i++)
                {
                    double angle=(i%4)*.53-.8;
                    Star(dc,180+(i<4?1:-1)*(105+18*p)*Math.Cos(angle),169+105*Math.Sin(angle)-26*p,p>.76?2:3);
                }
            }
        }
    }
}
