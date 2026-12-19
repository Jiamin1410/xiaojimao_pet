using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace XiaoJiMaoDesktopPet
{
    internal enum Taste { Neutral, Like, Favourite, Dislike, Hate }

    internal sealed class Meal
    {
        internal int Food;
        internal string Message, Reaction;
        internal bool First, Refused;
        internal double Gain;
    }

    internal sealed class Pantry
    {
        const int Count=FoodCatalog.Count;
        static readonly int[] DailyStaples={12,13,14}; // Egg, rice and potato
        static readonly int[] DailySides={1,2,3}; // Bread, carrot and apple
        static readonly int[] DailyRare=FoodCatalog.Rare.Where(id=>id!=6).ToArray();
        static readonly Lang.Catalog LabelsText=new Lang.Catalog("一般","喜欢","最爱","不太喜欢","讨厌");
        static string[] Labels { get { return LabelsText.Current; } }
        static readonly Lang.Catalog NotesText=new Lang.Catalog(
            "玉米粒一颗一颗的，嚼起来脆脆的。","面包边也给我留一点嘛！","我把最后一小截藏起来了。",
            "咬一口，咔嚓！","喝完会有一圈白胡子。","草莓尖尖给你，我吃剩下的。",
            "我可以把这根骨头埋起来吗？","隔着背包都能闻到香味！","奶油沾到鼻尖上啦。",
            "一小勺就很甜啦。","刚才我是不是变色了？","肚子里也亮起小星星啦！",
            "软软的蛋黄最香啦。","一粒米也没落下！","土豆绵绵的，好暖和。","闻到小溪的味道啦。","再来一小块奶酪吧！",
            "粉色那颗有花香！","鼻尖冰冰的，嘴里甜甜的。","咔嚓！尾巴也脆脆的。",
            "剥开还有热气呢。","轻轻戳一下，蛋黄就流出来啦。","咬到一颗流星！","小白教我剥成一朵小花。");
        static string[] Notes { get { return NotesText.Current; } }
        // Corresponds to the six traits in Personality. Each food keeps its first rolled taste.
        static readonly int[][] Favourites={
            new[]{4,6},new[]{3,7},new[]{8,7},new[]{4,9},new[]{10,11},new[]{5,6}
        };
        readonly int[] stock=new int[Count], tasted=new int[Count];
        int seed=Guid.NewGuid().GetHashCode(), claimedDay, last=-1, streak, cooked;
        bool claimedCookingParcel;
        bool refused;
        Taste[] tastes;

        internal Pantry() { stock[0]=-1; }

        internal void Prepare(Personality personality)
        {
            if(tastes!=null) return;
            var rng=new Random(seed);
            var weights=Enumerable.Repeat(1.0,Count).ToArray();
            for(int i=0;i<Favourites.Length;i++)
                foreach(int id in Favourites[i])
                    weights[id]+=Math.Min(5,personality.Score((Trait)i)/5.0);
            // Sample without replacement. Corn always stays neutral and special finds are edible.
            var order=Enumerable.Range(1,Count-1).OrderBy(i=>-Math.Log(1-rng.NextDouble())/weights[i]).ToArray();
            tastes=new Taste[Count];
            for(int j=0;j<5;j++) tastes[order[j]]=j<2?Taste.Favourite:Taste.Like;
            int hate=order.Last(i=>i<10);
            tastes[hate]=Taste.Hate;
            foreach(int id in order.Reverse().Where(i=>i!=hate).Take(2)) tastes[id]=Taste.Dislike;
        }

        internal int Quantity(int id) {return stock[id];}
        internal bool Known(int id) {return stock[id]!=0||TasteKnown(id)||(cooked&(1<<id))!=0;}
        // Favourite snacks stay unchanged. If necessary, the new ingredients supply
        // an extra cooking preference, stable for the pet's existing seed.
        internal bool CookingFavourite(int id)
        {
            if(tastes[id]==Taste.Favourite)return true;
            if(id<12||tastes[id]==Taste.Dislike||tastes[id]==Taste.Hate)return false;
            int missing=2-FoodCatalog.Ingredients.Count(i=>tastes[i]==Taste.Favourite);
            return Enumerable.Range(0,5).Select(j=>12+(j+(seed&0x7fffffff)%5)%5)
                .Where(i=>tastes[i]==Taste.Neutral||tastes[i]==Taste.Like).Take(missing).Contains(id);
        }
        internal bool Spend(int[] food,Func<bool> save)
        {
            if(food.GroupBy(i=>i).Any(g=>g.Key!=0&&stock[g.Key]<g.Count()))return false;
            int seen=cooked;
            foreach(int id in food)if(id!=0){stock[id]--;cooked|=1<<id;}
            if(save())return true;
            foreach(int id in food)if(id!=0)stock[id]++;
            cooked=seen;return false;
        }
        bool TasteKnown(int i) { return tasted[i]>0 || (refused && tastes[i]==Taste.Hate); }
        string Comment(int i)
        {
            switch(tastes[i])
            {
                case Taste.Favourite: return string.Format(Lang.T("最爱{0}了！{1}"),FoodCatalog.Names[i],Notes[i]);
                case Taste.Dislike: return Lang.T("唔……下次可以换个口味吗？");
                case Taste.Hate: return Lang.T("闻了一下，还是留给你吧。");
                default: return Notes[i];
            }
        }

        internal int RequestedSnack()
        {
            if(tastes!=null)
                for(int i=1;i<Count;i++)
                    if(tasted[i]>0 && stock[i]>0 && tastes[i]==Taste.Favourite) return i;
            return 0;
        }

        static int Day(DateTime local) { return (int)(local.Date.Ticks/TimeSpan.TicksPerDay); }
        internal bool Claimed(DateTime now) {return claimedDay>=Day(now);}
        int[] Parcel(int day)
        {
            // Stable across reopening and restarting, including before collection.
            var rng=new Random(seed ^ unchecked(day*16777619));
            var parcel=new int[Count];
            int first=rng.Next(DailyStaples.Length);
            int second=(first+rng.Next(1,DailyStaples.Length))%DailyStaples.Length;
            parcel[DailyStaples[first]]=1;
            parcel[DailyStaples[second]]=1;
            parcel[Pick(rng,DailySides)]++;
            parcel[Pick(rng,DailySides)]++;
            parcel[Pick(rng,DailyRare)]=1;
            if(rng.Next(5)==0)parcel[6]=1; // Bone biscuit
            if(rng.Next(100)<5)parcel[Pick(rng,FoodCatalog.Epic)]=1;
            return parcel;
        }

        static int Pick(Random rng,int[] pool) {return pool[rng.Next(pool.Length)];}
        void Add(int[] items)
        {
            for(int i=1;i<Count;i++) stock[i]=(int)Math.Min(int.MaxValue,(long)stock[i]+items[i]);
        }

        internal bool Claim(DateTime local,Func<bool> save)
        {
            int day=Day(local);
            if(day<=claimedDay) return false;
            var before=(int[])stock.Clone();
            int previous=claimedDay;
            bool previousCookingParcel=claimedCookingParcel;
            Add(Parcel(day));
            claimedDay=day;
            claimedCookingParcel=true;
            if(save()) return true;
            claimedDay=previous;
            claimedCookingParcel=previousCookingParcel;
            before.CopyTo(stock,0);
            return false;
        }

        internal int[] BringHome(DateTime startedUtc,bool foodie,int harvest=0,Destination route=null)
        {
            var rng=new Random(seed ^ startedUtc.Ticks.GetHashCode());
            var items=new int[Count];
            if(route!=null && route.HasCard)
            {
                items[route.Specialty]=rng.Next(1,3);
                var supplies=FoodCatalog.Common.Where(i=>i!=route.Specialty).ToArray();
                int portions=rng.Next(1,3);
                for(int j=0;j<portions;j++) items[Pick(rng,supplies)]++;
                if(rng.Next(100)<30) items[route.Snack]++;
                if(rng.Next(100)<3) items[11]++;
            }
            else
            {
                int portions=rng.Next(2,5);
                for(int j=0;j<portions;j++) items[Pick(rng,FoodCatalog.Common)]++;
                if(rng.Next(100)<60) items[Pick(rng,FoodCatalog.Rare)]++;
                if(rng.Next(100)<15) items[Pick(rng,FoodCatalog.Epic)]++;
                if(rng.Next(100)<3) items[11]++;
                if(rng.Next(100)<45)items[15]++;
                if(route!=null) items[route.Specialty]++;
            }
            if(foodie)items[Pick(rng,rng.Next(2)==0?FoodCatalog.Common:FoodCatalog.Rare)]++;
            for(int j=0;j<(harvest==3?1:harvest);j++) items[Pick(rng,FoodCatalog.Common)]++;
            if(harvest==3)items[Pick(rng,FoodCatalog.Rare)]++;
            Add(items);
            return items;
        }

        internal static int Wait(PetAttributes pet,DateTime local)
        {
            double seconds=(local.ToUniversalTime()-pet.LastFed.ToUniversalTime()).TotalSeconds;
            return seconds<0?0:(int)Math.Max(0,Math.Ceiling(20-seconds));
        }

        internal FoodViewState View(PetAttributes pet,DateTime local)
        {
            Prepare(pet.Personality);
            int day=Day(local);
            bool claimed=claimedDay>=day;
            // Older saves record when supplies were claimed, without a copy of their contents.
            var parcel=claimed&&!claimedCookingParcel?new int[Count]:Parcel(Math.Max(day,claimedDay));
            var snapshot=new FoodViewState {
                Hunger=pet.DisplayHunger,CookedIngredients=cooked, WaitSeconds=Wait(pet,local), Away=pet.Trip.Away,
                Stock=(int[])stock.Clone(), Tasted=(int[])tasted.Clone(),
                Parcel=parcel, Claimed=claimed,
                Taste=new string[Count], Comments=new string[Count]
            };
            for(int i=0;i<Count;i++)
                if(TasteKnown(i))
                {
                    snapshot.Taste[i]=Labels[(int)tastes[i]];
                    snapshot.Comments[i]=Comment(i);
                }
            return snapshot;
        }

        internal Meal Offer(PetAttributes pet,int id,DateTime local,bool invited,Random rng)
        {
            if(id<0 || id>=Count || stock[id]==0 || pet.IsFull || pet.Trip.Away || Wait(pet,local)>0)
                return null;
            Prepare(pet.Personality);
            var meal=new Meal {Food=id,First=!TasteKnown(id)};
            Taste taste=tastes[id];
            if(taste==Taste.Hate)
            {
                refused=meal.Refused=true;
                meal.Reaction="Pout";
                meal.Message=Comment(id);
                return meal;
            }

            DateTime utc=local.ToUniversalTime();
            double hours=(utc-pet.LastFed.ToUniversalTime()).TotalHours;
            streak=id==last && hours>=0 && hours<6?Math.Min(5,streak+1):1;
            last=id;
            if(id!=0) stock[id]--;
            if(tasted[id]<int.MaxValue) tasted[id]++;
            bool favourite=taste==Taste.Favourite;
            double bonus=streak>=5?0.5:1;
            meal.Gain=Math.Min(FoodCatalog.DirectNutrition(id),100-pet.Hunger);
            pet.Hunger+=meal.Gain;
            pet.Affection=PetAttributes.Clamp(pet.Affection+FoodCatalog.FeedingAffection+bonus*FoodCatalog.DirectExtraAffection(id,favourite));
            pet.Mood=PetAttributes.Clamp(pet.Mood+bonus*FoodCatalog.DirectMood(id,favourite));
            pet.Energy=PetAttributes.Clamp(pet.Energy+bonus*FoodCatalog.DirectEnergy(id));
            pet.Curiosity=PetAttributes.Clamp(pet.Curiosity+bonus*FoodCatalog.DirectCuriosity(id));
            if(invited)pet.AnswerInvitation();
            pet.LastFed=local;
            pet.Personality.Learn(Trait.Foodie,utc);
            meal.Message=invited?Lang.T("你还记得我的零食呀 ♡"):Comment(id);
            if(favourite) meal.Reaction="Jump";
            else if(taste==Taste.Like) meal.Reaction="Petting";
            else if(taste==Taste.Dislike) meal.Reaction="Pout";
            if(id==10)
            {
                int surprise=rng.Next(3);
                meal.Reaction=new[]{"Wave","Jump","Expect"}[surprise];
                meal.Message=new[]{Lang.T("咦？爪子自己挥起来了！"),Lang.T("脚底好像装了弹簧！"),Lang.T("刚才有颗星星飞过去了？")}[surprise];
            }
            if(streak>=3)
            {
                meal.Reaction="Pout";
                meal.Message=streak>=5?Lang.T("有点吃腻了，额外加成减半啦。"):Lang.T("又是")+FoodCatalog.Names[id]+Lang.T("呀，换个口味嘛～");
            }
            return meal;
        }

        internal Meal ServeDish(PetAttributes pet,Kitchen.Recipe r,DateTime now,bool invited)
        {
            int id=Count+r.Id;
            double hours=(now.ToUniversalTime()-pet.LastFed.ToUniversalTime()).TotalHours;
            streak=last==id&&hours>=0&&hours<6?Math.Min(5,streak+1):1;
            last=id;
            var meal=new Meal {Food=id,Gain=Math.Min(100-pet.Hunger,r.Hunger),
                Message=r.Bad?Lang.T("呜……味道怪怪的。"):r.Name+Lang.T("，好香呀！"),Reaction=r.Bad?"Pout":r.Loves>0?"Jump":"Petting"};
            pet.Hunger+=meal.Gain;
            pet.LastFed=now;
            double bonus=r.Bonus*(streak>=5&&!r.Bad?0.5:1);
            if(!r.Bad){
                pet.Affection=PetAttributes.Clamp(pet.Affection+FoodCatalog.FeedingAffection);
                if(invited)pet.AnswerInvitation();
                pet.Personality.Learn(Trait.Foodie,now.ToUniversalTime());
                if(streak>=3){
                    meal.Reaction="Pout";
                    meal.Message=streak>=5?Lang.T("有点吃腻了，额外加成减半啦。"):Lang.T("下次换道菜吧～");
                }
            }
            switch(r.Attribute){
                case "亲密":pet.Affection=PetAttributes.Clamp(pet.Affection+bonus);break;
                case "心情":pet.Mood=PetAttributes.Clamp(pet.Mood+bonus);break;
                case "精力":pet.Energy=PetAttributes.Clamp(pet.Energy+bonus);break;
                case "好奇":pet.Curiosity=PetAttributes.Clamp(pet.Curiosity+bonus);break;
            }
            return meal;
        }

        internal void Write(List<string> lines)
        {
            lines.Add("FoodSeed="+seed);
            lines.Add("FoodCooked="+cooked);
            lines.Add("FoodDay="+claimedDay);
            lines.Add("FoodCookingParcel="+(claimedCookingParcel?1:0));
            lines.Add("FoodStock="+string.Join(",",stock));
            lines.Add("FoodTasted="+string.Join(",",tasted));
            if(tastes!=null) lines.Add("FoodTaste="+string.Join(",",tastes.Select(t=>(int)t)));
            lines.Add("FoodRefused="+(refused?1:0));
            // Store dishes separately so future food additions won't shift their IDs.
            if(last>=Count) lines.Add("LastDish="+(last-Count));
            else lines.Add("LastSnack="+last);
            lines.Add("FoodStreak="+streak);
        }

        internal static int[] ReadCounts(string raw)
        {
            string[] fields=raw.Split(',');
            var values=new int[Count];
            for(int i=0;i<Math.Min(fields.Length,Count);i++)
            {
                int n;
                if(int.TryParse(fields[i],NumberStyles.Integer,CultureInfo.InvariantCulture,out n) && n>=0)
                    values[i]=n;
            }
            return values;
        }

        internal void Read(string key,string raw)
        {
            if(key=="FoodStock") { ReadCounts(raw).CopyTo(stock,0); stock[0]=-1; return; }
            if(key=="FoodTasted") { ReadCounts(raw).CopyTo(tasted,0); return; }
            if(key=="FoodTaste")
            {
                int[] ids=ReadCounts(raw);
                if(ids[0]==0 && ids.All(i=>i<5) && ids.Count(i=>i==4)==1 && ids[10]!=4 && ids[11]!=4
                    && ids.Count(i=>i==2)==2 && ids.Count(i=>i==1)==3 && ids.Count(i=>i==3)==2)
                    tastes=ids.Select(i=>(Taste)i).ToArray();
                return;
            }
            int value;
            if(!int.TryParse(raw,NumberStyles.Integer,CultureInfo.InvariantCulture,out value)) return;
            if(key=="FoodSeed") seed=value;
            if(key=="FoodCooked"&&value>=0)cooked=value;
            if(key=="FoodDay" && value>0 && value<=Day(DateTime.MaxValue)) claimedDay=value;
            if(key=="FoodCookingParcel") claimedCookingParcel=value==1;
            if(key=="FoodRefused") refused=value==1;
            if(key=="FoodLast" && value>=-1 && value<FoodCatalog.FirstTravelSnack+Kitchen.Cooking.Dishes.Length)
                last=value<FoodCatalog.FirstTravelSnack?value:Count+value-FoodCatalog.FirstTravelSnack;
            if(key=="LastDish" && value>=0 && value<Kitchen.Cooking.Dishes.Length) last=Count+value;
            if(key=="LastSnack" && value>=-1 && value<Count) last=value;
            if(key=="FoodStreak" && value>=0 && value<=5) streak=value;
        }
    }
}
