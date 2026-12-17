using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet
{
    internal sealed class SpriteRenderer : FrameworkElement
    {
        private const double CharacterScale = 0.63;
        private BitmapSource frame;
        private BitmapSource eyes;
        private readonly Dictionary<BitmapSource,byte[]> masks=new Dictionary<BitmapSource,byte[]>();
        private Rect bounds;
        private Rect eyeBounds;
        private double scale;
        private double headBottom;
        internal Rect StandingBounds { get; private set; }
        private bool mirrored;
        internal MealMotion Meal;
        internal bool WaitingForWake;

        // Transform the preview's coordinates using the same frame bounds as the pet.
        internal Point MealPoint(Point local)
        {
            return MealMotion.Origin+(local-bounds.TopLeft)*(MealMotion.Scale/scale);
        }

        public SpriteRenderer()
        {
            Width=192;
            Height=192;
            SnapsToDevicePixels=true;
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.NearestNeighbor);
        }

        public void Configure(AssetManager assets)
        {
            double width=Width*CharacterScale;
            scale=width/assets.Cell;
            // Keep the foot anchor fixed as animation frames change.
            bounds=new Rect(Width/2-assets.Anchor.X*scale,168-assets.Anchor.Y*scale,width,Height*CharacterScale);
            Int32Rect eyes=assets.BlinkBounds;
            eyeBounds=new Rect(bounds.X+eyes.X*scale,bounds.Y+eyes.Y*scale,eyes.Width*scale,eyes.Height*scale);
            headBottom=bounds.Y+(assets.Cell==144?76:56)*scale;

            BitmapSource idle=assets["Idle"].Frames[0];
            byte[] pixels=Mask(idle);
            int left=idle.PixelWidth, right=-1, top=idle.PixelHeight, bottom=-1;
            for(int y=0;y<idle.PixelHeight;y++)
            {
                for(int x=0;x<idle.PixelWidth;x++)
                {
                    if(pixels[(y*idle.PixelWidth+x)*4+3]<=48) continue;
                    left=Math.Min(left,x);
                    right=Math.Max(right,x);
                    top=Math.Min(top,y);
                    bottom=Math.Max(bottom,y);
                }
            }
            StandingBounds=right<0?bounds:new Rect(bounds.X+left*scale,bounds.Y+top*scale,
                (right-left+1)*scale,(bottom-top+1)*scale);
        }

        public void SetFrame(BitmapSource value, BitmapSource eyelids=null, bool mirror=false)
        {
            if(frame==value&&eyes==eyelids&&mirrored==mirror) return;
            frame=value;
            eyes=eyelids;
            mirrored=mirror;
            InvalidateVisual();
        }

        internal bool IsHead(Point point) { return point.Y<headBottom; }

        private byte[] Mask(BitmapSource source)
        {
            byte[] pixels;
            if(!masks.TryGetValue(source,out pixels))
            {
                FormatConvertedBitmap converted=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);
                int stride=source.PixelWidth*4;
                pixels=new byte[stride*source.PixelHeight];
                converted.CopyPixels(pixels,stride,0);
                masks[source]=pixels;
            }
            return pixels;
        }

        public bool OpaqueAt(Point point)
        {
            if(frame==null) return false;
            double left=mirrored?Width-bounds.Right:bounds.X;
            int x=(int)Math.Floor((point.X-left)/scale);
            int y=(int)Math.Floor((point.Y-bounds.Y)/scale);
            if(x<0||x>=frame.PixelWidth||y<0||y>=frame.PixelHeight) return false;
            if(mirrored) x=frame.PixelWidth-1-x;
            return Mask(frame)[(y*frame.PixelWidth+x)*4+3]>48;
        }

        protected override HitTestResult HitTestCore(PointHitTestParameters p)
        {
            return OpaqueAt(p.HitPoint)?new PointHitTestResult(this,p.HitPoint):null;
        }

        protected override void OnRender(DrawingContext drawing)
        {
            if(frame==null) return;
            bool active=Meal!=null && Meal.State!=Phase.Idle;
            bool pose=active && !WaitingForWake && (Meal.Attentive || Meal.Eating || Meal.State==Phase.Refused);
            if(pose) drawing.DrawImage(Meal.Pose,bounds);
            else
            {
                if(mirrored) drawing.PushTransform(new ScaleTransform(-1,1,Width/2,0));
                drawing.DrawImage(frame,bounds);
                if(eyes!=null) drawing.DrawImage(eyes,eyeBounds);
                if(mirrored) drawing.Pop();
            }
            if(active)
            {
                double zoom=scale/MealMotion.Scale;
                drawing.PushTransform(new TranslateTransform(bounds.X-MealMotion.Origin.X*zoom,bounds.Y-MealMotion.Origin.Y*zoom));
                drawing.PushTransform(new ScaleTransform(zoom,zoom));
                if(!WaitingForWake) MealEffects.Draw(drawing,Meal);
                Meal.DrawFood(drawing,44/zoom,48/zoom);
                drawing.Pop();drawing.Pop();
            }
        }

        public void Release() { frame=null; eyes=null; Meal=null; masks.Clear(); }
    }
}
