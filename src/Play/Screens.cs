using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XiaoJiMaoDesktopPet.Combined;

namespace XiaoJiMaoDesktopPet.Catch
{
    internal sealed partial class Board
    {
        const int DogSize=120;
        static readonly BitmapSource[] Icons=Array.ConvertAll(ShortcutBar.Icons,id=>new Sign().Draw(id));
        static readonly Button[] Shortcuts={Button.Feed,Button.Play,Button.Travel,Button.Stats};

        static double Clamp(double t) { return Math.Max(0,Math.Min(1,t)); }
        static double Ease(double t) { t=Clamp(t); return t*t*(3-2*t); }
        void Capsule(double x,double y,double w,double h,int fill,double radius,bool border)
        {
            dc.DrawRoundedRectangle(ColorOf(fill),border ? new Pen(ColorOf(0xD4BC95),1) : null,
                new Rect(x,y,w,h),radius,radius);
        }

        static int Mix(int a,int b,double t)
        {
            int result=0;
            for(int k=0;k<=16;k+=8)
                result|=(int)Math.Round(((a>>k)&255)*(1-t)+((b>>k)&255)*t)<<k;
            return result;
        }
        static readonly Geometry Arrow=Geometry.Parse("M -5,-9 Q -5,-11 -3,-10 L 9,-2 Q 11,0 9,2 L -3,10 Q -5,11 -5,9 Z");
        static readonly Geometry Back=Geometry.Parse("M 5,-8 L -4,0 L 5,8");
        void Chevron(double x,double y,double scale)
        {
            dc.PushTransform(new TranslateTransform(x,y));
            dc.PushTransform(new ScaleTransform(scale,Math.Abs(scale)));
            dc.DrawGeometry(null,new Pen(ColorOf(0x694329),3.4) {
                LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round
            },Back);
            dc.Pop(); dc.Pop();
        }

        const double ChoiceIconX=-43;
        void GameName(GamePicker.Entry entry,double offset,bool lifting)
        {
            dc.PushTransform(new TranslateTransform(offset,0));
            if(!lifting)
            {
                double zoom=Math.Min(42.0/entry.Icon.PixelWidth,23.0/entry.Icon.PixelHeight);
                double h=entry.Icon.PixelHeight*zoom;
                dc.DrawImage(entry.Icon,new Rect(ChoiceIconX-entry.Icon.PixelWidth*zoom/2,-h/2,
                    entry.Icon.PixelWidth*zoom,h));
            }
            var text=TextRun(entry.Name,15,0x542F28,false);
            double scale=Math.Min(1,81/text.Width);
            dc.PushTransform(new TranslateTransform(22,0));
            dc.PushTransform(new ScaleTransform(scale,scale));
            dc.DrawText(text,new Point(-text.Width/2,-text.Height/2));
            dc.Pop(); dc.Pop(); dc.Pop();
        }

        void Choice(double y,double reveal,bool lifting)
        {
            dc.PushOpacity(reveal);
            dc.PushTransform(new TranslateTransform(0,y+7*(1-reveal)));
            bool multiple=Games.Count>1;
            if(multiple)
            {
                Chevron(-72,0,hover==Button.Previous ? .76 : .57);
                Chevron(72,0,hover==Button.Next ? -.76 : -.57);
            }
            dc.PushClip(new RectangleGeometry(new Rect(-65,-16,130,32)));
            double slide=Games.Slide;
            double x=140*Ease(Math.Abs(slide))*Math.Sign(slide);
            if(slide!=0) GameName(Games.Previous,x-140*Math.Sign(slide),false);
            GameName(Games.Selected,x,lifting);
            dc.Pop(); dc.Pop(); dc.Pop();
        }

