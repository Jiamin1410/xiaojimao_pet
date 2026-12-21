using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
namespace XiaoJiMaoDesktopPet {
    internal enum BondStage { Wary, Familiar, Close, Trusted }

    internal sealed class PetAttributes
    {
        public const double LowHunger = 20;
        public const double LowAffection = 20;
        public const double FullHunger = FoodCatalog.FullHunger;
        public const double TiredEnergy = 35;
        public const double CallAffection = 80;
        public double Hunger = 76;
        public double Affection = 28;
        public double Mood = 70;
        public double Energy = 80;
        public double Curiosity = 65;
        public int CatchBest,RunBest;
        public readonly Expedition Trip = new Expedition();
        public readonly Personality Personality = new Personality();
        internal readonly Pantry Food = new Pantry();
        internal readonly PetKitchen Kitchen;
        public PetAttributes() { Kitchen=new PetKitchen(this); }
        internal void AnswerInvitation()
        {
            if(Kitchen.Warm<=0)return;
            Kitchen.Warm--;Affection=Clamp(Affection+2);
        }
        public TimeSpan Absence {get;private set;}
        public bool Roaming = true;
        public bool English;
        public bool DesktopCalls = true;
        public bool AutoHideFullscreen = true;
        public bool SoundEnabled = true;
        public bool WindowPerching = true;
        public DateTime LastUpdated = DateTime.Now;
        public DateTime LastFed = DateTime.MinValue;
        public double Left = double.NaN;
        public double Top = double.NaN;

        public bool IsFull { get { return Hunger >= FullHunger; } }
        // Keep the visible thresholds consistent with whether feeding and play are available.
        internal int DisplayHunger
        {
            get {
                int value=(int)Math.Round(Hunger);
                if(Hunger<LowHunger)return Math.Min(value,(int)LowHunger-1);
                return IsFull?value:Math.Min(value,FoodCatalog.FullHunger-1);
            }
        }
        public bool IsTired { get { return Energy < TiredEnergy; } }
        public bool CanCall { get { return Affection >= CallAffection; } }
        public int PlayAffectionGain
        {
            get
            {
                if (Hunger < LowHunger) return 0;
                if (IsTired) return 1;
                return Hunger < 40 ? 2 : 4;
            }
        }
        public BondStage Bond
        {
            get
            {
                if (CanCall) return BondStage.Trusted;
                if (Affection >= 60) return BondStage.Close;
                return Affection >= 30 ? BondStage.Familiar : BondStage.Wary;
            }
        }

        internal double Play(bool invited)
        {
            int reward=PlayAffectionGain;
            if(reward==0) return 0;
            Hunger-=4;
            Energy=Math.Max(0,Energy-5);
            double before=Affection;
            Affection=Clamp(Affection+reward+(invited?2:0));
            if(invited)AnswerInvitation();
            Mood=Clamp(Mood+(invited?6:2));
            Personality.Learn(Trait.Playful,DateTime.UtcNow);
            return Affection-before;
        }

        public void ApplyElapsed() { ApplyElapsed(DateTime.Now); }
        internal void ApplyElapsed(DateTime now)
        {
            DateTime from=LastUpdated.ToUniversalTime(), to=now.ToUniversalTime();
            double hours=(to-from).TotalHours;
            if(Trip.Away)
            {
                // Packed food covers only the part of this save interval spent away.
                DateTime start=from>Trip.StartedUtc?from:Trip.StartedUtc;
                DateTime end=to<Trip.DueUtc?to:Trip.DueUtc;
                hours-=Math.Max(0,(end-start).TotalHours);
            }
            hours=Math.Max(0,Math.Min(24*30,hours));
            Hunger = Math.Max(0, Hunger - hours * 2.3);
            if (Hunger < LowHunger) Affection = Math.Max(0, Affection - hours * 0.32);
            LastUpdated = now;
        }

        internal bool FinishTrip(DateTime utc,bool recall)
        {
            DateTime started=Trip.StartedUtc;
            int harvest=Trip.Harvest;
            if(!Trip.Finish(utc,recall)) return false;
            if(Trip.Last!=Expedition.Recalled)
            {
                Trip.FoodFound=Food.BringHome(started,Personality.Has(Trait.Foodie),harvest,Trip.LastRoute);
                Personality.Learn(Trait.Curious,utc,false);
            }
            return true;
        }

