using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet.Catch
{
    // Precompute opaque spans and skip empty areas when scrolling.
    internal sealed class Strip
    {
        struct Span
        {
            internal int Row,Start,End;
        }
        readonly Span[] spans;
        readonly int[] source;
        const int Tile=Vista.Width*Vista.Pixel;

        internal static int[] Read(BitmapSource src)
        {
            var data=new int[src.PixelWidth*src.PixelHeight];
            src.CopyPixels(data,src.PixelWidth*4,0);
            return data;
        }
        internal Strip(BitmapSource image)
        {
            int[] a=Read(image);
            var runs=new System.Collections.Generic.List<Span>();
            source=new int[a.Length*Vista.Pixel];
            for(int row=0;row<image.PixelHeight;row++)
            {
                int start=-1;
                for(int x=0;x<=Vista.Width;x++)
                {
                    int i=row*Vista.Width+x;
                    if(x==Vista.Width || a[i]==0)
                    {
                        if(start>=0)runs.Add(new Span {Row=row,Start=start*3,End=x*3});
                        start=-1;continue;
                    }
                    if(start<0)start=x;
                    int p=i*Vista.Pixel;
                    source[p]=source[p+1]=source[p+2]=a[i];
                }
            }
            spans=runs.ToArray();
        }
        internal void Paint(int[] frame,int width,int shift,int left,int right)
        {
            if(right<=left)return;
            int top=Panorama.Rows-source.Length/Tile;
            int first=left-(shift+left)%Tile;
            foreach(var span in spans)
            {
                int row=(top+span.Row)*width;
                for(int x=first;x+span.Start<right;x+=Tile)
                {
                    int lo=Math.Max(left,x+span.Start),hi=Math.Min(right,x+span.End);
                    if(hi>lo)Array.Copy(source,span.Row*Tile+lo-x,frame,row+lo,hi-lo);
                }
            }
        }
    }

    internal sealed class Panorama
    {
        internal const int Rows=108;
        const int Scale=Vista.Pixel;
        static readonly int[] NearFade=Ramp(144),FarFade=Ramp(228);
        static int[] Ramp(int span)
        {
            var weights=new int[span];
            for(int i=0;i<span;i++)weights[i]=i*256/span;
            return weights;
        }
        readonly int width;
        static readonly int[] Sun=Strip.Read(Vista.Sun());
        readonly int[] frame,blend;
        readonly WriteableBitmap surface;
        static readonly Duration NoWait=new Duration(TimeSpan.Zero);
        double lastScroll=double.NaN;

        internal Panorama(RunSurface v)
        {
            width=(int)Math.Ceiling(v.Width);
            frame=new int[width*Rows];blend=new int[frame.Length];
            surface=new WriteableBitmap(width,Rows,96,96,PixelFormats.Pbgra32,null);
        }

        // A bitmap normally catches clicks throughout its rectangle. Keep the
        // empty sky clear while allowing clicks on the visible scenery to jump.
        internal sealed class Layer : DrawingVisual
        {
            Panorama panorama;
            double top;
            internal void Attach(Panorama image,RunSurface v)
            {
                if(panorama==image)return;
                panorama=image;
                top=v.Floor-Rows*Scale;
                using(var dc=RenderOpen())image.Draw(dc,v);
            }
            protected override HitTestResult HitTestCore(PointHitTestParameters hit)
            {
                Point p=hit.HitPoint;
                if(panorama==null || p.X<0 || p.X>=panorama.width || p.Y<top || p.Y>=top+Rows*Scale)return null;
                int row=(int)((p.Y-top)/Scale);
                if((panorama.frame[row*panorama.width+(int)p.X]>>24)==0)return null;
                return new PointHitTestResult(this,p);
            }
        }

        // Interpolate premultiplied channels in pairs. 256 = entirely b.
        internal static int Mix(int a,int b,int weight)
        {
            const uint mask=0xff00ff;
            uint u=(uint)(256-weight),v=(uint)weight;
            uint rb=((uint)a&mask)*u+((uint)b&mask)*v;
            uint ag=(((uint)a>>8)&mask)*u+(((uint)b>>8)&mask)*v;
            return (int)(((rb>>8)&mask)|(ag&0xff00ff00));
        }

        static int Shift(RunSurface v,RouteSection section,bool near)
        {
            int tile=Vista.Width*Scale;
            double focus=section.Begin+.4*(section.End-section.Begin);
            double offset=near?v.Scroll*.239-Math.Min(v.Width,1920)*.06:
                (v.Scroll-focus)*.078+tile*.55-Math.Min(1950,v.Width)*.62;
            return (int)Math.Round((offset%tile+tile)%tile);
        }

        // Only the narrow moving seam needs both maps. Each side of it
        // draws once, with no viewport-sized WPF opacity masks or groups.
        void Plane(RunSurface v,RouteSection section,bool near,double t)
        {
            var a=World.Maps[(int)section.Here];
            int offset=Shift(v,section,near);
            Strip outgoing=near?a.Near:a.Far;
            if(t<=0){outgoing.Paint(frame,width,offset,0,width);return;}

            var b=World.Maps[(int)section.Next];
            Strip incoming=near?b.Near:b.Far;
            int nextOffset=Shift(v,World.Locate(section.End),near);
            int[] weights=near?NearFade:FarFade;
            int half=weights.Length/2;
            double fraction=near?Math.Max(0,(t-.075)/.925):Math.Min(1,t/.925);
            int center=(int)Math.Round(width+half-(width+half*2)*fraction);
            int left=Math.Max(0,center-half),right=Math.Min(width,center+half);
            int size=right-left;
            if(size>0)
                for(int row=left;row<frame.Length;row+=width)Array.Copy(frame,row,blend,row,size);
            outgoing.Paint(frame,width,offset,0,right);
            incoming.Paint(frame,width,nextOffset,right,width);
            if(size==0)return;
            incoming.Paint(blend,width,nextOffset,left,right);
            int first=left-center+half;
            for(int row=left;row<frame.Length;row+=width)
            {
                for(int j=0;j<size;j++)
                    frame[row+j]=Mix(frame[row+j],blend[row+j],weights[first+j]);
            }
        }

        void Sprite(int[] src,int size,int scale,int x,int y,int alpha)
        {
            if(alpha==0)return;
            for(int j=0;j<size;j++)
            {
                int row=y+j*scale/Scale;
                if(row<0 || row>=Rows)continue;
                for(int k=0;k<size;k++)
                {
                    int c=src[j*size+k];
                    if(c==0)continue;
                    int left=x+k*scale;
                    for(int d=left;d<left+scale;d++)
                    {
                        if(d<0 || d>=width)continue;
                        int p=row*width+d;
                        frame[p]=Mix(frame[p],c,alpha);
                    }
                }
            }
        }

        void Weather(RunSurface v,Zone zone,double t)
        {
            int[] sprite=World.Maps[(int)zone].Fleck;
            int count=zone==Zone.Snow?12:7;
            for(int i=0;i<count;i++)
            {
                double time=v.Race.Time,w=width+22;
                double u=(time*(.12+i%4*.021)+i*.381)%1;
                double drift=(i*.723*w+Math.Sin(time*2+i*7)*15-v.Scroll*(.11+i%4*.026))%w;
                int x=(int)Math.Round((drift+w)%w)-14;
                int y=Rows-84+(int)Math.Round(71*(zone==Zone.Crater?1-u:u));
                int alpha=(int)((i%2==0?220:146)*Math.Abs(1-2*t));
                Sprite(sprite,6,2,x,y,alpha);
            }
        }
        internal void Update(RunSurface v,RouteSection section)
        {
            if(lastScroll==v.Scroll)return;
            // The simulation, controls and hazards must never wait for the
            // previous panorama upload. If busy, draw the newest one next tick.
            if(v.Race.Mode==RunMode.Running && !double.IsNaN(lastScroll))
            {
                if(!surface.TryLock(NoWait))return;
            }
            else surface.Lock();
            try
            {
                int start=Compose(v,section);
                int stride=surface.BackBufferStride;
                if(stride==width*4)Marshal.Copy(frame,start*width,IntPtr.Add(surface.BackBuffer,start*stride),(Rows-start)*width);
                else for(int row=start;row<Rows;row++)
                    Marshal.Copy(frame,row*width,IntPtr.Add(surface.BackBuffer,row*stride),width);
                surface.AddDirtyRect(new Int32Rect(0,start,width,Rows-start));
                lastScroll=v.Scroll;
            }
            finally {surface.Unlock();}
        }
        int Compose(RunSurface v,RouteSection section)
        {
            Array.Clear(frame,0,frame.Length);
            // Keep the sun at the same screen position on both sides of a crossing.
            Sprite(Sun,28,Scale,(int)Math.Round(width*.536)-14*Scale,Rows-83-14,256);
            double t=section.Blend();
            Plane(v,section,false,t);
            Plane(v,section,true,t);
            Weather(v,t>.5?section.Next:section.Here,t);
            // Only the bottom 96 rows contain moving scenery.
            return double.IsNaN(lastScroll)?0:Rows-96;
        }
        internal void Draw(DrawingContext dc,RunSurface v)
        {
            dc.DrawImage(surface,new Rect(0,v.Floor-Rows*Scale,width,Rows*Scale));
        }
    }
}
