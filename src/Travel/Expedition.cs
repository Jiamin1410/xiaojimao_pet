using System;
using System.Collections.Generic;
using System.Globalization;

namespace XiaoJiMaoDesktopPet
{
    internal sealed class Expedition
    {
        internal const int Hours = 12;
        internal const int Empty = -1, Recalled = -2, None = -3;
        static readonly Lang.Catalog NamesText=new Lang.Catalog(
            "小树叶","溪边石子","蓝纽扣","毛线球","四叶草","小贝壳","小铃铛",
            "星星碎片","彩虹羽毛","月亮糖果","第一封信",
            "樱花书签","流萤玻璃瓶","永不凋谢的樱花","装着风的瓶子","海玻璃","日落八音盒",
            "红枫标本","松果吊坠","琥珀里的秋天","温泉石","雪花水晶","不会融化的雪人",
            "萤光砂","星图卷轴","油菜花","橘子挂件","双人拍立得");
        internal static string[] Names { get { return NamesText.Current; } }
        static readonly Lang.Catalog StoriesText=new Lang.Catalog(
            "风把它吹到了我的鼻尖上。","溪水把它磨得圆圆的，摸一摸！",
            "找了好久，也没找到丢了它的外套。","追着它跑下山，差点忘了回家。",
            "数了三遍，真的有四片！好运分你一半。","贴近耳朵听听，海浪也跟我回来啦。",
            "我走一步，它就叮一声。","在草尖上捡到了昨晚的星光。",
            "太阳一照，它就换一种颜色。","月亮托我带给你的，做个甜甜的梦吧。",
            "写给你，路上有好多好看的风景，可我最喜欢看见你。",
            "把花瓣夹在这里，下次就知道读到哪儿啦。",
            "萤火虫都回家了，瓶子里还留着一点点光。",
            "我把春天藏起来了一点，这样冬天的时候也能送给你。",
            "我追了好久才抓住的，你打开的时候要小心，它跑得可快啦！",
            "对着太阳举起来看，里面有一小片海。",
            "拧一拧，就能听见那天傍晚的海浪声。",
            "这一片像我的小爪子，连指头都数得清。",
            "我给松果系了根绳子，挂到你的包上吧。",
            "原来秋天也可以被好好地保存下来。",
            "我用两只爪子捂了一路，还热乎着呢。",
            "凑近看，雪花的六个角都在闪光。",
            "怕你没见过山上的雪，我就带了一个小家伙回来。",
            "摸黑走回去，脚印一颗一颗地亮起来了。",
            "最大的那颗星星下面，我画了我们的小窝。",
            "小白说，闭上眼睛也能闻到春天。",
            "剥不开的橘子！小白笑了好久才告诉我。",
            "小白说数到三再笑，结果我们数到一就笑啦。");
        internal static string[] Stories { get { return StoriesText.Current; } }
        static readonly Lang.Catalog RanksText=new Lang.Catalog( "普通","稀有","史诗","传说");
        internal static string[] Ranks { get { return RanksText.Current; } }
        internal static int Rank(int id)
        {
            foreach(var route in Destination.Routes)
            {
                int rank=Array.IndexOf(route.Souvenirs,id);
                if(rank>=0) return rank;
            }
            return -1;
        }

        readonly Dictionary<int,VisitRecord> stamps=new Dictionary<int,VisitRecord>();
        internal VisitRecord Record(Destination route) { return stamps[route.Id]; }

        internal readonly int[] Counts = new int[Names.Length];
        internal int[] FoodFound=new int[FoodCatalog.Count];
        internal string FoodReport
        {
            get
            {
                var items=new List<string>();
                for(int i=1;i<FoodFound.Length;i++)
                    if(FoodFound[i]>0) items.Add(FoodCatalog.Names[i]+" ×"+FoodFound[i]);
                return items.Count==0?"":Lang.T("已放入食物篮  ")+string.Join(Lang.T("、"),items);
            }
        }
        internal DateTime StartedUtc { get; private set; }
        // One queued benefit, locked to the trip at departure. Feeding is blocked while away.
        internal int Boost;
        internal int Harvest {get{return Math.Max(0,-Boost);}}
        internal Destination Route {get; private set;}
        internal Destination LastRoute {get; private set;}
        internal double HoursFor(Destination route) {return (route==null?Hours:route.Hours)-Math.Max(0,Boost)*0.5;}
        internal double DurationHours {get{return HoursFor(Route);}}
        internal string Benefit {get{return Boost==0?"":Boost>0?Lang.T("轻快 · 缩短 ")+(Boost*30)+Lang.T(" 分钟"):
            Lang.T("丰收 · ")+(Harvest==3?Lang.T("多带普通、稀有各 1 份"):Lang.T("多带 ")+Harvest+Lang.T(" 份普通食物"));}}
        internal DateTime DueUtc { get { return StartedUtc.AddHours(DurationHours); } }
        internal bool Away { get { return StartedUtc!=DateTime.MinValue; } }
        internal int Last { get; private set; }
        // Old saves already counted Last. Only an explicit marker makes it claimable.
        private bool unclaimed;
        internal bool HasGift { get { return !Away && Last>=0 && unclaimed; } }
        private int pending = Empty;
        private DateTime inviteAfter;
        internal Expedition()
        {
            Last=None;
            foreach(var route in Destination.Routes) stamps.Add(route.Id,new VisitRecord());
        }

