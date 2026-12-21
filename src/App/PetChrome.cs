using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using XiaoJiMaoDesktopPet.Combined;

namespace XiaoJiMaoDesktopPet
{
    internal sealed partial class PetWindow
    {
        private string lastHint;
        private double lastChromeX, lastChromeY;
        private void BuildChrome()
        {
            PetTypography.Apply(speech);
            PetTypography.Apply(modeText);
            PetTypography.Apply(effectText);
            speechBubble.Background=Color("#FFF9ED");speechBubble.BorderBrush=Color("#D4AE77");
            speechBubble.BorderThickness=new Thickness(1);speechBubble.CornerRadius=new CornerRadius(9);
            speechBubble.Padding=new Thickness(7,3,7,3);speechBubble.Child=speech;
            speech.Foreground=Color("#5B402F");speech.FontSize=14;
            speech.TextWrapping=TextWrapping.Wrap;speech.TextAlignment=TextAlignment.Center;
            speechBubble.Visibility=Visibility.Collapsed;
            root.Children.Add(speechBubble);
            modeText.Foreground=Color("#9A7658");modeText.FontSize=12;
            root.Children.Add(modeText);

            effectText.FontSize=16;effectText.Foreground=Color("#442F23");
            effectText.TextAlignment=TextAlignment.Center;effectText.TextWrapping=TextWrapping.Wrap;
            effectBubble.Child=effectText;effectBubble.Background=Color("#FFFDF7");
            effectBubble.Padding=new Thickness(12,8,12,8);effectBubble.CornerRadius=new CornerRadius(15);
            effectBubble.BorderThickness=new Thickness(1);effectBubble.BorderBrush=Color("#E7D3B1");
            effectBubble.Visibility=Visibility.Collapsed;effectBubble.IsHitTestVisible=false;
            root.Children.Add(effectBubble);
            actionBar.Opacity=0;actionBar.IsHitTestVisible=false;root.Children.Add(actionBar);
            statusCard.Visibility=Visibility.Collapsed;root.Children.Add(statusCard);
        }
        private void ShowEffect(string text)
        {
            if(string.IsNullOrEmpty(text))return;
            effectText.Text=text;effectText.FontSize=text.Length>27?12:16;
            effectBubble.Visibility=Visibility.Visible;
            effectUntil=DateTime.Now.AddSeconds(1.7);
            SetActionBarVisible(false);
            PositionChrome();
        }
        private void ClearEffect()
        {
            effectBubble.Visibility=Visibility.Collapsed;
            PositionChrome();
        }
        private string StatusHint()
        {
            if(state.Kitchen.Pending!=null)return state.Kitchen.Pending.Bad?Lang.T("唔……这次闻起来有点怪。"):Lang.T("出锅啦，闻起来好香呀～");
            if(state.Kitchen.Busy)return Lang.T("咕嘟咕嘟，好期待呀！");
            switch(controller.Behavior.Request){
                case Invitation.Play:return Lang.T("陪我玩一会儿，好不好？");
                case Invitation.Snack:return Lang.T("想吃一口小零食～");
                case Invitation.Pet:return Lang.T("摸摸我的脑袋吧～");
            }
            if(state.Hunger<PetAttributes.LowHunger)return Lang.T("太饿啦，先吃点东西再玩吧。");
            if(state.IsFull)return Lang.T("肚子饱饱的，等一会儿再喂吧。");
            if(state.IsTired)return Lang.T("有点累了，想吃点补充精力的。");
            if(state.Mood<55)return Lang.T("今天想吃点甜的～");
            if(state.CanCall&&state.DesktopCalls&&!callUnavailable)return Lang.T("桌面右键菜单旁点「呼唤小鸡毛」");
            return IsNight()?Lang.T("有点困了，明早再一起玩吧。"):Lang.T("今天想做点什么好吃的？");
        }
        private void RefreshStatus()
        {
            RefreshProfile();
            SyncDesktopCall();
            bool night=IsNight();
            modeText.Text=statusOpen?"":state.Personality.Today!=null?state.Personality.Today.Name:night?Lang.T("☾ 夜晚"):Lang.T("☀ 白天");
            lastHint=StatusHint();
            actionBar.Child=DiningPanel.Shortcuts(state,statusOpen,!state.Food.Claimed(DateTime.Now),Feed,Play,OpenBook,ToggleStatus);
            statusCard.Child=statusOpen?DiningPanel.StatusCard(state,lastHint,night,BondLabel(),SwitchLanguage):null;
            PositionChrome();
        }

