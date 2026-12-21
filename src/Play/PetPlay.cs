using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using XiaoJiMaoDesktopPet.Combined;
using GameButton = XiaoJiMaoDesktopPet.Catch.Button;
using GamePhase = XiaoJiMaoDesktopPet.Catch.Phase;

namespace XiaoJiMaoDesktopPet
{
    internal sealed partial class PetWindow
    {
        private Catch.Round playGame;
        private Catch.Board playBoard;
        private Catch.RunSurface playSession;
        private Viewbox playSurface;
        private bool playInvited, renderingPlay, previousFocusable;
        private double playScale, playTop, lastPlayReward=double.NegativeInfinity;
        private string playMessage;
        private bool Playing { get { return playBoard!=null; } }

        private bool CanStartRound()
        {
            state.ApplyElapsed();
            if(state.PlayAffectionGain>0)return true;
            playMessage=Lang.T("太饿了，先吃点东西吧～");
            return false;
        }

        private void Play()
        {
            if(Playing || closing || Travelling || controller.Mouse.Current!=Gesture.None)return;
            if(controller.IsFalling || Serving) { Say(Lang.T("等我一下，马上就好～")); return; }
            if(!CanStartRound()) { Say(playMessage); playMessage=null; return; }

            playInvited=controller.Behavior.Request==Invitation.Play;
            controller.Behavior.ArriveHome();
            controller.ToGround();
            StopDesktopCall();
            StopFrameSource();
            messageTimer.Stop();
            speechBubble.Visibility=statusCard.Visibility=Visibility.Collapsed;
            statusOpen=false;
            ClearEffect();

            // Use the pet's existing transparent window and the same foot anchor.
            // Only shrink the playing field on very small work areas.
            playScale=Math.Min(1,Math.Min(Width/960,Height/640));
            playTop=Top;
            playGame=new Catch.Round(personalityRandom,Width/playScale,Height/playScale,controller.PetX/playScale);
            playGame.Best=state.CatchBest;
            playGame.Finished+=SettlePlay;
            playSession=controller.CreatePlaySurface(playGame,personalityRandom);
            playSession.ScaleTrack(Catch.RunSurface.FitScale(Width,Height)/playScale);
            playSession.Race.Best=state.RunBest;
            playSession.Race.Finished+=SettlePlay;
            playBoard=playSession.Menu;
            var bounds=controller.StandingBounds;
            playBoard.BarOffset=new Vector(root.RenderTransform.Value.OffsetX+bounds.Left+bounds.Width/2-controller.PetX,
                root.RenderTransform.Value.OffsetY+bounds.Top-ChromeGap-Catch.Board.BarBottom-3-(Height-TaskbarGap-155));
            playBoard.CanStart=CanStartRound;
            playSession.Changed+=SyncPlay;
            playBoard.ExitRequested+=EndPlay;
            playBoard.TravelRequested+=TravelFromPlay;
            playSurface=new Viewbox { Width=Width, Height=Height, Child=playSession.Host };
            Canvas.SetBottom(playSurface,0);
            root.Visibility=Visibility.Hidden;
            ((Canvas)Content).Children.Add(playSurface);
            previousFocusable=Focusable;
            Focusable=true;
            if(IsVisible) { Activate(); playSession.Host.Focus(); }
            playBoard.Activate(GameButton.Play);
        }

        private void PlayKeyDown(object sender,KeyEventArgs e)
        {
            if(!Playing || Keyboard.Modifiers!=ModifierKeys.None)return;
            if(!e.IsRepeat)playSession.KeyDownGame(e.Key);
            e.Handled=true;
        }

        private void PlayKeyUp(object sender,KeyEventArgs e)
        {
            if(Playing && playSession.Active)playSession.KeyUpGame(e.Key);
        }

        private void PausePlay(object sender,EventArgs e)
        {
            if(Playing)playSession.Deactivate();
        }

        // Crop only the transparent window. The game coordinates stay anchored
        // to the same desktop floor and the pet's saved position is untouched.
        private void SetPlayHeight(double height)
        {
            double top=playTop+playSurface.Height-height;
            if(Height!=height)Height=height;
            if(Top!=top)Top=top;
        }

        private void SyncPlay()
        {
            SetPlayHeight(playSession.WindowHeight(playSurface.Height));
            playSession.ResetClock();
            bool run=playSession.Live;
            if(run==renderingPlay)return;
            if(run)CompositionTarget.Rendering+=RenderPlay;
            else CompositionTarget.Rendering-=RenderPlay;
            renderingPlay=run;
        }

        private void RenderPlay(object sender,EventArgs e)
        {
            AdvancePlay(((RenderingEventArgs)e).RenderingTime.TotalSeconds);
        }

        private void AdvancePlay(double timestamp)
        {
            if(!renderingPlay)return;
            playSession.Frame(timestamp);
            if(!playSession.Active && playGame.Screen==GamePhase.Title && !playBoard.Games.Visible)EndPlay();
            else if(!playSession.Live)SyncPlay();
        }

        // Only natural finishes reach this callback. Both games share the
        // reward cooldown but keep separate records, even on quick replays.
        private void SettlePlay()
        {
            state.ApplyElapsed();
            PlaySfx(SoundKind.Score);
            if(playSession.Active)state.RunBest=playSession.Race.Best;
            else state.CatchBest=playGame.Best;
            if(state.PlayAffectionGain==0) playBoard.SummaryNote=Lang.T("肚子饿啦，先吃点东西吧～");
            else if(controller.Time-lastPlayReward<15) playBoard.SummaryNote=Lang.T("这局只计分，休息一下～");
            else
            {
                var before=DiningPanel.Values(state);
                state.Play(playInvited);
                lastPlayReward=controller.Time;
                playBoard.SummaryNote=DiningPanel.Changes(before,state);
            }
            playInvited=false;
            if(!state.Save(stateFile))playMessage=Lang.T("这次进度暂未保存，会自动重试。");
            RefreshProfile();
        }

        private void TravelFromPlay()
        {
            EndPlay();
            OpenBook();
        }

        private void EndPlay()
        {
            if(!Playing)return;
            CompositionTarget.Rendering-=RenderPlay;
            renderingPlay=false;
            playGame.Finished-=SettlePlay;
            playSession.Race.Finished-=SettlePlay;
            playSession.Changed-=SyncPlay;
            playBoard.ExitRequested-=EndPlay;
            playBoard.TravelRequested-=TravelFromPlay;
            playSession.Release();
            SetPlayHeight(playSurface.Height);
            ((Canvas)Content).Children.Remove(playSurface);
            Focusable=previousFocusable;
            controller.LandAfterPlay(playGame.StartX*playScale);
            playBoard=null;
            playSession=null;
            playGame=null;
            playSurface=null;
            root.Visibility=Visibility.Visible;
            if(closing)return;
            hoverUntil=controller.Time+1.2;
            SetActionBarVisible(true);
            RefreshStatus();
            if(playMessage!=null) { Say(playMessage); playMessage=null; }
            SyncFrameSource();
        }
    }
}
