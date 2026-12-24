using System;
using System.Collections.Generic;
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
        private const double FallGravity = 1200;
        private const double PerchFootMargin = 24;
        private const double DragSnapRange = 38;
        private const double LeapCrouchDuration = 0.16;
        private readonly Window window;
        private readonly SpriteRenderer renderer;
        private readonly AssetManager assets;
        private readonly PetAttributes attributes;
        private readonly double contentWidth;
        private readonly double contentHeight;
        private readonly double anchorX;
        private readonly TranslateTransform position=new TranslateTransform();
        private readonly ScaleTransform squash=new ScaleTransform(1,1);
        private Rect workArea = Rect.Empty;
        private double logicalLeft, logicalTop;
        private Point dragPosition;
        private double dpiX = 1, dpiY = 1;
        private readonly Stopwatch clock=Stopwatch.StartNew();
        private double previous,nearIn;
        private double fallVelocity;
        private bool ignoreWindowsOnFall;
        private IntPtr ignoredFallHwnd = IntPtr.Zero;
        private IntPtr perchedHwnd = IntPtr.Zero;
        private double perchedOffsetRatio = 0.5, perchedLastLeft, perchedLastTop, perchedLastWidth;
        private List<PerchTarget> cachedWindows = new List<PerchTarget>();
        private double nextWindowScan;
        public event Action<Rect> SnapPreviewChanged;
        private Rect previewBounds = Rect.Empty;
        private readonly Random leapRng = new Random();
        private double nextAutoLeapTime;
        private int leapPhase; // 0=none, 1=crouch, 2=airborne
        private IntPtr leapTargetHwnd = IntPtr.Zero;
        private double leapStartX, leapStartY, leapEndX, leapEndY, leapApexY, leapEndRatio, leapElapsed, leapDuration;
        private bool leapFacingLeft, leapBracing;
        private double landBounceRemaining, landBounceDuration;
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
        public event Action<SoundKind> SoundRequested;
        public event Action MotionChanged;
        public Rect StandingBounds { get; private set; }
        public bool CursorNearPet { get; private set; }
        public bool UiEngaged;
        public double Time {get{return clock.Elapsed.TotalSeconds;}}
        public bool IsFalling {get{return Behavior.State==PetMode.Falling;}}
        public bool IsPerched {get{return perchedHwnd!=IntPtr.Zero;}}
        private bool manualPerch;
        public bool ManuallyPerched { get { return IsPerched && manualPerch; } }
        public bool IsLeaping {get{return leapPhase!=0;}}
        public bool NeedsSmoothRender {get{return IsFalling||IsLeaping||Behavior.IsCalling||IsPerched||landBounceRemaining>0;}}
        // Use the visible body rather than the transparent margins of the animation canvas.
        private double MinX {get{return workArea.Left-StandingBounds.Left+6;}}
        private double MaxX {get{return Math.Max(MinX,workArea.Right-StandingBounds.Right-6);}}
        private double Floor { get { return workArea.Bottom - contentHeight; } }
        private double FootCenterX { get { return logicalLeft + StandingBounds.Left + StandingBounds.Width / 2; } }
        private double FootY { get { return logicalTop + StandingBounds.Bottom; } }
        private double ActiveMinX
        {
            get {
                if(perchedHwnd==IntPtr.Zero) return MinX;
                return Math.Max(MinX, perchedLastLeft - StandingBounds.Left + 8);
            }
        }
        private double ActiveMaxX
        {
            get {
                if(perchedHwnd==IntPtr.Zero) return MaxX;
                return Math.Max(ActiveMinX, Math.Min(MaxX, perchedLastLeft + perchedLastWidth - StandingBounds.Right - 8));
            }
        }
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
            squash.CenterX = renderer.StandingBounds.Left + renderer.StandingBounds.Width / 2;
            squash.CenterY = renderer.StandingBounds.Bottom;
            renderer.RenderTransform = squash;
            anchorX=spriteOffset.X+renderer.Width/2;
            Rect standingBounds = renderer.StandingBounds;
            standingBounds.Offset(spriteOffset);
            StandingBounds = standingBounds;
            contentHeight = Math.Ceiling(standingBounds.Bottom) + taskbarGap;
            content.Height = window.Height = contentHeight;
            Behavior=new PetBehaviorController(attributes,Environment.TickCount);
            nextAutoLeapTime = 18 + leapRng.NextDouble() * 17;
            Behavior.AnimationDuration=delegate(string name){AnimationClip clip=assets[name];return clip.Loop?0:clip.Duration;};
            Behavior.AnimationRequested+=delegate(string name,int priority,bool force){Animation.Play(name,priority,null,force);};
            Mouse.DragStarted += delegate
            {
                perchedHwnd = IntPtr.Zero;
                leapPhase = 0;
                leapTargetHwnd = IntPtr.Zero;
                nextAutoLeapTime = Math.Max(nextAutoLeapTime, Time + 35);
                ResetSquash();
                dragPosition = new Point(logicalLeft, logicalTop);
                nextWindowScan = 0;
                Behavior.BeginDrag();
                UpdateSprite();
                NotifyMotionChanged();
            };
            Mouse.DragDelta += delegate(Point delta)
            {
                if (delta.X == 0 && delta.Y == 0) return;
                dragPosition.Offset(delta.X, delta.Y);
                logicalLeft = dragPosition.X;
                logicalTop = dragPosition.Y;
                SwitchMonitorForCursor();
                ClampPosition();
                PresentPosition();
            };
            Mouse.DragEnded += FinishDrag;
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
            if(SoundRequested!=null) SoundRequested(annoyed?SoundKind.Pout:SoundKind.Pat);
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
            return ScreenWorkArea(screen);
        }
        private Rect ScreenWorkArea(Forms.Screen screen)
        {
            System.Drawing.Rectangle r=screen.WorkingArea;
            PresentationSource source=PresentationSource.FromVisual(window);
            Matrix transform=source==null?Matrix.Identity:source.CompositionTarget.TransformFromDevice;
            Point tl=transform.Transform(new Point(r.Left,r.Top)),br=transform.Transform(new Point(r.Right,r.Bottom));
            return new Rect(tl,br);
        }
        private Rect[] AllWorkAreas()
        {
            Forms.Screen[] screens=Forms.Screen.AllScreens;
            Rect[] areas=new Rect[screens.Length];
            for(int i=0;i<screens.Length;i++) areas[i]=ScreenWorkArea(screens[i]);
            return areas;
        }
        internal static Rect PickMonitor(Point target,Rect[] monitors,Rect fallback)
        {
            if(monitors==null||monitors.Length==0) return fallback;
            for(int i=0;i<monitors.Length;i++)
                if(monitors[i].Contains(target)) return monitors[i];
            Rect best=monitors[0];
            double bestDist=double.PositiveInfinity;
            for(int i=0;i<monitors.Length;i++)
            {
                Rect m=monitors[i];
                double cx=Math.Max(m.Left,Math.Min(m.Right,target.X));
                double cy=Math.Max(m.Top,Math.Min(m.Bottom,target.Y));
                double dx=target.X-cx, dy=target.Y-cy;
                double d=dx*dx+dy*dy;
                if(d<bestDist){bestDist=d;best=m;}
            }
            return best;
        }
        private void SwitchMonitorForCursor()
        {
            System.Drawing.Point raw=Forms.Cursor.Position;
            PresentationSource source=PresentationSource.FromVisual(window);
            Matrix transform=source==null?Matrix.Identity:source.CompositionTarget.TransformFromDevice;
            Point cursor=transform.Transform(new Point(raw.X,raw.Y));
            if(!workArea.IsEmpty && workArea.Contains(cursor)) return;
            Rect next=PickMonitor(cursor,AllWorkAreas(),workArea);
            if(next.IsEmpty || next==workArea) return;
            ApplyViewport(next,false);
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
            perchedHwnd = IntPtr.Zero;
            leapPhase = 0;
            leapTargetHwnd = IntPtr.Zero;
            ignoreWindowsOnFall = false;
            ignoredFallHwnd = IntPtr.Zero;
            ResetSquash();
            RefreshViewport();
            logicalTop = Floor;
            PresentPosition();
            if (IsFalling)
            {
                TriggerLandBounce();
                Behavior.Land();
                UpdateSprite();
                if (SoundRequested != null) SoundRequested(SoundKind.Land);
            }
            NotifyMotionChanged();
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
            Rect area;
            if(workArea.IsEmpty && !double.IsNaN(attributes.Left))
            {
                double py=double.IsNaN(attributes.Top)?window.Top+contentHeight/2:attributes.Top+StandingBounds.Top+StandingBounds.Height/2;
                area=PickMonitor(new Point(attributes.Left+anchorX,py),AllWorkAreas(),Area());
            }
            else
            {
                area=Area();
            }
            ApplyViewport(area,true);
        }
        private void ApplyViewport(Rect area,bool clamp)
        {
            PresentationSource source = PresentationSource.FromVisual(window);
            Matrix transform = source == null ? Matrix.Identity : source.CompositionTarget.TransformToDevice;
            if (area == workArea && dpiX == transform.M11 && dpiY == transform.M22) return;

            // Keep the layered window fixed while the pet moves anywhere in the active monitor's work area.
            workArea = area;
            nextWindowScan = 0;
            dpiX = transform.M11;
            dpiY = transform.M22;
            window.Left = area.Left;
            window.Top = area.Top;
            window.Width = area.Width;
            window.Height = area.Height;
            if(clamp) ClampPosition();
        }
        private Matrix FromDeviceMatrix()
        {
            PresentationSource source = PresentationSource.FromVisual(window);
            return source == null ? Matrix.Identity : source.CompositionTarget.TransformFromDevice;
        }
        private void NotifyMotionChanged() { if (MotionChanged != null) MotionChanged(); }
        private void ResetSquash() { squash.ScaleX = 1; squash.ScaleY = 1; }
        private void TriggerLandBounce()
        {
            landBounceDuration = Math.Max(0.18, assets["Land"].Duration);
            landBounceRemaining = landBounceDuration;
        }
        private void ScheduleNextAutoLeap(bool onWindow)
        {
            double min = onWindow ? 50 : 40;
            double span = onWindow ? 65 : 65;
            double delay = min + leapRng.NextDouble() * span;
            if (attributes.Personality.Has(Trait.Playful) || attributes.Personality.Has(Trait.Curious))
                delay *= 0.8;
            nextAutoLeapTime = Time + delay;
        }
        internal static PerchTarget PickRandomWindow(List<PerchTarget> candidates, IntPtr currentHwnd, Random rng)
        {
            if (candidates == null || candidates.Count == 0) return null;
            List<PerchTarget> top = new List<PerchTarget>(3);
            for (int i = 0; i < candidates.Count && top.Count < 3; i++)
            {
                PerchTarget w = candidates[i];
                if (w.OccluderOnly || w.Handle == currentHwnd) continue;
                double cx = (w.Left + w.Right) * 0.5;
                if (WindowScanner.IsOccluded(w.Handle, cx, w.Top, candidates)) continue;
                top.Add(w);
            }
            if (top.Count == 0) return null;
            // Weight toward frontmost windows (3, 2, 1) so hops feel relevant to active work.
            int totalWeight = 0;
            for (int i = 0; i < top.Count; i++) totalWeight += (top.Count - i);
            int roll = rng.Next(totalWeight);
            for (int i = 0; i < top.Count; i++)
            {
                int w = top.Count - i;
                if (roll < w) return top[i];
                roll -= w;
            }
            return top[0];
        }
        public bool TryAutoLeap(bool allowed)
        {
            if (!allowed || !attributes.WindowPerching || IsFalling || IsLeaping ||
                Mouse.Current != Gesture.None || workArea.IsEmpty || Behavior.State != PetMode.Idle ||
                attributes.IsTired || attributes.Hunger < PetAttributes.LowHunger || Time < nextAutoLeapTime)
                return false;

            cachedWindows = WindowScanner.Scan(workArea, FromDeviceMatrix());
            PerchTarget next = PickRandomWindow(cachedWindows, perchedHwnd, leapRng);
            if (IsPerched)
            {
                // After lounging on a window, either hop down to the taskbar or jump to another window.
                if (next == null || leapRng.NextDouble() < 0.55)
                {
                    ScheduleNextAutoLeap(false);
                    return DropToTaskbar(true);
                }
                ScheduleNextAutoLeap(true);
                BeginLeapTo(next);
                return true;
            }
            if (next == null)
            {
                nextAutoLeapTime = Time + 20 + leapRng.NextDouble() * 15;
                return false;
            }
            ScheduleNextAutoLeap(true);
            BeginLeapTo(next);
            return true;
        }
        private void AttachToWindow(PerchTarget target, bool playLand, bool manual = false)
        {
            manualPerch = manual;
            perchedHwnd = target.Handle;
            perchedLastLeft = target.Left;
            perchedLastTop = target.Top;
            perchedLastWidth = target.Width;
            ignoreWindowsOnFall = false;
            ignoredFallHwnd = IntPtr.Zero;
            leapPhase = 0;
            leapTargetHwnd = IntPtr.Zero;
            logicalLeft = Math.Max(ActiveMinX, Math.Min(ActiveMaxX, logicalLeft));
            logicalTop = target.Top - StandingBounds.Bottom;
            perchedOffsetRatio = target.Width > 1 ? (FootCenterX - target.Left) / target.Width : 0.5;
            PresentPosition();
            if (playLand)
            {
                TriggerLandBounce();
                Behavior.Land();
                UpdateSprite();
                if (SoundRequested != null) SoundRequested(SoundKind.Land);
            }
            NotifyMotionChanged();
        }
        private void BeginLeapTo(PerchTarget chosen)
        {
            perchedHwnd = IntPtr.Zero;
            leapTargetHwnd = chosen.Handle;
            leapStartX = FootCenterX;
            leapStartY = FootY;
            leapEndX = PickLandingX(chosen);
            if (WindowScanner.IsOccluded(chosen.Handle, leapEndX, chosen.Top, cachedWindows))
                leapEndX = (chosen.Left + chosen.Right) * 0.5;
            leapEndY = chosen.Top;
            leapEndRatio = chosen.Width > 1 ? (leapEndX - chosen.Left) / chosen.Width : 0.5;
            double dist = Math.Sqrt(Math.Pow(leapEndX - leapStartX, 2) + Math.Pow(leapEndY - leapStartY, 2));
            double lift = Math.Min(165, Math.Max(78, 68 + dist * 0.16));
            leapApexY = Math.Max(workArea.Top + 64, Math.Min(leapStartY, leapEndY) - lift);
            leapFacingLeft = leapEndX < leapStartX;
            leapBracing = false;
            leapPhase = 1;
            leapElapsed = 0;
            leapDuration = LeapCrouchDuration;
            Behavior.ArriveHome();
            Animation.Play("Idle", 60, null, true);
            UpdateSprite();
            NotifyMotionChanged();
        }
        private double PickLandingX(PerchTarget w)
        {
            double lo = w.Left + PerchFootMargin + 12;
            double hi = w.Right - PerchFootMargin - 12;
            if (lo > hi) return (w.Left + w.Right) * 0.5;
            double clamped = Math.Max(lo, Math.Min(hi, FootCenterX));
            return clamped * 0.65 + ((lo + hi) * 0.5) * 0.35;
        }
        public bool DropToTaskbar(bool animated)
        {
            if (!IsPerched && !IsLeaping && logicalTop >= Floor - 2) return false;
            if (!animated)
            {
                ToGround();
                return true;
            }
            IntPtr from = perchedHwnd;
            perchedHwnd = IntPtr.Zero;
            leapPhase = 0;
            leapTargetHwnd = IntPtr.Zero;
            StartFall(true, from, -210);
            if (SoundRequested != null) SoundRequested(SoundKind.Jump);
            return true;
        }
        public void TickLeap(double seconds)
        {
            if (!IsLeaping) return;
            seconds = Math.Max(0, Math.Min(0.05, seconds));
            if (leapPhase == 1)
            {
                leapElapsed += seconds;
                double u = Math.Min(1.0, leapElapsed / leapDuration);
                double ease = Math.Sin(u * Math.PI * 0.5);
                squash.ScaleX = 1.0 + 0.13 * ease;
                squash.ScaleY = 1.0 - 0.17 * ease;
                if (leapElapsed >= leapDuration)
                {
                    double dist = Math.Sqrt(Math.Pow(leapEndX - leapStartX, 2) + Math.Pow(leapEndY - leapStartY, 2));
                    leapPhase = 2;
                    leapElapsed = 0;
                    leapDuration = Math.Max(0.42, Math.Min(0.68, 0.34 + dist / 1450.0));
                    Animation.Play("Jump", 80, null, true);
                    if (SoundRequested != null) SoundRequested(SoundKind.Jump);
                }
            }
            else if (leapPhase == 2)
            {
                leapElapsed += seconds;
                Rect liveBounds;
                if (WindowScanner.TryGetBounds(leapTargetHwnd, FromDeviceMatrix(), out liveBounds) &&
                    liveBounds.Top >= workArea.Top + 42 && liveBounds.Top <= workArea.Bottom - 20)
                {
                    leapEndX = Math.Max(liveBounds.Left + PerchFootMargin, Math.Min(liveBounds.Right - PerchFootMargin, liveBounds.Left + leapEndRatio * liveBounds.Width));
                    leapEndY = liveBounds.Top;
                }
                else
                {
                    leapPhase = 0;
                    leapTargetHwnd = IntPtr.Zero;
                    StartFall(false, IntPtr.Zero, 0);
                    return;
                }

                double t = Math.Min(1.0, leapElapsed / leapDuration);
                double tx = t < 0.5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2;
                double footX = leapStartX + (leapEndX - leapStartX) * (0.35 * tx + 0.65 * t);
                double ctrlY = 2.0 * leapApexY - 0.5 * (leapStartY + leapEndY);
                double oneMinusT = 1.0 - t;
                double footY = oneMinusT * oneMinusT * leapStartY + 2 * oneMinusT * t * ctrlY + t * t * leapEndY;
                logicalLeft = footX - (StandingBounds.Left + StandingBounds.Width / 2);
                logicalTop = footY - StandingBounds.Bottom;

                if (t < 0.30)
                {
                    double s = Math.Sin((t / 0.30) * Math.PI);
                    squash.ScaleX = 1.0 - 0.09 * s;
                    squash.ScaleY = 1.0 + 0.13 * s;
                }
                else
                {
                    ResetSquash();
                }
                if (!leapBracing && t >= 0.78)
                {
                    leapBracing = true;
                    Animation.Play("Fall", 85, null, true);
                }
                if (t >= 1.0)
                {
                    cachedWindows = WindowScanner.Scan(workArea, FromDeviceMatrix());
                    PerchTarget landed = cachedWindows.Find(w => w.Handle == leapTargetHwnd);
                    if (landed == null || landed.OccluderOnly ||
                        WindowScanner.IsOccluded(landed.Handle, FootCenterX, landed.Top, cachedWindows))
                    {
                        leapPhase = 0;
                        leapTargetHwnd = IntPtr.Zero;
                        StartFall(false, IntPtr.Zero, 0);
                        return;
                    }
                    AttachToWindow(landed, true);
                    return;
                }
            }
            Animation.Update(seconds);
            UpdateSprite();
            PresentPosition();
        }
        private PerchTarget DragTarget(bool refresh)
        {
            if (workArea.IsEmpty) return null;
            if (refresh || Time >= nextWindowScan)
            {
                cachedWindows = WindowScanner.Scan(workArea, FromDeviceMatrix());
                nextWindowScan = Time + 0.08;
            }
            return WindowScanner.FindSnapTarget(FootCenterX, FootY, DragSnapRange,
                cachedWindows, Math.Max(PerchFootMargin, StandingBounds.Width / 2 + 8));
        }
        private void SetSnapPreview(Rect bounds)
        {
            if (previewBounds == bounds) return;
            previewBounds = bounds;
            if (SnapPreviewChanged != null) SnapPreviewChanged(bounds);
        }
        private void FinishDrag()
        {
            SetSnapPreview(Rect.Empty);
            // Manual placement works even when autonomous jumps are disabled.
            if (Mouse.Current == Gesture.None)
            {
                PerchTarget target = DragTarget(true);
                if (target != null)
                {
                    ScheduleNextAutoLeap(true);
                    AttachToWindow(target, true, true);
                    return;
                }
            }
            if (logicalTop >= Floor)
            {
                TriggerLandBounce();
                Behavior.Land();
                UpdateSprite();
                if (SoundRequested != null) SoundRequested(SoundKind.Land);
                return;
            }
            StartFall(true, IntPtr.Zero, 0);
        }
        private void StartFall(bool ignoreAllWindows, IntPtr ignoreOneWindow, double initialVy)
        {
            perchedHwnd = IntPtr.Zero;
            ignoreWindowsOnFall = ignoreAllWindows;
            ignoredFallHwnd = ignoreOneWindow;
            fallVelocity = initialVy;
            ResetSquash();
            Behavior.BeginFall();
            UpdateSprite();
            NotifyMotionChanged();
        }
        public void TickFall(double seconds)
        {
            if (!IsFalling) return;
            seconds = Math.Max(0, Math.Min(0.05, seconds));
            double prevFootY = FootY;
            fallVelocity += FallGravity * seconds;
            logicalTop += fallVelocity * seconds;
            double stretch = Math.Min(0.08, Math.Max(0, fallVelocity / 11000.0));
            squash.ScaleX = 1.0 - stretch * 0.6;
            squash.ScaleY = 1.0 + stretch;

            if (attributes.WindowPerching && !ignoreWindowsOnFall && fallVelocity > 0 && !workArea.IsEmpty)
            {
                double now = Time;
                if (now >= nextWindowScan)
                {
                    cachedWindows = WindowScanner.Scan(workArea, FromDeviceMatrix());
                    nextWindowScan = now + 0.12;
                }
                PerchTarget hit = WindowScanner.FindFallTarget(FootCenterX, prevFootY, FootY, cachedWindows, PerchFootMargin, ignoredFallHwnd);
                if (hit != null)
                {
                    AttachToWindow(hit, true);
                    return;
                }
            }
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
        public void Walk(){nearIn=8;Behavior.Walk(logicalLeft,ActiveMinX,ActiveMaxX);}
        public bool Call(Point screenPoint)
        {
            Point point=window.PointFromScreen(screenPoint);
            if(point.X<0||point.X>=window.Width||point.Y<0||point.Y>=window.Height)return false;
            if(IsPerched || IsLeaping) ToGround();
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
            if (Mouse.Current == Gesture.Dragging)
            {
                PerchTarget target = DragTarget(false);
                Rect bounds = target == null ? Rect.Empty : target.Bounds;
                if (!bounds.IsEmpty) bounds.Offset(-window.Left, -window.Top);
                SetSnapPreview(bounds);
            }
            if(landBounceRemaining>0)
            {
                landBounceRemaining=Math.Max(0,landBounceRemaining-dt);
                double u=1.0-landBounceRemaining/Math.Max(0.05,landBounceDuration);
                double bounce=Math.Sin(u*Math.PI)*(1.0-u);
                squash.ScaleX=1.0+0.14*bounce;
                squash.ScaleY=1.0-0.15*bounce;
                if(landBounceRemaining<=0) ResetSquash();
            }
            if(IsPerched && !IsFalling && !IsLeaping && Behavior.State!=PetMode.BeingDragged)
            {
                if(!attributes.WindowPerching && !ManuallyPerched)
                {
                    DropToTaskbar(true);
                    return;
                }
                if(now>=nextWindowScan)
                {
                    cachedWindows=WindowScanner.Scan(workArea,FromDeviceMatrix());
                    nextWindowScan=now+0.16;
                }
                Rect bounds;
                bool valid=WindowScanner.TryGetBounds(perchedHwnd,FromDeviceMatrix(),out bounds) &&
                    bounds.Top>=workArea.Top+42 && bounds.Top<=workArea.Bottom-20;
                if(valid)
                {
                    bool moved=Math.Abs(bounds.Left-perchedLastLeft)>0.5 || Math.Abs(bounds.Top-perchedLastTop)>0.5;
                    if(Math.Abs(bounds.Width-perchedLastWidth)>2)
                        logicalLeft=bounds.Left+perchedOffsetRatio*bounds.Width-(StandingBounds.Left+StandingBounds.Width/2);
                    else
                        logicalLeft+=bounds.Left-perchedLastLeft;
                    perchedLastLeft=bounds.Left;
                    perchedLastTop=bounds.Top;
                    perchedLastWidth=bounds.Width;
                    logicalTop=bounds.Top-StandingBounds.Bottom;
                    double minX=ActiveMinX, maxX=ActiveMaxX;
                    if(bounds.Width<StandingBounds.Width+16) valid=false;
                    else
                    {
                        logicalLeft=Math.Max(minX,Math.Min(maxX,logicalLeft));
                        perchedOffsetRatio=(FootCenterX-bounds.Left)/bounds.Width;
                        if(!moved && WindowScanner.IsOccluded(perchedHwnd,FootCenterX,bounds.Top,cachedWindows))
                            valid=false;
                    }
                }
                if(!valid)
                {
                    StartFall(false,perchedHwnd,0);
                    return;
                }
            }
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
            double walkMin=ActiveMinX, walkMax=ActiveMaxX;
            Behavior.Update(dt,night,logicalLeft,walkMin,walkMax,engaged);
            double dx=cursorLocal.X-petCenter.X;
            Behavior.Consider(DateTime.UtcNow,night,engaged||SpeechBusy,
                inWindow.X>=0 && inWindow.X<window.Width && inWindow.Y>=0 && inWindow.Y<window.Height?still:0,
                dx,logicalLeft,walkMin,walkMax);
            if(Behavior.State!=PetMode.BeingDragged&&!engaged)
                logicalLeft=Math.Max(walkMin,Math.Min(walkMax,logicalLeft+Behavior.Velocity*dt));
            if(IsPerched && perchedLastWidth>1)
                perchedOffsetRatio=(FootCenterX-perchedLastLeft)/perchedLastWidth;
            UpdateSprite();
            PresentPosition();
        }
        private void UpdateSprite()
        {
            renderer.SetFrame(Animation.Frame, Animation.Eyes, Animation.ShouldMirror(IsLeaping?leapFacingLeft:Behavior.FacingLeft));
        }
        public void Dispose(){Mouse.Cancel();renderer.Release();assets.Dispose();clock.Stop();}
    }
}