        public static PetAttributes Load(string file)
        {
            PetAttributes value = new PetAttributes();
            if (!File.Exists(file)) return value;
            try
            {
                foreach (string line in File.ReadAllLines(file, Encoding.UTF8))
                {
                    string[] pair = line.Split(new char[] { '=' }, 2);
                    if (pair.Length != 2) continue;
                    value.Personality.Read(pair[0],pair[1]);
                    value.Trip.Read(pair[0],pair[1]);
                    value.Food.Read(pair[0],pair[1]);
                    value.Kitchen.Read(pair[0],pair[1]);
                    double number;
                    int score;
                    DateTime date;
                    if(pair[0]=="CatchBest" && int.TryParse(pair[1],NumberStyles.None,CultureInfo.InvariantCulture,out score)) value.CatchBest=score;
                    if(pair[0]=="RunBest" && int.TryParse(pair[1],NumberStyles.None,CultureInfo.InvariantCulture,out score)) value.RunBest=score;
                    if (pair[0] == "Hunger" && double.TryParse(pair[1], NumberStyles.Float, CultureInfo.InvariantCulture, out number)) value.Hunger = Clamp(number);
                    if (pair[0] == "Affection" && double.TryParse(pair[1], NumberStyles.Float, CultureInfo.InvariantCulture, out number)) value.Affection = Clamp(number);
                    if (pair[0] == "Mood" && double.TryParse(pair[1], NumberStyles.Float, CultureInfo.InvariantCulture, out number)) value.Mood = Clamp(number);
                    if (pair[0] == "Energy" && double.TryParse(pair[1], NumberStyles.Float, CultureInfo.InvariantCulture, out number)) value.Energy = Clamp(number);
                    if (pair[0] == "Curiosity" && double.TryParse(pair[1], NumberStyles.Float, CultureInfo.InvariantCulture, out number)) value.Curiosity = Clamp(number);
                    if (pair[0] == "DesktopCalls") value.DesktopCalls = pair[1] != "false";
                    if (pair[0] == "AutoHideFullscreen") value.AutoHideFullscreen = pair[1] != "false";
                    if (pair[0] == "SoundEnabled") value.SoundEnabled = pair[1] != "false";
                    if (pair[0] == "WindowPerching") value.WindowPerching = pair[1] != "false";
                    if (pair[0] == "Roaming") value.Roaming = pair[1] != "false";
                    if (pair[0] == "Language") value.English = pair[1] == "en";
                    if (pair[0] == "Left" && double.TryParse(pair[1], NumberStyles.Float, CultureInfo.InvariantCulture, out number) && !double.IsInfinity(number)) value.Left = number;
                    if (pair[0] == "Top" && double.TryParse(pair[1], NumberStyles.Float, CultureInfo.InvariantCulture, out number) && !double.IsInfinity(number)) value.Top = number;
                    if (pair[0] == "LastUpdated" && DateTime.TryParse(pair[1], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out date)) value.LastUpdated = date;
                    if (pair[0] == "LastFed" && DateTime.TryParse(pair[1], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out date)) value.LastFed = date;
                }
            }
            catch { }
            value.Absence=DateTime.UtcNow-value.LastUpdated.ToUniversalTime();
            value.ApplyElapsed();
            return value;
        }

        public bool Save(string file)
        {
            ApplyElapsed();
            List<string> lines = new List<string> {
                "Hunger=" + Clamp(Hunger).ToString("F2", CultureInfo.InvariantCulture),
                "Affection=" + Clamp(Affection).ToString("F2", CultureInfo.InvariantCulture),
                "Mood=" + Clamp(Mood).ToString("F2", CultureInfo.InvariantCulture),
                "Energy=" + Clamp(Energy).ToString("F2", CultureInfo.InvariantCulture),
                "Curiosity=" + Clamp(Curiosity).ToString("F2", CultureInfo.InvariantCulture),
                "CatchBest=" + CatchBest.ToString(CultureInfo.InvariantCulture),
                "RunBest=" + RunBest.ToString(CultureInfo.InvariantCulture),
                "DesktopCalls=" + DesktopCalls.ToString().ToLowerInvariant(),
                "AutoHideFullscreen=" + AutoHideFullscreen.ToString().ToLowerInvariant(),
                "SoundEnabled=" + SoundEnabled.ToString().ToLowerInvariant(),
                "WindowPerching=" + WindowPerching.ToString().ToLowerInvariant(),
                "Roaming=" + Roaming.ToString().ToLowerInvariant(),
                "Language=" + (English ? "en" : "zh"),
                "LastUpdated=" + LastUpdated.ToString("o", CultureInfo.InvariantCulture),
                "LastFed=" + LastFed.ToString("o", CultureInfo.InvariantCulture),
                "Left=" + Left.ToString("F1", CultureInfo.InvariantCulture),
                "Top=" + Top.ToString("F1", CultureInfo.InvariantCulture)
            };
            Trip.Write(lines);
            Food.Write(lines);
            Kitchen.Write(lines);
            Personality.Write(lines);
            try
            {
                string dir=Path.GetDirectoryName(file);
                if(!string.IsNullOrEmpty(dir))Directory.CreateDirectory(dir);
                string temporary=file+".tmp";
                File.WriteAllLines(temporary,lines,Encoding.UTF8);
                if(File.Exists(file))File.Replace(temporary,file,null);
                else File.Move(temporary,file);
                return true;
            }
            catch { return false; }
        }

        public static double Clamp(double n) { return double.IsNaN(n)||double.IsInfinity(n)?50:Math.Max(0, Math.Min(100, n)); }
    }

}