        private const double ChromeMaxWidth=315;
        private void FollowChrome()
        {
            var pos=root.RenderTransform.Value;
            double x=pos.OffsetX, y=pos.OffsetY;
            if(x==lastChromeX && y==lastChromeY)return;
            // Reposition at horizontal edges or when vertical position changes (e.g. window perching).
            if(y!=lastChromeY){PositionChrome();return;}
            double center=controller.StandingBounds.Left+controller.StandingBounds.Width/2;
            double margin=ChromeMaxWidth/2+4;
            double min=margin-center,max=Width-margin-center;
            if(x<min||x>max||lastChromeX<min||lastChromeX>max)PositionChrome();
        }

        private void PositionChrome()
        {
            Rect pet=controller.StandingBounds;
            // The transparent window covers the whole work area. The moving root is only 250 DIPs wide.
            // Clamp to the screen, not to that smaller root, so a full-size card fits above the pet.
            var pos=root.RenderTransform.Value;
            lastChromeX=pos.OffsetX;
            lastChromeY=pos.OffsetY;
            double room=IsLoaded?Width:Math.Max(304,Width);
            double center=pet.Left+pet.Width/2;
            Action<FrameworkElement,double> place=delegate(FrameworkElement item,double y){
                double width=item.DesiredSize.Width;
                double x=Math.Max(4-pos.OffsetX,Math.Min(center-width/2,room-width-4-pos.OffsetX));
                Canvas.SetLeft(item,x);Canvas.SetTop(item,y);
            };
            double top=reward.Active?Canvas.GetTop(reward):pet.Top-sprite.DecorationRise;
            var available=new Size(ChromeMaxWidth,double.PositiveInfinity);
            actionBar.Measure(available);
            double actionTop=top-ChromeGap-actionBar.DesiredSize.Height;
            place(actionBar,actionTop);
            double anchor=actionBar.IsHitTestVisible?actionTop:top;
            if(effectBubble.Visibility==Visibility.Visible){
                effectBubble.Measure(available);
                place(effectBubble,actionTop+5);anchor=actionTop;
            }
            speechBubble.MaxWidth=Math.Min(pet.Width+44,254);
            speechBubble.Measure(available);
            double message=speechBubble.Visibility==Visibility.Visible?speechBubble.DesiredSize.Height+ChromeGap:0;
            if(statusOpen&&statusCard.Child!=null){
                var card=(FrameworkElement)statusCard.Child;
                double space=pos.OffsetY+actionTop-ChromeGap-message-6;
                double scale=IsLoaded?Math.Max(.6,Math.Min(1,space/card.Height)):1;
                if(Math.Abs(statusCard.LayoutTransform.Value.M11-scale)>.001)
                    statusCard.LayoutTransform=scale==1?Transform.Identity:new ScaleTransform(scale,scale);
                statusCard.Measure(available);
                anchor=actionTop-ChromeGap-statusCard.DesiredSize.Height;
                place(statusCard,anchor);
            }
            if(crossing)anchor=Canvas.GetTop(traveller);
            place(speechBubble,Math.Max(3-pos.OffsetY,anchor-message));
            modeText.Measure(available);
            double labelWidth=modeText.DesiredSize.Width;
            Canvas.SetLeft(modeText,pos.OffsetX+pet.Right+5+labelWidth<=room?pet.Right+5:pet.Left-labelWidth-5);
            Canvas.SetTop(modeText,pet.Top+2);
        }
    }
}
