using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet.Catch
{
    internal sealed partial class Board
    {
        internal int[] PosePixels(double elapsed,bool low)
        {
            var visual=new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.NearestNeighbor);
            using(dc=visual.RenderOpen())Walk(DogSize/2,108,elapsed,true,low);
            dc=null;
            var target=new RenderTargetBitmap(DogSize,DogSize,96,96,PixelFormats.Pbgra32);
            target.Render(visual);
            var pixels=new int[DogSize*DogSize];
            target.CopyPixels(pixels,DogSize*4,0);
            return pixels;
        }
    }

    internal static class RunnerTests
    {
        internal static void Run(AssetManager assets)
        {
            Physics();
            Poses(assets);
            Integration(assets);
            Terrain(assets);
        }
        static Race Start(int seed,double width)
        {
            var r=new Race(new Random(seed));
            r.Prepare(width,width/2-106);
            for(int k=0;k<240 && r.Mode!=RunMode.Ready;k++)r.Tick();
            Tests.Check(r.Mode==RunMode.Ready && r.Distance==0,"wait at flag");
            r.Start();
            return r;
        }
        static double Peak(bool hold)
        {
            var r=Start(3,960);
            r.Jump();
            if(!hold)r.Release();
            double peak=0;
            for(int i=0;i<112;i++) { r.Tick();peak=Math.Max(peak,r.Height); }
            Tests.Check(r.Height==0 && r.Velocity==0,"feet settle");
            return peak;
        }
        static void Steer(Race r,double timing=.30,bool fullJump=false)
        {
            int i=r.Gates.FindIndex(a=>!a.Passed);
            var g=r.Gates[i];
            double lead=(g.At-r.Distance)/r.Speed;
            r.Duck(g.Kind==Hazard.Bird && lead<timing);
            if(!r.Down && lead<timing && r.Height==0)
            {
                r.Jump();
                // Use only the visible spacing: tap for a single, hold for a group.
                if(!fullJump && (i+1==r.Gates.Count || r.Gates[i+1].At-g.At>r.Speed*.4))r.Release();
            }
            if(r.Velocity<0)r.Release();
        }
        static void Physics()
        {
            double tap=Peak(false),high=Peak(true);
            Tests.Check(tap>70 && tap<112 && high>165 && high<178,"tap and hold arcs");
            var r=Start(2,960);
            r.Jump();
            for(int i=0;i<28;i++)r.Tick();
            r.Release();r.Jump();
            double vertical=r.Velocity;
            r.Tick();
            Tests.Check(r.Velocity<vertical,"no second jump in midair");
            r.Duck(true);
            for(int i=0;i<35;i++)r.Tick();
            Tests.Check(r.Height==0 && r.Low,"dive to slide");
            r.Duck(false);
            for(int i=0;i<360;i++)r.Tick();
            Tests.Check(r.Mode==RunMode.Results && r.Score==20 && r.Best==r.Score && r.Record,"miss and record");
            int best=r.Best;
            r.Start();
            Tests.Check(r.Score==0 && r.Height==0 && r.Best==best && r.Speed==Race.StartSpeed && !r.Record,"retry resets round only");
            r.Gates[0].At=0;
            r.Tick();
            Tests.Check(r.Mode==RunMode.Impact && r.Best==best && !r.Record,"lower score keeps best");
            foreach(Hazard h in Enum.GetValues(typeof(Hazard)))
            {
                r=Start(0,960);
                r.Gates[0].Kind=h;r.Gates[0].At=0;
                r.Tick();
                Tests.Check(r.Mode==RunMode.Impact,"hazard hits "+h);
                r=Start(0,960);
                r.Gates[0].Kind=h;r.Gates[0].At=0;
                if(h==Hazard.Bird)r.Duck(true);else r.Height=118;
                r.Tick();
                Tests.Check(r.Mode==RunMode.Running,"hazard avoided "+h);
            }
            r=Start(11,960);
            var crouched=Start(11,1920);
            var jumping=Start(11,960);
            crouched.Duck(true); jumping.Jump();
            for(int i=0;i<120;i++) { r.Tick(); crouched.Tick(); jumping.Tick(); }
            Tests.Check(r.Score==14 && r.Score==crouched.Score && r.Score==jumping.Score,"points depend only on distance");
            Tests.Check(Math.Abs(r.Speed-366)<1e-6 && Math.Abs(r.Distance-362)<1e-6,"continuous acceleration from start");
            double distance=r.Distance;
            r.Pause();
            for(int i=0;i<120;i++)r.Tick();
            Tests.Check(r.Distance==distance && r.Score==14 && r.Speed==jumping.Speed,"pause stops speed and scoring");
            var route=Start(17,330000).Gates;
            int pairs=0,lastPair=-1,switches=0,shortHops=0;
            for(int i=1;i<route.Count;i++)
            {
                var gate=route[i];
                var previous=route[i-1];
                double spacing=gate.At-previous.At;
                Tests.Check(spacing>gate.HalfWidth+previous.HalfWidth,"separate obstacle silhouettes");
                double speed=Race.SpeedAt(previous.At);
                double gap=spacing/speed;
                bool opening=previous.At<700*Race.UnitsPerPoint;
                if(gap<.4)
                {
                    Tests.Check(i>=6 && i-lastPair>=3 && gap<=(opening?.26:.34),"no triples or consecutive pairs");
                    Tests.Check(previous.Kind!=Hazard.Bird && gate.Kind!=Hazard.Bird,"no birds inside a pair");
                    pairs++; lastPair=i;
                }
                else if(previous.Kind==Hazard.Bird || gate.Kind==Hazard.Bird)
                {
                    Tests.Check(gap>=(opening?.999:.409),"room to switch between jump and duck");
                    if(gap<.55)switches++;
                }
                else
                {
                    Tests.Check(gap>=(opening?.879:.649),"enough time to land before another jump");
                    if(gap<.75)shortHops++;
                }
            }
            Tests.Check(pairs>0 && switches>0 && shortHops>0,"late routes require changing rhythm");
            Tests.Check(Math.Abs(Race.SpeedAt(7000*Race.UnitsPerPoint)-1287.35)<.01 &&
                Race.SpeedAt(9000*Race.UnitsPerPoint)>1400,"speed continues rising past 7000 points");
            int firstTen=0,lastTen=0,total=0,late=0,expert=0,fixedJumpLosses=0;
            for(int seed=0;seed<20;seed++)
            {
                r=Start(seed,960+seed*94);
                double lastSpeed=r.Speed;
                var jitter=new Random(seed+77);
                int interval=1+seed%4;
                double timing=.30;
                for(int i=0;i<120*300;i++)
                {
                    if(i%interval==0)Steer(r,timing);
                    int before=r.Cleared;
                    r.Tick();
                    if(r.Cleared!=before)timing=.27+.06*jitter.NextDouble();
                    if(r.Mode!=RunMode.Running || r.Speed<lastSpeed || r.Speed>Race.MaxSpeed ||
                        r.Speed-lastSpeed>Race.Acceleration*Race.Step+1e-6 || r.Gates.Count>16)
                        throw new Exception("unplayable route "+seed+" at "+r.Time+" s, gates="+r.Gates.Count+" mode="+r.Mode);
                    if(i==1199)firstTen+=r.Cleared;
                    if(i==9599)lastTen-=r.Cleared;
                    if(i==3599)Tests.Check(Math.Abs(r.Speed-598)<1e-6 && r.Score==573,"pace after 30 seconds "+seed);
                    if(i==10799)
                    {
                        lastTen+=r.Cleared; total+=r.Cleared;
                        Tests.Check(Math.Abs(r.Speed-971.2)<1e-5 && r.Score==2537,"90s pace "+seed);
                    }
                    if(i==189*120-1)late-=r.Cleared;
                    if(i==219*120-1)late+=r.Cleared;
                    if(i==270*120-1)expert-=r.Cleared;
                    lastSpeed=r.Speed;
                }
                expert+=r.Cleared;
                Tests.Check(r.Speed==Race.MaxSpeed && r.Score>13000,"five-minute route "+seed);
                r.Gates.Find(a=>!a.Passed).At=r.Distance;
                r.Height=r.Velocity=0;
                r.Duck(false);r.Tick();
                Tests.Check(r.Mode==RunMode.Impact && r.Best==r.Score,"collision at top speed "+seed);
                // Compare to a player reacting to birds but always doing a full jump.
                var fixedJump=Start(seed,960+seed*94);
                while(fixedJump.Mode==RunMode.Running && fixedJump.Score<7000)
                {
                    Steer(fixedJump,.30,true);
                    fixedJump.Tick();
                }
                if(fixedJump.Mode==RunMode.Impact)fixedJumpLosses++;
            }
            Tests.Check(firstTen==8*20 && lastTen>firstTen,"unchanged opening and denser late-game routes");
            Tests.Check(total>=90*20 && total<=110*20,"moderate opening 90 seconds");
            Console.WriteLine("Mean obstacles at 90s {0:F1}, per 10s at start/80s/7000 pts/end {1:F1}/{2:F1}/{3:F1}/{4:F1}, fixed jump losses {5}/20",
                total/20.0,firstTen/20.0,lastTen/20.0,late/60.0,expert/60.0,fixedJumpLosses);
            Tests.Check(late>lastTen*3.6 && fixedJumpLosses>=18,"late game rewards varying jump lengths");
        }
        static void Layout(RunSurface v)
        {
            v.Host.Measure(new Size(v.Width,v.Height));
            v.Host.Arrange(new Rect(0,0,v.Width,v.Height));
            v.Host.UpdateLayout();
        }
        static void Poses(AssetManager assets)
        {
            var b=new Board(assets,new Round(new Random(0),960,640));
            var walk=assets["Walk"];
            var times=new[]{.06,.16,.26,.36,.46,.56};
            for(int i=0;i<times.Length;i++)
            {
                var reference=new DrawingVisual();
                RenderOptions.SetBitmapScalingMode(reference,BitmapScalingMode.NearestNeighbor);
                using(var c=reference.RenderOpen())
                {
                    c.PushTransform(new ScaleTransform(-1,1,60,0));
                    c.DrawImage(walk.Frames[i],new Rect(0,0,120,120));
                    c.Pop();
                }
                var bitmap=new RenderTargetBitmap(120,120,96,96,PixelFormats.Pbgra32);
                bitmap.Render(reference);
                var pixels=new int[120*120];
                bitmap.CopyPixels(pixels,480,0);
                Tests.Check(SameRows(pixels,0,b.PosePixels(times[i],false),0,120),"exact right-facing walk frame "+i);
            }
            var r=Start(3,960);
            for(int i=0;i<20;i++)r.Tick();
            Tests.Check(r.WalkTime>r.Time*1.75 && r.WalkTime<r.Time*1.76,"speed up the approved walk");
            double takeoff=r.WalkTime;
            r.Jump();
            for(int i=0;i<96;i++)r.Tick();
            Tests.Check(r.Height>0 && r.WalkTime==takeoff,"keep both feet and pose fixed while airborne");
            for(int i=0;i<12;i++)r.Tick();
            Tests.Check(r.Height==0 && r.WalkTime>takeoff,"resume walk after landing");
            var standing=b.PosePixels(0,false);
            var low=b.PosePixels(0,true);
            Tests.Check(SameRows(low,0,b.PosePixels(.32,true),0,120),"single crouch pose");
            Tests.Check(SameRows(standing,10,low,25,54),"preserve head and face in crouch");
            Tests.Check(SameRows(standing,95,low,95,15),"keep original feet anchored");
            foreach(int x in new[]{17,99})
            {
                Tests.Check((low[89*120+x]>>24)!=0 && (low[89*120+x]&0xff0000)>0x900000,"fur inside paw "+x);
                Tests.Check((low[92*120+x]>>24)!=0 && (low[92*120+x]&0xff0000)<0x400000,"solid outline under paw "+x);
                // WPF can leave a fringe of partial coverage at the scaled edge.
                Tests.Check((uint)low[94*120+x]>>24<32 && (uint)low[95*120+x]>>24<8,"space below paw "+x);
            }
        }
        static bool SameRows(int[] a,int ay,int[] b,int by,int count)
        {
            for(int i=0;i<count*120;i++)if(a[ay*120+i]!=b[by*120+i])return false;
            return true;
        }
        static void Terrain(AssetManager assets)
        {
            var order=new[]{Zone.Grove,Zone.Maple,Zone.Snow,Zone.Dune,Zone.Crater};
            Tests.Check(World.Maps.Length==order.Length,"five runner terrains");
            for(int i=0;i<order.Length;i++)
            {
                double end=(i+1)*60;
                var middle=World.Locate(World.DistanceAt(end-5));
                Tests.Check(middle.Here==order[i] && middle.Next==order[(i+1)%order.Length] &&
                    Math.Abs(middle.Blend()-.5)<1e-8,"halfway through transition "+order[i]);
                Tests.Check(World.Locate(middle.End-.01).Here==middle.Here &&
                    World.Locate(middle.End).Here==middle.Next,"gate skin at terrain boundary "+order[i]);
                foreach(Hazard kind in Enum.GetValues(typeof(Hazard)))
                {
                    if(kind==Hazard.Bird)continue;
                    var original=TrailArt.Blocks[(int)kind];
                    var block=Obstacles.Blocks[i,(int)kind];
                    Tests.Check(block.IsFrozen && block.PixelWidth==original.PixelWidth &&
                        block.PixelHeight==original.PixelHeight,"obstacle dimensions "+order[i]+"/"+kind);
                }
                for(int wing=0;wing<4;wing++)Tests.Check(Obstacles.Fliers[i,wing].IsFrozen,"cached flying obstacle");
            }

            var random=new Random(10);
            var v=new RunSurface(assets,random,new Round(random,1440,500));
            v.Menu.Activate(Button.Play);v.Menu.Advance(.5);
            v.KeyDownGame(Key.Right);v.Menu.Advance(.3);v.KeyDownGame(Key.Enter);
            for(int i=0;i<=120;i++)v.Frame(i/60.0);
            Layout(v);
            var track=(RunLayers)VisualTreeHelper.GetChild(v,0);
            var pose=track.Pose;
            var digit=track.Score.Children[0];
            var r=v.Race;
            double now=2;
            v.KeyDownGame(Key.Space);v.KeyUpGame(Key.Space);v.Frame(now);
            var sky=new int[(int)v.Width];
            int crossings=0,blending=0;
            var last=Zone.Grove;
            for(int i=1;i<=361*60 && crossings<6;i++)
            {
                Steer(r);
                v.Frame(now+=1.0/60);
                if(r.Mode!=RunMode.Running)throw new Exception("terrain run interrupted at "+r.Time);
                var section=World.Locate(v.Scroll);
                if(section.Blend()>0)blending++;
                if(i%(5*60)==0)
                {
                    // The top of the sun stays clear of clouds and volcanic smoke.
                    var image=(ImageDrawing)track.Backdrop.Drawing.Children[0];
                    var source=(BitmapSource)image.ImageSource;
                    source.CopyPixels(new Int32Rect(0,13,sky.Length,1),sky,sky.Length*4,0);
                    Tests.Check(sky[0]==0 && sky[(int)Math.Round(v.Width*.536)]==unchecked((int)0xFFFFE67B),
                        "transparent sky with fixed sun in "+section.Here);
                }
                if(section.Here!=last)
                {
                    crossings++;
                    Tests.Check(section.Here==order[crossings%order.Length] &&
                        Math.Abs(r.Time-crossings*60)<.04,"60 seconds per terrain");
                    Tests.Check(Math.Abs(blending-600)<=1,"10 seconds per transition");
                    Tests.Check(track.Pose==pose && track.Score.Children[0]==digit &&
                        track.LastScore==r.Score && track.Obstacles.Children.Count<=12,"preserve runner layers");
                    Tests.Check(track.Ground.ContentBounds.Left==0 && track.Ground.ContentBounds.Right==v.Width &&
                        track.Ground.ContentBounds.Top==v.Floor,"continuous road at boundary");
                    blending=0;last=section.Here;
                }
                if(i==55*60)
                {
                    double frozen=v.Scroll;
                    v.Deactivate();v.Frame(now+=30);
                    Tests.Check(v.Scroll==frozen && !v.Live,"pause during transition");
                    v.KeyDownGame(Key.P);v.Frame(now);
                }
            }
            Tests.Check(crossings==6 && r.Speed==Race.MaxSpeed,"cycle at top speed");
            for(int i=0;i<360 && v.Live;i++)v.Frame(now+=1.0/60);
            int best=r.Best;
            v.KeyDownGame(Key.Space);
            Tests.Check(r.Mode==RunMode.Running && r.Best==best && best>0 && v.Scroll==0 &&
                World.Locate(v.Scroll).Here==Zone.Grove,"retry from first terrain with record");
        }
        static void Integration(AssetManager assets)
        {
            var random=new Random(8);
            var v=new RunSurface(assets,random,new Round(random,960,640));
            var r=v.Race;
            var m=v.Menu;
            Tests.Check(m.Games.Count==2 && m.Games.Selected.Name=="接住小鸡毛","catch first in picker");
            m.Activate(Button.Play); m.Advance(.5);
            m.KeyPress(Key.Right); m.Advance(.28);
            Tests.Check(m.Games.Selected.Name=="桌面跑酷","runner selected");
            m.Press(new Point(m.BarX,m.BarY+20));
            Tests.Check(v.Active && m.Visibility==Visibility.Collapsed,"swap on same host");
            double t=0;v.Frame(t);
            for(int i=0;i<130;i++)v.Frame(t+=1.0/60);
            Tests.Check(r.Mode==RunMode.Ready && r.Distance==0,"no automatic start");
            Layout(v);
            Tests.Check(VisualTreeHelper.HitTest(v.Host,new Point(400,15))==null,"transparent upper desktop");
            var track=(RunLayers)VisualTreeHelper.GetChild(v,0);
            var first=(RunSprite)track.Obstacles.Children[0];
            double firstX=first.Offset.X;
            Tests.Check(track.Ground.ContentBounds.Top==v.Floor && track.Ground.ContentBounds.Bottom==v.Height,
                "flat grass stays below feet");
            Tests.Check(VisualTreeHelper.HitTest(v.Host,new Point(400,v.Floor-315))==null &&
                VisualTreeHelper.HitTest(v.Host,new Point(400,v.Floor-2))!=null &&
                VisualTreeHelper.HitTest(v.Host,new Point(400,v.Floor+2))!=null,"clear sky above clickable terrain and track");
            var sign=new Point(r.X+62,v.Floor-157);
            Tests.Check(VisualTreeHelper.HitTest(v.Host,sign)!=null,"visible flag control");
            v.Press(sign);v.Frame(t);v.Frame(t+=.3);
            Tests.Check(r.Mode==RunMode.Running && r.Time<=4*Race.Step,"cap after stall");
            v.Press(new Point(v.Keys+21,v.HudY+20));
            v.Frame(t+=.02); v.Release();
            Tests.Check(r.Height>0 && !r.Held,"mouse jump");
            Tests.Check(v.IsArrangeValid && track.Obstacles.Children[0]==first && first.Offset.X<firstX,
                "move retained obstacle without invalidating layout");
            v.Deactivate();
            double paused=r.Distance;
            v.Frame(t+=30);
            Tests.Check(!v.Live && r.Distance==paused,"frozen inactive clock");
            v.KeyDownGame(Key.Space);v.Frame(t);
            Tests.Check(v.Live && r.Distance==paused,"resume without catching up");
            for(int i=0;i<220;i++)v.Frame(t+=1.0/60);
            Layout(v);
            Tests.Check(r.Mode==RunMode.Results && !v.Live,"stop rendering at result");
            Tests.Check(VisualTreeHelper.GetChildrenCount(v)==0,"release track at the end of a run");
            v.Press(new Point(v.CardX-63,v.Floor-149));
            Tests.Check(r.Mode==RunMode.Running && r.Score==0 && r.Best>0,"click retry");
            v.KeyDownGame(Key.Escape);v.Frame(t);
            for(int i=0;i<56;i++)v.Frame(t+=1.0/60);
            Tests.Check(!v.Active && m.Games.Open && m.Visibility==Visibility.Visible,"back to game picker");
            foreach(int hz in new[]{30,60,90,120,144,240})
            {
                random=new Random(4);
                var surface=new RunSurface(assets,random,new Round(random,960,640));
                surface.Menu.Activate(Button.Play); surface.Menu.Advance(.5);
                surface.KeyDownGame(Key.Right); surface.Menu.Advance(.28);
                surface.KeyDownGame(Key.Enter);
                for(int i=0;i<=2*hz;i++)surface.Frame((double)i/hz);
                surface.KeyDownGame(Key.Space);
                for(int i=0;i<=hz;i++)surface.Frame(2+(double)i/hz);
                Tests.Check(Math.Abs(surface.Race.Time-1)<1e-6 && Math.Abs(surface.Race.Distance-362)<.01 &&
                    surface.Race.Score==14,"refresh rate "+hz);
                if(hz>=60)
                {
                    double start=surface.Scroll;
                    surface.Frame(3+2.0/hz);
                    Tests.Check(surface.Scroll-start<1.31*surface.Race.Speed/hz,"limit one missed refresh "+hz);
                    for(int i=3;i<=20;i++)surface.Frame(3+(double)i/hz);
                    double elapsed=1+20.0/hz;
                    Tests.Check(Math.Abs(surface.Race.Time-elapsed)<Race.Step+1e-8,"recover elapsed time "+hz);
                    start=surface.Scroll;
                    surface.Frame(5);
                    Tests.Check(surface.Scroll-start<1.1*surface.Race.Speed/hz,"discard long stall "+hz);
                }
            }
        }
    }
}