        // Fold the suitcase into the expanding game selector. The final three
        // controls keep the picker's existing positions and hit targets.
        // y=48 is the lower edge of the original toolbar, anchored above the pet.
        void Bar(double amount,bool lifting)
        {
            if(amount<=0) return;
            double p=lifting ? 1 : Games.Progress;
            double t=Ease((p-.04)/.82);
            double press=Math.Sin(Math.PI*Clamp(p/.36));
            double settle=3.2*Math.Sin(Math.PI*Clamp((p-.49)/.51));
            double h=48+6*t+settle, y=48-h/2;
            double half=ShortcutBar.Width*.5*(1-t)+132*t+settle;
            double middle=ShortcutBar.Tile*(1-t)+164*t+2*settle;
            double gap=ShortcutBar.Gap*(1-t)+5*t;
            double old=1-Ease((p-.055)/.46), fresh=Ease((p-.29)/.54);
            double extra=ShortcutBar.Step*old;
            double side=half-ShortcutBar.Inset-gap-(middle+extra)/2;
            dc.PushOpacity(amount);
            dc.PushTransform(new TranslateTransform(BarX,BarY+12*(1-amount)));
            dc.PushTransform(new ScaleTransform(1-(lifting ? .40 : .16)*(1-amount),.84+.16*amount,0,48));
            dc.PushOpacity(.25);
            Capsule(-half,51-h,2*half,h,0x735244,22+t*4,false);
            dc.Pop();
            Capsule(-half,48-h,2*half,h,0xFFFDF7,22+4*t,true);
            for(int i=0;i<Shortcuts.Length;i++)
            {
                if(i==2 && old<=0)continue;
                double right=half-ShortcutBar.Inset-side/2;
                double x=i==0 ? -right : i==1 ? -extra/2 : i==2 ? middle/2+gap-ShortcutBar.Gap*old/2 : right;
                double w=i==1 ? middle : i==2 ? ShortcutBar.Tile*old : side;
                double cy=y+(i==1 ? 1.8*press : 0);
                double tileH=h-12-(i==1 ? 3*press : 0);
                bool active=hover==Shortcuts[i];
                bool focus=hover==(i==0 ? Button.Back : Button.Choose);
                int fill=Mix(active ? (i==1 ? 0xFFBDB1 : 0xFFDB95) : ShortcutBar.Fills[i],
                    i==0 ? 0xF8EED8 : i==1 ? 0xFFDCD2 : 0xFFB24D,t);
                if(i==1) fill=Mix(fill,0xFFA994,press*.62);
                if(focus) fill=Mix(fill,i==0 ? 0xFFDB95 : i==1 ? 0xFFCBBE : 0xFF9B35,.9*t);
                if(i==2) dc.PushOpacity(old);
                Capsule(x-w/2,cy-tileH/2,w,tileH,fill,14+5*t,false);
                if(i==2) dc.Pop();
                if(old>0)
                {
                    dc.PushOpacity(old);
                    dc.PushTransform(new TranslateTransform(x,cy-9*(1-old)));
                    dc.PushTransform(new ScaleTransform(.84+.16*old,.84+.16*old));
                    Picture(Icons[i],-17,-9,18,18);
                    Label(ShortcutBar.Names[i],10,-1,14,0x442F23);
                    dc.Pop(); dc.Pop(); dc.Pop();
                }
                if(fresh<=0 || i==2) continue;
                if(i==1) Choice(cy,fresh,lifting);
                else
                {
                    dc.PushOpacity(fresh);
                    dc.PushTransform(new TranslateTransform(x,cy));
                    double scale=.72+.28*fresh;
                    dc.PushTransform(new ScaleTransform(scale,scale));
                    if(i==0) Chevron(0,0,.9);
                    else dc.DrawGeometry(ColorOf(0x633421),null,Arrow);
                    dc.Pop(); dc.Pop(); dc.Pop();
                }
            }
            dc.Pop(); dc.Pop(); dc.Pop();
        }

        // The trampoline leaves the selector as a small icon, then unfolds at the dog's side.
        void Unpack(double age)
        {
            Bar(1-Ease((age-.04)/.225),true);
            double t=Ease((age-.065)/.485);
            double x=BarX+ChoiceIconX;
            x+=(game.Pad-x)*t*(2-t);
            double y=BarY+21;
            y+=(game.Ground-33-y)*t*t-17*Math.Sin(Math.PI*t);
            double w=42+(game.PadWidth-42)*t,h=15+51*t;
            dc.DrawImage(Art.Beds[0],new Rect(x-w/2,y-h/2,w,h));
        }

