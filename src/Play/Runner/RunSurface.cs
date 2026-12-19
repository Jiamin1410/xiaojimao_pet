using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace XiaoJiMaoDesktopPet.Catch
{
    internal enum RunAction { None, Start, Jump, Duck, Pause, Home, Retry }

    internal sealed class RunSurface : FrameworkElement
    {
        internal readonly Race Race;
        internal readonly Round Home;
        internal readonly Board Menu;
        internal readonly Grid Host;
        readonly VisualCollection visuals;
        readonly FrameClock pacing=new FrameClock();
        RunLayers track;
        protected override int VisualChildrenCount { get { return visuals==null ? 0 : visuals.Count; } }
        protected override Visual GetVisualChild(int index) { return visuals[index]; }
        internal event Action Changed;
        internal bool Active { get { return Race.Mode!=RunMode.Off; } }
        internal bool Live { get { return Active ? Race.Mode!=RunMode.Paused && (Race.Mode!=RunMode.Results || Race.Age<.35) :
            Home.Screen!=Phase.Paused && (Home.Screen!=Phase.Results || Home.Age<=.3); } }
        bool exitAfterClose;
        internal RunAction Hover;
        RunAction pressed;
        double last=double.NaN,remaining,period,deferred;
        internal double Scroll { get { return Race.PreviousDistance+(Race.Distance-Race.PreviousDistance)*Blend; } }
        internal double Lift
        {
            get
            {
                if(Race.Mode==RunMode.Results)return 0;
                if(Race.Mode==RunMode.Impact)return Math.Max(0,Race.Height-.5*Race.Gravity*Race.Age*Race.Age);
                if(Race.Low)return 0;
                return Race.PreviousHeight+(Race.Height-Race.PreviousHeight)*Blend;
            }
        }
        double Blend { get { return Race.Mode==RunMode.Running || Race.Mode==RunMode.Paused ? remaining/Race.Step : 1; } }
        // The grass extends ten pixels below the paws, down to the taskbar.
        internal double Floor { get { return Height-10; } }
        internal double HudY { get { return Floor-354; } }
        internal double TrackScale { get { return Home.Width/Width; } }
        internal static double FitScale(double width,double height)
        {
            return Math.Min(1.18,Math.Min(width/960,height/500));
        }
        // Scale only the track to keep reaction times consistent across displays.
        internal void ScaleTrack(double zoom)
        {
            Width=Home.Width/zoom;
            Height=Home.Height/zoom;
            HorizontalAlignment=HorizontalAlignment.Left;
            VerticalAlignment=VerticalAlignment.Top;
            RenderTransform=new ScaleTransform(zoom,zoom);
        }
        internal double WindowHeight(double fullHeight)
        {
            return Active ? Math.Min(fullHeight,Math.Ceiling((Height-HudY+20)*fullHeight/Height)) : fullHeight;
        }
        internal double HudLeft { get { return Math.Max(30,Race.X-129); } }
        internal double Keys { get { return Width-HudLeft-226; } }
        internal double CardX { get { return Race.X; } }
        internal double FlagX { get { return Race.X+115; } }
        internal double IntroProgress { get { return Math.Min(1,Race.Age/Race.Intro); } }
        internal double ActorX
        {
            get
            {
                if(Race.Mode==RunMode.Opening)
                {
                    double t=Math.Max(0,Math.Min(1,(IntroProgress-.12)/.80));
                    return Race.Origin+(Race.X-Race.Origin)*t*t*(3-2*t);
                }
                return Race.X;
            }
        }
        internal RunSurface(AssetManager assets,Random random,Round home)
        {
            visuals=new VisualCollection(this);
            Home=home;
            Menu=new Board(assets,Home);
            Race=new Race(random);
            Host=new Grid { ClipToBounds=true,Focusable=true };
            Host.Children.Add(Menu); Host.Children.Add(this);
            Visibility=Visibility.Collapsed;
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.NearestNeighbor);
            RenderOptions.SetEdgeMode(this,EdgeMode.Aliased);
            Menu.Games.Register(Lang.T("桌面跑酷"),TrailArt.Flag[0],EnterRace);
            Menu.Changed+=Notify;
            MouseMove+=delegate(object sender,MouseEventArgs e) {
                var hit=Hit(e.GetPosition(this));
                if(hit==Hover)return;
                Hover=hit; Cursor=hit==RunAction.None?Cursors.Arrow:Cursors.Hand; Refresh();
            };
            MouseLeave+=delegate { Hover=RunAction.None; Cursor=Cursors.Arrow; Refresh(); };
            MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e) {
                Press(e.GetPosition(this));
                if(pressed!=RunAction.None)CaptureMouse();
                e.Handled=true;
            };
            MouseLeftButtonUp+=delegate { Release(); };
            LostMouseCapture+=delegate { Release(); };
            MouseRightButtonDown+=delegate { Back(); };
            // Keep the real pet's starting position from the existing round.
            Host.Width=Width=Home.Width;
            Host.Height=Height=Home.Height;
        }
        void EnterRace()
        {
            exitAfterClose=false;
            Race.Prepare(Width,Home.StartX/TrackScale);
            Menu.WarmUpRunner();
            Menu.Visibility=Visibility.Collapsed;
            Visibility=Visibility.Visible;
            remaining=0;
            Hover=RunAction.None;
            InvalidateVisual();
        }
        void Leave()
        {
            Release();
            Race.Mode=RunMode.Off;
            Visibility=Visibility.Collapsed;
            Menu.Visibility=Visibility.Visible;
            if(exitAfterClose)Notify();
            else Menu.Activate(Button.Play);
        }
        void Notify()
        {
            ResetClock(); Refresh();
            if(Changed!=null)Changed();
        }
        void Refresh()
        {
            if(Race.Mode==RunMode.Ready || Race.Mode==RunMode.Running || Race.Mode==RunMode.Paused)
            {
                if(track==null)
                {
                    track=new RunLayers();
                    visuals.Add(track);
                    InvalidateVisual(); // Clear the previous transition.
                }
                Menu.UpdateTrack(this,track);
            }
            else
            {
                if(track!=null) { visuals.Clear(); track=null; }
                InvalidateVisual();
            }
        }
        internal void ResetClock()
        {
            pacing.Reset();
            last=double.NaN;
            period=deferred=0;
            Menu.ResetClock();
        }
        double FrameDelta(double elapsed)
        {
            double dt=Math.Min(4*Race.Step,elapsed);
            if(Race.Mode!=RunMode.Running)return dt;
            if(period==0) { period=dt; return dt; }
            // Do not replay a long interruption. For an occasional missed
            // refresh, spread at most one frame across the next few updates.
            if(elapsed>.08) { deferred=0; return period; }
            double available=dt+deferred;
            double limit=Math.Min(period*1.3,Math.Max(dt,period*1.08));
            double advance=Math.Min(available,Math.Min(4*Race.Step,limit));
            deferred=Math.Min(period,available-advance);
            period+=(dt-period)*.125;
            return advance;
        }
        internal void Frame(double now)
        {
            if(!Active) { Menu.RenderFrame(now); return; }
            if(!Live)return;
            if(Race.Mode==RunMode.Running)now=pacing.Sample(now);
            if(double.IsNaN(last) || now<last) { last=now; return; }
            if(now==last)return;
            remaining+=FrameDelta(now-last); last=now;
            while(remaining+1e-10>=Race.Step)
            {
                Race.Tick();remaining=Math.Max(0,remaining-Race.Step);
                if(!Active) { Leave(); return; }
            }
            Refresh();
        }
        internal void Deactivate()
        {
            if(!Active) { if(Home.Screen==Phase.Running)Menu.Activate(Button.Pause); return; }
            Release(); Race.Pause(); Notify();
        }
        void Back()
        {
            Release();
            Race.Close(ActorX,Lift); Notify();
        }
        internal void KeyDownGame(Key key)
        {
            if(!Active) { Menu.KeyPress(key); return; }
            if(key==Key.Escape) { Back(); return; }
            if(key==Key.P) { Act(RunAction.Pause); return; }
            if(key==Key.Down || key==Key.S) { Race.Duck(true); return; }
            if(key!=Key.Space && key!=Key.Up && key!=Key.W && key!=Key.Enter)return;
            if(Race.Mode==RunMode.Paused)Act(RunAction.Pause);
            else if(Race.Mode==RunMode.Ready || Race.Mode==RunMode.Results)Act(RunAction.Start);
            else Race.Jump();
        }
        internal void KeyUpGame(Key key)
        {
            if(key==Key.Down || key==Key.S)Race.Duck(false);
            if(key==Key.Space || key==Key.Up || key==Key.W || key==Key.Enter)Race.Release();
        }
        internal RunAction Hit(Point p)
        {
            if(Race.Mode==RunMode.Results)
            {
                if(Math.Abs(p.X-CardX)<119 && p.Y>=Floor-168 && p.Y<=Floor-127)
                    return p.X<CardX?RunAction.Retry:RunAction.Home;
                return RunAction.None;
            }
            if(Race.Mode==RunMode.Running || Race.Mode==RunMode.Ready || Race.Mode==RunMode.Paused)
            {
                if(p.Y>=HudY && p.Y<=HudY+46 && p.X>=Keys && p.X<Keys+226)
                {
                    int index=(int)((p.X-Keys)/58);
                    if(index==3)return RunAction.Home;
                    if(index==2)return Race.Mode==RunMode.Ready?RunAction.Start:RunAction.Pause;
                    if(Race.Mode==RunMode.Ready)return RunAction.Start;
                    if(Race.Mode==RunMode.Running)return index==0?RunAction.Jump:RunAction.Duck;
                }
                if(Race.Mode==RunMode.Ready)return RunAction.Start;
                if(Race.Mode==RunMode.Paused)return RunAction.Pause;
                if(p.Y>=Floor-273)return RunAction.Jump;
            }
            return RunAction.None;
        }
        internal void Press(Point p)
        {
            var action=Hit(p);
            if(action==RunAction.Jump || action==RunAction.Duck)pressed=action;
            Act(action);
        }
        internal void Release()
        {
            var old=pressed; pressed=RunAction.None;
            if(old==RunAction.Jump)Race.Release();
            if(old==RunAction.Duck)Race.Duck(false);
            if(IsMouseCaptured)ReleaseMouseCapture();
        }
        void Act(RunAction action)
        {
            switch(action)
            {
                case RunAction.Home: Back(); return;
                case RunAction.Jump: Race.Jump(); return;
                case RunAction.Duck: Race.Duck(true); return;
                case RunAction.Start:
                case RunAction.Retry:
                    if(Menu.CanStart!=null && !Menu.CanStart())
                    {
                        exitAfterClose=true;
                        Back();
                        return;
                    }
                    Menu.SummaryNote=null;
                    Race.Start(); remaining=0; break;
                case RunAction.Pause:
                    if(Race.Mode==RunMode.Paused)Race.Resume();
                    else { Release(); Race.Pause(); }
                    break;
                default:return;
            }
            Hover=RunAction.None; Notify();
        }
        protected override void OnRender(DrawingContext context) { if(Active && track==null)Menu.DrawRace(context,this); }
    }
}
