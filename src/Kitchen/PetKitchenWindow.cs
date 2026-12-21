using System;
using System.Windows;
using System.Windows.Controls;
using XiaoJiMaoDesktopPet.Combined;
using XiaoJiMaoDesktopPet.Kitchen;

namespace XiaoJiMaoDesktopPet
{
    internal sealed partial class PetWindow
    {
        private Window kitchenWindow;
        private DiningPanel kitchenPanel;

        private void Feed() {OpenDining(state.Trip.Away?DiningPanel.Tab.Supply:DiningPanel.Tab.Basket);}
        private void OpenKitchen() {if(!Travelling)OpenDining(DiningPanel.Tab.Stove);}

        private void OpenDining(DiningPanel.Tab tab)
        {
            if(crossing)return;
            if(kitchenWindow==null){
                if(sprite.Meal==null)sprite.Meal=controller.CreateMeal();
                var kitchen=state.Kitchen;
                kitchen.Ready=()=>CanServe()&&(!Serving||sprite.Meal.State==Phase.Drag);
                kitchen.Invited=()=>controller.Behavior.Request==Invitation.Snack;
                kitchen.ReplaceBenefit=ConfirmBenefit;
                kitchen.Save=delegate {
                    if(!state.Save(stateFile))return false;
                    RefreshStatus();
                    return true;
                };
                kitchenPanel=new DiningPanel(state,tab,personalityRandom,()=>Serving,ShowMeal,CookReaction);
                kitchenPanel.PreviewTrip=delegate(Destination route){
                    OpenBook();
                    if(route!=null) book.Preview(route);
                };
                foodDrag=new FoodDrag(kitchenPanel,kitchenPanel.CanDrag,kitchenPanel.Offer,sprite.Meal,
                    screen=>sprite.MealPoint(sprite.PointFromScreen(screen)),()=>CanServe()&&!Serving,RefreshDelivery);
                kitchenPanel.PressFood+=foodDrag.Press;
                Rect area=controller.Area();
                // The desktop pet remains outside the window, available as a drop target.
                double x=Left+root.RenderTransform.Value.OffsetX+controller.StandingBounds.Left+controller.StandingBounds.Width/2;
                double width=area.Width-40;
                if(!Travelling){
                    double side=Math.Max(x-area.Left,area.Right-x)-174;
                    width=Math.Min(width,Math.Max(640,side));
                }
                double scale=Math.Min(1,Math.Min(width/DiningPanel.PanelWidth,(area.Height-64)/DiningPanel.H));
                kitchenWindow=new Window {
                    Title=Lang.T("小鸡毛 · 食物篮与小厨房"),Icon=Sprites.Meals[18],
                    SizeToContent=SizeToContent.WidthAndHeight,ResizeMode=ResizeMode.CanMinimize,
                    WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=kitchenPanel.Background,
                    Content=new Viewbox {Child=kitchenPanel,Width=DiningPanel.PanelWidth*scale,Height=DiningPanel.H*scale}
                };
                kitchenWindow.Deactivated+=delegate {if(foodDrag!=null)foodDrag.Cancel();};
                kitchenWindow.Closed+=delegate {
                    kitchenPanel.Close();
                    foodDrag.Cancel();
                    if(sprite.Meal.State==Phase.Return)StopMeal();
                    kitchenPanel=null;kitchenWindow=null;foodDrag=null;
                };
                kitchenWindow.Show();
                double w=kitchenWindow.ActualWidth;
                if(!Travelling){
                    double side=x-area.Left>=area.Right-x?x-w-148:x+148;
                    kitchenWindow.Left=Math.Max(area.Left,Math.Min(side,area.Right-w));
                }
                kitchenWindow.Top=area.Top+Math.Max(0,(area.Height-kitchenWindow.ActualHeight)/2);
                kitchenPanel.StartClock();
                RefreshStatus();
            }else{
                if(!foodDrag.Holding)kitchenPanel.Open(tab);
                if(kitchenWindow.WindowState==WindowState.Minimized)kitchenWindow.WindowState=WindowState.Normal;
            }
            kitchenWindow.Activate();
        }

        private void CookReaction(string animation)
        {
            if(animation=="Jump"||animation=="Happy") PlaySfx(SoundKind.Cook);
            if(!CanServe()||Serving||controller.Behavior.IsCalling||state.Trip.HasGift||controller.Behavior.Request!=Invitation.None||
                controller.Behavior.IsAsleep||controller.Behavior.State==PetMode.Waking)return;
            controller.Act(animation,0);
        }

        private bool? ConfirmBenefit(string oldEffect,string newEffect)
        {
            var choice=MessageBox.Show(kitchenWindow,
                Lang.T("下次探险已有「")+oldEffect+Lang.T("」，要换成「")+newEffect+Lang.T("」吗？\n\n选“否”会照常喂食，保留原效果。选“取消”会收回料理。"),
                Lang.T("下次探险效果"),MessageBoxButton.YesNoCancel,MessageBoxImage.Question,MessageBoxResult.No);
            if(choice==MessageBoxResult.Cancel)return null;
            return choice==MessageBoxResult.Yes;
        }
    }
}