        void Trampoline(double x,double depth)
        {
            Picture(Art.Beds[(int)Math.Round(5*depth)],x,game.Ground-66,game.PadWidth,66);
        }
        void RevealBed(double progress,bool opening)
        {
            if(progress<=0) return;
            double u=Ease(progress);
            double lift=opening ? 22*Math.Sin(u*Math.PI) : 6*Math.Sin(u*Math.PI);
            double x=game.Pad-(opening ? game.Side*54*(1-u) : 0);
            dc.PushOpacity(Clamp(u*2));
            dc.PushTransform(new TranslateTransform(x,game.Ground-lift));
            dc.PushTransform(new ScaleTransform(.25+.75*u,.07+.93*u));
            Picture(Art.Beds[0],0,-66,game.PadWidth,66);
            dc.Pop(); dc.Pop(); dc.Pop();
        }

        void Opening()
        {
            bool waiting=game.Screen==Phase.Waiting;
            double a=waiting ? Round.Unfold+game.Age : game.Age;
            if(a<.55)
            {
                if(fromPicker) Unpack(a);
                else RevealBed((a-.12)/.43,true);
            }
            else
            {
                double tension=Clamp((a-.55)/.22);
                Trampoline(game.Pad,.68*Math.Sin(tension*Math.PI));
                if(tension<1)
                {
                    dc.PushOpacity(Math.Sin(Math.PI*tension));
                    for(int side=-1;side<=1;side+=2)
                        Spark(game.Pad+side*(game.PadWidth/2+12*tension),game.Surface-26*tension,2.5,Gold);
                    dc.Pop();
                }
            }
            if(a<.15) Dog("Idle",0,game.StartX,game.Ground,DogSize,0);
            else if(a<.66) Dog("Jump",assets["Jump"].FrameIndex(a-.05),game.StartX,game.Ground,DogSize,0);
            else
            {
                Dog("Expect",3+(int)(2*a)%2,game.StartX,game.Ground,DogSize,0);
                if(waiting)
                {
                    double y=game.Ground-97+4*Math.Sin(game.Age*5);
                    dc.PushOpacity(Ease(game.Age/.18));
                    for(int j=0;j<5;j++)
                    {
                        Box(game.Pad-13+j*2,y+j*3,26-j*4,3,Ink);
                        if(j<4) Box(game.Pad-10+j*2,y+1+j*3,20-j*4,3,Gold);
                    }
                    dc.Pop();
                }
            }
        }
        void ReturnToPet()
        {
            double a=game.Age;
            if(fromPicker && game.CancelAge>=0 && game.CancelAge<.55)
            {
                dc.PushOpacity(1-Ease(a/.21));
                Unpack(game.CancelAge);
                dc.Pop();
            }
            else RevealBed(game.BedExtent*(1-Ease(a/.34)),false);
            if(a<game.ReturnDuration)
                Dog("Idle",0,game.X,game.Y,DogSize,game.Angle);
            else if(game.ReturnDuration>0)
                Dog("Land",assets["Land"].FrameIndex(a-game.ReturnDuration),game.StartX,game.Ground,DogSize,0);
            else Dog("Idle",0,game.StartX,game.Ground,DogSize,0);
            if(game.ShowHud>0) SlideHud(game.ShowHud*(1-Ease(a/.16)));
            if(!game.ShowResults)
                Bar(Ease((a-Math.Max(.21,game.ReturnDuration))/.23),false);
        }

