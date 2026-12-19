using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Controls;
using Forms=System.Windows.Forms;
namespace XiaoJiMaoDesktopPet
{
    internal sealed class PetController : IDisposable
    {
        private const double FallGravity = 1000;
        private readonly Window window;
        private readonly SpriteRenderer renderer;
        private readonly AssetManager assets;
        private readonly PetAttributes attributes;
        private readonly double contentWidth;
        private readonly double contentHeight;
        private readonly double anchorX;
        private readonly TranslateTransform position=new TranslateTransform();
        private Rect workArea = Rect.Empty;
        private double logicalLeft, logicalTop;
        private Point dragPosition;
        private double dpiX = 1, dpiY = 1;
        private readonly Stopwatch clock=Stopwatch.StartNew();
        private double previous,nearIn;
        private double fallStartTop, fallElapsed;
        private bool wasNear;
        private Point pointerOrigin;
        private double still;
        public bool SpeechBusy;
        public event Action PlayAccepted;
        private Point lastCursor;
        public readonly AnimationController Animation;
        public readonly PetBehaviorController Behavior;
        public readonly MouseInteractionController Mouse=new MouseInteractionController();
        public event Action<string> Reaction;
        public Rect StandingBounds { get; private set; }
        public bool CursorNearPet { get; private set; }
        public bool UiEngaged;
        public double Time {get{return clock.Elapsed.TotalSeconds;}}
        public bool IsFalling {get{return Behavior.State==PetMode.Falling;}}
        // Use the visible body rather than the transparent margins of the animation canvas.
        private double MinX {get{return workArea.Left-StandingBounds.Left+6;}}
        private double MaxX {get{return Math.Max(MinX,workArea.Right-StandingBounds.Right-6);}}
        private double Floor { get { return workArea.Bottom - contentHeight; } }
        public bool NeedsFastTick {get{return renderer.ChangingHat||Mouse.Current!=Gesture.None||Behavior.Locomotion||
            Animation.BlinkDue||(!Animation.Looping&&!Animation.Finished);}}
        public PetController(Window window, Canvas content, SpriteRenderer renderer, Vector spriteOffset,
            PetAttributes attributes, double taskbarGap)
        {
            this.window=window;this.renderer=renderer;this.attributes=attributes;
            contentWidth = content.Width;
            content.RenderTransform=position;logicalLeft=window.Left;
            assets=new AssetManager(AppDomain.CurrentDomain.BaseDirectory);Animation=new AnimationController(assets);
            renderer.Configure(assets);
            anchorX=spriteOffset.X+renderer.Width/2;
            Rect standingBounds = renderer.StandingBounds;
            standingBounds.Offset(spriteOffset);
            StandingBounds = standingBounds;
            contentHeight = Math.Ceiling(standingBounds.Bottom) + taskbarGap;
            content.Height = window.Height = contentHeight;
            Behavior=new PetBehaviorController(attributes,Environment.TickCount);
            Behavior.AnimationDuration=delegate(string name){AnimationClip clip=assets[name];return clip.Loop?0:clip.Duration;};
            Behavior.AnimationRequested+=delegate(string name,int priority,bool force){Animation.Play(name,priority,null,force);};
            Mouse.DragStarted += delegate
            {
                dragPosition = new Point(logicalLeft, logicalTop);
                Behavior.BeginDrag();
                UpdateSprite();
            };
            Mouse.DragDelta += delegate(Point delta)
            {
                if (delta.X == 0 && delta.Y == 0) return;
                dragPosition.Offset(delta.X, delta.Y);
                logicalLeft = dragPosition.X;
                logicalTop = dragPosition.Y;
                ClampPosition();
                PresentPosition();
            };
            Mouse.DragEnded += BeginFall;
            Behavior.Speech+=delegate(string message){if(Reaction!=null)Reaction(message);};
            Mouse.Stroked+=delegate{Touch(false,true);};
            Mouse.Clicked+=delegate(bool annoyed){
                if(!annoyed && Behavior.Request==Invitation.Play && PlayAccepted!=null)
                    PlayAccepted();
                else Touch(annoyed,false);
            };
            renderer.SetFrame(Animation.Frame);
        }
        private void Touch(bool annoyed,bool stroke)
        {
            string response=Behavior.Touch(annoyed,DateTime.UtcNow);
            if(!annoyed && !attributes.Personality.Upset(DateTime.UtcNow))
                attributes.Affection=PetAttributes.Clamp(attributes.Affection+(stroke?0.3:0.5));
            if(Reaction!=null) Reaction(response??PettingMessage());
        }
        private string PettingMessage()
        {
            var festival=attributes.Personality.Today;
            if(festival!=null) return festival.Reply(attributes.Personality.Pets);
            if(attributes.Personality.Pets%12==0 && attributes.Trip.Last>=0 &&
                attributes.Trip.Counts[attributes.Trip.Last]>0 && !attributes.Trip.HasGift)
                return Lang.T("还记得我带回来的「")+Expedition.Names[attributes.Trip.Last]+Lang.T("」吗？");
            switch (attributes.Bond)
            {
                case BondStage.Trusted: return Lang.T("再摸一会儿嘛，我喜欢跟你待在一起 ♡");
                case BondStage.Close: return Lang.T("被你摸摸头，好舒服呀 ♡");
                case BondStage.Familiar: return Lang.T("你又来摸摸我啦～");
                default: return Lang.T("可以轻轻摸一下哦……");
            }
        }
        public Rect Area()
        {
            Forms.Screen screen=Forms.Screen.FromHandle(new WindowInteropHelper(window).Handle);
            System.Drawing.Rectangle r=screen.WorkingArea;
            PresentationSource source=PresentationSource.FromVisual(window);
            Matrix transform=source==null?Matrix.Identity:source.CompositionTarget.TransformFromDevice;
            Point tl=transform.Transform(new Point(r.Left,r.Top)),br=transform.Transform(new Point(r.Right,r.Bottom));
            return new Rect(tl,br);
        }
        private void ClampPosition()
        {
            logicalLeft = Math.Max(MinX, Math.Min(MaxX, logicalLeft));
            double ceiling = Math.Min(workArea.Top - StandingBounds.Top + renderer.DecorationRise, Floor);
            logicalTop = Math.Max(ceiling, Math.Min(Floor, logicalTop));
        }
        private void PresentPosition()
        {
            double x = Math.Round((logicalLeft - window.Left) * dpiX) / dpiX;
            double y = Math.Round((logicalTop - window.Top) * dpiY) / dpiY;
            if (position.X != x) position.X = x;
            if (position.Y != y) position.Y = y;
            attributes.Left = logicalLeft;
            attributes.Top = logicalTop;
        }
        public void ToGround()
        {
            RefreshViewport();
            logicalTop = Floor;
            PresentPosition();
            if (IsFalling)
            {
                Behavior.Land();
                UpdateSprite();
            }
        }
        public void RestorePosition()
        {
            RefreshViewport();
            ClampPosition();
            PresentPosition();
        }
        // Move only the visual while travelling. The saved position stays at home.
        public double DistanceToExit(out bool left)
        {
            RefreshViewport();
            double west=logicalLeft+contentWidth-workArea.Left;
            double east=workArea.Right-logicalLeft;
            left=west<=east;
            return Math.Min(west,east);
        }
        public void TravelOffset(double offset)
        {
            position.X=Math.Round((logicalLeft-window.Left+offset)*dpiX)/dpiX;
        }
        private void RefreshViewport()
        {
            Rect area = Area();
            PresentationSource source = PresentationSource.FromVisual(window);
            Matrix transform = source == null ? Matrix.Identity : source.CompositionTarget.TransformToDevice;
            if (area == workArea && dpiX == transform.M11 && dpiY == transform.M22) return;

            // Keep the layered window fixed while the pet moves anywhere in the work area.
            workArea = area;
            dpiX = transform.M11;
            dpiY = transform.M22;
            window.Left = area.Left;
            window.Top = area.Top;
            window.Width = area.Width;
            window.Height = area.Height;
            ClampPosition();
        }
        private void BeginFall()
        {
            if (logicalTop >= Floor)
            {
                Behavior.Land();
                UpdateSprite();
                return;
            }

            fallStartTop = logicalTop;
            fallElapsed = 0;
            Behavior.BeginFall();
            UpdateSprite();
        }
        public void TickFall(double seconds)
        {
            if (!IsFalling) return;
            fallElapsed += seconds;
            logicalTop = fallStartTop + 0.5 * FallGravity * fallElapsed * fallElapsed;
            if (logicalTop >= Floor)
            {
                ToGround();
                return;
            }

            PresentPosition();
            Animation.Update(seconds);
            UpdateSprite();
        }
        public void ResetFrameClock() { previous=Time; }
        internal double PetX { get { return position.X+anchorX; } }
        internal Catch.Board CreateBoard(Catch.Round game) { return new Catch.Board(assets,game); }
        internal Catch.RunSurface CreatePlaySurface(Catch.Round game,Random random)
        {
            return new Catch.RunSurface(assets,random,game);
        }
        internal void LandAfterPlay(double x)
        {
            logicalLeft=window.Left+x-anchorX;
            logicalTop=Floor;
            ClampPosition();
            PresentPosition();
            Behavior.ArriveHome();
            UpdateSprite();
            ResetFrameClock();
        }
        public void Walk(){nearIn=8;Behavior.Walk(logicalLeft,MinX,MaxX);}
        public bool Call(Point screenPoint)
        {
            Point point=window.PointFromScreen(screenPoint);
            if(point.X<0||point.X>=window.Width||point.Y<0||point.Y>=window.Height)return false;
            double target=window.Left+point.X-(StandingBounds.Left+StandingBounds.Width/2);
            bool accepted=Behavior.Call(logicalLeft,target,MinX,MaxX);
            if(accepted) nearIn=8;
            return accepted;
        }
        public void Rest(bool sleep)
        {
            nearIn=5;
            if(!Behavior.IsAsleep && !IsFalling && Behavior.State!=PetMode.BeingDragged)
                attributes.Personality.Learn(Trait.Sleepy,DateTime.UtcNow);
            if(sleep)Behavior.Sleep();else Behavior.Pause();
        }
        public void Wake(){nearIn=3;Behavior.NudgeAwake();}
        internal double Duration(string clip) { return assets[clip].Duration; }
        internal MealMotion CreateMeal()
        {
            return new MealMotion(assets,TravelArt.Read(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","food","food.png")));
        }
        public void Act(string name,double seconds){Behavior.Interact(name,seconds);}
        public void Tick(double? frameSeconds=null)
        {
            double now=Time,dt=Math.Max(0,Math.Min(0.1,frameSeconds??(now-previous)));previous=now;
            if(renderer.ChangingHat)
            {
                // A pat, drag or call takes priority over the cosmetic animation.
                if(Mouse.Current!=Gesture.None || Behavior.State!=PetMode.Idle)renderer.Dress(attributes.Personality.Today);
                else renderer.AdvanceHat(dt);
            }
            System.Drawing.Point cursor=Forms.Cursor.Position;
            Point inWindow=window.PointFromScreen(new Point(cursor.X,cursor.Y));
            Point cursorLocal = new Point(inWindow.X - position.X, inWindow.Y - position.Y);
            Point petCenter = new Point(StandingBounds.Left + StandingBounds.Width / 2,
                StandingBounds.Top + StandingBounds.Height / 2);
            CursorNearPet = (cursorLocal - petCenter).Length < 112;
            nearIn-=dt;
            bool engaged=(UiEngaged&&!Behavior.IsCalling)||Mouse.Current!=Gesture.None;
            double animationDt=Animation.Name=="Walk"?dt*Math.Min(2.4,Math.Max(0.12,Math.Abs(Behavior.Velocity)/16)):dt;
            if(engaged&&(Behavior.Locomotion||Behavior.State==PetMode.Returning))animationDt=0;
            Animation.Update(animationDt);
            if(!UiEngaged&&CursorNearPet&&nearIn<=0&&(!wasNear||(cursorLocal-lastCursor).Length>4)){Behavior.Observe();nearIn=4;}
            wasNear=CursorNearPet;lastCursor=cursorLocal;
            if((inWindow-pointerOrigin).Length>5){pointerOrigin=inWindow;still=0;}else still+=dt;
            int hour=DateTime.Now.Hour;
            bool night=hour>=22 || hour<7;
            Behavior.Update(dt,night,logicalLeft,MinX,MaxX,engaged);
            double dx=cursorLocal.X-petCenter.X;
            Behavior.Consider(DateTime.UtcNow,night,engaged||SpeechBusy,
                inWindow.X>=0 && inWindow.X<window.Width && inWindow.Y>=0 && inWindow.Y<window.Height?still:0,
                dx,logicalLeft,MinX,MaxX);
            if(Behavior.State!=PetMode.BeingDragged&&!engaged)
                logicalLeft=Math.Max(MinX,Math.Min(MaxX,logicalLeft+Behavior.Velocity*dt));
            UpdateSprite();
            PresentPosition();
        }
        private void UpdateSprite()
        {
            renderer.SetFrame(Animation.Frame, Animation.Eyes, Animation.ShouldMirror(Behavior.FacingLeft));
        }
        public void Dispose(){Mouse.Cancel();renderer.Release();assets.Dispose();clock.Stop();}
    }
}
