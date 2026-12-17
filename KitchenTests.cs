using System;
using System.IO;
using System.Linq;
using System.Windows;
using XiaoJiMaoDesktopPet.Kitchen;
using XiaoJiMaoDesktopPet.Combined;

namespace XiaoJiMaoDesktopPet
{
    internal static class KitchenTests
    {
        static void Check(bool ok,string message) {Tests.Check(ok,"kitchen: "+message);}
        static PetAttributes Fixture(string file)
        {
            var pet=new PetAttributes {Hunger=25,Mood=35,Curiosity=30,Energy=40};
            pet.Food.Read("FoodSeed","41");
            pet.Food.Read("FoodStock","0,"+string.Join(",",Enumerable.Repeat(8,FoodCatalog.Count-1)));
            pet.Food.Read("FoodTaste","0,0,3,1,1,2,4,2,1,3,0,0");
            pet.Kitchen.Save=()=>pet.Save(file);
            return pet;
        }

        static Recipe Cook(PetKitchen k,params int[] ids)
        {
            Check(k.Pick(ids)&&k.Begin()&&!k.Begin()&&!k.Add(0),"one active pot");
            var dish=k.Finish();
            Check(dish!=null&&k.Finish()==null,"one result");
            return dish;
        }
        internal static void Run(string file)
        {
            File.WriteAllText(file,"Hunger=45\nFoodStock=-1,3,0,0,0,0,0,1,0,0,0,0\nFoodTaste=0,0,3,1,1,2,4,2,1,3,0,0");
            var p=PetAttributes.Load(file);
            var k=p.Kitchen;
            Check(k.Total==0&&k.Quantity(1)==3&&k.Quantity(6)==1&&k.Quantity(12)==0&&k.Unlimited(0),"legacy inventory");
            Check(k.Favourite(5)&&k.Favourite(6)&&!k.Favourite(3),"old tastes mapped by food ID");
            Check(!k.Pick(new[]{6,6})&&k.Add(6)&&!k.Add(6),"stock limits");
            Check(k.Add(1)&&k.Begin(),"staged");
            k.Cancel();
            Check(!k.Busy&&k.Quantity(6)==1&&k.Total==0,"cancel does not spend");
            k.Save=()=>false;
            Check(k.Pick(new[]{1,1})&&k.Begin()&&k.Finish()==null&&k.Left()==0&&k.Total==0&&k.Quantity(1)==3,"failed cook");
            k.Save=()=>p.Save(file);
            var chicken=Cook(k,6,0);
            Check(chicken.Loves==1&&chicken.Bonus==18&&k.Quantity(6)==0&&k.Known(6),"last portion and love");
            var corn=Cook(k,0,0,0,0);
            Cook(k,0,0,0,0);
            Cook(k,0,0);
            Check(k.Made(1)==3&&k.Stock(1).Length==2&&k.Left(1)==3&&k.Example(1).Items.Length==2,"stack by effect only");
            p=PetAttributes.Load(file);k=p.Kitchen;k.Save=()=>p.Save(file);
            Check(k.Total==4&&k.Discovered==2&&k.Left()==4&&k.Known(6)&&!p.Food.View(p,DateTime.Now).TasteKnown(7),"persist without tasting");
            Check(k.Consume(corn)&&k.Left(1)==2&&k.Made(1)==3,"discard keeps count");
            Check(k.Pick(new[]{1,1,1})&&k.Begin(),"reserve inventory");
            p.Food.Offer(p,1,DateTime.Now,false,new Random(1));
            Check(k.Finish()==null&&k.Total==4&&k.Quantity(1)==2,"shared inventory rechecked");
            Check(!k.Consume(chicken,true)&&k.Left(chicken.Id)==1,"direct feed blocks cooked meal");
            Feeding(file);
            Benefits(file);
            Interface(file);
            Recipes(k);
        }

