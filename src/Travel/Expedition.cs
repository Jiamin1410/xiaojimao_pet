using System;
using System.Collections.Generic;
using System.Globalization;

namespace XiaoJiMaoDesktopPet
{
    internal sealed class Expedition
    {
        internal const int Hours = 12;
        internal const int Empty = -1, Recalled = -2, None = -3;
        internal static readonly string[] Names = {
            "小树叶","溪边石子","蓝纽扣","毛线球","四叶草","小贝壳","小铃铛",
            "星星碎片","彩虹羽毛","月亮糖果","第一封信"
        };
        internal static readonly string[] Stories = {
            "风把它吹到了我的鼻尖上。","溪水把它磨得圆圆的，摸一摸！",
            "找了好久，也没找到丢了它的外套。","追着它跑下山，差点忘了回家。",
            "数了三遍，真的有四片！好运分你一半。","贴近耳朵听听，海浪也跟我回来啦。",
            "我走一步，它就叮一声。","在草尖上捡到了昨晚的星光。",
            "太阳一照，它就换一种颜色。","月亮托我带给你的，做个甜甜的梦吧。",
            "写给你，路上有好多好看的风景，可我最喜欢看见你。"
        };
        internal static readonly string[] Ranks = { "普通","稀有","史诗","传说" };
        internal static int Rank(int id) { return id<4?0:id<7?1:id<9?2:3; }

        internal readonly int[] Counts = new int[Names.Length];
        internal int[] FoodFound=new int[FoodCatalog.Count];
        internal string FoodReport
        {
            get
            {
                var items=new List<string>();
                for(int i=1;i<FoodFound.Length;i++)
                    if(FoodFound[i]>0) items.Add(FoodCatalog.Names[i]+" ×"+FoodFound[i]);
                return items.Count==0?"":"已放入食物篮  "+string.Join("、",items);
            }
        }
        internal DateTime StartedUtc { get; private set; }
        // One queued benefit, locked to the trip at departure. Feeding is blocked while away.
        internal int Boost;
        internal int Harvest {get{return Math.Max(0,-Boost);}}
        internal double DurationHours {get{return Hours-Math.Max(0,Boost)*0.5;}}
        internal string Benefit {get{return Boost==0?"":Boost>0?"轻快 · 缩短 "+(Boost*30)+" 分钟":
            "丰收 · "+(Harvest==3?"多带普通、稀有各 1 份":"多带 "+Harvest+" 份普通食物");}}
        internal DateTime DueUtc { get { return StartedUtc.AddHours(DurationHours); } }
        internal bool Away { get { return StartedUtc!=DateTime.MinValue; } }
        internal int Last { get; private set; }
        // Old saves already counted Last. Only an explicit marker makes it claimable.
        private bool unclaimed;
        internal bool HasGift { get { return !Away && Last>=0 && unclaimed; } }
        private int pending = Empty;
        private DateTime inviteAfter;
        internal Expedition() { Last=None; }

        internal string Report
        {
            get
            {
                if(Last==None) return "想去小溪边走走，看看能捡到什么。";
                if(Last==Recalled) return "听见你叫我，我就赶回来啦！";
                if(Last==Empty) return FoodReport.Length>0?"没找到宝物，但带回了好吃的！":"今天两手空空，不过我看见了好多蝴蝶！";
                if(HasGift) return "「"+Names[Last]+"」送给你！\n点一下宝物收下吧～";
                return "带回了「"+Names[Last]+"」！"+Stories[Last];
            }
        }

        internal bool Invite(PetAttributes pet,DateTime utc)
        {
            if(pet.Personality.Quiet || Away || HasGift || utc<inviteAfter || pet.Curiosity<(pet.Personality.Has(Trait.Curious)?70:80) || pet.IsTired ||
               pet.Hunger<PetAttributes.LowHunger) return false;
            inviteAfter=utc.AddHours(12);
            return true;
        }

        internal bool Start(PetAttributes pet,DateTime utc,Random random)
        {
            if(Away || HasGift) return false;
            StartedUtc=utc;
            // Select once at departure so restarting cannot reroll a souvenir.
            int roll=random.Next(100);
            int bonus=(int)((pet.Mood+pet.Affection)/20);
            if(pet.Personality.Has(Trait.Curious)) bonus+=4;
            int hour=utc.ToLocalTime().Hour;
            if(hour>=18 || hour<6) bonus+=3;
            pending=roll<5 && Last>=0 ? Empty :
                roll<65-bonus ? random.Next(4) :
                roll<88-bonus/2 ? random.Next(4,7) :
                roll<98-bonus/4 ? random.Next(7,9) : random.Next(9,11);
            if(pending==10 && pet.Personality.Has(Trait.Foodie) && random.Next(2)==0) pending=9;
            pet.Curiosity=0;
            return true;
        }

        internal bool Finish(DateTime utc,bool recall)
        {
            if(!Away || (utc<DueUtc && !recall)) return false;
            Last=utc<DueUtc ? Recalled : pending;
            Boost=0;
            Array.Clear(FoodFound,0,FoodFound.Length);
            unclaimed=Last>=0;
            StartedUtc=DateTime.MinValue;
            pending=Empty;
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
        }

        internal void Write(List<string> lines)
        {
            lines.Add("TripUtc="+StartedUtc.Ticks);
            lines.Add("TripGift="+pending);
            lines.Add("TripBoost="+Boost);
            lines.Add("TripFood="+string.Join(",",FoodFound));
            lines.Add("LastGift="+Last);
            lines.Add("AwaitingClaim="+(HasGift?"1":"0"));
            lines.Add("InviteUtc="+inviteAfter.Ticks);
            lines.Add("Treasure="+string.Join(",",Counts));
        }

        internal void Read(string key,string raw)
        {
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
            if(key=="TripGift" && value>=Empty && value<Names.Length) pending=(int)value;
            if(key=="LastGift" && value>=None && value<Names.Length) Last=(int)value;
            if(key=="AwaitingClaim") unclaimed=value==1;
            if(value<=0 || value>DateTime.UtcNow.AddHours(Hours).Ticks) return;
            if(key=="TripUtc") StartedUtc=new DateTime(value,DateTimeKind.Utc);
            if(key=="InviteUtc") inviteAfter=new DateTime(value,DateTimeKind.Utc);
        }
    }
}
