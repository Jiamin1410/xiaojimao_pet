using System;
using System.Collections.Generic;
using System.Linq;

namespace XiaoJiMaoDesktopPet.Kitchen
{
    // Ingredient IDs in saved recipes map to the pantry through FoodCatalog.Ingredients.
    internal static class Cooking
    {
        static readonly Lang.Catalog NamesText=new Lang.Catalog("玉米","小面包","胡萝卜","苹果","牛奶","草莓","大鸡腿","蜂蜜",
            "神秘蘑菇","鸡蛋","大米","土豆","鲜鱼","奶酪");
        internal static string[] Names { get { return NamesText.Current; } }
        static readonly Lang.Catalog EffectsText=new Lang.Catalog("","轻快","丰收","亲昵");
        internal static string[] Effects { get { return EffectsText.Current; } }
        internal static readonly string[] Grades={"","Ⅰ","Ⅱ","Ⅲ"};
        internal static readonly int[] Points={0,0,1,0,0,3,0,3,2,0,0,1,2,0};
        static readonly Lang.Catalog DishesText=new Lang.Catalog("糟糕的料理","烤玉米","远行便当","花园下午茶","奶酪焗鱼","鸡肉盖饭",
            "草莓吐司","田园炖鸡","蛋炒饭","鲜鱼饭团","芝士三明治","奶油浓汤","水果奶昔","蜂蜜苹果","野餐饭团",
            "香煎鱼排","烤鸡拼盘","烤面包片","暖心炖菜","鲜果拼盘","野餐小点");
        internal static string[] Dishes { get { return DishesText.Current; } }
        static readonly string[] Stat={"心情","","精力","心情","好奇","精力","心情","精力","精力","好奇","亲密",
            "精力","心情","心情","精力","好奇","精力","心情","精力","心情","亲密"};
        static readonly int[] Base={-6,0,28,30,25,22,22,22,16,18,5,18,18,18,12,14,14,12,12,12,3};
        internal static bool Valid(int[] items)
        {
            return items!=null && items.Length>=2 && items.Length<=4 && items.All(x=>x>=0 && x<Names.Length);
        }
        internal static string ListFood(IEnumerable<int> pot)
        {
            return string.Join(" ＋ ",pot.GroupBy(x=>x).Select(g=>Names[g.Key]+(g.Count()>1?" ×"+g.Count():"")));
        }
        const int Corn=0, Bread=1, Carrot=2, Apple=3, Milk=4, Strawberry=5, Chicken=6, Honey=7,
            Mushroom=8, Egg=9, Rice=10, Potato=11, Fish=12, Cheese=13;
        // One stable example for each discovered dish. D00 uses an actual failed mix.
        static readonly int[][] Examples={
            null,new[]{Corn,Corn},new[]{Rice,Chicken,Carrot,Potato},new[]{Bread,Milk,Strawberry,Honey},
            new[]{Fish,Milk,Mushroom,Cheese},new[]{Rice,Egg,Chicken},new[]{Bread,Milk,Strawberry},
            new[]{Chicken,Potato,Carrot},new[]{Rice,Egg},new[]{Rice,Fish},new[]{Bread,Cheese},
            new[]{Milk,Potato},new[]{Milk,Strawberry},new[]{Honey,Apple},new[]{Rice,Rice},
            new[]{Fish,Cheese},new[]{Chicken,Honey},new[]{Bread,Bread},new[]{Potato,Carrot},
            new[]{Apple,Strawberry},new[]{Egg,Milk}
        };
        internal static Recipe Example(int id,Func<int,bool> favourite) {return Resolve(Examples[id],favourite);}

        // Fixed V4 bit order: three ingredients, then four, both in ingredient ID order.
        internal static readonly int[][] Failures=FailureCombinations().ToArray();
        static IEnumerable<int[]> FailureCombinations()
        {
            for(int n=3;n<=4;n++)
            for(int a=0;a<14;a++)
            for(int b=a;b<14;b++)
            for(int c=b;c<14;c++)
            for(int d=c;d<(n==3?c+1:14);d++){
                int[] p=n==3?new[]{a,b,c}:new[]{a,b,c,d};
                if(Dish(p)==0)yield return p;
            }
        }

        internal static bool SavouryMain(int id)
        {
            return id==Chicken || id==Fish || id==Mushroom;
        }

