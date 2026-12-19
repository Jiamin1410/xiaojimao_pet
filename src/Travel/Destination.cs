using System;

namespace XiaoJiMaoDesktopPet
{
    internal sealed class Destination
    {
        // IDs 1–3 stay readable for travellers already on the road.
        static readonly Destination[] Legacy = {
            new Destination(1,"松风林",2,9),
            new Destination(2,"石桥溪",6,15),
            new Destination(3,"晚霞湾",12,16)
        };
        internal static readonly Destination[] Routes = {
            new Destination(101,"落樱溪谷",2,5,17,new[]{1,11,12,13},
                "听说，花瓣会顺着小溪漂到桥那头。","溪边的樱花开了。\n天黑前来吧，萤火虫会替你引路。"),
            new Destination(102,"风吹草原",3,4,18,new[]{3,4,8,14},
                "我想去追那朵跑得最快的云！","今天风很大，草坡上跑过一群云。\n带上你最快的四只小脚来吧！"),
            new Destination(103,"晚霞海岸",6,15,19,new[]{2,5,15,16},
                "这回要赶在太阳掉进海里之前到！","傍晚退潮的时候，记得到沙滩上走走。\n有一枚贝壳，和晚霞一个颜色。"),
            new Destination(104,"红枫山径",8,3,20,new[]{0,17,18,19},
                "我踩过落叶，声音跟饼干一样脆。","红叶快把上山的石阶全盖住了。\n来挑一片最红的，夹进你的手帐吧。"),
            new Destination(105,"雪松温泉",10,12,21,new[]{20,6,21,22},
                "我把小毛巾塞进背包啦。","山里下雪了，泉水还是暖暖的。\n松树下那盏灯，今晚为你亮着。"),
            new Destination(106,"星眠湖",12,10,22,new[]{23,24,7,9},
                "愿望想好了，就差一颗流星。","今晚有流星，记得带上两个愿望。\n湖面上还会划过一颗呢。"),
            new Destination(107,"风铃花岬",5,9,23,new[]{25,26,27,10},
                "是小白的信！我认得他的字。","这里的油菜花，黄得跟你一模一样。\n快来躲猫猫吧，这次换我找你！")
        };

        internal readonly int Id, Hours, Specialty, Snack;
        internal string Name { get { return Lang.T(_Name); } }
        internal string TrailNote { get { return Lang.T(_TrailNote); } }
        internal string Greeting { get { return Lang.T(_Greeting); } }
        readonly string _Name, _TrailNote, _Greeting;
        internal readonly int[] Souvenirs;
        internal bool IsCape { get { return Id==107; } }
        internal bool HasCard { get { return Snack>=0; } }

        Destination(int id,string name,int hours,int specialty,int snack=-1,int[] souvenirs=null,
            string note="",string greeting="")
        {
            Id=id;
            _Name=name;
            Hours=hours;
            Specialty=specialty;
            Snack=snack;
            Souvenirs=souvenirs;
            _TrailNote=note;
            _Greeting=greeting;
        }

        internal static Destination Find(long id)
        {
            return Array.Find(Routes, r=>r.Id==id) ?? Array.Find(Legacy, r=>r.Id==id);
        }

        internal int PickGift(Random random,int bonus,VisitRecord record,int[] owned)
        {
            // The third visit is a photo together. Keep that slot a surprise until then.
            if(IsCape && record.Visits==2) return Souvenirs[2];
            int[] weights={55-bonus,30+bonus-bonus/2,12+bonus/2-bonus/4,3+bonus/4};
            if(IsCape && record.Visits<2) weights[2]=0;
            if(record.Visits==0 || record.Repeats>=3)
            {
                bool fresh=false;
                for(int i=0;i<4;i++)
                    if(weights[i]>0 && owned[Souvenirs[i]]==0) fresh=true;
                if(fresh)
                    for(int i=0;i<4;i++) if(owned[Souvenirs[i]]>0) weights[i]=0;
            }
            int roll=random.Next(weights[0]+weights[1]+weights[2]+weights[3]);
            for(int i=0;i<4;i++)
                if((roll-=weights[i])<0) return Souvenirs[i];
            throw new InvalidOperationException("Invalid destination reward weights.");
        }
    }

    internal sealed class VisitRecord
    {
        internal int Visits, Repeats;
        internal DateTime FirstVisit;
        internal void Arrive(DateTime due,bool duplicate)
        {
            if(Visits==0) FirstVisit=due.ToLocalTime().Date;
            if(Visits<int.MaxValue) Visits++;
            Repeats=duplicate?Math.Min(3,Repeats+1):0;
        }

        internal void Read(string raw)
        {
            var parts=raw.Split(',');
            int visits,repeats;
            long ticks;
            if(parts.Length!=3 || !int.TryParse(parts[0],out visits) || visits<1 ||
                !int.TryParse(parts[1],out repeats) || repeats<0 || repeats>3 ||
                !long.TryParse(parts[2],out ticks) || ticks<1 || ticks>DateTime.MaxValue.Ticks) return;
            Visits=visits;
            Repeats=repeats;
            FirstVisit=new DateTime(ticks);
        }
    }
}
