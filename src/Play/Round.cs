using System;
using System.Collections.Generic;

namespace XiaoJiMaoDesktopPet.Catch
{
    internal enum Phase { Title, Opening, Waiting, Running, Paused, Returning, Results }
    internal enum Prize { Star, Rainbow, Feather, Trampoline, Heart }

    internal sealed class Pickup
    {
        internal Prize Kind;
        internal double X, Y, Life;
        internal Pickup(Prize kind, double x, double y)
        {
            Kind=kind; X=x; Y=y; Life=kind==Prize.Star ? 9 : 7;
        }
    }

    internal sealed class Pop
    {
        internal double X, Y, Age;
        internal string Text;
        internal bool Miss;
    }

    internal sealed class Bluebird
    {
        readonly double altitude, speed;
        internal readonly int Direction;
        internal double X, Y, Age, HitX, HitY;
        internal double SinceHit=-1;

        internal Bluebird(double width,int direction,double altitude,double seconds)
        {
            Direction=direction;
            X=direction>0 ? -44 : width+44;
            speed=direction*(width+88)/seconds;
            this.altitude=Y=altitude;
        }

        internal void Advance(double dt)
        {
            Age+=dt;
            X+=speed*dt;
            Y=altitude+13*Math.Sin(Age*4.5)+3*Math.Sin(Age*17);
            if(SinceHit<0) return;
            SinceHit+=dt;
            // Pull up after contact, then settle into level flight again.
            Y-=66*(1-Math.Exp(-SinceHit*7));
        }
    }

    // The playfield is the monitor's usable desktop. X,Y mark the dog's feet.
    internal sealed class Round
    {
        internal const int Duration=45, MaxHearts=2;
        internal const double Step=1.0/120, Radius=65, ContactTime=.155, HopTime=.76, Crouch=.18;
        internal double Width, Height;
        internal double Ground { get { return Height-6; } }
        internal double Surface { get { return Ground-48; } }
        internal double Center { get { return Width/2; } }
        internal double StartX { get; private set; }
        internal double Side { get { return StartX<=Center ? 1 : -1; } }
        internal double StartPad { get { return StartX+Side*(PadWidth/2+77); } }
        internal const double Unfold=.77;
        internal double Age, ReturnHeight, ReturnX, ReturnAngle, ReturnDuration, BedExtent, ShowHud, CancelAge;
        internal bool ShowResults;
        bool replay;
        internal double Angle { get; private set; }
        internal double Compression { get { return Contact<=0 ? 0 : Math.Sin(Math.PI*Contact/ContactTime); } }
        internal bool Mounting { get { return Ready>0; } }
        internal Phase Screen=Phase.Title;
        internal int Score, Best, Chain, Longest, Catches, Hearts;
        internal double X, Y, Vx, Vy, Pad, Elapsed, Wide, Slow, Double, Contact, Rest, Ready;
        internal bool NewBest;
        internal event Action Finished;
        internal readonly List<Pickup> Items=new List<Pickup>();
        internal readonly List<Pop> Pops=new List<Pop>();
        internal Bluebird Bird;
        double nextBird;
        readonly Random random;
        double gravity, nextStar, nextBonus, target, launchX, returnPad, flight, inAir;
        int bonusIndex, spin;
        bool initial;

        internal Round(Random random,double width,double height,double? startX=null)
        {
            this.random=random;
            Width=width; Height=height; StartX=startX??(Center-106);
            Home();
        }
        internal void Home()
        {
            Screen=Phase.Title; Wide=Rest=Contact=Ready=Angle=Age=0;
            BedExtent=ShowHud=0;
            Bird=null;
            X=StartX; Y=Ground; Pad=target=StartPad;
            Items.Clear(); Pops.Clear();
        }
        double NormalWidth { get { return Math.Min(265,Math.Max(198,Width*.145)); } }
        internal double PadWidth { get { return NormalWidth*(Wide>0 ? 1.4 : 1); } }
        internal int Seconds { get { return Math.Max(0,(int)Math.Ceiling(Duration-Elapsed)); } }
        internal int Multiplier { get { return Double>0 ? 2 : 1; } }
        internal void Prepare()
        {
            replay=Screen==Phase.Results;
            Home();
            Screen=Phase.Opening;
        }

        // Retract from the current pose, including a cancelled entrance or midair exit.
        internal void Return(bool results)
        {
            if(Screen==Phase.Returning || Screen==Phase.Title) return;
            ShowResults=results;
            Bird=null;
            CancelAge=Screen==Phase.Opening ? Age : -1;
            if(Screen==Phase.Opening) BedExtent=Math.Max(0,Math.Min(1,(Age-.12)/.43));
            else BedExtent=Screen==Phase.Results ? 0 : 1;
            ShowHud=(Screen==Phase.Running || Screen==Phase.Paused) ? Math.Min(1,Elapsed/.22) : 0;
            ReturnHeight=Math.Max(0,Ground-Y);
            ReturnAngle=Angle;
            ReturnX=X;
            if(ReturnHeight>0)
                StartX=Math.Max(Radius,Math.Min(Width-Radius,X+Math.Sign(Vx)*Math.Min(66,ReturnHeight*.16)));
            else StartX=X;
            ReturnDuration=ReturnHeight<1 ? 0 : Math.Sqrt(2*ReturnHeight/2800);
            Age=0;
            Screen=Phase.Returning;
        }

