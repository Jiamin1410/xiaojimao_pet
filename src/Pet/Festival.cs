using System;
using System.Globalization;

namespace XiaoJiMaoDesktopPet
{
    internal sealed class Festival
    {
        internal static readonly Festival Spring = new Festival("春节","Jump",
            "过年好呀！小鸡毛来给你拜年啦！",
            "咚咚锵！小狮子也想要摸摸～","小白把福字贴倒啦，福到啦！","今年的第一声汪，送给你！");
        internal static readonly Festival XiaoBai = new Festival("小白生日","Wave",
            "今天小白过生日！一起给它唱首歌吧？",
            "这顶帽子像不像小白呀？","我在风铃花岬藏了份礼物，嘘～","卡片上还差一个爪印，啪！");
        internal static readonly Festival Birthday = new Festival("小鸡毛生日","Jump",
            "今天我过生日！你陪我吹蜡烛好不好？",
            "许好愿啦！说出来就不灵了。","奶油沾到鼻尖了？帮我擦擦～","最喜欢的生日礼物就是摸摸啦！");
        internal static readonly Festival Christmas = new Festival("圣诞节","Wave",
            "圣诞快乐！帽尖上落了一朵小雪花！",
            "我的袜子里多了一块小饼干！","嘘，窗边有驯鹿的脚印！","小白说，第一片雪要和你一起看。");

        internal string Name { get { return Lang.T(_Name); } }
        internal string Greeting { get { return Lang.T(_Greeting); } }
        internal readonly string Action;
        readonly string _Name, _Greeting;
        private readonly string[] replies;

        private Festival(string name,string action,string greeting,params string[] replies)
        {
            _Name=name; Action=action; _Greeting=greeting; this.replies=replies;
        }

        internal string Reply(int pats) { return Lang.T(replies[pats%replies.Length]); }

        internal static Festival On(DateTime local)
        {
            if(local.Month==9 && local.Day==27) return XiaoBai;
            if(local.Month==12 && local.Day==15) return Birthday;
            if(local.Month==12 && local.Day==25) return Christmas;
            if(local.Month>2) return null;

            var lunar=new ChineseLunisolarCalendar();
            if(local>=lunar.MinSupportedDateTime && local<=lunar.MaxSupportedDateTime &&
                lunar.GetMonth(local)==1 && lunar.GetDayOfMonth(local)==1) return Spring;
            return null;
        }
    }
}
