using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XiaoJiMaoDesktopPet.Combined;
using XiaoJiMaoDesktopPet.Kitchen;

namespace XiaoJiMaoDesktopPet
{
    internal static class DiningTests
    {
        static void Check(bool ok,string message){Tests.Check(ok,"dining: "+message);}
        internal static Button Find(Canvas root,string label)
        {
            return root.Children.OfType<Button>().SingleOrDefault(b=>AutomationProperties.GetName(b)==label);
        }
        internal static void Click(DiningPanel panel,params string[] labels)
        {
            foreach(string label in labels){
                Button b=Find(panel.Surface,label);
                Check(b!=null&&b.IsEnabled,"available "+label+" on "+panel.Page);
                b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,b));
            }
        }
        internal static DiningPanel Open(PetAttributes p,string file,Action<Meal,string> react,Action<string> animate=null)
        {
            p.Kitchen.Save=()=>p.Save(file);
            p.Kitchen.Ready=()=>true;
            p.Kitchen.Invited=()=>false;
            return new DiningPanel(p,DiningPanel.Tab.Basket,new Random(7),()=>false,react,animate);
        }

        internal static void Run(string file)
        {
            CheckShortcuts();
            var edge=new PetAttributes {Hunger=84.9};
            Check(edge.DisplayHunger==84&&!edge.IsFull,"below full");
            edge.Hunger=19.9;
            Check(edge.DisplayHunger==19&&edge.PlayAffectionGain==0,"below play threshold");
            var p=new PetAttributes{Hunger=38,Affection=64,Mood=72,Energy=56,Curiosity=48};
            p.Food.Read("FoodSeed","382");
            p.Food.Read("FoodTaste","0,0,3,1,1,2,4,2,1,3,0,0");
            p.Food.Read("FoodTasted","2,1,1,2,1,5,0,1,0,0,0,0,0,0,0,0,1");
            p.Food.Read("FoodStock","-1,5,5,4,7,9,2,4,1,3,4,0,6,6,5,4,3");
            var k=p.Kitchen;
            k.Save=()=>p.Save(file);k.Warm=2;p.Trip.Boost=1;
            Check(k.Pick(new[]{9,10,2})&&k.Begin()&&k.Finish().Id==8,"existing serving");
            p=PetAttributes.Load(file);k=p.Kitchen;
            int meals=0;
            string changes="";
            MealMotion motion=null;
            Action<Meal,string> react=(m,delta)=>{
                meals++;changes=delta;
                if(motion!=null)motion.Resolve(m.Refused,m.Reaction);
            };
            var panel=Open(p,file,react);
            Check(k.Left(8)==1&&k.Pending==null&&panel.CanDrag(5),"legacy inventory");
            Check(Find(panel.Surface,"模拟消食")==null&&Find(panel.Surface,"重置试玩")==null,"no demo actions");
            Check(p.Food.View(p,DateTime.Now).Hunger==38&&p.DisplayHunger==38,"same hunger in basket and status");
            Click(panel,"草莓");
            Capture(panel,p,"basket");
            int berries=p.Food.Quantity(5),rice=k.Quantity(10);
            k.Save=()=>false;
            Click(panel,"直接喂食");
            Check(p.Food.Quantity(5)==berries&&meals==0&&p.LastFed==DateTime.MinValue,"failed raw save");
            k.Save=()=>p.Save(file);
            Click(panel,"大米","放入锅中","鸡蛋","开始烹饪");
            panel.Tick(.6);panel.Close();
            Check(k.Quantity(10)==rice&&k.Count==0&&!k.Busy&&k.Total==1,"close while cooking");
            var reactions=new System.Collections.Generic.List<string>();
            panel=Open(p,file,react,reactions.Add);
            Click(panel,"大米","放入锅中","鸡蛋","胡萝卜","土豆","开始烹饪");
            panel.Tick(.67);
            Check(k.Busy&&!Find(panel.Surface,"食物篮").IsEnabled,"cooking locks tab");
            Capture(panel,p,"cooking");
            panel.Tick(3);panel.Tick(4);
            Check(k.Pending!=null&&k.Pending.Id==8&&k.Pending.Tier==2&&k.Left(8)==1&&k.Made(8)==2,"pending serving");
            Check(!panel.CanDrag(5)&&Find(panel.Surface,"直接喂食")==null&&!Find(panel.Surface,"玉米").IsEnabled,"stove never feeds");
            Check(reactions.SequenceEqual(new[]{"Expect","Jump"}),"one desktop reaction for each stage");
            Capture(panel,p,"result");
            panel.Close();
            p=PetAttributes.Load(file);k=p.Kitchen;
            reactions.Clear();
            panel=Open(p,file,react,reactions.Add);
            panel.Open(DiningPanel.Tab.Basket);panel.Tick(100);
            Check(panel.Page==DiningPanel.Tab.Stove&&k.Pending.Tier==2&&k.Left(8)==1&&k.Quantity(10)==rice-1,"pending across restarts");
            k.Save=()=>false;
            Click(panel,"保留");
            Check(k.Pending!=null&&k.Left(8)==1,"failed decision rolls back");
            k.Save=()=>p.Save(file);
            Click(panel,"保留","去食物篮");
            Check(k.Pending==null&&k.Left(8)==2&&k.Stock(8).Length==2&&!k.Decide(true)&&meals==0,"keep once");
            Capture(panel,p,"stored");
            Click(panel,"直接喂食");
            Check(k.Left(8)==1&&p.Trip.Boost==2&&meals==1&&changes.Contains("饱腹 +")&&!panel.CanDrag(5),"right serving and cooldown");
            p.LastFed=DateTime.MinValue;panel.Tick(102);
            using(var assets=new AssetManager(AppDomain.CurrentDomain.BaseDirectory)){
                motion=new MealMotion(assets,TravelArt.Read(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","food","food.png")));
                foreach(int food in new[]{5,FoodCatalog.Count+8}){
                    p.LastFed=DateTime.MinValue;
                    motion.BeginDelivery(food,new Point(0,0));motion.Move(MealMotion.Mouth);
                    FoodDrag.Complete(motion,false,panel.CanDrag,panel.Offer);
                    Check(motion.Eating,"drop from basket "+food);
                    motion.Stop();
                }
                motion=null;
            }
            Check(p.Food.Quantity(5)==berries-1&&k.Left(8)==0&&meals==3,"drag raw and cooked once");
            Click(panel,"做菜","牛奶","草莓","大鸡腿","开始烹饪");panel.Tick(106);
            Check(reactions.SequenceEqual(new[]{"Expect","Pout"}),"restoring does not replay reaction, failed dish pouts");
            Check(k.Pending.Bad&&k.Fresh.Contains(0)&&k.Made(0)==1,"failed recipe saved on reveal");
            panel.Close();
            p=PetAttributes.Load(file);k=p.Kitchen;
            panel=Open(p,file,react);
            double mood=p.Mood;
            Click(panel,"丢弃","大鸡腿","草莓","牛奶");
            Check(k.Pending==null&&k.Warn&&k.Left(0)==0&&p.Mood==mood&&k.Made(0)==1,"discard keeps warning without penalty");
            Click(panel,"清空","美食图鉴");
            Check(k.Fresh.Count==0&&PetAttributes.Load(file).Kitchen.Fresh.Count==0,"guide acknowledges");
            panel.Close();
            p.Trip.Start(p,DateTime.UtcNow,new Random(4));
            panel=Open(p,file,react);
            Check(panel.Page==DiningPanel.Tab.Supply&&!Find(panel.Surface,"做菜").IsEnabled,"away opens supplies");
            Click(panel,"领取今日补给","去食物篮看看");
            Check(p.Food.Claimed(DateTime.Now)&&!panel.CanDrag(5)&&!panel.Offer(5),"away supply only");
            panel.Close();
        }

        static void CheckShortcuts()
        {
            var pet=new PetAttributes();
            var log="";
            var bar=DiningPanel.Shortcuts(pet,false,true,()=>log+="F",()=>log+="P",()=>log+="T",()=>log+="S");
            bar.Measure(new Size(bar.Width,bar.Height));
            bar.Arrange(new Rect(0,0,bar.Width,bar.Height));
            bar.UpdateLayout();
            int index=0;
            foreach(string name in new[]{"喂食","玩耍","探险","状态"}){
                var button=Find(bar,name);
                var expected=ShortcutBar.Bounds(index++);
                Check(button!=null && Canvas.GetLeft(button)==expected.X && Canvas.GetTop(button)==expected.Y,"grid order "+name);
                Check(expected.Bottom<bar.Height && bar.Height>2*button.ActualHeight && bar.Width<3*button.ActualWidth,"two rows and columns");
                double right=Canvas.GetLeft(button)+button.ActualWidth;
                Check(right<bar.Width && button.IsEnabled && button.IsHitTestVisible,"toolbar fits "+name);
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,button));
            }
            Check(log=="FPTS","shortcut routing");
            JournalTests.SaveProof(bar,"shortcuts",144);
        }

        internal static void Capture(DiningPanel panel,PetAttributes p,string file)
        {
            if(Environment.GetEnvironmentVariable("XJM_DINING_PROOFS")!="1")return;
            string dir=Environment.GetEnvironmentVariable("XJM_DINING_PROOF_DIR") ??
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"art","kitchen","desktop");
            Directory.CreateDirectory(dir);
            var root=new Canvas {Width=1200,Height=680,Background=new SolidColorBrush(Color.FromRgb(224,236,207))};
            Action<UIElement,int,int> put=(item,x,y)=>{
                root.Children.Add(item);Canvas.SetLeft(item,x);Canvas.SetTop(item,y);
            };
            using(var assets=new AssetManager(AppDomain.CurrentDomain.BaseDirectory)){
                var dog=new SpriteRenderer();
                dog.Configure(assets);
                dog.SetFrame(assets[p.Kitchen.Busy?"Expect":"Idle"].Frames[p.Kitchen.Busy?4:0]);
                var bounds=dog.StandingBounds;
                int top=(int)Math.Round(674-bounds.Bottom);
                put(dog,(int)Math.Round(156-bounds.Left-bounds.Width/2),top);
                int barY=top+(int)Math.Round(bounds.Top)-ShortcutBar.Height-9;
                var shortcuts=DiningPanel.Shortcuts(p,true,!p.Food.Claimed(DateTime.Now),null,null,null,null);
                put(shortcuts,156-(int)shortcuts.Width/2,barY);
                var hint=p.Kitchen.Pending!=null?"出锅啦，闻起来好香呀～":p.Kitchen.Busy?"咕嘟咕嘟，好期待呀！":"今天想做点什么好吃的？";
                var card=DiningPanel.StatusCard(p,Lang.T(hint),false,Lang.T("亲近"),delegate {});
                put(card,20,barY-6-(int)card.Height);
                put(panel,312,0);
                root.Measure(new Size(1200,680));root.Arrange(new Rect(0,0,1200,680));root.UpdateLayout();
                var image=new RenderTargetBitmap(1200,680,96,96,PixelFormats.Pbgra32);image.Render(root);
                var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
                using(var stream=File.Create(Path.Combine(dir,file+".png")))png.Save(stream);
                root.Children.Remove(panel);
                dog.Release();
            }
        }
    }
}