        void Transition()
        {
            Age+=Step;
            if(Screen==Phase.Opening && Age>=Unfold)
            {
                Age=0; Screen=Phase.Waiting;
                if(replay) Start();
            }
            else if(Screen==Phase.Returning)
            {
                double u=ReturnDuration==0 ? 1 : Math.Min(1,Age/ReturnDuration);
                X=ReturnX+(StartX-ReturnX)*u;
                Y=Ground-ReturnHeight*(1-u*u);
                Angle=ReturnAngle+(360*Math.Round(ReturnAngle/360)-ReturnAngle)*u;
                if(Age>=Math.Max(.45,ReturnDuration+.26))
                {
                    Home();
                    if(ShowResults) Screen=Phase.Results;
                }
            }
        }

        internal void Start()
        {
            Score=Chain=Longest=Catches=0;
            Elapsed=Wide=Slow=Double=Contact=Rest=Angle=0;
            NewBest=false; Hearts=MaxHearts; Pad=target=StartPad;
            Items.Clear(); Pops.Clear();
            X=StartX; Y=Ground; initial=true;
            BeginHop();
            nextStar=2.2; nextBonus=4; bonusIndex=random.Next(3);
            Bird=null; nextBird=6+random.NextDouble()*2;
            Age=0; Screen=Phase.Running;
        }

        internal void Aim(double x)
        {
            if(Screen==Phase.Running && Rest<=0 && !Mounting && Contact<=0)
                target=Math.Max(0,Math.Min(Width,x));
        }
        internal void Pause() { if(Screen==Phase.Running) Screen=Phase.Paused; }
        internal void Resume() { if(Screen==Phase.Paused) Screen=Phase.Running; }

        void BeginHop()
        {
            launchX=X;
            Vx=Vy=Angle=0;
            Ready=HopTime+Crouch;
        }

        void Hop()
        {
            Ready=Math.Max(0,Ready-Step);
            double t=Math.Max(0,1-Ready/HopTime);
            X=launchX+(Pad-launchX)*t;
            Y=Ground+(Surface-Ground)*t-4*125*t*(1-t);
            if(Ready>0) return;
            // A free landing starts each attempt. Only player catches score.
            Vx=(X>Center ? -1 : 1)*Width*.165;
            Launch();
            if(initial)
            {
                initial=false;
                Items.Add(new Pickup(Prize.Star,Width*.16,Height*.48));
                Items.Add(new Pickup(Prize.Star,Width*.60,Height*.33));
                Items.Add(new Pickup(Prize.Star,Width*.83,Height*.57));
            }
        }

        void Finish()
        {
            Return(true);
            NewBest=Score>Best;
            Best=Math.Max(Score,Best);
            if(Finished!=null) Finished();
        }

        void Burst(double x, double y, string text, bool miss)
        {
            Pops.Add(new Pop { X=x, Y=y, Text=text, Miss=miss });
        }

        void Bounce()
        {
            Catches++; Chain++; Longest=Math.Max(Chain,Longest);
            int points=(10+Math.Min(10,Chain-1)*2)*Multiplier;
            Score+=points;
            Burst(X,Surface-119,"+"+points,false);
            // An off-centre hit steers the next arc. Keep a little incoming momentum.
            double offset=(X-Pad)/(PadWidth/2);
            double speed=Width*(.18+Elapsed*.0025);
            double v=Vx*.42+offset*speed*1.9;
            Vx=(v<0 ? -1 : 1)*Math.Max(speed*.88,Math.Min(speed*1.55,Math.Abs(v)));
            Launch();
        }

        void Launch()
        {
            flight=1.70-.011*Elapsed;
            double rise=(Surface-210)*(.84+random.NextDouble()*.16);
            gravity=8*rise/(flight*flight);
            Vy=-4*rise/flight;
            Y=Surface; Contact=ContactTime;
            spin=Vx<0 ? -1 : 1; Angle=inAir=0;
        }

        void Miss()
        {
            Y=Ground; Rest=.62; Hearts--; Chain=0; Angle=0;
            returnPad=Pad;
            target=X+(X<Center ? 1 : -1)*(PadWidth/2+80);
            target=ClampPad(target);
            Burst(X,Ground-116,Lang.T("漏接了"),true);
        }

        void Collect(Pickup p)
        {
            string message;
            switch(p.Kind)
            {
                case Prize.Rainbow: Double=6; message=Lang.T("双倍得分"); break;
                case Prize.Feather: Slow=5; message=Lang.T("轻飘飘"); break;
                case Prize.Trampoline: Wide=7; message=Lang.T("蹦床加宽"); break;
                case Prize.Heart:
                    if(Hearts<MaxHearts) { Hearts++; message=Lang.T("爱心 +1"); break; }
                    goto default;
                default: int points=25*Multiplier; Score+=points; message="+"+points; break;
            }
            Burst(p.X,p.Y,message,false);
        }

