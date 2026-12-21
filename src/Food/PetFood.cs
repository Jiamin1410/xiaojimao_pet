using System;
using System.Windows;

namespace XiaoJiMaoDesktopPet
{
    internal sealed partial class PetWindow
    {
        private FoodDrag foodDrag;
        private string biteChanges;
        private static string DropHint { get { return Lang.T("松开鼠标，给我尝尝！"); } }
        private double mealClock;
        private Meal bite;
        private bool Serving {get {return sprite.Meal!=null && sprite.Meal.State!=Phase.Idle;}}

        private bool CanServe()
        {
            return IsVisible && !Travelling && !Playing && !controller.IsFalling && controller.Mouse.Current==Gesture.None;
        }

        private void RefreshDelivery()
        {
            if(sprite.Meal.Time==0)mealClock=controller.Time;
            if(sprite.Meal.State==Phase.Drag&&sprite.Meal.Near){
                if(speech.Text!=DropHint&&!state.Trip.HasGift&&!state.IsFull)Say(DropHint,8);
            }else if(speech.Text==DropHint){
                messageTimer.Stop();speech.Text="";speechBubble.Visibility=Visibility.Collapsed;
                PositionChrome();
            }
            sprite.InvalidateVisual();
        }

        private void ShowMeal(Meal meal,string changes)
        {
            biteChanges=changes;
            if(book!=null)book.RefreshBenefit();
            var motion=sprite.Meal;
            if(motion.State!=Phase.Drag)
            {
                // A button feed enters beside the muzzle, then uses the same bite sequence.
                motion.BeginDelivery(meal.Food,new Point(42,196));
            }
            motion.Resolve(meal.Refused,meal.Reaction);
            mealClock=controller.Time;
            bite=meal.Refused?null:meal;
            if(meal.Refused)
            {
                controller.Act(meal.Reaction??"Blink",0);
                PlaySfx(SoundKind.Pout);
                Say(meal.Message,4);
            }
            else
            {
                controller.Behavior.Eat(meal.Reaction,MealMotion.Approach);
                PlaySfx(SoundKind.Eat);
                Say(motion.Drink?Lang.T("咕嘟，咕嘟……"):Lang.T("啊呜～"),4);
            }
            sprite.WaitingForWake=controller.Behavior.State==PetMode.Waking || controller.Behavior.Animation=="Land";
            sprite.InvalidateVisual();
            RefreshStatus();
        }

        private void StopMeal()
        {
            if(!Serving) return;
            if(foodDrag!=null) foodDrag.Cancel();
            sprite.Meal.Stop();
            sprite.WaitingForWake=false;
            bite=null;
            sprite.InvalidateVisual();
        }

        private void TickMeal()
        {
            if(!Serving) return;
            var motion=sprite.Meal;
            var behavior=controller.Behavior;
            double now=controller.Time, dt=Math.Min(.1,Math.Max(0,now-mealClock));
            mealClock=now;
            bool waiting=behavior.State==PetMode.Waking || behavior.Animation=="Land";
            sprite.WaitingForWake=waiting || behavior.IsAsleep;
            if(motion.Eating || motion.State==Phase.Refused)
            {
                if(waiting) return;
                string clip=motion.Eating?"Feed":motion.Follow??"Blink";
                if(behavior.Animation!=clip && behavior.Animation!=motion.Follow &&
                    !(behavior.State==PetMode.Idle && (motion.State==Phase.Refused || motion.Time>=motion.FollowAt-.11)))
                {
                    StopMeal();
                    return;
                }
            }
            motion.Advance(dt);
            if(bite!=null && motion.Eating && motion.Time>=MealMotion.LastBite)
            {
                ShowEffect(biteChanges);
                Say(bite.Message,5);
                bite=null;
            }
            sprite.InvalidateVisual();
        }
    }
}