        internal string Report
        {
            get
            {
                if(Last==None) return Lang.T("想去小溪边走走，看看能捡到什么。");
                if(Last==Recalled) return Lang.T("听见你叫我，我就赶回来啦！");
                if(Last==Empty) return FoodReport.Length>0?Lang.T("没找到宝物，但带回了好吃的！"):Lang.T("今天两手空空，不过我看见了好多蝴蝶！");
                if(HasGift) return Lang.T("「")+Names[Last]+Lang.T("」送给你！\n点一下宝物收下吧～");
                return Lang.T("带回了「")+Names[Last]+Lang.T("」！")+Stories[Last];
            }
        }

        internal bool Invite(PetAttributes pet,DateTime utc)
        {
            if(pet.Personality.Quiet || Away || HasGift || utc<inviteAfter || pet.Curiosity<(pet.Personality.Has(Trait.Curious)?70:80) || pet.IsTired ||
               pet.Hunger<PetAttributes.LowHunger) return false;
            inviteAfter=utc.AddHours(12);
            return true;
        }

        internal bool Start(PetAttributes pet,DateTime utc,Random random,Destination route=null)
        {
            if(Away || HasGift || (route!=null && !route.HasCard)) return false;
            StartedUtc=utc;
            Route=route;
            // Select once at departure so restarting cannot reroll a souvenir.
            int roll=random.Next(100);
            int bonus=(int)((pet.Mood+pet.Affection)/20);
            if(pet.Personality.Has(Trait.Curious)) bonus+=4;
            int hour=utc.ToLocalTime().Hour;
            if(hour>=18 || hour<6) bonus+=3;
            pending=route!=null ? route.PickGift(random,bonus,Record(route),Counts) :
                roll<5 && Last>=0 ? Empty :
                roll<65-bonus ? random.Next(4) :
                roll<88-bonus/2 ? random.Next(4,7) :
                roll<98-bonus/4 ? random.Next(7,9) : random.Next(9,11);
            if(route==null && pending==10 && pet.Personality.Has(Trait.Foodie) && random.Next(2)==0) pending=9;
            pet.Curiosity=0;
            return true;
        }

        internal bool Finish(DateTime utc,bool recall)
        {
            if(!Away || (utc<DueUtc && !recall)) return false;
            Last=utc<DueUtc ? Recalled : pending;
            LastRoute=Route;
            if(Last>=0 && Route!=null && Route.HasCard)
                Record(Route).Arrive(DueUtc,Counts[Last]>0);
            Boost=0;
            Array.Clear(FoodFound,0,FoodFound.Length);
            unclaimed=Last>=0;
            StartedUtc=DateTime.MinValue;
            pending=Empty;
            Route=null;
            inviteAfter=utc.AddHours(12);
            return true;
        }

        // Store the count and cleared marker in the same atomic save.
        internal bool Claim(Func<bool> persist)
        {
            if(!HasGift) return false;
            int before=Counts[Last];
            unclaimed=false;
            if(before<int.MaxValue) Counts[Last]++;
            if(persist()) return true;
            Counts[Last]=before;
            unclaimed=true;
            return false;
        }

        internal void CancelUnsavedStart()
        {
            StartedUtc=DateTime.MinValue;
            pending=Empty;
            Route=null;
        }

        internal void Write(List<string> lines)
        {
            lines.Add("TripUtc="+StartedUtc.Ticks);
            lines.Add("TripGift="+pending);
            lines.Add("TripRoute="+(Route==null?0:Route.Id));
            lines.Add("LastTripRoute="+(LastRoute==null?0:LastRoute.Id));
            lines.Add("TripBoost="+Boost);
            lines.Add("TripFood="+string.Join(",",FoodFound));
            lines.Add("LastGift="+Last);
            lines.Add("AwaitingClaim="+(HasGift?"1":"0"));
            lines.Add("InviteUtc="+inviteAfter.Ticks);
            lines.Add("Treasure="+string.Join(",",Counts));
            foreach(var pair in stamps)
            {
                VisitRecord r=pair.Value;
                if(r.Visits>0) lines.Add("TripStamp"+pair.Key+"="+r.Visits+","+r.Repeats+","+r.FirstVisit.Ticks);
            }
        }

        internal void Read(string key,string raw)
        {
            if(key.StartsWith("TripStamp",StringComparison.Ordinal))
            {
                int id;
                if(int.TryParse(key.Substring(9),out id) && stamps.ContainsKey(id)) stamps[id].Read(raw);
                return;
            }
            if(key=="TripFood") { FoodFound=Pantry.ReadCounts(raw); return; }
            if(key=="Treasure")
            {
                string[] values=raw.Split(',');
                for(int i=0;i<values.Length && i<Counts.Length;i++)
                {
                    int n;
                    if(int.TryParse(values[i],out n) && n>=0) Counts[i]=n;
                }
                return;
            }
            long value;
            if(!long.TryParse(raw,NumberStyles.Integer,CultureInfo.InvariantCulture,out value)) return;
            if(key=="TripBoost" && value>=-3 && value<=3) Boost=(int)value;
            if(key=="TripRoute") Route=Destination.Find(value);
            if(key=="LastTripRoute") LastRoute=Destination.Find(value);
            if(key=="TripGift" && value>=Empty && value<Names.Length) pending=(int)value;
            if(key=="LastGift" && value>=None && value<Names.Length) Last=(int)value;
            if(key=="AwaitingClaim") unclaimed=value==1;
            if(value<=0 || value>DateTime.UtcNow.AddHours(Hours).Ticks) return;
            if(key=="TripUtc") StartedUtc=new DateTime(value,DateTimeKind.Utc);
            if(key=="InviteUtc") inviteAfter=new DateTime(value,DateTimeKind.Utc);
        }
    }
}
