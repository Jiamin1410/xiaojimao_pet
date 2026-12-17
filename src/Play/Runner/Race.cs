using System;
using System.Collections.Generic;

namespace XiaoJiMaoDesktopPet.Catch
{
    internal enum RunMode { Off, Opening, Ready, Running, Paused, Impact, Results, Closing }
    internal enum Hazard { Rock, Crate, Stump, Bird, Pool }

    internal sealed class Gate
    {
        internal Hazard Kind;
        internal double At;
        internal bool Passed;
        // The silhouette is slightly more generous than the outer pixel outline.
        internal double HalfWidth { get { return Kind==Hazard.Pool?49:Kind==Hazard.Bird?26:Kind==Hazard.Stump?28:23; } }
        internal double Top { get { return Kind==Hazard.Pool?5:Kind==Hazard.Rock?35:Kind==Hazard.Crate?56:Kind==Hazard.Bird?Race.BirdHeight+21:47; } }
    }

    // All horizontal positions on the route are world coordinates. The pet
    // stays at a fixed screen X, so widening the desktop only reveals more road.
    internal sealed class Race
    {
        internal const double Step=1.0/120, Gravity=1940, JumpSpeed=822;
        internal const double StartSpeed=358, Acceleration=8, UnitsPerPoint=25;
        internal const double SecondStage=900, LateAcceleration=3.2, MaxSpeed=1440;
        const double SecondStageAt=(SecondStage*SecondStage-StartSpeed*StartSpeed)/(2*Acceleration);
        internal const double BirdHeight=114, WalkRate=1.75, MaxWalkRate=2.4;
        internal readonly List<Gate> Gates=new List<Gate>();
        internal event Action Finished;
        internal RunMode Mode;
        internal int Best,Cleared;
        internal double Age,Time,Distance,Height,Velocity,WalkTime;
        internal bool Held,Down,Record;
        internal int Score { get { return (int)(Distance/UnitsPerPoint); } }
        internal double Speed { get { return SpeedAt(Distance); } }
        internal bool Low { get { return Down && Height==0; } }
        internal double X { get { return Math.Min(340,Math.Max(162,width*.18)); } }
        internal double Intro { get { return Math.Min(1.65,.78+Math.Abs(origin-X)/980); } }
        internal double Origin { get { return origin; } }
        internal double PreviousDistance,PreviousHeight;
        internal double ReturnX,ReturnY;
        readonly Random random;
        double width,origin,buffer,airTime;
        int groups,quickGaps;
        bool lastCluster;
        bool cut;

        internal Race(Random random) { this.random=random; }
        void Enter(RunMode mode) { Mode=mode; Age=0; }
        internal void Prepare(double screenWidth,double petX)
        {
            width=screenWidth; origin=petX;
            Reset();
            Enter(RunMode.Opening);
        }
        void Reset()
        {
            Distance=PreviousDistance=Height=PreviousHeight=Time=Velocity=WalkTime=buffer=airTime=0;
            Record=Held=Down=cut=false;
            Cleared=groups=quickGaps=0;
            lastCluster=false;
            Gates.Clear();
            FillRoute();
        }
        internal void Start()
        {
            if(Mode==RunMode.Results)Reset();
            else if(Mode!=RunMode.Ready)return;
            Enter(RunMode.Running);
        }
        internal void Pause()
        {
            if(Mode!=RunMode.Running)return;
            Mode=RunMode.Paused;
            Held=Down=false; buffer=0;
        }
        internal void Resume()
        {
            if(Mode==RunMode.Paused)Mode=RunMode.Running;
        }
        internal void Close(double x,double y)
        {
            if(Mode==RunMode.Off || Mode==RunMode.Closing)return;
            ReturnX=x; ReturnY=y; Enter(RunMode.Closing);
        }
        internal void Jump()
        {
            if(Mode!=RunMode.Running || Held)return;
            Held=true;
            buffer=.105;
        }
        internal void Release() { Held=false; }
        internal void Duck(bool value) { Down=value && Mode==RunMode.Running; }

        // Use the same acceleration curve for scrolling and obstacle spacing,
        // including obstacles generated far ahead on a wide desktop.
        internal static double SpeedAt(double distance)
        {
            if(distance<SecondStageAt)return Math.Sqrt(StartSpeed*StartSpeed+2*Acceleration*distance);
            return Math.Min(MaxSpeed,Math.Sqrt(SecondStage*SecondStage+2*LateAcceleration*(distance-SecondStageAt)));
        }
        static double SpeedProgress(double speed) { return Math.Min(1,(speed-StartSpeed)/(SecondStage-StartSpeed)); }
        static readonly Hazard[] Ground={Hazard.Rock,Hazard.Crate,Hazard.Stump,Hazard.Pool};

        // Gaps are measured between obstacle centres. Convert to world units
        // at the point of encounter, independent of how far ahead we draw.
        static double After(double at,double seconds)
        {
            double speed=SpeedAt(at);
            if(speed<SecondStage)
            {
                double until=(SecondStage-speed)/Acceleration;
                if(seconds<=until)return at+(speed+.5*Acceleration*seconds)*seconds;
                at=SecondStageAt;
                speed=SecondStage;
                seconds-=until;
            }
            double accelerating=Math.Min(seconds,(MaxSpeed-speed)/LateAcceleration);
            return at+(speed+.5*LateAcceleration*accelerating)*accelerating+MaxSpeed*(seconds-accelerating);
        }

