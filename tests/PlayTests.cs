using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GamePhase = XiaoJiMaoDesktopPet.Catch.Phase;
using RunMode = XiaoJiMaoDesktopPet.Catch.RunMode;

namespace XiaoJiMaoDesktopPet
{
    internal sealed partial class PetWindow
    {
        // Exercise the production window without showing a tray icon or opening the user's save.
        internal static void CheckPlay(string file)
        {
            File.WriteAllText(file,"Hunger=76\nDesktopCalls=false\nCatchBest=-3");
            var pet=new PetWindow(file);
            try { pet.CheckDesktopPlay(); }
            finally { pet.Close(); }
            Tests.Check(!pet.renderingPlay && !pet.Playing,"closing detaches game");

            File.WriteAllText(file,"Hunger=76\nDesktopCalls=false\nCatchBest=512");
            pet=new PetWindow(file);
            try { pet.CheckDesktopRunner(); }
            finally { pet.Close(); }
            Tests.Check(!pet.renderingPlay && !pet.Playing,"closing detaches runner");
            if(Environment.GetEnvironmentVariable("XJM_PLAY_LIVE")=="1")
            {
                File.WriteAllText(file,"Hunger=76\nDesktopCalls=false\nRoaming=false");
                new PetWindow(file).CheckVisibleGame();
            }
        }

        // Opt-in desktop check. Route events through this pet's focused WPF
        // element, without sending input to the desktop or to other apps.
        private void TestPlayKey(Key key,bool up=false)
        {
            Tests.Check(playSession.Host.IsKeyboardFocusWithin,"play host keeps keyboard focus");
            var e=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(this),Environment.TickCount,key);
            e.RoutedEvent=up ? Keyboard.PreviewKeyUpEvent : Keyboard.PreviewKeyDownEvent;
            playSession.Host.RaiseEvent(e);
        }
        private void CheckVisibleGame()
        {
            int stage=0,ticks=0;
            double height=0,top=0;
            Exception failure=null;
            var timer=new System.Windows.Threading.DispatcherTimer { Interval=TimeSpan.FromMilliseconds(55) };
            timer.Tick+=delegate {
                try
                {
                    if(++ticks>220)throw new Exception("timeout at desktop stage "+stage);
                    switch(stage)
                    {
                        case 0:
                            if(!IsLoaded)return;
                            height=Height;top=Top;
                            Play();
                            break;
                        case 1:
                            if(!playBoard.Games.Ready)return;
                            TestPlayKey(Key.Right);
                            break;
                        case 2:
                            if(!playBoard.Games.Ready)return;
                            TestPlayKey(Key.Enter);
                            break;
                        case 3:
                            if(playSession.Race.Mode!=RunMode.Ready)return;
                            var floor=playSession.TranslatePoint(new Point(0,playSession.Height),this);
                            Tests.Check(Math.Abs(floor.Y-ActualHeight)<2,"visible runner anchored to bottom");
                            TestPlayKey(Key.Space);
                            break;
                        case 4:
                            TestPlayKey(Key.Down);
                            Tests.Check(playSession.Race.Low,"live down key");
                            break;
                        case 5:
                            TestPlayKey(Key.Down,true);
                            TestPlayKey(Key.Up);
                            break;
                        case 6:
                            if(playSession.Race.Height==0)return;
                            TestPlayKey(Key.Up,true);
                            TestPlayKey(Key.P);
                            Tests.Check(!renderingPlay && !playSession.Race.Held,"live release and pause");
                            break;
                        case 7:
                            TestPlayKey(Key.Space);
                            break;
                        case 8:
                            if(playSession.Race.Mode!=RunMode.Results || renderingPlay)return;
                            Tests.Check(PetAttributes.Load(stateFile).RunBest>0,"live runner saved temporary record");
                            TestPlayKey(Key.Escape);
                            break;
                        case 9:
                            if(playSession.Active || !playBoard.Games.Ready)return;
                            TestPlayKey(Key.Escape);
                            break;
                        case 10:
                            if(Playing)return;
                            Tests.Check(Math.Abs(Height-height)<1 && Math.Abs(Top-top)<1 &&
                                root.IsVisible && frameTimer.IsEnabled,"live pet and viewport restored");
                            timer.Stop(); Close(); return;
                    }
                    stage++;
                }
                catch(Exception ex) { failure=ex; timer.Stop(); Close(); }
            };
            timer.Start();
            try { ShowDialog(); } finally { timer.Stop(); }
            if(failure!=null)throw new Exception("visible runner stage "+stage,failure);
            Tests.Check(stage==10,"live runner completed");
        }

