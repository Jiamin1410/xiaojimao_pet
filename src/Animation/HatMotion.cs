using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet
{
    // All distances are in animation-cell pixels. The body and the hat share the
    // same clock, even when the desktop timer skips a frame.
    internal sealed class HatMotion
    {
        internal const double PutOnSeconds=1.8, TakeOffSeconds=1.5;
        internal readonly bool PuttingOn;
        readonly AssetManager assets;
        readonly int rise;
        double time;
        static readonly Brush Gold=Paint(255,186,50), Light=Paint(255,251,193),
            White=Paint(255,255,255), Fur=Paint(232,189,123), Coral=Paint(255,120,98);
        static readonly Rect Cell=new Rect(0,0,144,144);
        static readonly Geometry Head=Clip(0,74), Body=Clip(74,70);

        static Brush Paint(byte r,byte g,byte b)
        {
            var color=new SolidColorBrush(Color.FromRgb(r,g,b));
            color.Freeze();return color;
        }

        static Geometry Clip(int y,int h)
        {
            var clip=new RectangleGeometry(new Rect(0,y,144,h));
            clip.Freeze();return clip;
        }

        internal HatMotion(AssetManager assets,bool puttingOn,int rise)
        {
            this.assets=assets;PuttingOn=puttingOn;this.rise=rise;
        }
        internal bool Advance(double dt)
        {
            time+=Math.Max(0,dt);
            return time+1e-8>=(PuttingOn?PutOnSeconds:TakeOffSeconds);
        }

        internal BitmapSource Pose
        {
            get
            {
                if(PuttingOn)
                {
                    // Eyes lead the muzzle. The crouch frames keep the soles fixed.
                    if(time<.34)return assets["Expect"].Frames[(int)(time/.085)];
                    if(time<.74)return assets["Expect"].Frames[4];
                    if(time<.90)return assets["Expect"].Frames[(int)((.90-time)/.04)];
                    var jump=assets["Jump"].Frames;
                    if(time<.95)return jump[1];
                    if(time<1.06)return jump[2];
                    if(time<1.14)return jump[9];
                    if(time<1.70)return jump[10];
                }
                else
                {
                    if(time<.06)return assets["Idle"].Frames[0];
                    if(time<.11 || (time>=.64 && time<.70))return assets["Blink"].Frames[0];
                    if(time<.64)return assets["Blink"].Frames[1];
                    if(time<.90)return assets["Expect"].Frames[(int)((time-.70)/.05)];
                    if(time<1.12)return assets["Expect"].Frames[4];
                    if(time<1.32)return assets["Expect"].Frames[(int)((1.32-time)/.05)];
                }
                return assets["Idle"].Frames[0];
            }
        }

        static double Ease(double u)
        {
            u=Math.Max(0,Math.Min(1,u));return u*u*(3-2*u);
        }
        static double Arc(double u){return u<=0 || u>=1?0:4*u*(1-u);}
        double Shake()
        {
            if(time<.19)return -8*Ease((time-.07)/.12);
            if(time<.30)return -8+14*Ease((time-.19)/.11);
            if(time<.40)return 6-16*Ease((time-.30)/.10);
            if(time<.51)return -10+14*Ease((time-.40)/.11);
            return 4-4*Ease((time-.51)/.14);
        }

        internal void Draw(DrawingContext dc,Rect bounds,BitmapSource pose,BitmapSource hat,Rect cap)
        {
            double scale=bounds.Width/Cell.Width;
            var local=new Rect((cap.X-bounds.X)/scale,(cap.Y-bounds.Y)/scale,cap.Width/scale,cap.Height/scale);
            dc.PushTransform(new TranslateTransform(bounds.X,bounds.Y));
            dc.PushTransform(new ScaleTransform(scale,scale));
            if(PuttingOn)
            {
                dc.DrawImage(pose,Cell);
                Land(dc,hat,local);
            }
            else Toss(dc,pose,hat,local);
            dc.Pop();dc.Pop();
        }

        void Land(DrawingContext dc,BitmapSource hat,Rect cap)
        {
            if(time<.4)return;
            double u=Math.Min(1,(time-.4)/.50);
            double bounce=Arc((time-.98)/.26),settle=Arc((time-1.24)/.13);
            double x=16*(1-u)+6*Math.Sin(2*Math.PI*u);
            double height=54*(1-u*u)+12*bounce+3*settle;
            double angle=(1-u)*(-12+18*Math.Sin(2*Math.PI*u))+5*bounce-2*settle;
            cap.Offset(Math.Round(x),-Math.Round(height));
            double reveal=Ease(u/.32);
            dc.PushOpacity(reveal);
            dc.PushTransform(new RotateTransform(angle,cap.X+54,cap.Y+24));
            dc.DrawImage(hat,cap);
            dc.Pop();dc.Pop();
            if(time<.95)
            {
                Star(dc,cap.X-7,cap.Y+32,(time-.4)/.44,7,Gold);
                Star(dc,cap.Right+4,cap.Y+12,(time-.48)/.42,5,White);
            }
            if(time<.92 || time>1.65)return;
            for(int i=0;i<6;i++)
            {
                double age=(time-.92-(i/2)*.10)/.49;
                double side=i%2==0?-1:1;
                Star(dc,75+side*(46+age*25),12-(i/2)*14-23*age,
                    age,i<2?9:6,i==2 || i==5?White:Gold);
            }
        }

        void Toss(DrawingContext dc,BitmapSource pose,BitmapSource hat,Rect cap)
        {
            double tilt=Shake();
            if(Math.Abs(tilt)>.01)
            {
                // Hinge at the collar. Only the head turns, leaving both feet planted.
                dc.DrawRectangle(Fur,null,new Rect(35,66,74,12));
                dc.PushClip(Body);dc.DrawImage(pose,Cell);dc.Pop();
                dc.PushTransform(new RotateTransform(tilt,74,74));
                dc.PushClip(Head);dc.DrawImage(pose,Cell);dc.Pop();
                if(time<.40)dc.DrawImage(hat,cap);
                dc.Pop();
            }
            else
            {
                dc.DrawImage(pose,Cell);
                if(time<.40)dc.DrawImage(hat,cap);
            }
            if(time<.40 || time>=1.39)return;

            // Release from the leftmost tilt. After release the hat flies independently
            // of the dog's gaze. The apex is reached 0.4 seconds later.
            double u=(time-.40)/.40;
            double x=FestivalArt.CrownX-12-16*u;
            double h=44*u*(2-u);
            double y=11-h;
            double fade=(time-.80)/.36;
            if(fade<1)
            {
                dc.PushTransform(new TranslateTransform(Math.Round(x),Math.Round(y)));
                dc.PushTransform(new RotateTransform(-10-15*u));
                var flying=new Rect(-54,-rise,cap.Width,cap.Height);
                if(fade>0)
                {
                    dc.PushClip(Scatter(flying,fade));
                    dc.PushOpacity(1-.75*Ease(fade));
                }
                dc.DrawImage(hat,flying);
                if(fade>0){dc.Pop();dc.Pop();}
                dc.Pop();dc.Pop();
            }
            for(int i=0;i<11;i++)
            {
                double age=(time-.73-.05*(i%5))/.46;
                double a=i*2.4;
                double radius=16+48*Ease(age);
                Star(dc,40+radius*Math.Cos(a),-44+radius*.58*Math.Sin(a)+18*age*age,
                    age,i%3==0?9:6,i%4==0?Coral:i%3==1?White:Gold);
            }
        }

        // A stable pattern of 2x2 pixel fragments disperses from the brim up.
        static Geometry Scatter(Rect cap,double t)
        {
            var mask=new GeometryGroup();
            var pattern=new Random(47);
            for(int y=0;y<13;y++)
            for(int x=0;x<18;x++)
            {
                double life=(12-y)*.028+pattern.NextDouble()*.66;
                if(t<life)mask.Children.Add(new RectangleGeometry(new Rect(cap.X+x*6,cap.Y+y*6,6,6)));
            }
            return mask;
        }

        static void Star(DrawingContext dc,double x,double y,double age,int size,Brush color)
        {
            if(age<=0 || age>=1)return;
            int r=(int)Math.Round(size*Math.Sin(Math.PI*age));
            if(r<1)return;
            x=Math.Round(x);y=Math.Round(y);
            dc.DrawRectangle(color,null,new Rect(x-1,y-r,3,2*r+1));
            dc.DrawRectangle(color,null,new Rect(x-r,y-1,2*r+1,3));
            if(r>=5)dc.DrawRectangle(color,null,new Rect(x-3,y-3,7,7));
            if(r>=3)dc.DrawRectangle(Light,null,new Rect(x-1,y-1,3,3));
        }
    }
}