        void Summary()
        {
            double t=Ease(game.Age/.22);
            dc.PushOpacity(t);
            dc.PushTransform(new TranslateTransform(BarX,BarY+10*(1-t)));
            if(string.IsNullOrEmpty(SummaryNote)) Capsule(-121,-46,242,94,0xFFFDF7,18,true);
            else
            {
                Capsule(-132,-91,264,139,0xFFFDF7,18,true);
                Label((game.NewBest ? Lang.T("新纪录  ") : Lang.T("最高分  "))+game.Best,0,-72,14,0xAD5433);
                Label(SummaryNote,0,-46,12,0x77543B);
            }
            Label(game.Score+Lang.T(" 分    接住 ")+game.Catches+Lang.T(" 次    ")+game.Longest+Lang.T(" 连击"),0,-19,15,0x442F23);
            Capsule(-109,4,105,35,hover==Button.Play ? 0xFFBEAB : 0xFFE2DC,14,false);
            Capsule(4,4,105,35,hover==Button.Home ? 0xFFE19F : 0xF7EFD9,14,false);
            Label(Lang.T("再玩一次"),-56,21,14,0x442F23); Label(Lang.T("结束"),56,21,14,0x442F23);
            dc.Pop(); dc.Pop();
        }
        void Lobby()
        {
            if(game.Screen==Phase.Opening || game.Screen==Phase.Waiting) { Opening(); return; }
            if(game.Screen==Phase.Returning) { ReturnToPet(); return; }
            string clip=clock<reactionUntil ? reaction : "Idle";
            var motion=assets[clip];
            int index=motion.FrameIndex(clip!="Idle" ? motion.Duration+clock-reactionUntil : clock%motion.Duration);
            Dog(clip,index,game.StartX,game.Ground,DogSize,0);
            if(game.Screen==Phase.Results) { Summary(); return; }
            Bar(bar,false);
            if(clock<statsUntil)
            {
                Capsule(BarX-83,BarY-40,166,33,0xFFFDF7,14,true);
                Label(Lang.T("蹦床最高分   ")+game.Best,BarX,BarY-24,14,0x442F23);
            }
        }
        void EffectMeter(int icon,double left,double total,ref double x)
        {
            if(left<=0) return;
            Slice(x,69,86,32,Slate,6);
            Picture(Art.Items[icon],x+19,icon==3 ? 80 : 73,icon==3 ? 30 : 24,icon==3 ? 10 : 24);
            Box(x+37,82,41,6,0x876477); Box(x+37,82,41*left/total,6,Gold);
            x+=92;
        }
        // The score strip is unchanged for most frames. Keep the moving
        // power-up meters independent of text, button and heart layout.
        double hudMid;
        int hudScore,hudSeconds,hudHearts,hudChain;
        bool hudPaused;
        Button hudHover;

        void UpdateScoreStrip()
        {
            bool paused=game.Screen==Phase.Paused;
            if(layersActive && hudMid==Mid && hudScore==game.Score && hudSeconds==game.Seconds &&
                hudHearts==game.Hearts && hudChain==game.Chain && hudPaused==paused && hudHover==hover)
                return;
            hudMid=Mid; hudScore=game.Score; hudSeconds=game.Seconds;
            hudHearts=game.Hearts; hudChain=game.Chain; hudPaused=paused; hudHover=hover;
            using(dc=strip.RenderOpen()) DrawScoreStrip();
        }

        void DrawScoreStrip()
        {
            dc.PushTransform(new TranslateTransform(26,0));
            Plate(Mid-249,12,339,45);
            Picture(Art.Items[0],Mid-223,18,32,32);
            Label(game.Score.ToString("D5"),Mid-166,34,25,Ink,true);
            Box(Mid-119,21,2,24,0xEBBD91);
            Label("00:"+game.Seconds.ToString("D2"),Mid-68,34,26,game.Seconds<=10 ? 0xD33A49 : Ink,true);
            Box(Mid-16,21,2,24,0xEBBD91);
            for(int i=0;i<Round.MaxHearts;i++)
                Picture(i<game.Hearts ? Art.Items[4] : Art.Empty,Mid+18+i*40,18,32,30);
            dc.Pop();
            Tool(PauseBox,game.Screen==Phase.Paused ? Button.Resume : Button.Pause);
            Tool(ExitBox,Button.Home);
            if(game.Chain>=2) Big(game.Chain+Lang.T(" 连击"),Mid+170,84,23,Gold);
        }

        void SlideHud(double t)
        {
            if(t<=0) return;
            if(t<1)
            {
                dc.PushOpacity(t);
                dc.PushTransform(new TranslateTransform(0,-65*(1-t)));
            }
            // During the return animation the game layers have been cleared.
            if(game.Screen==Phase.Returning) DrawScoreStrip();
            double x=Mid-249;
            EffectMeter(1,game.Double,6,ref x); EffectMeter(2,game.Slow,5,ref x); EffectMeter(3,game.Wide,7,ref x);
            if(t<1) { dc.Pop(); dc.Pop(); }
        }

