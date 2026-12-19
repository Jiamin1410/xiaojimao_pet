using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet.Catch
{
    internal class RunSprite : DrawingVisual
    {
        int frame=int.MinValue;
        internal bool Change(int next)
        {
            if(next==frame)return false;
            frame=next;
            return true;
        }
    }

    // The live counter and pose only change their image. Keep the drawing
    // commands attached to the same visual throughout the round.
    internal sealed class ImageSlot : DrawingVisual
    {
        readonly ImageDrawing image=new ImageDrawing();
        internal ImageSlot(Rect bounds)
        {
            image.Rect=bounds;
            using(var canvas=RenderOpen())canvas.DrawDrawing(image);
        }
        internal void Set(BitmapSource source)
        {
            if(image.ImageSource!=source)image.ImageSource=source;
        }
    }

    internal sealed class HurdleLayer : ContainerVisual
    {
        sealed class Slot : RunSprite
        {
            internal Gate Owner;
            internal bool Seen;
        }
        internal RunSprite For(Gate gate)
        {
            Slot free=null;
            for(int i=0;i<Children.Count;i++)
            {
                var slot=(Slot)Children[i];
                if(slot.Owner==gate){slot.Seen=true;return slot;}
                if(slot.Owner==null)free=slot;
            }
            if(free==null){free=new Slot();Children.Add(free);}
            free.Owner=gate;free.Seen=true;
            return free;
        }
        internal void Recycle()
        {
            for(int i=0;i<Children.Count;i++)
            {
                var slot=(Slot)Children[i];
                if(!slot.Seen && slot.Owner!=null)
                {
                    slot.Owner=null;
                    slot.Offset=new Vector(-160,0);
                }
                slot.Seen=false;
            }
        }
    }

    internal sealed class RunLayers : ContainerVisual
    {
        internal readonly HurdleLayer Obstacles=new HurdleLayer();
        internal readonly Panorama.Layer Backdrop=new Panorama.Layer();
        internal readonly RunSprite Badge=new RunSprite();
        internal readonly RunSprite Ground=new RunSprite(), Flag=new RunSprite(), Shadow=new RunSprite(),
            Dust=new RunSprite(), Panel=new RunSprite(),
            Keys=new RunSprite(), Sign=new RunSprite();
        internal readonly ContainerVisual Score=new ContainerVisual(),Pet=new ContainerVisual();
        internal ImageSlot Pose;
        internal ScaleTransform Flip;
        internal int LastScore=-1;
        internal RunLayers()
        {
            Children.Add(Backdrop); Children.Add(Ground); Children.Add(Obstacles); Children.Add(Flag);
            Children.Add(Shadow); Children.Add(Dust); Children.Add(Pet);
            Children.Add(Panel); Children.Add(Score); Children.Add(Badge); Children.Add(Keys); Children.Add(Sign);
        }
    }

    // The runner shares the pet's selector, typefaces and pixel drawing helpers.
    internal sealed partial class Board
    {
        const int Cocoa=0x432735, Paper=0xFFF9E8;

        void PaintSprite(BitmapSource bitmap,double x,double bottom,double scale,bool flip=false)
        {
            if(flip)dc.PushTransform(new ScaleTransform(-1,1,Math.Round(x),bottom));
            Picture(bitmap,x,bottom-bitmap.PixelHeight*scale,bitmap.PixelWidth*scale,bitmap.PixelHeight*scale);
            if(flip)dc.Pop();
        }
        // WPF can allocate a full render target for each PushOpacity group,
        // even when the only thing inside it is a few pixels of dust.
        static readonly Brush ShadeInk=ShadowBrush();
        static Brush ShadowBrush()
        {
            var b=new SolidColorBrush(Color.FromArgb(87,0x43,0x27,0x35));
            b.Freeze();return b;
        }
        void Shade(double x,double floor,double width)
        {
            double left=Math.Round(x-width/2);
            dc.DrawRectangle(ShadeInk,null,new Rect(left,floor-1,width,2));
            dc.DrawRectangle(ShadeInk,null,new Rect(left+3,floor-4,width-6,3));
            dc.DrawRectangle(ShadeInk,null,new Rect(left+3,floor+1,width-6,3));
        }
        static readonly BitmapSource[] Puffs=MakeDust();
        static BitmapSource[] MakeDust()
        {
            var tiles=new BitmapSource[65];
            for(int i=0;i<tiles.Length;i++)
            {
                int k=(int)Math.Round(5*i/64.0)+1,w=2*k+2,h=k+2;
                int alpha=(int)Math.Round(255*.85*i/64)<<24;
                int[] data=new int[w*h];
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                    data[y*w+x]=alpha|(x==0 || y==0 || x==w-1 || y==h-1?0x9C563B:0xFFE29D);
                tiles[i]=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,data,w*4);
                tiles[i].Freeze();
            }
            return tiles;
        }
        void Dust(double x,double y,double step,bool flip)
        {
            for(int i=0;i<5;i++)
            {
                double age=(step*.011+i*.2)%1;
                var puff=Puffs[(int)Math.Round((1-age)*64)];
                double left=Math.Round(x+(flip?1:-1)*(39+age*57)),top=y-5-Math.Round(age*(10+i*3));
                dc.DrawImage(puff,new Rect(left-1,top-1,puff.PixelWidth,puff.PixelHeight));
            }
        }
        void ArrowKey(double x,double y,bool down,double size)
        {
            dc.PushTransform(new TranslateTransform(x,y));
            dc.PushTransform(new ScaleTransform(size,down?-size:size));
            for(int i=0;i<5;i++)Box(-2-i*2,-10+i*2,4+4*i,3,Cocoa);
            Box(-3,0,6,11,Cocoa);
            dc.Pop();dc.Pop();
        }
        void RunControls(RunSurface v)
        {
            var r=v.Race;
            double y=v.HudY;
            for(int i=0;i<4;i++)
            {
                double x=v.Keys+i*58;
                bool lit=i==0?r.Held:i==1?r.Down:i==2?v.Hover==RunAction.Pause:v.Hover==RunAction.Home;
                double top=y+(lit?2:0);
                Plate(x,top,49,43,lit?0xFFD86B:Paper);
                if(i<2)ArrowKey(x+24,top+19,i==1,1.05);
                else if(i==2)
                {
                    if(r.Mode==RunMode.Ready || r.Mode==RunMode.Paused)
                        for(int k=0;k<6;k++)Box(x+18+k*3,top+9+k*2,3,23-k*4,0x30875B);
                    else { Box(x+15,top+10,7,20,Cocoa); Box(x+27,top+10,7,20,Cocoa); }
                }
                else for(int k=0;k<7;k++)
                {
                    Box(x+13+k*3,top+9+k*3,5,5,0xAD3D46);
                    Box(x+13+k*3,top+27-k*3,5,5,0xAD3D46);
                }
            }
        }
        void Counter(int value,int digits,double x,double y)
        {
            for(int i=digits-1;i>=0;i--)
            {
                Picture(TrailArt.Digits[value%10],x+i*16,y,14,21);
                value/=10;
            }
        }
        void LiveCounter(RunLayers layer,int value,int digits,double x,double y)
        {
            if(layer.LastScore==value)return;
            var slots=layer.Score.Children;
            bool resized=slots.Count!=digits;
            while(slots.Count>digits)slots.RemoveAt(slots.Count-1);
            while(slots.Count<digits)
                slots.Add(new ImageSlot(new Rect(Math.Round(x+slots.Count*16-7),Math.Round(y),14,21)));
            int prev=layer.LastScore;
            layer.LastScore=value;
            for(int i=digits-1;i>=0 && (resized || value!=prev);i--)
            {
                ((ImageSlot)slots[i]).Set(TrailArt.Digits[value%10]);
                value/=10;prev/=10;
            }
        }
        int ScoreDigits(int score)
        {
            int digits=5;
            for(int n=score/100000;n>0;n/=10)digits++;
            return digits;
        }
        void ScorePanel(RunSurface v,int digits)
        {
            Plate(v.HudLeft,v.HudY,70+digits*16,45,Paper);
            Label(Lang.T("得分"),v.HudLeft+31,v.HudY+20,16,Cocoa);
        }
        void RunHud(RunSurface v)
        {
            int digits=ScoreDigits(v.Race.Score);
            ScorePanel(v,digits);
            Counter(v.Race.Score,digits,v.HudLeft+59,v.HudY+10);
            RouteBadge(v,World.Locate(v.Scroll));
            RunControls(v);
        }

        void Hurdle(Zone zone,Hazard kind,double x,double y,int wing)
        {
            if(kind==Hazard.Bird)
            {
                for(int i=0;i<3;i++)Box(x+34+i*5,y+i*8-8,12+(i%2)*8,3,World.Maps[(int)zone].Gleam);
                PaintSprite(Obstacles.Fliers[(int)zone,wing],x,y+30,2.5,true);
            }
            else
            {
                Shade(x,y,kind==Hazard.Pool?110:69);
                PaintSprite(Obstacles.Blocks[(int)zone,(int)kind],x,y+2,3);
            }
        }
        void Hurdles(RunSurface v,HurdleLayer obstacles=null)
        {
            var r=v.Race;
            double clock=r.Time+(r.Mode==RunMode.Ready?r.Age:0);
            foreach(var g in r.Gates)
            {
                double x=Math.Round(r.X+g.At-v.Scroll);
                if(x>v.Width+70 || x< -70)continue;
                int wing=0;
                double y=v.Floor;
                if(g.Kind==Hazard.Bird)
                {
                    wing=(int)(clock*16)%6;
                    if(wing>3)wing=6-wing;
                    y=Math.Round(y-Race.BirdHeight+2*Math.Sin(clock*5));
                }
                // A gate belongs to its own stretch of road throughout its life.
                var zone=World.Locate(g.At).Here;
                if(obstacles==null) { Hurdle(zone,g.Kind,x,y,wing); continue; }
                // A moving obstacle only needs a new offset. Repaint its
                // local artwork when its kind or animation frame changes.
                var sprite=obstacles.For(g);
                sprite.Offset=new Vector(x,y);
                if(sprite.Change((int)zone*32+(int)g.Kind*4+wing))
                    using(dc=sprite.RenderOpen())Hurdle(zone,g.Kind,0,0,wing);
            }
            if(obstacles!=null)obstacles.Recycle();
        }


        BitmapSource crouch;
        internal void WarmUpRunner()
        {
            CrouchPose();
        }
        BitmapSource CrouchPose()
        {
            if(crouch!=null)return crouch;
            // Keep the Idle silhouette on the 144px grid. Leave the collar
            // intact and keep each step of both arm outlines below it.
            var idle=new FormatConvertedBitmap(assets["Idle"].Frames[0],PixelFormats.Pbgra32,null,0);
            int cell=assets.Cell;
            var pixels=new int[cell*cell];
            Action<int,int,int,int,int> strip=(x,w,src,dest,h)=>
                idle.CopyPixels(new Int32Rect(x,src,w,h),pixels,cell*4,dest*cell+x);
            strip(0,cell,0,18,83);   // Head and collar
            strip(0,cell,87,101,4);
            strip(0,cell,103,105,8);
            strip(0,cell,113,113,17); // Feet
            // Raise the shoulders alongside the collar, leaving a visible
            // waist between each paw and the foot directly underneath it.
            foreach(int x in new[]{0,103})
            {
                int w=x==0?32:cell-x;
                strip(x,w,78,95,2);
                strip(x,w,84,97,3);
                strip(x,w,89,100,3);
                strip(x,w,93,103,3);
                strip(x,w,97,106,3);
                strip(x,w,102,109,4);
            }
            crouch=BitmapSource.Create(cell,cell,96,96,idle.Format,null,pixels,cell*4);
            crouch.Freeze();
            return crouch;
        }
        void Walk(double x,double feet,double elapsed,bool right,bool low=false)
        {
            var clip=assets["Walk"];
            bool flip=right && clip.MirrorRight;
            if(flip)dc.PushTransform(new ScaleTransform(-1,1,Math.Round(x),0));
            if(low)Picture(CrouchPose(),x,feet-assets.Anchor.Y*DogSize/assets.Cell,DogSize,DogSize);
            else Dog("Walk",clip.FrameIndex(elapsed%clip.Duration),x,feet,DogSize,0);
            if(flip)dc.Pop();
        }
        // Keep the moving pieces independent on the transparent desktop.
        // The grass and controls usually stay untouched for the whole run.
        internal void UpdateTrack(RunSurface v,RunLayers layer)
        {
            var r=v.Race;
            bool ready=r.Mode==RunMode.Ready, paused=r.Mode==RunMode.Paused;
            UpdateWorld(v,layer);
            Hurdles(v,layer.Obstacles);

            double flagX=Math.Round(v.FlagX-v.Scroll);
            int flag=flagX< -60 ? -1 : (int)((ready?r.Age:r.Time)*9)%4;
            if(layer.Flag.Change(flag))
                using(dc=layer.Flag.RenderOpen())if(flag>=0)PaintSprite(TrailArt.Flag[flag],0,0,3);
            if(flag>=0)layer.Flag.Offset=new Vector(flagX,v.Floor+2);

            double lift=Math.Round(v.Lift);
            int shadeWidth=(int)Math.Round(65-lift*.22);
            if(layer.Shadow.Change(shadeWidth))
                using(dc=layer.Shadow.RenderOpen())Shade(r.X,v.Floor,shadeWidth);
            int dust=ready || r.Low || lift>0 ? -1 : (int)(v.Scroll/10);
            if(layer.Dust.Change(dust))
                using(dc=layer.Dust.RenderOpen())if(dust>=0)Dust(r.X,v.Floor,v.Scroll,false);
            var walk=assets["Walk"];
            if(layer.Pose==null)
            {
                layer.Pose=new ImageSlot(new Rect(Math.Round(r.X-DogSize/2),
                    Math.Round(v.Floor-assets.Anchor.Y*DogSize/assets.Cell),DogSize,DogSize));
                layer.Flip=new ScaleTransform(-1,1,Math.Round(r.X),0);layer.Flip.Freeze();
                layer.Pet.Children.Add(layer.Pose);
            }
            var flip=!ready && walk.MirrorRight?layer.Flip:null;
            if(layer.Pet.Transform!=flip)layer.Pet.Transform=flip;
            layer.Pose.Set(ready?assets["Idle"].Frames[0]:r.Low?crouch:walk.Frames[walk.FrameIndex(r.WalkTime%walk.Duration)]);
            layer.Pet.Offset=new Vector(0,-lift);

            int digits=ScoreDigits(r.Score);
            if(layer.Panel.Change(digits))using(dc=layer.Panel.RenderOpen())ScorePanel(v,digits);
            LiveCounter(layer,r.Score,digits,v.HudLeft+59,v.HudY+10);
            int controls=(int)v.Hover*8+(r.Held?1:0)+(r.Down?2:0)+(ready||paused?4:0);
            if(layer.Keys.Change(controls))using(dc=layer.Keys.RenderOpen())RunControls(v);
            if(layer.Sign.Change((int)r.Mode))
                using(dc=layer.Sign.RenderOpen())if(ready || paused)ReadySign(v,paused);
            layer.Sign.Offset=new Vector(0,ready?Math.Round(3*Math.Sin(r.Age*4)):0);
            dc=null;
        }
        void ReadySign(RunSurface v,bool paused)
        {
            double x=v.Race.X+62,y=v.Floor-157;
            Plate(x-75,y-23,150,46,Paper);
            Capsule(x-63,y-15,54,27,0xFFE19D,7,false);
            Label(Lang.T("空格"),x-36,y-2,14);
            Label(paused?Lang.T("继续"):Lang.T("开跑"),x+19,y-3,16);
            for(int j=0;j<4;j++)Box(x+46+j*3,y-10+j*2,3,15-4*j,0x3D9056);
        }
        void StartFlag(RunSurface v,double x,double baseY,double scale,double phase)
        {
            PaintSprite(TrailArt.Flag[(int)(phase*9)%4],x,baseY,scale);
        }
        void TrackBar(RunSurface v,double amount,bool lifting)
        {
            if(amount<=0)return;
            double scale=1/v.TrackScale;
            dc.PushTransform(new ScaleTransform(scale,scale));
            Bar(amount,lifting);
            dc.Pop();
        }
        void Deploy(RunSurface v)
        {
            var r=v.Race;
            double u=v.IntroProgress,drop=Ease((u-.06)/.55),run=Ease((u-.11)/.72);
            double scale=1/v.TrackScale;
            TrackBar(v,1-Ease((u-.03)/.24),true);
            Landscape(v,Ease((u-.38)/.52));
            double flagX=(BarX+ChoiceIconX)*scale*(1-drop)+v.FlagX*drop;
            double flagY=(BarY+32)*scale*(1-drop)+(v.Floor+2)*drop-62*Math.Sin(drop*Math.PI);
            StartFlag(v,flagX,flagY,.55*scale*(1-drop)+3*drop,r.Age);
            double x=v.ActorX;
            double bottom=game.Ground*scale*(1-run)+v.Floor*run;
            double size=scale*(1-run)+run;
            dc.PushTransform(new ScaleTransform(size,size,x,bottom));
            if(u<.12 || u>=.92)Dog("Idle",0,x,bottom,DogSize,0);
            else
            {
                bool right=r.X>r.Origin;
                Dust(x,bottom,r.Age*440,!right);
                Walk(x,bottom,r.Age*Race.WalkRate,right);
            }
            dc.Pop();
            if(u>.68)
            {
                dc.PushOpacity(Ease((u-.68)/.32)); Hurdles(v); RunHud(v); dc.Pop();
            }
        }
        void FinishCard(RunSurface v)
        {
            var r=v.Race;
            double p=Ease(r.Age/.24),x=v.CardX,y=v.Floor-216+12*(1-p);
            dc.PushOpacity(p);
            Capsule(x-134,y-76,268,174,Paper,19,true);
            Label(r.Record?Lang.T("跑出新纪录！"):Lang.T("本局得分"),x,y-55,15,0xAC4E38);
            Label(r.Score.ToString(),x,y-22,31,Cocoa,true);
            bool note=!string.IsNullOrEmpty(SummaryNote);
            Label(Lang.T("最佳  ")+r.Best,x,y+(note?6:13),15);
            if(note)Label(SummaryNote,x,y+29,12,0x77543B);
            Capsule(x-120,y+47,115,38,v.Hover==RunAction.Retry?0xFF9E6A:0xFFC081,15,false);
            Capsule(x+5,y+47,115,38,v.Hover==RunAction.Home?0xFFDF9B:0xF5EACF,15,false);
            Label(Lang.T("再跑一次"),x-63,y+65,15); Label(Lang.T("结束"),x+62,y+65,15);
            dc.Pop();
        }
        void Bump(RunSurface v)
        {
            var r=v.Race;
            double landed=r.Age-Math.Sqrt(2*r.Height/Race.Gravity);
            if(r.Mode==RunMode.Results)Dog("Pout",4,v.ActorX,v.Floor,DogSize,0);
            else if(v.Lift>0)Dog("Fall",assets["Fall"].FrameIndex(r.Age),v.ActorX,v.Floor-v.Lift,DogSize,0);
            else if(landed<.45)Dog("Land",assets["Land"].FrameIndex(landed),v.ActorX,v.Floor,DogSize,0);
            else Dog("Pout",assets["Pout"].FrameIndex(landed-.45),v.ActorX,v.Floor,DogSize,0);
            if(r.Mode==RunMode.Results)FinishCard(v);
        }
        void Fold(RunSurface v)
        {
            var r=v.Race;
            double u=Clamp(r.Age/.72),p=Ease(u/.86);
            Landscape(v,1-Ease(u/.58));
            double x=r.ReturnX+(r.Origin-r.ReturnX)*p;
            double bottom=game.Ground/v.TrackScale*p+(v.Floor-r.ReturnY)*(1-p);
            double size=1-p+p/v.TrackScale;
            dc.PushTransform(new ScaleTransform(size,size,x,bottom));
            if(p<1)Walk(x,bottom,r.Age*Race.WalkRate,r.Origin>r.ReturnX);
            else Dog("Idle",0,x,bottom,DogSize,0);
            dc.Pop();
            TrackBar(v,Ease((u-.73)/.27),false);
        }
        internal void DrawRace(DrawingContext context,RunSurface view)
        {
            var r=view.Race;
            dc=context;
            if(r.Mode==RunMode.Opening)Deploy(view);
            else if(r.Mode==RunMode.Closing)Fold(view);
            else
            {
                Landscape(view,1);
                if(r.Mode==RunMode.Impact && r.Age<.35)
                {
                    dc.PushOpacity(1-Ease(r.Age/.35));
                    Hurdles(view); RunHud(view);
                    if(view.FlagX-view.Scroll> -60)
                        StartFlag(view,view.FlagX-view.Scroll,view.Floor+2,3,r.Time);
                    dc.Pop();
                }
                Bump(view);
            }
            dc=null;
        }
    }
}
