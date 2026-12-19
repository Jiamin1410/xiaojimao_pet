using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet
{
    // The shelf and the overhead reward use the same approved, ID-ordered sprites.
    internal sealed class TreasureIcon : FrameworkElement
    {
        static readonly BitmapSource[] frames=Load();
        static readonly string[] unknown={
            "...ssss...","..ss..ss..","..s....s..","......ss..",".....ss...",
            "....ss....","....ss....","..........","....ss...."
        };
        readonly int id;
        static BitmapSource[] Load()
        {
            var sheet=TravelArt.Read(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","expedition","treasures.png"));
            if(sheet.PixelWidth!=192 || sheet.PixelHeight!=144)
                throw new InvalidDataException(Lang.T("宝物图集应为 192×144 像素"));
            var items=new BitmapSource[Expedition.Names.Length];
            for(int i=0;i<items.Length;i++)
            {
                items[i]=i<11 ? (BitmapSource)new CroppedBitmap(sheet,new Int32Rect(i%4*48,i/4*48,48,48))
                    : new TravelSprite().Souvenir(i);
                items[i].Freeze();
            }
            return items;
        }
        internal static BitmapSource Frame(int id) { return frames[id]; }

        internal TreasureIcon(int id)
        {
            this.id=id;
            Width=Height=24;
            Margin=new Thickness(0,0,4,0);
            SnapsToDevicePixels=true;
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.NearestNeighbor);
            Opacity=id<0?0.38:1;
        }

        protected override void OnRender(DrawingContext dc)
        {
            if(id>=0) dc.DrawImage(Frame(id),new Rect(0,0,24,24));
            else for(int y=0;y<unknown.Length;y++)
                for(int x=0;x<unknown[y].Length;x++)
                    if(unknown[y][x]=='s') dc.DrawRectangle(Brushes.SlateGray,null,new Rect(2+x*2,3+y*2,2,2));
        }
    }

    internal sealed class TreasureReward : FrameworkElement
    {
        const double Rise=0.52, Burst=0.42;
        const int Center=44;
        static readonly Rect Target=new Rect(Center-24,Center-24,48,48);
        readonly RadialGradientBrush glow=new RadialGradientBrush(
            Color.FromArgb(165,255,237,140),Color.FromArgb(0,255,193,49));
        BitmapSource icon;
        double start, elapsed;
        bool collected;
        internal event Action Clicked;
        internal bool Active {get{return Visibility==Visibility.Visible;}}
        internal bool Fast {get{return Active && (collected || elapsed<Rise);}}

        internal TreasureReward()
        {
            Width=Height=Center*2;
            Visibility=Visibility.Collapsed;
            Cursor=Cursors.Hand;
            glow.Freeze();
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.NearestNeighbor);
        }

        internal void Present(int id,double now)
        {
            icon=TreasureIcon.Frame(id);
            ToolTip=Lang.T("点击收下「")+Expedition.Names[id]+Lang.T("」");
            collected=false;
            start=now;
            elapsed=0;
            IsHitTestVisible=true;
            Visibility=Visibility.Visible;
            InvalidateVisual();
        }

        internal void Collect(double now)
        {
            collected=true;
            start=now;
            elapsed=0;
            IsHitTestVisible=false;
            ToolTip=null;
            InvalidateVisual();
        }

        internal void Tick(double now)
        {
            elapsed=Math.Max(0,now-start);
            if(collected && elapsed>=Burst) Visibility=Visibility.Collapsed;
            else InvalidateVisual();
        }

        // Keep the click target steady while the sprite bobs. Glints are decorative.
        protected override HitTestResult HitTestCore(PointHitTestParameters p)
        {
            return !collected && Target.Contains(p.HitPoint)?new PointHitTestResult(this,p.HitPoint):null;
        }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            e.Handled=true;
            CaptureMouse();
        }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            if(!IsMouseCaptured) return;
            e.Handled=true;
            bool inside=Target.Contains(e.GetPosition(this));
            ReleaseMouseCapture();
            if(inside && !collected && Clicked!=null) Clicked();
        }

        static void Star(DrawingContext dc,double x,double y,double strength)
        {
            if(strength<0.08) return;
            double r=Math.Round(2+4*strength);
            x=Math.Round(x); y=Math.Round(y);
            dc.PushOpacity(strength);
            dc.DrawRectangle(Brushes.Goldenrod,null,new Rect(x-1,y-r,2,2*r));
            dc.DrawRectangle(Brushes.Gold,null,new Rect(x-r+1,y-1,2*r-2,2));
            dc.DrawRectangle(Brushes.LemonChiffon,null,new Rect(x-2,y-2,4,4));
            dc.Pop();
        }

        protected override void OnRender(DrawingContext dc)
        {
            if(icon==null) return;
            double t=Math.Min(1,elapsed/(collected?Burst:Rise));
            double pulse=Math.Sin(3.2*elapsed);
            double y=Center+Math.Round(collected?-9*t:16*Math.Pow(1-t,3)-3*pulse);
            double scale=collected?1+0.18*Math.Sin(Math.PI*t)-t*t:
                1+2.35*Math.Pow(t-1,3)+1.35*Math.Pow(t-1,2);
            double half=Math.Round(24*scale);
            dc.PushOpacity(collected?1-t:0.77+0.18*pulse);
            dc.DrawEllipse(glow,null,new Point(Center,y),34,34);
            dc.Pop();
            if(half>0) dc.DrawImage(icon,new Rect(Center-half,y-half,2*half,2*half));
            if(collected)
            {
                for(int i=0;i<8;i++)
                {
                    double angle=i*Math.PI/4, radius=18+22*(1-(1-t)*(1-t));
                    Star(dc,Center+radius*Math.Cos(angle),Center+radius*Math.Sin(angle),1-t*t);
                }
            }
            else
            {
                Star(dc,Center-32,y-6,t*(0.63+0.37*Math.Sin(5*elapsed)));
                Star(dc,Center+31,y+10,t*(0.61+0.39*Math.Sin(5*elapsed+2)));
                Star(dc,Center+22,y-23,t*(0.56+0.34*Math.Sin(5*elapsed+4)));
            }
        }
    }
}
