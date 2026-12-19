using System;
using XiaoJiMaoDesktopPet.Combined;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet
{
    internal static class FoodTests
    {
        static void Check(bool condition,string text) { Tests.Check(condition,"food: "+text); }

        internal static void Run(string file)
        {
            DateTime now=DateTime.Now;
            File.WriteAllText(file,"Hunger=50\nAffection=44\nEnergy=69\nTraits=100,0,50,0,0,0\nTreasure=3,1");
            var pet=PetAttributes.Load(file);
            var initial=pet.Food.View(pet,now);
            Check(initial.Stock[0]==-1 && initial.Stock.Skip(1).Sum()==0 && initial.Taste.All(string.IsNullOrEmpty),"new pantry");
            Check(initial.Discovered(0) && !initial.TasteKnown(0) && !initial.Discovered(8),"corn visible from start, cake hidden");
            Check(pet.Save(file),"legacy upgrade");
            pet=PetAttributes.Load(file);
            Check(pet.Trip.Counts[0]==3 && pet.Affection==44 && pet.Personality.Has(Trait.Clingy),"preserve old progress");
            Check(initial.Parcel.SequenceEqual(pet.Food.View(pet,now).Parcel),"same unopened parcel after restart");
            Check(!pet.Food.Claim(now,()=>false) && initial.Stock.SequenceEqual(pet.Food.View(pet,now).Stock),"failed save rolls back stock");
            Check(pet.Food.Claim(now,()=>pet.Save(file)),"retry claim");
            pet=PetAttributes.Load(file);
            var received=pet.Food.View(pet,now);
            Check(received.Claimed && received.Stock.Skip(1).SequenceEqual(initial.Parcel.Skip(1)),"persist claim");
            Check(Enumerable.Range(1,FoodCatalog.Count-1).All(i=>received.Discovered(i)==(initial.Parcel[i]>0) && !received.TasteKnown(i)),
                "daily claim reveals food without revealing taste");
            Check(!pet.Food.Claim(now,()=>true) && !pet.Food.Claim(now.AddDays(-1),()=>true),"no duplicate or backwards claim");
            Check(pet.Food.Claim(now.Date.AddDays(1),()=>true),"new supply at midnight");
            var older = new PetAttributes();
            older.Food.Read("FoodDay",(now.Date.Ticks/TimeSpan.TicksPerDay).ToString());
            Check(older.Food.View(older,now).Claimed && older.Food.View(older,now).Parcel.Sum()==0 &&
                !older.Food.Claim(now,()=>true),"older claim stays claimed without displaying a different parcel");
            Check(older.Food.View(older,now.AddDays(1)).Parcel.Sum()>=5,"new parcel on the next day after upgrade");
            var fixedPet=new PetAttributes();
            fixedPet.Food.Read("FoodSeed","1537");
            bool epic=false,biscuit=false,both=false;
            for(int day=0;day<1000;day++)
            {
                var p=fixedPet.Food.View(fixedPet,new DateTime(2026,1,1).AddDays(day)).Parcel;
                int epicCount=FoodCatalog.Epic.Sum(id=>p[id]);
                Check(FoodCatalog.Common.Sum(id=>p[id])==4 && FoodCatalog.Common.Count(id=>p[id]>0)>=3 &&
                    p.Skip(12).Take(3).Count(n=>n==1)==2 && p.Skip(12).Take(3).Sum()==2 &&
                    FoodCatalog.Rare.Where(id=>id!=6).Sum(id=>p[id])==1,"five guaranteed cooking ingredients with two distinct staples");
                Check(epicCount<=1 && p[6]<=1 && p[0]==0 && p[11]==0 && p[15]==0 &&
                    p.Sum()==5+p[6]+epicCount,"bonus foods never replace the cooking ingredients");
                epic|=epicCount>0;
                biscuit|=p[6]>0;
                both|=epicCount>0 && p[6]>0;
            }
            Check(epic && biscuit && both,"both bonus drops can appear together");
            fixedPet.Food.Read("FoodStock","4,-2,invalid,99999999999,1");
            fixedPet.Food.Read("FoodTaste","5,5,5,5");
            Check(fixedPet.Food.View(fixedPet,now).Stock.Take(5).SequenceEqual(new[]{-1,0,0,0,1}),"corrupt data bounded");
            Discovery(now);
            Meals(file,now);
            Journeys(file);
            Interface(file);
            CakeDiscovery(file);
            using(var assets=new AssetManager(AppDomain.CurrentDomain.BaseDirectory)) DragMeals(assets,file);
        }

        static ImageSource TileIcon(DiningPanel panel,string label)
        {
            var tile=(Canvas)Find(panel,label).Content;
            return tile.Children.OfType<Image>().Single(i=>i.Width==52).Source;
        }

        static void CakeDiscovery(string file)
        {
            var pet=Fixture();
            pet.Food.Read("FoodStock","0");
            var panel=DiningTests.Open(pet,file,(m,delta)=>{});
            var mask=TileIcon(panel,"未获得 8");
            Click(panel,"美食图鉴");
            Check(TileIcon(panel,"未获得 8")==mask,"same silhouette before acquiring cake");
            pet.Food.Read("FoodStock","0,0,0,0,0,0,0,0,1");
            Click(panel,"食物篮","草莓蛋糕");
            var icon=TileIcon(panel,"草莓蛋糕");
            Click(panel,"美食图鉴");
            Check(icon!=mask && icon==TileIcon(panel,"草莓蛋糕") && !pet.Food.View(pet,DateTime.Now).TasteKnown(8),
                "show acquired cake on both pages before feeding");
            Click(panel,"食物篮","直接喂食","美食图鉴");
            Check(TileIcon(panel,"草莓蛋糕")==icon,"keep cake when empty");
            panel.Close();
            var restored=PetAttributes.Load(file);
            var saved=restored.Food.View(restored,DateTime.Now);
            Check(saved.Stock[8]==0 && saved.Discovered(8) && saved.TasteKnown(8),"discovery survives restart");
        }

        static void DragMeals(AssetManager assets,string file)
        {
            var pet=Fixture();
            bool ready=true;
            int saves=0;
            var sprite=new SpriteRenderer();
            sprite.Configure(assets);
            sprite.SetFrame(assets["Idle"].Frames[0]);
            var book=DiningTests.Open(pet,file,(meal,delta)=>sprite.Meal.Resolve(meal.Refused,meal.Reaction));
            pet.Kitchen.Save=delegate {saves++;return pet.Save(file);};
            pet.Kitchen.Ready=()=>ready;
            var m=sprite.Meal=new MealMotion(assets,TravelArt.Read(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","food","food.png")));
            var drag=new FoodDrag(book,book.CanDrag,book.Offer,m,sprite.MealPoint,()=>ready,sprite.InvalidateVisual);
            book.PressFood+=drag.Press;
            var basket=new Point(-440,-210);
            var center=sprite.MealPoint(new Point(96,120));
            Check(book.CanDrag(5) && !FoodDrag.BeyondThreshold(new Vector()) &&
                FoodDrag.BeyondThreshold(new Vector(-80,0)),"basket drag threshold");
            Click(book,"草莓");
            Check(saves==0 && Find(book,"直接喂食").IsEnabled,"normal click only selects");
            Click(book,"美食图鉴");
            Check(!book.CanDrag(5),"guide does not feed");
            Click(book,"食物篮");
            m.BeginDelivery(5,basket);
            m.Move(sprite.MealPoint(new Point(5,5)));
            FoodDrag.Complete(m,false,book.CanDrag,book.Offer);
            Check(m.State==Phase.Return && saves==0,"miss returns to basket");
            m.Advance(.31);
            Check((m.Position-basket).Length<4,"return ends at original tile");
            m.BeginDelivery(5,basket);m.Move(center);m.Advance(.5);
            Check(m.Near && m.Pose==assets["Expect"].Frames[4],"desktop hover uses approved expect pose");
            FoodDrag.Complete(m,true,book.CanDrag,book.Offer);
            Check(m.State==Phase.Return && saves==0,"escape and lost capture cancel");
            ready=false;
            m.BeginDelivery(5,basket);m.Move(center);FoodDrag.Complete(m,false,book.CanDrag,book.Offer);
            Check(m.State==Phase.Return && saves==0,"revalidate at release");
            ready=true;
            pet.Hunger=95;
            m.BeginDelivery(5,basket);m.Move(center);FoodDrag.Complete(m,false,book.CanDrag,book.Offer);
            Check(m.State==Phase.Refused && m.Follow==null && saves==0 && pet.LastFed==DateTime.MinValue,"full response has no cost");
            pet.Hunger=32;
            m.BeginDelivery(6,basket);m.Move(center);FoodDrag.Complete(m,false,book.CanDrag,book.Offer);
            Check(m.State==Phase.Refused && m.Follow=="Pout" && saves==1 &&
                pet.Food.View(pet,DateTime.Now).Stock[6]==10 && pet.LastFed==DateTime.MinValue,"refusal discovers taste without consuming");
            m.BeginDelivery(5,basket);m.Move(center);FoodDrag.Complete(m,false,book.CanDrag,book.Offer);
            FoodDrag.Complete(m,false,book.CanDrag,book.Offer);
            var saved=PetAttributes.Load(file);
            var view=saved.Food.View(saved,DateTime.Now);
            Check(saves==2 && view.Stock[5]==9 && view.Tasted[5]==1 && view.TasteKnown(6) && !book.CanDrag(5),"drop once and save");
            Check(m.Eating && m.Follow=="Jump" && m.ShowFood,"real favourite reaction");
            Check(!Find(book,"稍等 20 秒").IsEnabled,"click shares drag cooldown");
            m.Advance(MealMotion.FirstBite+.03);
            Check(m.Pose==assets["Feed"].Frames[2] && m.ShowFood,"first bite");
            m.Advance(.36);
            Check(!m.ShowFood,"last bite");
            m.Advance(m.FollowAt-m.Time+.46);
            Check(m.Pose==assets["Jump"].Frames[5],"favourite jump");
            m.Advance(2);
            Check(m.State==Phase.Idle,"end of meal");
            CheckDrawMeal(sprite,m);
            book.Close();
            sprite.Release();
        }

        static void CheckDrawMeal(SpriteRenderer sprite,MealMotion m)
        {
            var desktop=new Canvas {Width=720,Height=324};
            desktop.Children.Add(sprite);
            Canvas.SetLeft(sprite,450);Canvas.SetTop(sprite,80);
            desktop.Measure(new Size(720,324));desktop.Arrange(new Rect(desktop.DesiredSize));
            var tile=new Point(60-450,66-80);
            m.BeginDelivery(5,sprite.MealPoint(tile));m.Move(sprite.MealPoint(tile));
            Func<int,int,byte[]> pixels=(x,y)=>{
                sprite.InvalidateVisual();desktop.UpdateLayout();
                var bmp=new RenderTargetBitmap(720,324,96,96,PixelFormats.Pbgra32);
                bmp.Render(desktop);
                byte[] region=new byte[40*40*4];
                bmp.CopyPixels(new Int32Rect(x-20,y-20,40,40),region,160,0);
                return region;
            };
            Func<byte[],int> red=region=>Enumerable.Range(0,1600).Count(i=>
                region[i*4+2]>180 && region[i*4+1]<80 && region[i*4]<100);
            Check(red(pixels(60,66))>80,"food visible beyond sprite on desktop");
            m.Move(sprite.MealPoint(new Point(96,120)));
            sprite.WaitingForWake=true;
            Check(pixels(60,66).All(channel=>channel==0),"no stale icon at origin");
            sprite.WaitingForWake=false;
            m.Resolve(false,"Jump");
            m.Advance(.68);
            int bite=red(pixels(539,204));
            m.Stop();
            Check(bite>red(pixels(539,204))+20,"bite aligned with muzzle at runtime scale");
        }

        static void Discovery(DateTime now)
        {
            var pet=new PetAttributes();
            pet.Food.Read("FoodSeed","251");
            pet.Food.Read("FoodStock","0,"+string.Join(",",Enumerable.Repeat(1,FoodCatalog.Count-1)));
            var rng=new Random(7);
            for(int id=0;id<FoodCatalog.Count;id++)
            {
                pet.Hunger=20;
                var meal=pet.Food.Offer(pet,id,now.AddMinutes(id),false,rng);
                var view=pet.Food.View(pet,now);
                Check(meal.First && view.TasteKnown(id) && view.Taste.Skip(id+1).All(string.IsNullOrEmpty),"reveal only selected food");
                Check(meal.Refused ? view.Stock[id]==1 : meal.Gain==FoodCatalog.DirectNutrition(id) &&
                    view.Stock[id]==(id==0?-1:0),"actual stock and nutrition match catalog");
            }
            var all=pet.Food.View(pet,now);
            Check(all.Taste.Count(t=>t=="最爱")==2 && all.Taste.Count(t=>t=="讨厌")==1 &&
                all.Taste[0]=="一般" && all.Tasted[11]==1 && all.Tasted.Sum()==FoodCatalog.Count-1,"complete guide including refusal");
            int fav=pet.Food.RequestedSnack();
            Check(fav==0,"empty favourites never requested");
            pet.Food.Read("FoodStock","0,"+string.Join(",",Enumerable.Repeat(1,FoodCatalog.Count-1)));
            fav=pet.Food.RequestedSnack();
            var b=new PetBehaviorController(pet,8);
            string message="";
            b.Speech+=s=>message=s;
            b.Ask(Invitation.Snack);
            Check(all.Taste[fav]=="最爱" && message.Contains(FoodCatalog.Names[fav]),"request available favourite by name");
        }

        static PetAttributes Fixture()
        {
            var pet=new PetAttributes {Hunger=25,Mood=30,Energy=40,Affection=25,Curiosity=25};
            pet.Food.Read("FoodStock","-1,10,10,10,10,10,10,10,10,10,10,10");
            pet.Food.Read("FoodTaste","0,0,3,1,1,2,4,2,1,3,0,0");
            return pet;
        }

        static void Meals(string file,DateTime now)
        {
            var rng=new Random(10);
            var pet=Fixture();
            var bad=pet.Food.Offer(pet,6,now,false,rng);
            Check(bad.Refused && bad.First && bad.Reaction=="Pout" && pet.LastFed==DateTime.MinValue && pet.Hunger==25,"refusal");
            var v=pet.Food.View(pet,now);
            Check(v.Stock[6]==10 && v.TasteKnown(6) && v.Tasted[6]==0 && v.Taste[6]=="讨厌","discover refusal without spending");
            var good=pet.Food.Offer(pet,5,now,false,rng);
            Check(good.First && good.Reaction=="Jump" && pet.Mood==40 && pet.Hunger==31 && pet.Affection==30,"favourite ingredient gains");
            Check(pet.Food.Offer(pet,1,now.AddSeconds(19),false,rng)==null,"shared cooldown");
            Check(pet.Save(file),"save tastes");
            pet=PetAttributes.Load(file);
            v=pet.Food.View(pet,now);
            Check(v.Tasted[5]==1 && v.Stock[5]==9 && v.TasteKnown(6) && v.WaitSeconds==20 && pet.Food.RequestedSnack()==5,"retain known tastes");
            pet.Mood=30;
            for(int i=2;i<=5;i++)
            {
                double mood=pet.Mood;
                var m=pet.Food.Offer(pet,5,now.AddSeconds(20*(i-1)),false,rng);
                Check(m!=null && m.Gain==6 && m.Reaction==(i>=3?"Pout":"Jump") && pet.Mood-mood==(i==5?5:10),"repeat "+i);
            }
            pet.Hunger=5;
            Check(pet.Food.Offer(pet,5,now.AddHours(7),false,rng).Reaction=="Jump","recover with time");
            Check(pet.Food.Offer(pet,2,now.AddHours(8),false,rng).Reaction=="Pout" && pet.Energy==42,"disliked ingredient still gives reduced energy");
            Check(pet.Food.Offer(pet,3,now.AddHours(9),false,rng).Reaction=="Petting","like");
            Check(pet.Food.Offer(pet,10,now.AddHours(10),false,rng).Reaction!=null,"mushroom");
            double curiosityBefore=pet.Curiosity,moodBefore=pet.Mood,energyBefore=pet.Energy;
            Check(pet.Food.Offer(pet,11,now.AddHours(11),false,rng).Gain==20 && pet.Curiosity==curiosityBefore+15 &&
                pet.Energy==energyBefore+15 && pet.Mood==Math.Min(100,moodBefore+15),"finished treat keeps full gains");
            pet.Hunger=85;
            Check(pet.Food.Offer(pet,0,now.AddHours(12),false,rng)==null,"full");
            pet.Hunger=84;
            Check(pet.Food.Offer(pet,0,now.AddHours(12),true,rng).Gain==8 && pet.Food.View(pet,now).Stock[0]==-1,"corn remains unlimited with reduced fullness");
            pet=Fixture();
            pet.Food.Offer(pet,5,now,false,rng);
            pet.Food.Offer(pet,5,now.AddMinutes(1),false,rng);
            pet.Food.Offer(pet,0,now.AddMinutes(2),false,rng);
            Check(pet.Food.Offer(pet,5,now.AddMinutes(3),false,rng).Reaction=="Jump","variety breaks streak immediately");
            var b=new PetBehaviorController(pet,1);
            b.AnimationDuration=delegate {return 0.08;};
            b.Sleep(); b.Eat("Jump");
            Check(b.Animation=="WakeUp","wake before eating");
            b.Update(0.1,false,10,0,100,true);
            Check(b.Animation=="Feed","feed while basket open");
            b.Update(0.1,false,10,0,100,true);
            Check(b.Animation=="Jump","follow-up after eating");
            b.Eat("Jump"); b.Interact("Wave",0); b.Update(0.1,false,10,0,100,true);
            Check(b.Animation=="Idle","interrupted reaction cancelled");
        }

        static void Journeys(string file)
        {
            var pet=new PetAttributes();
            DateTime start=DateTime.UtcNow.AddHours(-13);
            pet.LastUpdated=start.ToLocalTime();
            pet.Trip.Start(pet,start,new Random(3));
            Check(pet.Save(file),"save departure");
            pet=PetAttributes.Load(file);
            Check(pet.FinishTrip(DateTime.UtcNow,false) && pet.Trip.HasGift,"offline finish");
            var stock=pet.Food.View(pet,DateTime.Now).Stock;
            Check(pet.Trip.FoodFound.Skip(1).SequenceEqual(stock.Skip(1)) && FoodCatalog.Common.Sum(id=>stock[id])>=2,"independent loot");
            string report=pet.Trip.FoodReport;
            Check(report.Length>0 && pet.Save(file),"save return");
            pet=PetAttributes.Load(file);
            Check(!pet.FinishTrip(DateTime.UtcNow,false) && pet.Trip.FoodReport==report && pet.Trip.Claim(()=>pet.Save(file)),"gift remains clickable");
            Check(pet.Food.View(pet,DateTime.Now).Stock.SequenceEqual(stock),"no extra on claim");
            pet.Trip.Start(pet,DateTime.UtcNow,new Random(1));
            Check(pet.FinishTrip(DateTime.UtcNow,true) && pet.Trip.FoodReport=="" && pet.Food.View(pet,DateTime.Now).Stock.SequenceEqual(stock),"no food on early recall");
            pet.Trip.Start(pet,start,new Random(2));
            pet.Trip.Read("TripGift","-1");
            Check(pet.FinishTrip(DateTime.UtcNow,false) && !pet.Trip.HasGift && pet.Trip.FoodReport.Length>0,"food without treasure");
            var a=new Pantry(); var b=new Pantry();
            a.Read("FoodSeed","30"); b.Read("FoodSeed","30");
            Check(a.BringHome(start,true).Sum()==b.BringHome(start,false).Sum()+1,"foodie extra portion");

            foreach(var route in Destination.Routes)
            {
                pet=new PetAttributes();
                pet.Trip.Boost=2;
                Check(pet.Trip.Start(pet,start,new Random(3),route) && pet.Save(file),"save selected destination");
                pet=PetAttributes.Load(file);
                DateTime due=start.AddHours(route.Hours-1);
                Check(pet.Trip.Route==route && pet.Trip.DueUtc==due &&
                    !pet.FinishTrip(due.AddSeconds(-1),false),"restore route and boosted due time");
                Check(pet.FinishTrip(due,false) && pet.Trip.HasGift &&
                    route.Souvenirs.Contains(pet.Trip.Last) && pet.Trip.FoodFound[route.Specialty]>0,"destination rewards");
                Check(pet.Save(file),"save destination report");
                pet=PetAttributes.Load(file);
                Check(pet.Trip.Route==null && pet.Trip.LastRoute==route && pet.Trip.HasGift &&
                    !pet.FinishTrip(due,false) && pet.Trip.Claim(()=>pet.Save(file)),"route report and single reward");
                Check(pet.Trip.Start(pet,start,new Random(3),route) && pet.FinishTrip(start,true) &&
                    pet.Trip.LastRoute==route && !pet.Trip.HasGift && pet.Trip.FoodFound.Sum()==0,"recall selected route");
            }
        }

        static Button Find(DiningPanel panel,string label)
        {
            var button=DiningTests.Find(panel.Surface,label);
            Check(button!=null,"render "+label);
            return button;
        }

        static void Click(DiningPanel panel,params string[] labels) { DiningTests.Click(panel,labels); }

        static void Interface(string file)
        {
            var pet=Fixture();
            Meal response=null;
            var panel=DiningTests.Open(pet,file,(meal,delta)=>response=meal);
            Click(panel,"草莓","直接喂食");
            Check(response!=null && response.Reaction=="Jump","real feedback");
            Check(!Find(panel,"稍等 20 秒").IsEnabled,"disabled during cooldown");
            Click(panel,"美食图鉴");
            Check(Find(panel,"草莓").IsEnabled,"revealed in guide");
            Check(panel.Surface.Children.OfType<Border>().Any(b=>b.Child is TextBlock &&
                ((TextBlock)b.Child).Text=="饱腹 +6 · 心情 +10 · 亲密 +5"),"guide shows actual favourite ingredient gains");
            Click(panel,"每日补给","领取今日补给","去食物篮看看");
            var restored=PetAttributes.Load(file);
            var v=restored.Food.View(restored,DateTime.Now);
            Check(v.Claimed && v.Tasted[5]==1 && v.Stock[5]==9+v.Parcel[5],"real clicks persisted");
            pet.LastFed=DateTime.Now.AddSeconds(-21);
            panel.Tick(21);
            Check(Find(panel,"直接喂食").IsEnabled,"live wait ends");
            panel.Close();
        }
    }
}
