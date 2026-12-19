using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace XiaoJiMaoDesktopPet
{
    internal enum Trait { Clingy, Playful, Foodie, Sleepy, Curious, Proud }
    internal enum Invitation { None, Pet, Play, Snack }

    internal sealed class Personality
    {
        static readonly Lang.Catalog LabelsText=new Lang.Catalog("黏人","活泼","贪吃","慵懒","好奇","傲娇");
        internal static string[] Labels { get { return LabelsText.Current; } }
        static readonly Lang.Catalog DescriptionsText=new Lang.Catalog(
            "你在旁边，我就想把脑袋凑过来。","只要你喊我玩，我就有使不完的劲！",
            "你刚刚是不是拆了一包好吃的？","最舒服的事，是在你身边打个盹。","下次出门，我想沿着小溪走远一点。",
            "我只是刚好路过你身边，真的。");
        internal static string[] Descriptions { get { return DescriptionsText.Current; } }
        // Scores are stored in tenths. A burst of clicks counts as only one lesson.
        private readonly int[] scores=new int[6], hours=new int[24];
        private readonly long[] learned=new long[6];
        private DateTime lastDay;
        private DateTime festivalDate, lastGreeting;
        internal Festival Today { get; private set; }
        internal bool GreetingDue { get { return Today!=null && !Quiet && festivalDate!=lastGreeting; } }
        private DateTime annoyedUntil;
        private int patience;
        internal DateTime NextRequestUtc;
        internal bool Quiet;
        internal int Days { get; private set; }
        internal int Pets { get; private set; }
        internal int Trips { get; private set; }
        internal int FavouriteHour
        {
            get { int n=hours.Max(); return n<4?-1:Array.IndexOf(hours,n); }
        }
        internal int Score(Trait trait) { return scores[(int)trait]/10; }
        internal bool Has(Trait trait) { return Score(trait)>=5; }
        internal Trait[] Top()
        {
            return Enumerable.Range(0,6).OrderByDescending(i=>scores[i]).Where(i=>scores[i]>=50)
                .Take(2).Select(i=>(Trait)i).ToArray();
        }

        // Unlike the visit counter, the outfit follows the local date in either direction.
        internal bool UpdateFestival(DateTime local)
        {
            if(local.Date==festivalDate)return false;
            festivalDate=local.Date;
            var previous=Today;
            Today=Festival.On(festivalDate);
            return previous!=Today;
        }

        internal bool TryGreet()
        {
            if(!GreetingDue)return false;
            lastGreeting=festivalDate;
            return true;
        }

        internal bool Visit(DateTime local)
        {
            if(local.Date<=lastDay) return false;
            lastDay=local.Date;
            if(Days<1000000) Days++;
            return Days==7 || Days==30 || Days==100 || Days%365==0;
        }

        internal void Learn(Trait trait,DateTime utc,bool interaction=true)
        {
            if(trait==Trait.Clingy && Pets<int.MaxValue) Pets++;
            if(trait==Trait.Curious && Trips<int.MaxValue) Trips++;
            int i=(int)trait;
            double minutes=trait==Trait.Sleepy || trait==Trait.Proud ? 20 : 2;
            long elapsed=utc.Ticks-learned[i];
            if(trait!=Trait.Curious && elapsed>=0 && elapsed<TimeSpan.FromMinutes(minutes).Ticks) return;
            learned[i]=utc.Ticks;
            if(interaction)
            {
                int hour=utc.ToLocalTime().Hour;
                if(hours[hour]>=1000) for(int j=0;j<24;j++) hours[j]/=2;
                hours[hour]++;
            }
            int amount=trait==Trait.Curious?30:trait==Trait.Clingy?10:15;
            scores[i]=Math.Min(1000,scores[i]+amount);
            // Habits can change even after a very long save.
            for(int j=0;j<scores.Length;j++)
                if(j!=i && scores[j]>100) scores[j]--;
        }

        internal bool Upset(DateTime utc) { return patience>0 && utc<annoyedUntil; }
        internal void Tease(DateTime utc)
        {
            patience=Has(Trait.Proud) || Upset(utc) ? 2 : 1;
            annoyedUntil=utc.AddSeconds(45);
        }
        internal bool Soothe(DateTime utc)
        {
            if(!Upset(utc)) return true;
            return --patience==0;
        }
        internal void Schedule(DateTime utc,Random random)
        {
            int seconds=random.Next(900,1801);
            if(utc.ToLocalTime().Hour==FavouriteHour) seconds=900+(seconds-900)/2;
            NextRequestUtc=utc.AddSeconds(seconds);
        }

        internal Invitation Choose(PetAttributes pet,Random random)
        {
            if(Quiet || pet.Trip.Away || pet.Trip.HasGift || pet.Hunger<PetAttributes.LowHunger)
                return Invitation.None;
            int play=pet.Energy>=50 && pet.Mood>=55?20+Score(Trait.Playful)*2:0;
            int food=pet.Hunger<75?10+Score(Trait.Foodie)*2:0;
            int pick=random.Next(30+Score(Trait.Clingy)*2+play+food);
            if(pick<play) return Invitation.Play;
            if(pick<play+food) return Invitation.Snack;
            return Invitation.Pet;
        }

        internal void Write(List<string> lines)
        {
            lines.Add("Traits="+string.Join(",",scores));
            lines.Add("LearnedUtc="+string.Join(",",learned));
            lines.Add("HabitHours="+string.Join(",",hours));
            lines.Add("Quiet="+(Quiet?1:0));
            lines.Add("CompanionDays="+Days);
            lines.Add("VisitDay="+lastDay.Ticks);
            lines.Add("FestivalGreeting="+lastGreeting.Ticks);
            lines.Add("PetCount="+Pets);
            lines.Add("TripCount="+Trips);
            lines.Add("AnnoyedUntil="+annoyedUntil.Ticks);
            lines.Add("Patience="+patience);
            lines.Add("NextRequestUtc="+NextRequestUtc.Ticks);
        }
        internal void Read(string key,string raw)
        {
            if(key=="Traits" || key=="HabitHours" || key=="LearnedUtc")
            {
                string[] parts=raw.Split(',');
                int size=key=="HabitHours"?24:6;
                for(int i=0;i<size && i<parts.Length;i++)
                {
                    long n;
                    if(!long.TryParse(parts[i],out n) || n<0) continue;
                    if(key=="LearnedUtc")
                    {
                        if(n<=DateTime.UtcNow.Ticks) learned[i]=n;
                    }
                    else if(n<=1000) (key=="Traits"?scores:hours)[i]=(int)n;
                }
                return;
            }
            long v;
            if(!long.TryParse(raw,NumberStyles.Integer,CultureInfo.InvariantCulture,out v)||v<0) return;
            switch(key)
            {
                case "Quiet": Quiet=v==1;break;
                case "CompanionDays": if(v<=1000000) Days=(int)v;break;
                case "VisitDay": if(v<=DateTime.Today.Ticks) lastDay=new DateTime(v);break;
                case "FestivalGreeting": if(v<=DateTime.MaxValue.Ticks) lastGreeting=new DateTime(v).Date;break;
                case "PetCount": if(v<=int.MaxValue) Pets=(int)v;break;
                case "TripCount": if(v<=int.MaxValue) Trips=(int)v;break;
                case "Patience": if(v<=2) patience=(int)v;break;
                case "AnnoyedUntil": if(v<=DateTime.UtcNow.AddMinutes(1).Ticks) annoyedUntil=new DateTime(v,DateTimeKind.Utc);break;
                case "NextRequestUtc": if(v<=DateTime.UtcNow.AddMinutes(30).Ticks) NextRequestUtc=new DateTime(v,DateTimeKind.Utc);break;
            }
        }
    }
}
