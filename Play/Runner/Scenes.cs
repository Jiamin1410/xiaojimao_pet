using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet.Catch
{
    internal sealed class RunSprite : DrawingVisual
    {
        int frame=int.MinValue;
        internal bool Change(int next)
        {
            if(next==frame)return false;
            frame=next;
            return true;
        }
    }

    internal sealed class RunLayers : ContainerVisual
    {
        internal readonly ContainerVisual Obstacles=new ContainerVisual();
        internal readonly RunSprite Ground=new RunSprite(), Flag=new RunSprite(), Shadow=new RunSprite(),
            Dust=new RunSprite(), Pet=new RunSprite(), Panel=new RunSprite(), Score=new RunSprite(),
            Keys=new RunSprite(), Sign=new RunSprite();
        internal RunLayers()
        {
            Children.Add(Ground); Children.Add(Obstacles); Children.Add(Flag);
            Children.Add(Shadow); Children.Add(Dust); Children.Add(Pet);
            Children.Add(Panel); Children.Add(Score); Children.Add(Keys); Children.Add(Sign);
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
        void Shade(double x,double floor,double width)
        {
            dc.PushOpacity(.34);
            Slice(Math.Round(x-width/2),floor-4,width,8,Cocoa,3);
            dc.Pop();
        }
        void Dust(double x,double y,double step,bool flip)
        {
            for(int i=0;i<5;i++)
            {
                double age=(step*.011+i*.2)%1;
                double k=Math.Round(5*(1-age))+1;
                double left=Math.Round(x+(flip?1:-1)*(39+age*57)),top=y-5-Math.Round(age*(10+i*3));
                dc.PushOpacity(.85*(1-age));
                Box(left-1,top-1,2*k+2,k+2,0x9C563B);
                Box(left,top,2*k,k,0xFFE29D);
                dc.Pop();
            }
        }
        void GrassTrack(RunSurface v,double progress)
        {
            double radius=v.Width*progress;
            double x=Math.Max(0,v.FlagX-radius),end=Math.Min(v.Width,v.FlagX+radius);
            double w=end-x, y=v.Floor;
            if(w<=0)return;
            Box(x,y,w,10,0x382535);
            Box(x,y+2,w,2,0xA6E45E);
            Box(x,y+4,w,2,0x59B25A);
            Box(x,y+6,w,2,0xAE7149);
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
        int ScoreDigits(int score)
        {
            int digits=5;
            for(int n=score/100000;n>0;n/=10)digits++;
            return digits;
        }
        void ScorePanel(RunSurface v,int digits)
        {
            Plate(v.HudLeft,v.HudY,70+digits*16,45,Paper);
            Label("得分",v.HudLeft+31,v.HudY+20,16,Cocoa);
        }
        void RunHud(RunSurface v)
        {
            int digits=ScoreDigits(v.Race.Score);
            ScorePanel(v,digits);
            Counter(v.Race.Score,digits,v.HudLeft+59,v.HudY+10);
            RunControls(v);
        }

        void Hurdle(Hazard kind,double x,double y,int wing)
        {
            if(kind==Hazard.Bird)
            {
                for(int i=0;i<3;i++)Box(x+34+i*5,y+i*8-8,12+(i%2)*8,3,0xCBEFFF);
                PaintSprite(Art.Flight[wing],x,y+30,2.5,true);
            }
            else
            {
                Shade(x,y,kind==Hazard.Pool?110:69);
                PaintSprite(TrailArt.Blocks[(int)kind],x,y+2,3);
            }
        }
        void Hurdles(RunSurface v,ContainerVisual obstacles=null)
        {
            var r=v.Race;
            double clock=r.Time+(r.Mode==RunMode.Ready?r.Age:0);
            int count=0;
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
                if(obstacles==null) { Hurdle(g.Kind,x,y,wing); continue; }
                // A moving obstacle only needs a new offset. Repaint its
                // local artwork when its kind or animation frame changes.
                if(count==obstacles.Children.Count)obstacles.Children.Add(new RunSprite());
                var sprite=(RunSprite)obstacles.Children[count++];
                sprite.Offset=new Vector(x,y);
                if(sprite.Change((int)g.Kind*4+wing))
                    using(dc=sprite.RenderOpen())Hurdle(g.Kind,0,0,wing);
            }
            if(obstacles!=null)
                while(obstacles.Children.Count>count)obstacles.Children.RemoveAt(obstacles.Children.Count-1);
        }


        BitmapSource crouch;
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
            if(layer.Ground.Change(0))using(dc=layer.Ground.RenderOpen())GrassTrack(v,1);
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
            int pose=ready ? -2 : r.Low ? -1 : walk.FrameIndex(r.WalkTime%walk.Duration);
            if(layer.Pet.Change(pose))
                using(dc=layer.Pet.RenderOpen())
                {
                    if(ready)Dog("Idle",0,r.X,v.Floor,DogSize,0);
                    else Walk(r.X,v.Floor,r.WalkTime,true,r.Low);
                }
            layer.Pet.Offset=new Vector(0,-lift);

            int digits=ScoreDigits(r.Score);
            if(layer.Panel.Change(digits))using(dc=layer.Panel.RenderOpen())ScorePanel(v,digits);
            if(layer.Score.Change(r.Score))
                using(dc=layer.Score.RenderOpen())Counter(r.Score,digits,v.HudLeft+59,v.HudY+10);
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
            Label("空格",x-36,y-2,14);
            Label(paused?"继续":"开跑",x+19,y-3,16);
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
            GrassTrack(v,Ease((u-.47)/.46));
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
            Label(r.Record?"跑出新纪录！":"本局得分",x,y-55,15,0xAC4E38);
            Label(r.Score.ToString(),x,y-22,31,Cocoa,true);
            bool note=!string.IsNullOrEmpty(SummaryNote);
            Label("最佳  "+r.Best,x,y+(note?6:13),15);
            if(note)Label(SummaryNote,x,y+29,12,0x77543B);
            Capsule(x-120,y+47,115,38,v.Hover==RunAction.Retry?0xFF9E6A:0xFFC081,15,false);
            Capsule(x+5,y+47,115,38,v.Hover==RunAction.Home?0xFFDF9B:0xF5EACF,15,false);
            Label("再跑一次",x-63,y+65,15); Label("结束",x+62,y+65,15);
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
            GrassTrack(v,1-Ease(u/.58));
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
                GrassTrack(view,1);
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
