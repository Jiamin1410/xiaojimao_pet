using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet.Catch
{
    internal enum Zone { Grove, Maple, Snow, Dune, Crater }

    internal struct RouteSection
    {
        internal Zone Here,Next;
        internal double Begin,End,Seconds,StartSeconds;
        internal double Progress(double at) { return (at-Begin)/(End-Begin); }
        internal double Blend()
        {
            double t=Math.Min(1,Math.Max(0,1-(StartSeconds+World.Duration-Seconds)/World.Crossing));
            return t*t*(3-2*t);
        }
    }

    internal sealed class World
    {
        internal const int Count=5;
        internal string Name { get { return Lang.T(_Name); } }
        readonly string _Name;
        internal readonly int Gleam,Edge,Soil,Accent;
        internal readonly BitmapSource Mark;
        internal readonly Strip Far,Near;
        internal readonly int[] Fleck;
        World(Zone z,string name,int gleam,int edge,int soil,int accent)
        {
            _Name=name;Gleam=gleam;Edge=edge;Soil=soil;Accent=accent;
            Far=new Strip(Vista.Horizon(z));Near=new Strip(Vista.Foothills(z));
            Mark=Vista.Emblem(z);Fleck=Strip.Read(Vista.Mote(z));
        }
        internal static readonly World[] Maps={
            new World(Zone.Grove,"青苔森林",0xC1EF75,0x59B25A,0x997154,0x499855),
            new World(Zone.Maple,"落叶枫林",0xFFDA73,0xF59442,0xAA5843,0xD76439),
            new World(Zone.Snow,"霜雪山巅",0xF4FFFF,0x81E0FB,0x5881AF,0x428ABE),
            new World(Zone.Dune,"流金沙海",0xFFF0A0,0xF3BC59,0xB77347,0xD28636),
            new World(Zone.Crater,"熔岩火山",0xFFCC58,0xF66241,0x654663,0xC0444A)
        };

        // Keep a constant amount of playing time even at top speed. Mapping
        // distance back to the race clock also works for gates far ahead.
        internal const int Duration=60,Crossing=10;
        const double Ramp=(Race.SecondStage-Race.StartSpeed)/Race.Acceleration;
        const double Cruise=Ramp+(Race.MaxSpeed-Race.SecondStage)/Race.LateAcceleration;
        const double AtRamp=(Race.StartSpeed+Race.SecondStage)*Ramp*.5;
        const double AtCruise=AtRamp+(Race.SecondStage+Race.MaxSpeed)*(Cruise-Ramp)*.5;
        internal static double DistanceAt(double s)
        {
            if(s<=Ramp)return (Race.StartSpeed+.5*Race.Acceleration*s)*s;
            if(s>=Cruise)return AtCruise+(s-Cruise)*Race.MaxSpeed;
            double t=s-Ramp;
            return AtRamp+(Race.SecondStage+.5*Race.LateAcceleration*t)*t;
        }
        internal static double SecondsAt(double d)
        {
            if(d>=AtCruise)return Cruise+(d-AtCruise)/Race.MaxSpeed;
            double speed=Race.SpeedAt(d);
            if(d<=AtRamp)return 2*d/(Race.StartSpeed+speed);
            return Ramp+2*(d-AtRamp)/(Race.SecondStage+speed);
        }
        internal static RouteSection Locate(double distance)
        {
            double seconds=SecondsAt(distance);
            int index=(int)(seconds/Duration);
            // Round-off at an exact boundary must never select the older gate.
            if(distance>=DistanceAt((index+1)*Duration))index++;
            else if(index>0 && distance<DistanceAt(index*Duration))index--;
            double begin=index*Duration;
            return new RouteSection { Here=(Zone)(index%Count),Next=(Zone)((index+1)%Count),
                Begin=DistanceAt(begin),End=DistanceAt(begin+Duration),Seconds=seconds,StartSeconds=begin };
        }
    }


    internal sealed partial class Board
    {
        Panorama scenery;

        void RouteBadge(RunSurface v,RouteSection s)
        {
            World w=World.Maps[(int)s.Here];
            double x=v.HudLeft+79+16*ScoreDigits(v.Race.Score), y=v.HudY;
            Plate(x,y,138,45,Paper);
            Picture(w.Mark,x+24,y+6,30,30);
            Label(w.Name,x+85,y+16,16,Cocoa);
            Box(x+46,y+29,78,4,0xE8D9C3);
            Box(x+46,y+29,Math.Round(78*s.Progress(v.Scroll)),4,w.Accent);
        }

        void Road(RunSurface v)
        {
            double x=0,y=v.Floor;
            var s=World.Locate(Math.Max(0,v.Scroll-v.Race.X));
            while(x<v.Width)
            {
                double end=Math.Min(v.Width,Math.Ceiling(v.Race.X+s.End-v.Scroll));
                var map=World.Maps[(int)s.Here];
                Box(x,y,end-x,10,0x382535);
                Box(x,y+2,end-x,2,map.Gleam);
                Box(x,y+4,end-x,2,map.Edge);
                Box(x,y+6,end-x,2,map.Soil);
                x=end;
                if(x<v.Width)s=World.Locate(s.End);
            }
        }
        void Landscape(RunSurface v,double amount)
        {
            if(amount<=0)return;
            dc.PushOpacity(amount);
            if(scenery==null)scenery=new Panorama(v);
            scenery.Update(v,World.Locate(v.Scroll));
            scenery.Draw(dc,v);
            double r=amount*v.Width;
            dc.PushClip(new RectangleGeometry(new Rect(v.FlagX-r,v.Floor,2*r,10)));
            Road(v);
            dc.Pop();dc.Pop();
        }
        void UpdateWorld(RunSurface v,RunLayers layer)
        {
            var stage=World.Locate(v.Scroll);
            if(scenery==null)scenery=new Panorama(v);
            scenery.Update(v,stage);
            layer.Backdrop.Attach(scenery,v);
            bool seam=v.Scroll-v.Race.X+v.Width>=stage.End || (stage.Begin>0 && v.Scroll-v.Race.X<stage.Begin);
            if(layer.Ground.Change(seam?-1:(int)stage.Here) || seam)
                using(dc=layer.Ground.RenderOpen())Road(v);
            int step=(int)Math.Round(78*stage.Progress(v.Scroll));
            if(layer.Badge.Change((int)stage.Here*1000+step*10+ScoreDigits(v.Race.Score)))
                using(dc=layer.Badge.RenderOpen())RouteBadge(v,stage);
        }
    }
}
