using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet
{
    internal enum Phase { Idle, Drag, Return, Refused, Eat }

    // Local stage coordinates. All animation times are in seconds.
    internal sealed partial class MealMotion
    {
        internal const int Width=360,Height=324;
        internal const double Scale=1.5;
        internal static readonly Point Origin=new Point(72,68), Mouth=new Point(168,166);
        internal static readonly Rect Target=new Rect(92,82,176,183);
        internal readonly BitmapSource[] Icons=new BitmapSource[FoodCatalog.Count+21];
        readonly AssetManager assets;
        internal int Food=5;
        internal Phase State {get;private set;}
        internal Point Position {get;private set;}
        internal bool Near {get;private set;}
        internal double Time {get;private set;}
        internal bool Drink {get {return Food==4 || Food==9 || Food==FoodCatalog.Count+12;}}
        internal string Follow {get;private set;}
        internal bool ShowFood {get {return State!=Phase.Idle && (State!=Phase.Eat || Time<LastBite) && (State!=Phase.Refused || Time<.93);}}
        internal bool Eating {get {return State==Phase.Eat;}}
        internal const double Approach=.28, FirstBite=Approach+.26, LastBite=Approach+.60;
        internal double FollowAt {get {return Approach+assets["Feed"].Duration;}}
        internal double Duration
        {
            get
            {
                if(State==Phase.Return) return .32;
                if(State==Phase.Refused) return Follow==null?1.4:assets["Pout"].Duration;
                if(Eating) return FollowAt+(Follow==null?.52:assets[Follow].Duration);
                return double.PositiveInfinity;
            }
        }
        Point start,home;
        double attention;

        internal MealMotion(AssetManager source,BitmapSource atlas)
        {
            assets=source;
            if(source.Cell!=144 || source.Anchor!=new Point(72,130) || atlas.PixelWidth!=192 || atlas.PixelHeight!=144)
                throw new InvalidOperationException(Lang.T("请检查站立模板和食物图集。"));
            for(int i=0;i<Icons.Length;i++)
            {
                Icons[i]=i<FoodCatalog.Count?FoodBook.FoodIcon(atlas,i):
                    new Kitchen.Sprite().Draw(i-FoodCatalog.Count);
            }
        }

        internal static double Unit(double x) {return Math.Max(0,Math.Min(1,x));}
        static double Ease(double x) {x=Unit(x);return x*x*(3-2*x);}
        internal static Point Arc(Point a,Point b,double u,double rise)
        {
            u=Ease(u);
            return a+(b-a)*u-new Vector(0,4*u*(1-u)*rise);
        }
        internal void BeginDelivery(int id,Point source)
        {
            Food=id; home=Position=source;
            State=Phase.Drag; Time=attention=0; Near=false;
            Follow=null;
        }
        internal void Move(Point cursor)
        {
            if(State!=Phase.Drag) return;
            Near=Target.Contains(cursor);
            // Ease the icon towards the muzzle without separating it from the pointer.
            double edge=Math.Min(Math.Min(cursor.X-Target.Left,Target.Right-cursor.X),
                Math.Min(cursor.Y-Target.Top,Target.Bottom-cursor.Y));
            double guide=Ease((edge+30)/45);
            Position=cursor+new Vector(0,Math.Min(42,Math.Max(12,195-cursor.Y))*guide);
        }
        internal void Cancel()
        {
            if(State!=Phase.Drag) return;
            start=Position; Time=0; Near=false; State=Phase.Return;
        }
        internal void Resolve(bool refused,string reaction)
        {
            if(State!=Phase.Drag) return;
            start=Position; Time=0; Near=false; Follow=reaction;
            State=refused?Phase.Refused:Phase.Eat;
        }
        internal void Stop() { State=Phase.Idle; Time=attention=0; Near=false; }
        internal bool Attentive {get {return attention>0;}}
        internal void Advance(double seconds)
        {
            Time+=seconds;
            if(State==Phase.Drag) attention=Math.Max(0,Math.Min(.47,attention+seconds*(Near?1:-1.5)));
            if(Time>=Duration) { Stop(); return; }
            if(State==Phase.Return) Position=Arc(start,home,Time/Duration,16);
            if(State==Phase.Refused)
            {
                var wait=new Point(128,208);
                Position=Time<.38?Arc(start,wait,Time/.38,4):Arc(wait,home,(Time-.48)/.45,30);
            }
            if(Eating)
            {
                Point landing=Drink?new Point(149,191):new Point(168,194);
                Position=Arc(start,landing,Time/Approach,9);
                if(Time>=Approach)
                {
                    double t=Time-Approach;
                    double lift=t<.26?Ease(t/.26):t<.4?1-Ease((t-.26)/.14):Ease((t-.4)/.2);
                    if(Drink) Position+=new Vector(3,-6)*lift;
                    else Position+=new Vector(0,-6*lift-(t>=.26?10:0));
                }
            }
        }
        BitmapSource Frame(string name,double t)
        {
            var clip=assets[name];
            return clip.Frames[clip.FrameIndex(Math.Max(0,t))];
        }
        internal BitmapSource Pose
        {
            get
            {
                if(State==Phase.Drag) return Frame("Expect",attention);
                if(State==Phase.Return) return Frame("Expect",attention*(1-Time/Duration));
                if(State==Phase.Refused && Follow=="Pout") return Frame("Pout",Time);
                if(State==Phase.Refused) return Time<.18?Frame("Blink",Time):Frame("Idle",0);
                if(Eating)
                {
                    if(Time<Approach) return Frame("Expect",attention*(1-Time/Approach));
                    if(Time<FollowAt || Follow==null) return Frame("Feed",Time-Approach);
                    return Frame(Follow,Time-FollowAt);
                }
                double idle=Time%4.4;
                return idle>2.8 && idle<2.98?Frame("Blink",idle-2.8):Frame("Idle",Time%assets["Idle"].Duration);
            }
        }

        // The pet is always an unchanged atlas frame. Only the food layer has a bite mask.
        static readonly Geometry bite=Geometry.Parse("M0,5 L10,5 10,12 15,12 15,17 21,17 21,20 29,20 29,17 35,17 35,12 40,12 40,5 48,5 48,48 0,48 Z");
        internal void DrawFood(DrawingContext dc,double pickup=58,double slot=48)
        {
            if(!ShowFood) return;
            double size=pickup;
            if(State==Phase.Return) size-=(pickup-slot)*Unit(Time/Duration);
            if(State==Phase.Refused) size=pickup+(58-pickup)*Unit(Time/.38)+(slot-58)*Unit((Time-.48)/.45);
            if(Eating) size-=(pickup-52)*Unit(Time/Approach);
            dc.PushTransform(new TranslateTransform(Math.Round(Position.X),Math.Round(Position.Y)));
            if(Eating && Drink)
            {
                double sip=Unit((Time-Approach)/.24);
                dc.PushTransform(new RotateTransform(40*sip));
            }
            dc.PushTransform(new ScaleTransform(size/48,size/48));
            dc.PushTransform(new TranslateTransform(-24,-24));
            bool bitten=Eating && !Drink && Time>=FirstBite;
            if(bitten) dc.PushClip(bite);
            dc.DrawImage(Icons[Food],new Rect(0,0,48,48));
            if(bitten) dc.Pop();
            dc.Pop();dc.Pop();
            if(Eating && Drink) dc.Pop();
            dc.Pop();
        }
    }
}
