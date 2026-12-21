using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace XiaoJiMaoDesktopPet
{
    internal sealed partial class PetWindow
    {
        private readonly TravelArt travelArt=new TravelArt();
        private readonly DispatcherTimer tripTimer=new DispatcherTimer();
        private readonly Image traveller=new Image {IsHitTestVisible=false};
        private readonly TreasureReward reward=new TreasureReward();
        private TravelBook book;
        private bool crossing, exitLeft, tripInitialized;
        private double crossingStart, distance, walkSeconds, goodbye;
        private DateTime homecomingUntil;
        private bool Travelling {get{return crossing || state.Trip.Away;}}

        private void RestoreTrip()
        {
            if(tripInitialized) return;
            tripInitialized=true;
            traveller.Width=TravelArt.Width*0.84;
            traveller.Height=TravelArt.Height*0.84;
            traveller.RenderTransformOrigin=new Point(0.5,0.5);
            RenderOptions.SetBitmapScalingMode(traveller,BitmapScalingMode.NearestNeighbor);
            Canvas.SetLeft(traveller,Canvas.GetLeft(dog)+Canvas.GetLeft(sprite)+(sprite.Width-traveller.Width)/2);
            Canvas.SetTop(traveller,Canvas.GetTop(dog)+168-TravelArt.FootY*0.84);
            root.Children.Add(traveller);
            traveller.Visibility=Visibility.Collapsed;
            root.Children.Add(reward);
            reward.Clicked+=CollectGift;
            if(state.Trip.HasGift) ShowGift();
            tripTimer.Interval=TimeSpan.FromSeconds(10);
            tripTimer.Tick+=delegate {
                if(DateTime.UtcNow>=state.Trip.DueUtc) ReturnHome(false);
                else if(book!=null) book.UpdateClock();
            };
            if(!state.Trip.Away) return;
            if(DateTime.UtcNow>=state.Trip.DueUtc) ReturnHome(false);
            else StayAway();
        }

        private void OpenBook()
        {
            if(book==null)
            {
                book=new TravelBook(state.Trip,travelArt.Standing,ChangeTrip);
                book.Closed+=delegate {book=null;};
                book.Show();
            }
            if(book.WindowState==WindowState.Minimized) book.WindowState=WindowState.Normal;
            book.Activate();
        }

        private void ChangeTrip(bool recall,Destination route)
        {
            if(reward.Active && !state.Trip.HasGift) TickGift();
            if(crossing || Playing || (reward.Active && !state.Trip.HasGift) || controller.IsFalling || controller.Mouse.Current!=Gesture.None)
            {
                MessageBox.Show(book,Lang.T("等我站稳再试一次吧。"),Lang.T("小鸡毛"));
                return;
            }
            if(state.Trip.HasGift)
            {
                book.Close();
                ShowPet();
                Say(state.Trip.Report,5);
                return;
            }
            if(recall) {ReturnHome(true);return;}
            double curiosity=state.Curiosity;
            if(route==null || !state.Trip.Start(state,DateTime.UtcNow,new Random(),route)) return;
            if(!state.Save(stateFile))
            {
                state.Trip.CancelUnsavedStart();
                state.Curiosity=curiosity;
                MessageBox.Show(book,Lang.T("行程保存失败，请检查存档目录是否可写。"),Lang.T("暂时无法出发"));
                return;
            }
            book.Close();
            BeginCrossing();
            var p=state.Personality;
            string bye=p.Has(Trait.Clingy)?Lang.T("我会想你的！"):p.Has(Trait.Proud)?Lang.T("我就随便逛逛。"):p.Has(Trait.Sleepy)?Lang.T("先伸个懒腰……"):Lang.T("我出发啦！");
            Say(string.Format(Lang.T("去{0}啦！{1}{2} 见～"),route.Name,bye,state.Trip.DueUtc.ToLocalTime().ToString("HH:mm")));
        }

        private void BeginCrossing()
        {
            StopMeal();
            if(kitchenWindow!=null)kitchenWindow.Close();
            crossing=true;
            homecomingUntil=DateTime.MinValue;
            controller.Behavior.ArriveHome();
            if(!IsVisible) Show();
            controller.ToGround();
            StopDesktopCall();
            statusOpen=false;
            hoverUntil=0;
            statusCard.Visibility=Visibility.Collapsed;
            SetActionBarVisible(false);
            ContextMenu.IsOpen=false;
            root.IsHitTestVisible=false;
            root.Visibility=Visibility.Visible;
            dog.Visibility=modeText.Visibility=Visibility.Collapsed;
            ClearEffect();
            traveller.Visibility=Visibility.Visible;
            distance=controller.DistanceToExit(out exitLeft);
            walkSeconds=Math.Max(1.6,Math.Min(8,distance/85));
            bool faceLeft=state.Trip.Away?exitLeft:!exitLeft;
            traveller.RenderTransform=new ScaleTransform(faceLeft?1:-1,1);
            goodbye=0;
            if(state.Trip.Away)
            {
                var p=state.Personality;
                string action=p.Has(Trait.Playful)?"Jump":p.Has(Trait.Sleepy)?"Yawn":p.Has(Trait.Clingy)?"Wave":null;
                if(action!=null)
                {
                    goodbye=controller.Duration(action);
                    controller.Act(action,0);
                    controller.ResetFrameClock();
                    controller.UiEngaged=true;
                    traveller.Visibility=Visibility.Collapsed;
                    dog.Visibility=Visibility.Visible;
                }
            }
            crossingStart=controller.Time;
            AnimateTrip();
            SyncFrameSource();
        }

        private void AnimateTrip()
        {
            bool leaving=state.Trip.Away;
            double elapsed=controller.Time-crossingStart;
            if(elapsed<goodbye) { controller.Tick(); return; }
            elapsed-=goodbye;
            dog.Visibility=Visibility.Collapsed;
            traveller.Visibility=Visibility.Visible;
            double walking=elapsed-(leaving?1.6:0);
            double progress=Math.Max(0,Math.Min(1,walking/walkSeconds));
            controller.TravelOffset((exitLeft?-distance:distance)*(leaving?progress:1-progress));
            traveller.Source=progress>0 && progress<1 ?
                travelArt.Steps[(int)(walking*10)%travelArt.Steps.Length] : travelArt.Standing;
            if(leaving && walking>=0) speechBubble.Visibility=Visibility.Collapsed;
            if(elapsed<walkSeconds+1.6) return;
            crossing=false;
            if(leaving) {StayAway();return;}
            controller.RestorePosition();
            controller.Behavior.ArriveHome();
            controller.ResetFrameClock();
            controller.Tick();
            traveller.Visibility=Visibility.Collapsed;
            dog.Visibility=modeText.Visibility=Visibility.Visible;
            root.IsHitTestVisible=true;
            RefreshStatus();
            if(state.Trip.HasGift) ShowGift();
            else
            {
                Say(state.Trip.Report,7);
                if(state.Trip.Last==Expedition.Empty) homecomingUntil=DateTime.UtcNow.AddSeconds(16);
            }
        }

        private void ShowGift()
        {
            Rect pet=controller.StandingBounds;
            Canvas.SetLeft(reward,Math.Round(pet.Left+(pet.Width-reward.Width)/2));
            Canvas.SetTop(reward,Math.Round(pet.Top-sprite.DecorationRise-36-reward.Height/2));
            reward.Present(state.Trip.Last,controller.Time);
            modeText.Visibility=Visibility.Collapsed;
            PlaySfx(SoundKind.Gift);
            tray.Text=Lang.T("小鸡毛带回了礼物，点击头顶的宝物领取");
            Say(state.Trip.Report+(state.Trip.FoodReport.Length>0?Lang.T("\n点心也放进食物篮啦！"):""),6);
        }

        private void CollectGift()
        {
            if(Travelling || !state.Trip.HasGift || !reward.Active) return;
            int id=state.Trip.Last;
            if(!state.Trip.Claim(delegate { return state.Save(stateFile); }))
            {
                Say(Lang.T("旅行手帐没存好，礼物还在，再点一次试试～"),6);
                return;
            }
            reward.Collect(controller.Time);
            PlaySfx(SoundKind.Gift);
            RefreshStatus();
            tray.Text=Lang.T("小鸡毛桌面宠物");
            if(book!=null) book.Refresh();
            controller.Act("Petting",0);
            string thank=state.Personality.Has(Trait.Proud)?Lang.T("特意给你找的，才不是顺手呢！"):Lang.T("已收入旅行手帐！");
            if(state.Trip.LastRoute!=null && state.Trip.LastRoute.IsCape)
            {
                int visits=state.Trip.Record(state.Trip.LastRoute).Visits;
                if(visits==1 || visits==10) thank=Lang.T("小白寄来的信收进印章册啦！");
                if(visits==5) thank=Lang.T("翻开风铃花岬，看看我和小白的合影！");
            }
            Say(thank+"\n"+Expedition.Stories[id],7);
            homecomingUntil=DateTime.UtcNow.AddSeconds(16);
        }

        private void CheckHomecoming()
        {
            if(homecomingUntil==DateTime.MinValue) return;
            if(DateTime.UtcNow>=homecomingUntil || state.Personality.Quiet || controller.Mouse.Current!=Gesture.None)
            {
                homecomingUntil=DateTime.MinValue;
                return;
            }
            if(controller.UiEngaged || controller.SpeechBusy || controller.Behavior.State!=PetMode.Idle) return;
            homecomingUntil=DateTime.MinValue;
            if(state.Personality.Has(Trait.Clingy))
            {
                controller.Behavior.Ask(Invitation.Pet);
                state.Personality.Schedule(DateTime.UtcNow,personalityRandom);
            }
            else if(state.Personality.Has(Trait.Sleepy)) controller.Act("Yawn",0);
        }

        private void TickGift()
        {
            reward.Tick(controller.Time);
            if(!reward.Active)
            {
                modeText.Visibility=Visibility.Visible;
                PositionChrome();
            }
        }

        private void StayAway()
        {
            root.Visibility=Visibility.Collapsed;
            StopFrameSource();
            RefreshTrayText();
            tripTimer.Start();
        }

        private void RefreshTrayText()
        {
            tray.Text=state.Trip.Away?Lang.T("小鸡毛探险中 · ")+(state.Trip.Route==null?"":state.Trip.Route.Name+" · ")+
                state.Trip.DueUtc.ToLocalTime().ToString("M/d HH:mm")+Lang.T(" 回家"):
                state.Trip.HasGift?Lang.T("小鸡毛带回了礼物，点击头顶的宝物领取"):Title;
        }

        private void ReturnHome(bool recall)
        {
            state.ApplyElapsed();
            if(!state.FinishTrip(DateTime.UtcNow,recall)) return;
            RefreshProfile();
            tripTimer.Stop();
            tray.Text=Lang.T("小鸡毛桌面宠物");
            if(!state.Save(stateFile)) tray.ShowBalloonTip(5000,Lang.T("小鸡毛"),Lang.T("归来记录暂未保存，将自动重试。"),System.Windows.Forms.ToolTipIcon.Warning);
            if(book!=null)
            {
                if(recall) book.Close();
                else book.Refresh();
            }
            BeginCrossing();
        }
    }
}
