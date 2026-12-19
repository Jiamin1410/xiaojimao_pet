using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using XiaoJiMaoDesktopPet.Kitchen;

namespace XiaoJiMaoDesktopPet.Combined
{
    // The released build mounts only the kitchen. Pet controls live on the transparent desktop.
    internal sealed partial class DiningPanel
    {
        readonly Func<bool> serving;
        readonly Action<Meal,string> react;
        readonly Action<string> animate;
        readonly DispatcherTimer timer=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(40)};
        internal event Action<Button,int,MouseButtonEventArgs> PressFood;
        double[] before;
        bool renderedActing,handling;
        double nextRefresh;
        bool Acting {get{return serving();}}
        internal Tab Page {get{return tab;}}
        internal Canvas Surface {get{return body;}}

        internal DiningPanel(PetAttributes state,Tab requested,Random rng,Func<bool> serving,
            Action<Meal,string> react,Action<string> animate)
        {
            pet=state;random=rng;this.serving=serving;this.react=react;this.animate=animate;
            pet.ApplyElapsed();
            InitializePanel(0);
            k.Respond=delegate(Meal meal){
                react(meal,before==null?"":Changes(before,pet));
            };
            tab=pet.Trip.Away?Tab.Supply:result!=null?Tab.Stove:requested;
            pick=k.Invited!=null&&k.Invited()?pet.Food.RequestedSnack():0;
            note=result==null?"":Lang.T("上次出锅的料理还在，请选择保留或丢弃。");
            Render();
            timer.Tick+=delegate{Tick(watch.Elapsed.TotalSeconds);};
        }
        internal void StartClock() {timer.Start();}
        internal void Close()
        {
            timer.Stop();
            // Pots still in progress have not spent anything. Finished dishes are in the save.
            k.Cancel();k.Respond=null;
        }
        void UpdateHost()
        {
            renderedActing=Acting;
            if(view.Away)Write(body,Lang.T("探险中"),L+252,14,96,48,14,Muted,true);
        }
        void RenderFooter()
        {
            Pic(body,marks[0],676,640,20);
            Write(body,Lang.T("饱腹 ")+view.Hunger+" / 100",704,631,135,40,14,Pine,true);
            if(view.WaitSeconds>0)Write(body,view.WaitSeconds+Lang.T(" 秒"),813,631,58,40,13,Muted,true,true);
        }
        void UpdateClock()
        {
            if(handling||IsMouseCaptureWithin||clock<nextRefresh)return;
            nextRefresh=clock+.22;
            DateTime now=DateTime.Now;
            if(!Locked&&day!=now.Date){note=Lang.T("今天的补给已送到。");Render();return;}
            if(pet.DisplayHunger!=view.Hunger||renderedActing!=Acting||view.WaitSeconds!=Pantry.Wait(pet,now))Render();
        }
        partial void AnimateCooking(string action) {if(animate!=null)animate(action);}
        void BindDrag(Button b,int id)
        {
            b.PreviewMouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
                if(PressFood!=null)PressFood(b,id,e);
            };
        }
        internal bool CanDrag(int id)
        {
            if(tab!=Tab.Basket||Locked||handling||pet.Trip.Away||id<0||
                id>=FirstDish+Cooking.Dishes.Length||Pantry.Wait(pet,DateTime.Now)>0)return false;
            if(Cooked(id))return k.Left(id-FirstDish)>0;
            return pet.Food.Quantity(id)!=0&&(Raw(id)<0||k.Free(Raw(id))>0);
        }
        void FeedClicked(){if(!Acting)Offer(pick);}
        internal bool Offer(int id)
        {
            if(!CanDrag(id))return false;
            if(id!=pick){variant=0;pick=id;}
            pet.ApplyElapsed();
            if(pet.IsFull){
                note=Lang.T("肚子已经饱饱啦！");
                react(new Meal{Food=id,Refused=true,Message=note},"");
                Render();return true;
            }
            if(Cooked(id)){
                var stocks=k.Stock(id-FirstDish);
                return UseDish(stocks[variant].Food,true);
            }
            before=Values(pet);
            bool ok=k.OfferRaw(id,random);
            note=k.Feedback;Render();return ok;
        }
        bool UseDish(Recipe r,bool eat)
        {
            if(tab!=Tab.Basket||pet.Trip.Away||Locked||handling)return false;
            before=Values(pet);
            // The confirmation for a conflicting travel benefit may run a nested UI loop.
            handling=true;
            bool ok;
            try {ok=k.Consume(r,eat);}
            finally {handling=false;}
            if(ok){
                variant=0;
                Locate();
                if(pick<0){filter=0;pick=0;}
            }
            note=k.Feedback;Render();return ok;
        }
    }
}