        void Player()
        {
            Point feet=DisplayFeet;
            double x=feet.X,y=feet.Y;
            if(game.Rest>0)
            {
                double dt=.62-game.Rest;
                if(dt<.31) Dog("Land",assets["Land"].FrameIndex(dt),x,y,DogSize,0);
                else Dog("Pout",4,x,y,DogSize,0);
            }
            else if(game.Mounting)
            {
                if(game.Ready>Round.HopTime) Dog("Land",1,x,y,DogSize,0);
                else Dog("Jump",game.Ready<.13 ? 2 : 4,x,y,DogSize,0);
            }
            else if(game.Contact>0)
                Dog("Land",game.Compression>.55 ? 1 : 0,x,y+11*game.Compression,DogSize,0);
            else
                Dog("Idle",0,x,y,DogSize,DisplayAngle);
        }

        void DrawBird(Bluebird bird)
        {
            bool bumped=bird.SinceHit>=0 && bird.SinceHit<.21;
            int beat=(int)(bird.Age*18)%6;
            int wing=beat>3 ? 6-beat : beat;
            dc.PushTransform(new ScaleTransform(bird.Direction,1,bird.X,bird.Y));
            dc.PushTransform(new RotateTransform(bumped ? -24 : 4*Math.Sin(bird.Age*4.5),bird.X,bird.Y));
            Picture(bumped ? Art.Surprised : Art.Flight[wing],bird.X,bird.Y-36,84,72);
            dc.Pop(); dc.Pop();
            if(bird.SinceHit<0 || bird.SinceHit>=.34) return;
            double t=bird.SinceHit/.34;
            dc.PushOpacity(1-t*t);
            for(int i=0;i<7;i++)
            {
                double a=i*Math.PI*2/7, r=14+48*(2*t-t*t);
                double x=bird.HitX+r*Math.Cos(a),y=bird.HitY+r*Math.Sin(a);
                Spark(x,y,3*(1-t)+1,Ink);
                Spark(x,y,3*(1-t),i%2==0 ? Gold : 0x70DFFF);
            }
            dc.Pop();
        }

        void DrawPickups()
        {
            foreach(var p in game.Items)
            {
                double y=p.Y+Math.Sin(clock*3+p.X)*4;
                if(p.Life<1) dc.PushOpacity(.62+.35*Math.Cos(p.Life*19));
                bool bed=p.Kind==Prize.Trampoline;
                Spark(p.X-23,y+13,1.75+Math.Sin(clock*5+p.X),White);
                Spark(p.X+18,y-19,1.65+Math.Cos(clock*4+p.Y),White);
                Picture(Art.Items[(int)p.Kind],p.X,y-(bed ? 12 : 21),bed ? 74 : 42,bed ? 25 : 42);
                if(p.Life<1) dc.Pop();
            }
        }

        void DrawEffects(double reveal)
        {
            if(game.Bird!=null) DrawBird(game.Bird);
            foreach(var p in game.Pops)
            {
                dc.PushOpacity(Math.Min(1,(.72-p.Age)*4));
                Big(p.Text,Math.Max(69,Math.Min(Width-69,p.X)),Math.Max(118,p.Y-32-p.Age*62),
                    p.Text[0]=='+' ? 27 : 21,p.Miss ? 0xFFABB1 : 0xFFEA67);
                dc.Pop();
            }
            SlideHud(reveal);
        }

        double lastPad,lastPadWidth,lastCompression;
        bool hadEffects;
        void Running()
        {
            double reveal=game.Screen==Phase.Paused ? 1 : Ease(game.Elapsed/.22);
            using(dc=pickups.RenderOpen()) DrawPickups();
            if(!layersActive || lastPad!=game.Pad || lastPadWidth!=game.PadWidth || lastCompression!=game.Compression)
            {
                lastPad=game.Pad; lastPadWidth=game.PadWidth; lastCompression=game.Compression;
                using(dc=trampoline.RenderOpen()) Trampoline(lastPad,lastCompression);
            }
            using(dc=player.RenderOpen()) Player();
            bool showEffects=game.Bird!=null || game.Pops.Count>0 || game.Wide>0 || game.Double>0 || game.Slow>0;
            if(showEffects || hadEffects)
            {
                using(dc=effects.RenderOpen()) DrawEffects(reveal);
                hadEffects=showEffects;
            }
            if(strip.Opacity!=reveal)
            {
                strip.Opacity=reveal;
                strip.Offset=new Vector(0,-65*(1-reveal));
            }
            UpdateScoreStrip();
            layersActive=true;
            dc=null;
        }
    }
}