        static void Feeding(string file)
        {
            var p=Fixture(file);var k=p.Kitchen;
            Check(k.Pick(new[]{4,5,6})&&!k.Warn,"unknown combination");
            var bad=Cook(k,4,5,6);
            Check(bad.Bad&&p.Mood==35&&k.Example(0).Bad,"no penalty on cooking");
            p=PetAttributes.Load(file);k=p.Kitchen;k.Save=()=>p.Save(file);
            Check(k.Pick(new[]{6,4,5})&&k.Warn&&k.Pick(new[]{6,4,3})&&!k.Warn,"only warn exact known failures");
            Check(k.Consume(bad,true)&&p.Mood==29&&p.Affection==28&&p.Trip.Boost==0&&!k.Consume(bad,true),"penalty on eating only");
            var fish=Cook(k,11,10,9,12);
            Check(fish.Id==9&&k.Quantity(12)==7&&k.Quantity(11)==7,"fish wins over fried rice");
            p.LastFed=DateTime.MinValue;p.Hunger=90;
            Check(!k.Consume(fish,true)&&k.Left()==1,"full");
            p.Hunger=30;k.Ready=()=>false;
            Check(!k.Consume(fish,true),"not ready");
            k.Ready=()=>true;
            var shake=Cook(k,5,5,4);
            k.Save=()=>false;
            Check(!k.Consume(shake,true)&&p.LastFed==DateTime.MinValue&&p.Mood==29&&k.Warm==0&&
                p.Affection==28&&p.Hunger<=30&&k.Left()==2&&!k.Consume(fish),"failed save restores cooked meal and attributes");
            k.Save=()=>p.Save(file);
            Meal feedback=null;k.Respond=m=>feedback=m;
            Check(k.Consume(shake,true)&&shake.Loves==1&&p.Mood==52&&k.Warm==2&&feedback.Reaction=="Jump","one love per distinct ingredient");
            Check(p.Food.Offer(p,0,DateTime.Now,false,new Random(2))==null,"cooked meal blocks direct feed");
            p=PetAttributes.Load(file);
            Check(p.Kitchen.Warm==2&&p.Kitchen.Left()==1&&p.Mood==52,"feeding survives reload");
            double before=p.Affection;
            Check(p.Play(true)==8&&p.Kitchen.Warm==1&&p.Affection==before+8,"warm invitation");
            p.LastFed=DateTime.MinValue;
            p.Kitchen.Invited=()=>true;
            p.Kitchen.Save=()=>p.Save(file);
            Check(p.Kitchen.Consume(fish,true)&&p.Kitchen.Warm==0&&p.Affection==before+13,"respond to requested snack with dish");
            using(var assets=new AssetManager(AppDomain.CurrentDomain.BaseDirectory)){
                var motion=new MealMotion(assets,TravelArt.Read(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","food","food.png")));
                motion.BeginDelivery(feedback.Food,new Point());
                motion.Resolve(false,feedback.Reaction);
                Check(motion.Drink&&motion.Eating&&motion.Icons[feedback.Food]!=null&&motion.Icons.All(x=>x!=null),"cooked meal graphics");
            }
        }

        static void Benefits(string file)
        {
            var p=Fixture(file);var k=p.Kitchen;
            var quick=Cook(k,2,2,2);
            var harvest=Cook(k,12,12,12);
            Check(p.Trip.Boost==0&&k.Consume(quick,true)&&p.Trip.DurationHours==10.5,"speed on feeding");
            p.LastFed=DateTime.MinValue;
            k.ReplaceBenefit=(a,b)=>null;
            Check(!k.Consume(harvest,true)&&k.Left()==1&&p.Trip.Boost==3,"cancel replacement");
            k.ReplaceBenefit=(a,b)=>false;
            Check(k.Consume(harvest,true)&&p.Trip.Boost==3,"keep old benefit");
            DateTime start=DateTime.UtcNow;
            Check(p.Trip.Start(p,start,new Random(1))&&p.Save(file),"start quick trip");
            p=PetAttributes.Load(file);k=p.Kitchen;k.Save=()=>p.Save(file);
            Check(p.Trip.DueUtc==start.AddHours(10.5)&&!p.FinishTrip(start.AddHours(10),false),"speed locked on reload");
            Check(k.Pick(new[]{0,0})&&k.Begin()&&k.Finish()==null&&k.Total==2,"no cooking away");
            Check(p.FinishTrip(start.AddHours(10.5),false)&&p.Trip.DurationHours==12,"speed used once");
            p=Fixture(file);k=p.Kitchen;p.Trip.Boost=1;
            harvest=Cook(k,12,12,12);
            k.ReplaceBenefit=(a,b)=>true;
            Check(k.Consume(harvest,true)&&p.Trip.Harvest==3&&p.Trip.Start(p,start,new Random(2))&&p.Save(file),"replace benefit");
            p=PetAttributes.Load(file);
            var baseline=new Pantry();baseline.Read("FoodSeed","41");
            int[] normal=baseline.BringHome(start,p.Personality.Has(Trait.Foodie));
            Check(p.FinishTrip(start.AddHours(12),false)&&p.Trip.Boost==0&&
                FoodCatalog.Common.Sum(i=>p.Trip.FoodFound[i]-normal[i])==1&&
                FoodCatalog.Rare.Sum(i=>p.Trip.FoodFound[i]-normal[i])==1,"harvest reward exactly once");
            p=Fixture(file);p.Trip.Boost=-2;
            Check(p.Trip.Start(p,start,new Random(3))&&p.FinishTrip(start.AddHours(1),true)&&
                p.Trip.FoodFound.Sum()==0&&p.Trip.Boost==0,"early recall");
        }

        static void Recipes(PetKitchen k)
        {
            int total=0,bad=0;
            var seen=new bool[Cooking.Dishes.Length];
            int count=Cooking.Names.Length;
            for(int a=0;a<count;a++)
            for(int b=a;b<count;b++)
            for(int c=b;c<=count;c++)
            for(int d=c;d<=count;d++){
                int[] items=c==count?new[]{a,b}:d==count?new[]{a,b,c}:new[]{a,b,c,d};
                Recipe dish=Cooking.Resolve(items,k.Favourite);
                Recipe reverse=Cooking.Resolve(items.Reverse().ToArray(),k.Favourite);
                Check(dish.Id==reverse.Id&&dish.Bonus==reverse.Bonus&&dish.Kind==reverse.Kind&&dish.Tier==reverse.Tier,
                    "ingredient order does not affect the result");
                if(dish.Bad){
                    bad++;
                    Check(dish.Hunger==5&&dish.Bonus==-6&&dish.Tier==0&&dish.Loves==0,"failure effects");
                }
                total++;seen[dish.Id]=true;
            }
            Check(total==3045&&bad==156&&seen.All(x=>x),"all two-to-four ingredient combinations");
        }

        static void Interface(string file)
        {
            var p=Fixture(file);var k=p.Kitchen;
            p.Food.Read("FoodStock","0,2,0,2,1,1,0,1,0,0,1,0,1,1,1,1,0");
            var panel=DiningTests.Open(p,file,(m,delta)=>{});
            DiningTests.Click(panel,"做菜");
            Check(!DiningTests.Find(panel.Surface,"未获得 2").IsEnabled,"missing ingredient disabled");
            DiningTests.Click(panel,"鲜鱼","大米","开始烹饪");
            panel.Tick(10);
            Check(k.Pending!=null&&k.Pending.Id==9&&k.Left(9)==0&&!DiningTests.Find(panel.Surface,"玉米").IsEnabled
                &&k.Quantity(12)==0,"protect unfinished result");
            DiningTests.Click(panel,"保留","美食图鉴","鲜鱼饭团","取用成品 · 1 份","直接喂食");
            Check(panel.Page==DiningPanel.Tab.Basket&&k.Left()==0&&k.Made(9)==1&&p.Trip.Harvest==1,"consume saved serving from basket");
            DiningTests.Click(panel,"每日补给","领取今日补给");
            Check(p.Food.View(p,DateTime.Now).Claimed,"supply updates the shared inventory");
            panel.Close();
        }
    }
}