        private void StepPlay(ref double now,int frames)
        {
            for(int i=0;i<frames;i++)AdvancePlay(now+=1.0/60);
        }

        private void PlayProof(string name,double center,int width,int height)
        {
            var host=(Canvas)Content;
            host.Measure(new Size(Width,Height));
            host.Arrange(new Rect(0,0,Width,Height));
            host.UpdateLayout();
            if(Environment.GetEnvironmentVariable("XJM_PLAY_PROOFS")!="1")return;
            var frame=new RenderTargetBitmap((int)Width,(int)Height,96,96,PixelFormats.Pbgra32);
            frame.Render(host);
            width=Math.Min(width,frame.PixelWidth);
            height=Math.Min(height,frame.PixelHeight);
            int x=Math.Max(0,Math.Min(frame.PixelWidth-width,(int)center-width/2));
            var crop=new CroppedBitmap(frame,new Int32Rect(x,frame.PixelHeight-height,width,height));
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(crop));
            Directory.CreateDirectory("checkpoints");
            using(var stream=File.Create("checkpoints/play-run-"+name+".png"))png.Save(stream);
        }

        private void SelectRunner(ref double now)
        {
            playBoard.Advance(.5);
            playBoard.Press(new Point(playBoard.BarX+72,playBoard.BarY+20));
            playBoard.Advance(.28);
            Tests.Check(playBoard.Games.Ready && playBoard.Games.Selected.Name=="桌面跑酷","browse to runner");
            PlayProof("picker",playBoard.BarX*playScale,336,220);
            playBoard.Press(new Point(playBoard.BarX,playBoard.BarY+20));
            Tests.Check(playSession.Active && !playBoard.Games.Visible && playBoard.Visibility==Visibility.Collapsed,
                "choose runner in the pet window");
            StepPlay(ref now,125);
            Tests.Check(playSession.Race.Mode==RunMode.Ready && playSession.Race.Score==0,"runner waits at the flag");
        }

        private void CheckDesktopRunner()
        {
            controller.ToGround();
            controller.LandAfterPlay(Width*.74);
            double origin=controller.PetX,top=Top,height=Height,now=0;
            Tests.Check(state.CatchBest==512 && state.RunBest==0,"old save defaults to zero runner record");
            controller.Behavior.Ask(Invitation.Play);
            Play();
            SelectRunner(ref now);
            var session=playSession;
            var race=session.Race;
            double scale=Catch.RunSurface.FitScale(Width,height);
            Tests.Check(Math.Abs(race.Origin*scale-origin)<.01 && Math.Abs(session.Width*scale-Width)<.01,
                "runner viewport starts at actual pet position");
            Tests.Check(Height<=height && Math.Abs(Top+Height-top-height)<.01,"runner stays above taskbar");
            PlayProof("ready",Width/2,(int)Width,(int)Height);
            var host=(Canvas)Content;
            Point pause=session.TranslatePoint(new Point(session.Keys+134,session.HudY+21),host);
            Tests.Check(pause.Y>0 && pause.Y<90 && VisualTreeHelper.HitTest(host,pause)!=null &&
                VisualTreeHelper.HitTest(host,new Point(Width/2,100))==null,"cropped controls visible with clear desktop");
            session.KeyDownGame(Key.Space);
            StepPlay(ref now,10);
            session.KeyDownGame(Key.Down);
            Tests.Check(race.Low,"runner key down");
            session.KeyUpGame(Key.Down);
            Tests.Check(!race.Low,"runner key up");
            session.KeyDownGame(Key.Up);
            StepPlay(ref now,12);
            session.KeyUpGame(Key.Up);
            PausePlay(null,null);
            double elapsed=race.Time;
            StepPlay(ref now,90);
            Tests.Check(!renderingPlay && race.Mode==RunMode.Paused && race.Time==elapsed && race.Height>0,
                "focus loss pauses midjump");
            session.KeyDownGame(Key.Space);
            StepPlay(ref now,2);
            Tests.Check(renderingPlay && race.Time-elapsed<.03,"runner resumes without lag");
            session.KeyDownGame(Key.Escape);
            StepPlay(ref now,80);
            Tests.Check(!session.Active && playBoard.Games.Ready && playInvited && state.RunBest==0 &&
                state.Energy==80 && Height==height && Top==top,"midair cancel restores picker and preserves invitation");

            session.KeyDownGame(Key.Enter);
            StepPlay(ref now,125);
            session.KeyDownGame(Key.Space);
            StepPlay(ref now,190);
            Tests.Check(race.Mode==RunMode.Results && !renderingPlay && race.Record && race.Score==20 &&
                state.RunBest==race.Score && state.CatchBest==512,"runner collision sets independent record");
            Tests.Check(!playInvited && state.Energy==75 && state.Affection==34 && state.Mood==76 &&
                Math.Abs(state.Hunger-72)<.1 && playBoard.SummaryNote.Contains("亲密"),"settle invitation exactly once");
            PlayProof("result",session.CardX*scale,390,390);
            session.Press(new Point(session.CardX-63,session.Floor-149));
            Tests.Check(race.Mode==RunMode.Running && race.Best==20 && race.Score==0,"replay keeps record");
            StepPlay(ref now,73);
            session.KeyDownGame(Key.Space);
            StepPlay(ref now,30);
            session.KeyUpGame(Key.Space);
            StepPlay(ref now,180);
            var saved=PetAttributes.Load(stateFile);
            Tests.Check(race.Mode==RunMode.Results && saved.RunBest>20 && saved.RunBest==race.Best &&
                saved.CatchBest==512 && state.Energy==75 && playBoard.SummaryNote.Contains("只计分"),
                "quick replay saves higher score without double charging");
            session.Press(new Point(session.CardX+62,session.Floor-149));
            StepPlay(ref now,80);
            session.KeyDownGame(Key.Left);
            SelectGame();
            AdvanceGame(1700,false);
            Tests.Check(playGame.Screen==GamePhase.Results && state.Energy==75 && state.RunBest==saved.RunBest &&
                playBoard.SummaryNote.Contains("只计分"),"switch to trampoline with shared cooldown");
            session.KeyDownGame(Key.Escape);
            StepPlay(ref now,70);
            Tests.Check(!Playing && root.Visibility==Visibility.Visible && Height==height && Top==top,
                "return from trampoline restores pet");
            Play();
            SelectRunner(ref now);
            Tests.Check(playSession.Race.Best==saved.RunBest,"restore runner record when reopening play");
            state.Hunger=19;
            playSession.KeyDownGame(Key.Space);
            StepPlay(ref now,75);
            Tests.Check(!Playing && !renderingPlay && messageTimer.IsEnabled && state.Energy==75 &&
                Height==height && Top==top,"decline hungry start and restore normal pet");
            state.Hunger=76;
            Play();
            SelectRunner(ref now);
            session=playSession;
            session.KeyDownGame(Key.Space);
            StepPlay(ref now,10);
            HidePet();
            Tests.Check(!Playing && !renderingPlay && Height==height && Top==top &&
                state.Energy==75 && saved.RunBest==state.RunBest,"hide during a run cancels cleanly");
        }

        private void CheckFrameTiming()
        {
            // Identical input over two seconds must produce the same physical
            // arc, even when the display refresh is not a multiple of 120 Hz.
            var reference=new Catch.Round(new Random(17),1920,1080);
            reference.Start();
            for(int i=0;i<240;i++)reference.Tick(0);
            foreach(int hz in new[]{30,60,75,90,120,144,165,240})
            {
                var round=new Catch.Round(new Random(17),1920,1080);
                var board=controller.CreateBoard(round);
                round.Start();
                board.RenderFrame(350);
                bool smooth=true;
                for(int i=1;i<=2*hz;i++)
                {
                    double before=board.DisplayFeet.Y;
                    double t=(double)i/hz;
                    board.RenderFrame(350+t);
                    if(t>1.2 && t<1.8 && board.DisplayFeet.Y>=before)smooth=false;
                }
                Tests.Check(smooth,"continuous interpolated ascent at "+hz+" Hz");
                Tests.Check(round.X==reference.X && round.Y==reference.Y && round.Elapsed==reference.Elapsed &&
                    round.Angle==reference.Angle,"same simulation at "+hz+" Hz");
            }

            foreach(int frame in new[]{68,157})
            {
                var round=new Catch.Round(new Random(17),1920,1080);
                var board=controller.CreateBoard(round);
                round.Start();
                double now=frame/60.0;
                for(int i=0;i<=frame;i++)board.RenderFrame(i/60.0);
                double y=board.DisplayFeet.Y,elapsed=round.Elapsed;
                board.RenderFrame(now);
                Tests.Check(board.DisplayFeet.Y==y && round.Elapsed==elapsed,"duplicate timestamp");
                board.RenderFrame(now+=.15);
                double moved=board.DisplayFeet.Y-y;
                Tests.Check((frame==68 ? moved<0 : moved>0) && Math.Abs(moved)<70 &&
                    Math.Abs(round.Elapsed-elapsed-4*Catch.Round.Step)<1e-8,"bounded motion after stall");
                board.RenderFrame(now+1.0/60);
                Tests.Check(Math.Abs(round.Elapsed-elapsed-.05)<1e-8,"no deferred catch-up");
                round.Pause();board.ResetClock();
                Point paused=board.DisplayFeet;
                elapsed=round.Elapsed;
                round.Resume();board.ResetClock();board.RenderFrame(now+60);
                Tests.Check(paused==board.DisplayFeet && elapsed==round.Elapsed,"resume without advancing during pause");
            }
            CheckLandingAfterStall();
        }

        private void CheckLandingAfterStall()
        {
            var round=new Catch.Round(new Random(17),1280,720);
            var board=controller.CreateBoard(round);
            var area=new Rect(0,0,round.Width,round.Height);
            round.Start();
            board.Measure(area.Size);
            board.Arrange(area);
            double now=0;
            board.RenderFrame(now);
            // Leave just under a tenth of a second to get back under the pet.
            for(int i=0;i<162;i++)
            {
                round.Aim(0);
                board.RenderFrame(now+=1.0/60);
            }
            Tests.Check(round.Vy>0 && round.Pad==round.PadWidth/2,"descending away from the pad");
            board.RenderFrame(now+=.35);
            Tests.Check(round.Y<round.Surface && round.Hearts==2,"stalled frame leaves time to steer");
            for(int i=0;i<10;i++)
            {
                round.Aim(round.X);
                board.RenderFrame(now+=1.0/60);
            }
            Tests.Check(round.Catches==1 && round.Hearts==2 && round.Contact>0,"single catch after stall");
            var pause=new Point(round.Center+147,34);
            Tests.Check(VisualTreeHelper.HitTest(board,pause)!=null &&
                VisualTreeHelper.HitTest(board,new Point(3,3))==null,"retained controls and transparent desktop");
            board.Press(pause);
            board.Arrange(area);
            Tests.Check(round.Screen==GamePhase.Paused && VisualTreeHelper.HitTest(board,pause)!=null,"pause remains clickable");
            board.KeyPress(Key.Escape);
            for(int i=0;i<120;i++)round.Tick(0);
            board.Advance(1);
            board.Arrange(area);
            Tests.Check(round.Screen==GamePhase.Title && VisualTreeHelper.HitTest(board,pause)==null,"clear overlay on exit");
        }

        private void AdvanceGame(int ticks,bool follow)
        {
            for(int i=0;i<ticks;i++)
            {
                playGame.Aim(follow ? playGame.X : playGame.X<playGame.Center ? playGame.Width : 0);
                playGame.Tick(0);
            }
            playBoard.Advance(ticks*Catch.Round.Step);
        }

        private void SelectGame()
        {
            playBoard.Advance(.45);
            playBoard.Press(new Point(playBoard.BarX,playBoard.BarY+19));
            AdvanceGame(110,false);
            Tests.Check(playGame.Screen==GamePhase.Waiting && playGame.Y==playGame.Ground,"wait on ground");
            playBoard.Press(new Point(playGame.Pad,playGame.Surface));
            Tests.Check(playGame.Screen==GamePhase.Running && playGame.Hearts==2,"start at trampoline");
        }

        private void CheckDesktopPlay()
        {
            CheckFrameTiming();
            controller.ToGround();
            foreach(var item in ContextMenu.Items){
                var entry=item as MenuItem;
                if(entry!=null)Tests.Check(Array.IndexOf(new[]{"走一走","歇一会儿","睡一会儿","叫醒小鸡毛","回到桌面底部"},
                    Convert.ToString(entry.Header))<0,"removed manual menu commands");
            }
            foreach(double edge in new[]{0.0,Width}){
                controller.LandAfterPlay(edge);
                PositionChrome();
                double left=Canvas.GetLeft(actionBar)+root.RenderTransform.Value.OffsetX;
                Tests.Check(left>=3.99 && left+actionBar.Child.DesiredSize.Width<=Width-3.99,"all shortcuts inside work area");
            }
            Tests.Check(DiningTests.Find((Canvas)actionBar.Child,"探险")!=null,"travel on desktop");
            controller.LandAfterPlay(Width*.72);
            SetActionBarVisible(true);
            var host=(Canvas)Content;
            var button=DiningTests.Find((Canvas)actionBar.Child,"玩耍");
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,button));
            Tests.Check(Playing && renderingPlay && !frameTimer.IsEnabled && playBoard.Games.Open,"toolbar enters play");
            Tests.Check(host.Children.Count==2 && root.Visibility==Visibility.Hidden && playSurface.Child==playSession.Host &&
                playSession.Host.Children.Contains(playBoard) && playSession.Host.Children.Contains(playSession),
                "play is part of the pet window");
            Tests.Check(playBoard.Games.Count==2 && playBoard.Games.Selected.Name=="接住小鸡毛",
                "both games in the picker, trampoline first");
            Tests.Check(playGame.Best==0 && Math.Abs(playGame.StartX*playScale-controller.PetX)<.1 &&
                playGame.StartPad<playGame.StartX,"restore actual pet location, face inwards");
            playBoard.Advance(.18);
            playBoard.KeyPress(Key.Escape);
            playBoard.Advance(.4);
            AdvancePlay(0);
            Tests.Check(!Playing && !renderingPlay && host.Children.Count==1 && root.Visibility==Visibility.Visible &&
                actionBar.IsHitTestVisible && !Focusable,"reverse to normal pet and restore input");

            foreach(var item in ContextMenu.Items)
            {
                var entry=item as MenuItem;
                if(entry!=null && Convert.ToString(entry.Header).Contains("玩耍"))entry.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent,entry));
            }
            Tests.Check(Playing && playBoard.Games.Open,"context menu shares picker");
            SelectGame();
            AdvanceGame(211,true);
            PausePlay(null,null);
            double time=playGame.Elapsed;
            AdvanceGame(20,true);
            Tests.Check(playGame.Screen==GamePhase.Paused && !renderingPlay && time==playGame.Elapsed,"focus loss pauses");
            playBoard.KeyPress(Key.Space);
            Tests.Check(renderingPlay && playGame.Screen==GamePhase.Running,"resume with space");
            playBoard.KeyPress(Key.Escape);
            AdvanceGame(200,false);
            double landing=playGame.StartX*playScale;
            AdvancePlay(0);
            Tests.Check(!Playing && Math.Abs(landing-controller.PetX)<1 && state.Energy==80 && state.Affection==28 &&
                state.CatchBest==0 && state.Hunger>75.9,"midair cancel lands without settlement");

            state.Kitchen.Warm=2;
            controller.Behavior.Ask(Invitation.Play);
            controller.Mouse.Down(new Point(),false,5);
            controller.Mouse.Up(5.1);
            Tests.Check(Playing && playInvited && state.Kitchen.Warm==2,"click accepts invitation without spending it");
            SelectGame();
            AdvanceGame(5800,true);
            AdvancePlay(0);
            Tests.Check(playGame.Screen==GamePhase.Results && !renderingPlay && playGame.Elapsed==45 &&
                playGame.Score>0 && state.CatchBest==playGame.Score,"natural finish and best score");
            Tests.Check(state.Kitchen.Warm==1 && !playInvited && state.Affection==36 && state.Mood==76 &&
                state.Energy==75 && Math.Abs(state.Hunger-72)<.1,"one invited play with kitchen bonus");
            var saved=PetAttributes.Load(stateFile);
            Tests.Check(saved.CatchBest==state.CatchBest && saved.Energy==75 && saved.Kitchen.Warm==1,
                "save results before leaving summary");
            CheckSummary();
            playBoard.KeyPress(Key.Enter);
            AdvanceGame(1500,false);
            Tests.Check(playGame.Screen==GamePhase.Results && playGame.Hearts==0 && state.Affection==36 &&
                state.Energy==75 && state.Kitchen.Warm==1 && state.CatchBest==saved.CatchBest,"short replay scores only");
            lastPlayReward-=16;
            playBoard.KeyPress(Key.Enter);
            AdvanceGame(1500,false);
            Tests.Check(state.Kitchen.Warm==1 && state.Affection==40 && state.Energy==70,"replay cannot repeat invitation");
            state.Hunger=19;
            playBoard.KeyPress(Key.Enter);
            AdvanceGame(100,false);
            AdvancePlay(0);
            Tests.Check(!Playing && messageTimer.IsEnabled && state.Energy==70,"hungry replay returns to pet");
            Play();
            Tests.Check(!Playing,"hungry pet declines new play");
            state.Hunger=76;
            Play();
            HidePet();
            Tests.Check(!Playing && !renderingPlay && !frameTimer.IsEnabled,"hide while playing");
            Play();
        }

        private void CheckSummary()
        {
            playSurface.Measure(new Size(Width,Height));
            playSurface.Arrange(new Rect(0,0,Width,Height));
            playSurface.UpdateLayout();
            Tests.Check(VisualTreeHelper.HitTest(playSurface,new Point(2,2))==null,"no hit surface over desktop");
            var end=new Point((playBoard.BarX+56)*playScale,(playBoard.BarY+21)*playScale);
            Tests.Check(VisualTreeHelper.HitTest(playSurface,end)!=null,"summary buttons are reachable");
            if(Environment.GetEnvironmentVariable("XJM_PLAY_PROOFS")!="1")return;
            var image=new RenderTargetBitmap((int)Width,(int)Height,96,96,PixelFormats.Pbgra32);
            image.Render(playSurface);
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(image));
            Directory.CreateDirectory("checkpoints");
            using(var stream=File.Create("checkpoints/play-summary.png"))png.Save(stream);
        }
    }
}