        // Gradually introduce short sequences after the opening. Use the
        // encounter score, so a wider monitor cannot change their timing.
        static double Pressure(double at)
        {
            double score=at/UnitsPerPoint;
            if(score<700)return 0;
            if(score<3000)return .5*(score-700)/2300;
            return Math.Min(1,.5+.5*(score-3000)/9000);
        }
        double NextGap(double difficulty,double pressure,bool bird)
        {
            if(groups==1)return 1.40;
            if(groups==2)return 1.30;
            if(groups==3)return 1.25;
            if(groups<=5)return 1.18-.26*difficulty+random.NextDouble()*.18;

            double gap=1.08-.20*difficulty+random.NextDouble()*.12;
            if(bird)gap+=.12;
            else if(lastCluster)gap+=.08;
            if(pressure==0)return gap;

            // A short chain is followed by at least one normal beat.
            if(quickGaps==0 && random.NextDouble()<.24+.56*pressure)
                quickGaps=2+random.Next(1+(int)(pressure*5));
            if(quickGaps<=0)
            {
                quickGaps=0;
                return gap-pressure*(bird?.16:.03);
            }
            if(--quickGaps==0)quickGaps=-1;

            // A tap lands in 0.59 s. For a held jump the previous pair
            // already spans part of its 0.85 s arc. Down also fast-falls.
            double tight=bird ? .41+random.NextDouble()*.14 :
                (lastCluster?.67:.65)+random.NextDouble()*.10;
            return gap+(tight-gap)*Math.Min(1,pressure*1.5);
        }
        void AddGroup()
        {
            if(groups==0)
            {
                Gates.Add(new Gate { At=560,Kind=Hazard.Rock });
                groups++;
                return;
            }
            var last=Gates[Gates.Count-1];
            double difficulty=SpeedProgress(SpeedAt(last.At));
            double pressure=Pressure(last.At);
            Hazard kind;
            if(groups==1)kind=Hazard.Crate;
            else if(groups==2)kind=Hazard.Bird;
            else if(groups==3)kind=Hazard.Stump;
            else if(groups==4)kind=Hazard.Pool;
            else if(groups==5)kind=Hazard.Stump;
            else if(last.Kind!=Hazard.Bird && random.NextDouble()<.17+.06*difficulty+.17*pressure)kind=Hazard.Bird;
            else
            {
                int i=random.Next(Ground.Length);
                if(Ground[i]==last.Kind)i=(i+1+random.Next(Ground.Length-1))%Ground.Length;
                kind=Ground[i];
            }

            double gap=NextGap(difficulty,pressure,kind==Hazard.Bird || last.Kind==Hazard.Bird);
            double at=After(last.At,gap);
            Gates.Add(new Gate { At=at,Kind=kind });
            // Introduce the first pair after five singles. Keep birds and
            // pools solo and never require two long jumps back-to-back.
            bool cluster=groups==5 || (groups>5 && !lastCluster && kind!=Hazard.Bird &&
                kind!=Hazard.Pool && random.NextDouble()<.16+.12*difficulty+.25*pressure);
            if(cluster)
            {
                double span=.215+.035*random.NextDouble()+.085*pressure;
                Gates.Add(new Gate { At=After(at,span),Kind=kind==Hazard.Rock ? Hazard.Stump : Hazard.Rock });
            }
            lastCluster=cluster;
            groups++;
        }
        void FillRoute()
        {
            // Always place the entire group, including on the narrowest screen.
            while(Gates.Count==0 || Gates[Gates.Count-1].At<Distance+width)AddGroup();
        }

        void MoveDog()
        {
            if(buffer>0 && Height==0 && !Down)
            {
                Velocity=JumpSpeed; airTime=buffer=0; cut=false;
            }
            buffer=Math.Max(0,buffer-Step);
            if(Height==0 && Velocity==0)
            {
                // Hold the takeoff frame through the entire arc.
                if(!Down)WalkTime+=Step*(WalkRate+(MaxWalkRate-WalkRate)*SpeedProgress(Speed));
                return;
            }
            airTime+=Step;
            if(!cut && !Held && airTime>=.115)
            {
                Velocity=Math.Min(Velocity,300); cut=true;
            }
            if(Down)Velocity=Math.Min(Velocity,-595);
            Height+=Velocity*Step-.5*Gravity*Step*Step;
            Velocity-=Gravity*Step;
            if(Height<=0)Height=Velocity=0;
        }

        void Obstacles()
        {
            for(int i=Gates.Count-1;i>=0;i--)
            {
                var gate=Gates[i];
                double dx=gate.At-Distance;
                if(dx < -X-75) { Gates.RemoveAt(i); continue; }
                if(gate.Passed)continue;
                if(dx < -gate.HalfWidth-24) { Cleared++; gate.Passed=true; continue; }
                if(dx>gate.HalfWidth+24)continue;
                if(Height>=gate.Top || (gate.Kind==Hazard.Bird && Low))continue;
                Record=Score>Best; Best=Math.Max(Best,Score);
                Enter(RunMode.Impact);
                if(Finished!=null)Finished();
                return;
            }
        }
        internal void Tick()
        {
            if(Mode==RunMode.Off || Mode==RunMode.Paused)return;
            Age+=Step;
            if(Mode==RunMode.Opening && Age>=Intro) Enter(RunMode.Ready);
            if(Mode==RunMode.Closing && Age>=.73) Enter(RunMode.Off);
            if(Mode==RunMode.Impact && Age>=.92) Enter(RunMode.Results);
            if(Mode!=RunMode.Running)return;
            PreviousDistance=Distance; PreviousHeight=Height;
            Time+=Step;
            Distance=After(Distance,Step);
            MoveDog(); Obstacles();
            FillRoute();
        }
    }
}