        static int Dish(int[] p)
        {
            Func<int,bool> has=i=>p.Contains(i);
            bool fruit=has(Apple)||has(Strawberry);
            if(fruit && (has(Milk)||has(Honey)) && p.Any(SavouryMain)) return 0;

            // IDs identify artwork and saved meals. Match complete recipes first.
            if(p.All(i=>i==Corn)) return 1;
            if(has(Rice)&&has(Chicken)&&has(Carrot)&&has(Potato)) return 2;
            if(has(Bread)&&has(Milk)&&has(Strawberry)&&has(Honey)) return 3;
            if(has(Fish)&&has(Milk)&&has(Mushroom)&&has(Cheese)) return 4;
            if(has(Rice)&&has(Egg)&&has(Chicken)) return 5;
            if(has(Bread)&&has(Milk)&&has(Strawberry)) return 6;
            if(has(Chicken)&&has(Potato)&&has(Carrot)) return 7;

            // Break ties within a tier in favour of a fish or chicken dish.
            if(has(Rice)&&has(Fish)) return 9;
            if(has(Rice)&&has(Egg)) return 8;
            if(has(Bread)&&has(Cheese)) return 10;
            if(has(Milk)&&has(Potato)) return 11;
            if(has(Milk)&&fruit) return 12;
            if(has(Honey)&&has(Apple)) return 13;

            if(has(Fish)) return 15;
            if(has(Chicken)) return 16;
            if(has(Rice)) return 14;
            if(has(Bread)) return 17;
            if(has(Corn)||has(Carrot)||has(Mushroom)||has(Potato)) return 18;
            return fruit?19:20;
        }

        internal static Recipe Resolve(int[] pot,Func<int,bool> favourite)
        {
            if(!Valid(pot)) throw new ArgumentException(Lang.T("原料组合不合法"));
            return Build(pot,Dish(pot),favourite);
        }

        internal static Recipe Serving(int id,int hunger,int loves,int kind,int tier)
        {
            if(id<0||id>=Dishes.Length||loves<0||loves>2||kind<0||kind>3||tier<0||tier>3||
                (kind==0)!=(tier==0)||(id==0?(hunger!=5||loves!=0||kind!=0):hunger<18||hunger>30))
                throw new FormatException();
            return new Recipe {Id=id,Attribute=Stat[id],Hunger=hunger,Loves=loves,Kind=kind,Tier=tier,
                Bonus=id==0?Base[id]:(Base[id]*(4+loves)+2)/4};
        }

        static Recipe Build(int[] pot,int id,Func<int,bool> favourite)
        {
            var result=id==0?Serving(0,5,0,0,0):
                Serving(id,14+pot.Sum(x=>x==Corn?2:4),pot.Distinct().Count(favourite),0,0);
            result.Items=(int[])pot.Clone();
            if(id==0)return result;
            int[] scores=new int[4];
            foreach(int i in pot) scores[Points[i]]++;
            int total=pot.Length-scores[0];
            for(int k=1;k<=3;k++)
            {
                int left=2*scores[k]-total;
                if(left<=0) continue;
                result.Kind=k;result.Tier=Math.Min(3,left);
            }
            result.Cancelled=total>0 && result.Tier==0;
            return result;
        }
    }

    internal sealed class Recipe
    {
        internal int Id,Hunger,Bonus,Kind,Tier,Loves;
        internal string Attribute;
        internal bool Cancelled;
        internal int[] Items;
        internal bool Bad {get{return Id==0;}}
        internal string Name {get{return Cooking.Dishes[Id];}}
        internal string Effect {get{return Cooking.Effects[Kind]+Cooking.Grades[Tier];}}
        internal string Stats {get{return Lang.T("饱腹 +")+Hunger+(Bonus==0?"":"     "+Lang.T(Attribute)+(Bonus>0?" +":" ")+Bonus);}}
        internal string Detail
        {
            get
            {
                if(Bad)
                {
                    if(Items==null)return Lang.T("这份料理的味道让小鸡毛皱起了眉头。");
                    var mains=Items.Where(Cooking.SavouryMain).Distinct().Select(i=>Cooking.Names[i]);
                    return Lang.T("甜甜的果味和")+string.Join(Lang.T("、"),mains)+Lang.T("不太搭……");
                }
                if(Kind==1) return Lang.T("下次探险缩短 ")+(Tier*30)+Lang.T(" 分钟");
                if(Kind==2) return Lang.T("下次探险额外带回")+(Tier==3?Lang.T("普通、稀有食物各 1 份"):Tier+Lang.T(" 份普通食物"));
                if(Kind==3) return Lang.T("接下来 ")+Tier+Lang.T(" 次回应主动邀请，每次亲密 +2");
                return Cancelled?Lang.T("食材效果相互抵消，基础属性保留。"):Lang.T("没有额外效果");
            }
        }
    }
}