        void Place(Prize kind)
        {
            for(int attempt=0;attempt<20;attempt++)
            {
                double x=70+random.NextDouble()*(Width-140), y=185+random.NextDouble()*(Surface-360);
                if(Math.Abs(x-X)<105 && Math.Abs(y-Y+49)<105) continue;
                if(Items.Exists(p=>Math.Abs(x-p.X)<105 && Math.Abs(y-p.Y)<85)) continue;
                Items.Add(new Pickup(kind,x,y));
                break;
            }
        }

        void TickItems(double dt)
        {
            if(Elapsed>=nextStar)
            {
                int count=0;
                foreach(var item in Items) if(item.Kind==Prize.Star) count++;
                if(count<3) Place(Prize.Star);
                nextStar=Elapsed+1.9;
            }
            if(Elapsed>=nextBonus)
            {
                Prize kind=(Prize)(1+bonusIndex++%3);
                if(Hearts==1) kind=Prize.Heart;
                Place(kind); nextBonus=Elapsed+7.4;
            }
            for(int i=Items.Count-1;i>=0;i--)
            {
                Pickup p=Items[i]; p.Life-=dt;
                double dx=X-p.X,dy=Y-49-p.Y;
                if(Rest<=0 && !Mounting && dx*dx+dy*dy<62*62) Collect(p);
                else if(p.Life>0) continue;
                Items.RemoveAt(i);
            }
        }

        void TickBird()
        {
            if(Bird==null && Elapsed>=nextBird && Elapsed<Duration-4 &&
               Rest<=0 && !Mounting && Hearts>0)
            {
                Bird=new Bluebird(Width,random.Next(2)==0 ? 1 : -1,
                    Height*(.30+.15*random.NextDouble()),3.1+.85*random.NextDouble());
                nextBird=Elapsed+9.5+random.NextDouble()*2.5;
            }
            if(Bird==null) return;
            Bird.Advance(Step);
            if(Bird.X < -44 || Bird.X > Width+44) Bird=null;
        }

        void Deflect()
        {
            if(Bird==null || Bird.SinceHit>=0) return;
            double dx=(X-Bird.X)/68, dy=(Y-49-Bird.Y)/58;
            if(dx*dx+dy*dy>1) return;
            // A hit can occur on the landing tick or just below a missed pad.
            // Keep the impulse bounded and pointing along the bird's flight.
            double left=Math.Max(Step,flight-inAir);
            double kick=Math.Min(Width*.34,NormalWidth/left);
            Vx=Math.Max(-Width*.52,Math.Min(Width*.52,Vx+Bird.Direction*kick));
            Bird.SinceHit=0;
            Bird.HitX=Bird.X+(X-Bird.X)*.36;
            Bird.HitY=Bird.Y+(Y-49-Bird.Y)*.36;
        }

        double ClampPad(double x) { return Math.Max(PadWidth/2,Math.Min(Width-PadWidth/2,x)); }
        internal void Tick(int keyboard)
        {
            if(Screen==Phase.Opening || Screen==Phase.Waiting || Screen==Phase.Returning || Screen==Phase.Results)
            {
                Transition(); return;
            }
            if(Screen!=Phase.Running) return;
            if(initial) { Hop(); return; }
            double dt=Step;
            Elapsed+=dt;
            if(Elapsed>=Duration-1e-8) { Elapsed=Duration; Finish(); return; }
            Wide=Math.Max(0,Wide-dt); Slow=Math.Max(0,Slow-dt); Double=Math.Max(0,Double-dt);
            for(int i=Pops.Count-1;i>=0;i--)
                if((Pops[i].Age+=dt)>.72) Pops.RemoveAt(i);
            TickItems(dt);
            TickBird();
            if(Rest>0)
            {
                Rest=Math.Max(0,Rest-dt);
                double t=Rest/.62;
                if(Hearts>0) Pad=target+(returnPad-target)*t*t*(3-2*t);
                if(Rest==0) { if(Hearts==0) Finish(); else BeginHop(); }
                return;
            }
            if(Mounting) { Hop(); return; }
            if(Contact>0) { Contact=Math.Max(0,Contact-dt); return; }
            if(keyboard!=0) target=Pad+keyboard*Width*.96*dt;
            Pad=ClampPad(target);

            // Slow time only for the airborne motion, preserving the bounce height.
            dt*=Slow>0 ? .72 : 1;
            inAir+=dt;
            // The dog's spin follows flight time, including feather slow motion.
            // A wall reflection changes travel without reversing the somersault.
            Angle=spin*360*Math.Min(1,inAir/flight);
            double previous=Y;
            X+=Vx*dt; Y+=Vy*dt+gravity*dt*dt*.5; Vy+=gravity*dt;
            if(X<Radius || X>Width-Radius)
            {
                X=X<Radius ? 2*Radius-X : 2*(Width-Radius)-X;
                Vx=-Vx;
            }
            Deflect();
            if(previous<Surface && Y>=Surface && Math.Abs(X-Pad)<=PadWidth/2+13)
                Bounce();
            else if(Y>=Ground) Miss();
        }
    }
}
