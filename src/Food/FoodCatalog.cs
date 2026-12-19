using System;

namespace XiaoJiMaoDesktopPet
{
    // The view reads one snapshot and reports user intent. It never awards food or writes a save.
    internal sealed class FoodViewState
    {
        internal int Hunger, WaitSeconds;
        internal int[] Stock, Tasted, Parcel;
        internal string[] Taste, Comments;
        internal bool Claimed, Away;
        internal int CookedIngredients;
        // Stock includes unlimited corn (-1). Eating the last portion leaves a tasting record.
        internal bool Discovered(int id) { return Stock[id]!=0 || Tasted[id]>0 || TasteKnown(id) || (CookedIngredients&(1<<id))!=0; }
        internal bool TasteKnown(int id) { return !string.IsNullOrEmpty(Taste[id]); }
    }

    internal static class FoodCatalog
    {
        internal const int FirstTravelSnack=17, Count=24;
        // Existing food IDs are save data. Travel snacks cannot go in the pot.
        internal static readonly int[] Ingredients={0,1,2,3,4,5,7,9,10,12,13,14,15,16};
        internal static readonly int[] Common={1,2,3,12,13,14}, Rare={4,5,6,7,16}, Epic={8,9,10};
        internal static int Rank(int id) {return id==0||Array.IndexOf(Common,id)>=0?0:
            Array.IndexOf(Rare,id)>=0||id==15?1:id==11?3:2;}
        internal const int FullHunger=85;
        internal const int FeedingAffection=3;
        static readonly Lang.Catalog NamesText=new Lang.Catalog(
            "玉米","小面包","胡萝卜","苹果","牛奶","草莓","骨头饼干","大鸡腿",
            "草莓蛋糕","蜂蜜罐","神秘蘑菇","星星布丁","鸡蛋","大米","土豆","鲜鱼","奶酪",
            "樱花团子","牧场冰淇淋","香酥炸虾","糖炒栗子","温泉蛋","星空软糖","济州蜜橘");
        internal static string[] Names { get { return NamesText.Current; } }
        static readonly int[] Nutrition={10,18,9,9,10,7,12,24,20,10,7,20,10,12,11,16,10, 14,12,20,16,15,8,10};
        static readonly int[] Mood={0,1,0,3,0,7,0,5,25,0,0,15,0,0,0,0,0, 8,16,6,4,0,8,6};
        static readonly int[] Energy={0,0,3,0,9,0,0,0,0,15,0,15,3,0,4,0,0, 0,0,0,8,12,0,0};
        static readonly int[] Affection={0,0,0,0,0,0,5,0,0,0,0,10,0,0,0,0,2, 2,0,0,0,0,0,4};

        static int ScaleDirectGain(int id,int amount)
        {
            // Ingredients give 80% of their usual direct gains, rounded to the nearest point.
            return Array.IndexOf(Ingredients,id)>=0?(amount*4+2)/5:amount;
        }

        internal static int DirectNutrition(int id) {return ScaleDirectGain(id,Nutrition[id]);}
        internal static int DirectMood(int id,bool favourite) {return ScaleDirectGain(id,Mood[id]+(favourite?5:0));}
        internal static int DirectEnergy(int id) {return ScaleDirectGain(id,Energy[id]);}
        internal static int DirectCuriosity(int id) {return ScaleDirectGain(id,id==11?15:id==15?6:id==22?10:0);}
        internal static int DirectExtraAffection(int id,bool favourite) {return ScaleDirectGain(id,Affection[id]+(favourite?2:0));}
    }
}
