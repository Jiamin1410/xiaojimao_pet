using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using XiaoJiMaoDesktopPet.Kitchen;

namespace XiaoJiMaoDesktopPet
{
    // One kitchen per pet. The basket, cooked servings and rewards share one atomic save.
    internal sealed class PetKitchen : KitchenState
    {
        readonly PetAttributes pet;
        internal Func<bool> Save, Ready, Invited;
        internal Action<Meal> Respond;
        internal Func<string,string,bool?> ReplaceBenefit;
        internal int Warm;
        int nextBoost;
        internal readonly HashSet<int> Fresh=new HashSet<int>();
        internal bool Decide(bool keep) {return ResolvePending(keep,Save);}
        internal bool Acknowledge()
        {
            if(Fresh.Count==0)return true;
            var previous=Fresh.ToArray();
            Fresh.Clear();
            if(Save!=null&&Save())return true;
            Fresh.UnionWith(previous);
            return false;
        }

        internal PetKitchen(PetAttributes pet) {this.pet=pet;}
        internal override int Quantity(int id) {return pet.Food.Quantity(FoodCatalog.Ingredients[id]);}
        internal override bool Known(int id)
        {
            pet.Food.Prepare(pet.Personality);
            return pet.Food.Known(FoodCatalog.Ingredients[id]);
        }
        internal override bool Favourite(int id)
        {
            pet.Food.Prepare(pet.Personality);
            return pet.Food.CookingFavourite(FoodCatalog.Ingredients[id]);
        }
        static string Benefit(int boost)
        {
            return (boost>0?Lang.T("轻快"):Lang.T("丰收"))+Cooking.Grades[Math.Abs(boost)];
        }
        protected override bool CommitCook(Recipe dish)
        {
            if(pet.Trip.Away){Feedback=Lang.T("等小鸡毛回来再开锅吧。");return false;}
            bool first=Pending!=null&&Made(dish.Id)==1&&Fresh.Add(dish.Id);
            if(Save!=null&&pet.Food.Spend(dish.Items.Select(i=>FoodCatalog.Ingredients[i]).ToArray(),Save))return true;
            if(first)Fresh.Remove(dish.Id);
            Feedback=Lang.T("出锅未能保存，食材已退回。");
            return false;
        }

        bool CanEat()
        {
            var now=DateTime.Now;
            pet.ApplyElapsed(now);
            int wait=Pantry.Wait(pet,now);
            if(pet.Trip.Away)Feedback=Lang.T("等小鸡毛回家再喂吧。");
            else if(pet.IsFull)Feedback=Lang.T("小鸡毛已经吃饱了，先收好这份料理吧。");
            else if(wait>0)Feedback=Lang.T("再等 ")+wait+Lang.T(" 秒就能喂食了。");
            else if(Ready!=null&&!Ready())Feedback=Lang.T("等小鸡毛站稳再喂吧。");
            else return true;
            return false;
        }

        // Ask before reserving a serving. A modal dialog can pump autosave and timer events.
        protected override bool AllowUse(Recipe dish,bool eat)
        {
            if(!eat)return true;
            if(!CanEat())return false;
            int old=pet.Trip.Boost;
            int proposed=dish.Kind==1?dish.Tier:dish.Kind==2?-dish.Tier:0;
            nextBoost=old;
            if(old*proposed<0){
                bool? replace=ReplaceBenefit==null?null:ReplaceBenefit(Benefit(old),dish.Effect);
                if(!replace.HasValue){Feedback=Lang.T("已取消喂食，料理仍在。");return false;}
                if(replace.Value)nextBoost=proposed;
                return CanEat();
            }
            if(Math.Abs(proposed)>Math.Abs(old))nextBoost=proposed;
            return true;
        }

        protected override bool CommitUse(Recipe dish,bool eat)
        {
            Feedback=Lang.T("未能保存，料理仍在。");
            if(Save==null)return false;
            if(!eat){
                if(!Save())return false;
                Feedback=Lang.T("已丢弃一份，图鉴中的做过次数不变。");
                return true;
            }
            return CommitMeal(delegate {
                var meal=pet.Food.ServeDish(pet,dish,DateTime.Now,Invited!=null&&Invited());
                pet.Trip.Boost=nextBoost;
                if(dish.Kind==3)Warm=Math.Max(Warm,dish.Tier);
                return meal;
            });
        }

        internal bool OfferRaw(int id,Random random)
        {
            if(Busy||Pending!=null||Save==null||!CanEat())return false;
            pet.Food.Prepare(pet.Personality);
            return CommitMeal(()=>pet.Food.Offer(pet,id,DateTime.Now,Invited!=null&&Invited(),random));
        }

        bool CommitMeal(Func<Meal> serve)
        {
            var snapshot=new List<string>();
            pet.Food.Write(snapshot);
            pet.Personality.Write(snapshot);
            double hunger=pet.Hunger,affection=pet.Affection,mood=pet.Mood,energy=pet.Energy,curiosity=pet.Curiosity;
            DateTime fed=pet.LastFed,updated=pet.LastUpdated;
            int warm=Warm,boost=pet.Trip.Boost;
            Meal meal=serve();
            if(meal==null){Feedback=Lang.T("这份食物暂时不能喂。");return false;}
            if(!Save()){
                Feedback=Lang.T("未能保存，食物已放回食物篮。");
                pet.Hunger=hunger;pet.Affection=affection;pet.Mood=mood;pet.Energy=energy;pet.Curiosity=curiosity;
                pet.LastFed=fed;pet.LastUpdated=updated;Warm=warm;pet.Trip.Boost=boost;
                foreach(string line in snapshot){
                    string[] pair=line.Split(new[]{'='},2);
                    pet.Food.Read(pair[0],pair[1]);
                    pet.Personality.Read(pair[0],pair[1]);
                }
                return false;
            }
            Feedback=meal.Message;
            if(Respond!=null)Respond(meal);
            return true;
        }

        internal void Write(List<string> lines)
        {
            lines.Add("KitchenWarm="+Warm);
            if(Total==0)return;
            using(var writer=new StringWriter()){
                writer.NewLine=";";
                WriteAlbum(writer);
                lines.Add("KitchenAlbum="+writer.ToString().TrimEnd(';'));
                if(Pending!=null)lines.Add("KitchenPending="+string.Join(",",Pending.Items));
                if(Fresh.Count!=0)lines.Add("KitchenFresh="+string.Join(",",Fresh.OrderBy(i=>i)));
            }
        }
        internal void Read(string key,string raw)
        {
            int n;
            if(key=="KitchenWarm"&&int.TryParse(raw,out n)&&n>=0&&n<=3)Warm=n;
            if(key=="KitchenPending"||key=="KitchenFresh"){
                if(raw.Length>128)return;
                int[] ids;
                try{ids=Numbers(raw);}
                catch(FormatException){return;}
                catch(OverflowException){return;}
                if(key=="KitchenPending"){
                    if(Cooking.Valid(ids))RestorePending(Cooking.Resolve(ids,Favourite));
                }else foreach(int id in ids)if(id>=0&&id<Cooking.Dishes.Length&&Made(id)>0)Fresh.Add(id);
                return;
            }
            if(key!="KitchenAlbum")return;
            ResetAlbum();
            try {ReadAlbum(raw.Split(';'));}
            catch(FormatException){ResetAlbum();}
            catch(OverflowException){ResetAlbum();}
        }
    }
}
