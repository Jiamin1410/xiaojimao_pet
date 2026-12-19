using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet.Catch
{
    internal static class CatchTests
    {
        static void CheckTransparency(Board board,string name)
        {
            board.InvalidateVisual();
            board.Measure(new Size((int)board.Width,(int)board.Height));
            board.Arrange(new Rect(0,0,(int)board.Width,(int)board.Height));
            board.UpdateLayout();
            var image=new RenderTargetBitmap((int)board.Width,(int)board.Height,96,96,PixelFormats.Pbgra32);
            image.Render(board);
            var alpha=new byte[4];
            image.CopyPixels(new Int32Rect(1,1,1,1),alpha,4,0);
            Tests.Check(alpha[3]==0,name+" transparent corner");
            image.CopyPixels(new Int32Rect(115,290,1,1),alpha,4,0);
            Tests.Check(alpha[3]==0,name+" transparent desktop");
        }
        static void Simulate(Round round,int frames,bool follow)
        {
            for(int i=0;i<frames;i++)
            {
                round.Aim(follow ? round.X : round.X<round.Center ? round.Width : 0);
                round.Tick(0);
            }
        }
        static void PickupTest(Round r,Prize kind)
        {
            r.Items.Clear();
            r.Items.Add(new Pickup(kind,r.X,r.Y-49));
            r.Tick(0);
            Tests.Check(r.Items.Count==0,"pickup removed");
        }
        static void BirdChecks()
        {
            var g=new Round(new Random(368),960,640);
            g.Start(); Simulate(g,200,true);
            Tests.Check(g.Bird==null && g.Hearts==2,"clear opening");
            var bird=new Bluebird(g.Width,1,g.Y-49,3.5);
            g.Bird=bird; bird.X=g.X-53;
            g.Pause(); g.Tick(0);
            Tests.Check(bird.Age==0 && bird.SinceHit<0,"pause freezes the bird");
            double before=g.Vx;
            g.Resume(); g.Tick(0);
            Tests.Check(bird.Age==Round.Step && bird.SinceHit==0 && g.Vx>before && g.Hearts==2 && g.Chain==0,
                "entry tick triggers a bump");
            double after=g.Vx;
            Simulate(g,8,true);
            Tests.Check(g.Vx==after && bird.SinceHit>0,"no consecutive impulses");
            g.Start();
            Tests.Check(g.Bird==null,"clear flyby on restart");
            Simulate(g,302,true);
            g.Bird=bird=new Bluebird(g.Width,-1,g.Y-49,3.2);
            bird.X=g.X; bird.Age=.55;
            before=g.Vx;
            g.Tick(0);
            Tests.Check(g.Vy>0 && g.Vx<before && bird.SinceHit==0,"bump during final descent");
            after=g.Vx;
            Simulate(g,5,true);
            Tests.Check(g.Vx==after && bird.SinceHit>0,"one impulse while overlapping on descent");
            g.Start(); Simulate(g,337,false);
            Tests.Check(g.Y>g.Surface && g.Y<g.Ground,"still airborne below a missed pad");
            g.Bird=bird=new Bluebird(g.Width,1,g.Y-49,3.2);
            bird.X=g.X;
            before=g.Vx;
            g.Tick(0);
            Tests.Check(bird.SinceHit==0 && g.Vx>before && g.Vx<=g.Width*.52,"late impulse stays bounded and correctly directed");
            g.Return(false); Tests.Check(g.Bird==null,"clear flyby on exit");
            g.Start(); Simulate(g,2600,false);
            Tests.Check(g.Hearts==0 && g.Screen==Phase.Results,"two misses end game");
        }

        internal static void Run(AssetManager assets)
        {
            var game=new Round(new Random(51),1280,720);
            var board=new Board(assets,game);
            board.Advance(1.36); CheckTransparency(board,"title");
            Tests.Check(VisualTreeHelper.HitTest(board,new Point(110,85))==null,"no hit on blank area");
            Tests.Check(board.OverControl(new Point(board.BarX-49,board.GridTop+25)) && VisualTreeHelper.HitTest(board,new Point(board.BarX-49,board.GridTop+25))!=null,"start on desktop");
            double startX=game.StartX;
            board.BarOffset=new Vector(-startX,0);
            Tests.Check(board.BarX==Combined.ShortcutBar.Width*.5+4,"grid clears left edge");
            board.BarOffset=new Vector(game.Width-startX,0);
            Tests.Check(board.BarX==game.Width-Combined.ShortcutBar.Width*.5-4,"grid clears right edge");
            board.BarOffset=new Vector();
            double offset=Combined.ShortcutBar.Step*.5;
            var play=new Point(board.BarX+offset,board.GridTop+25);
            bool travel=false;
            board.TravelRequested+=delegate {travel=true;};
            board.Press(new Point(board.BarX-offset,board.BarY+22));
            Tests.Check(travel && !board.Games.Open,"suitcase opens travel, not the picker");
            Tests.Check(!board.OverControl(new Point(board.BarX,board.BarY+22)),"gap separates travel and status");
            board.Press(play);
            Tests.Check(board.Games.Open && game.Screen==Phase.Title && board.Animating,"play opens picker");
            board.Advance(.15); board.Press(play);
            Tests.Check(game.Screen==Phase.Title && !board.Games.Ready,"double click cannot skip picker");
            double step=board.Games.Progress;
            board.KeyPress(System.Windows.Input.Key.Escape);
            Tests.Check(step==board.Games.Progress,"reverse from current frame");
            board.Advance(.35);
            Tests.Check(!board.Games.Visible && game.Screen==Phase.Title,"reverse to idle");
            board.Press(play);
            board.Advance(.24); CheckTransparency(board,"morph");
            board.Advance(.22); CheckTransparency(board,"choice");
            Tests.Check(board.Games.Count==1 && board.Games.Ready,"only playable games");
            board.Press(new Point(board.BarX-106,board.BarY+21));
            board.Advance(.45);
            Tests.Check(!board.Games.Visible && game.Elapsed==0,"back button");
            board.Press(play); board.Advance(.50);
            board.Press(new Point(board.BarX+106,board.BarY+21));
            Tests.Check(game.Screen==Phase.Opening,"start selected game");
            CheckTransparency(board,"lift");
            Simulate(game,42,false); CheckTransparency(board,"opening");
            Simulate(game,130,false); CheckTransparency(board,"waiting");
            Tests.Check(game.Screen==Phase.Waiting && game.Elapsed==0 && game.Y==game.Ground,"idle preparation");
            board.Press(new Point(game.X,game.Ground-63));
            Simulate(game,60,false);
            Tests.Check(game.Screen==Phase.Title && game.StartX==startX,"cancel preparation");
            board.Press(play); board.Advance(.45); board.Press(new Point(board.BarX,board.BarY+21)); Simulate(game,98,false);
            board.Press(new Point(game.Pad,game.Surface));
            Tests.Check(game.Screen==Phase.Running,"start by clicking trampoline");
            Tests.Check(game.Y==game.Ground && game.X<game.Pad-game.PadWidth/2,"starting on ground");
            Simulate(game,67,false);
            Tests.Check(game.Y<game.Surface && game.Elapsed==0 && game.Score==0 && game.Angle==0,"jump on");
            CheckTransparency(board,"hop");
            Simulate(game,46,false);
            Tests.Check(game.Contact>0 && game.Elapsed==0 && game.X==game.Pad && game.Y==game.Surface,"automatic landing");
            Simulate(game,9,false);
            Tests.Check(game.Compression>.95 && game.Catches==0 && game.Hearts==2,"net depression and two hearts");
            CheckTransparency(board,"land");
            Simulate(game,61,true);
            Tests.Check(Math.Abs(game.Angle+90)<2,"quarter turn");
            CheckTransparency(board,"playing");
            Simulate(game,51,true);
            Tests.Check(Math.Abs(game.Angle+180)<2 && game.Score==0,"half turn at apex");
            Simulate(game,101,true);
            Tests.Check(Math.Abs(game.Angle)>355 && game.Catches==0,"upright before landing");
            Simulate(game,3,true); Tests.Check(game.Angle==0 && game.Catches==1,"first catch");
            Simulate(game,520,true); board.Advance(6);
            Tests.Check(game.Chain>=3 && game.Score>0,"catch and score");
            board.Activate(Button.Pause);
            double elapsed=game.Elapsed;
            Simulate(game,140,false);
            Tests.Check(game.Elapsed==elapsed && game.Screen==Phase.Paused,"pause");
            CheckTransparency(board,"paused"); board.Activate(Button.Resume);
            Simulate(game,5400,true);
            Tests.Check(game.Hearts==2 && game.Elapsed==45 && game.Screen==Phase.Results && game.NewBest,"time limit");
            CheckTransparency(board,"results");
            int best=game.Best; board.Activate(Button.Play); Simulate(game,96,false);
            Tests.Check(game.Elapsed==0 && game.Score==0 && game.Pops.Count==0,"restart");
            Simulate(game,2000,false);
            Tests.Check(game.Hearts==0 && game.Chain==0 && game.Screen==Phase.Results && game.Best==best,"miss and best");
            board.Activate(Button.Start);
            Simulate(game,135,true);
            game.Aim(754); game.Tick(0);
            Tests.Check(game.Pad==754,"mouse tracking");
            game.Aim(-35); game.Tick(0);
            Tests.Check(game.Pad==game.PadWidth/2,"left boundary");
            game.Aim(1990); game.Tick(0);
            Tests.Check(game.Pad==game.Width-game.PadWidth/2,"right boundary");
            bool closed=false;
            board.ExitRequested+=delegate { closed=true; };
            board.KeyPress(System.Windows.Input.Key.Escape);
            Tests.Check(!closed && game.Screen==Phase.Returning,"escape to pet");
            Simulate(game,160,true);
            Tests.Check(game.Screen==Phase.Title && game.Items.Count==0 && game.Y==game.Ground,"land and return");
            board.KeyPress(System.Windows.Input.Key.Escape);
            Tests.Check(closed,"escape from idle");
            int another=0;
            board.Games.Register("测试项目",Art.Items[0],delegate { another++; });
            board.Activate(Button.Play); board.Advance(.45);
            board.Press(new Point(board.BarX+72,board.BarY+21));
            Tests.Check(board.Games.Selected.Name=="测试项目" && board.Games.Slide==1,"second game and slide");
            board.Advance(.3); CheckTransparency(board,"two-games");
            board.KeyPress(System.Windows.Input.Key.Left); board.Advance(.3);
            Tests.Check(board.Games.Selected.Name=="接住小鸡毛","previous game");
            board.KeyPress(System.Windows.Input.Key.Left); board.Advance(.3);
            board.KeyPress(System.Windows.Input.Key.Enter);
            Tests.Check(another==1 && !board.Games.Visible && game.Screen==Phase.Title,"wrap and dispatch");
            BirdChecks();
            game.Start();
            Simulate(game,140,true); game.Hearts=1;
            PickupTest(game,Prize.Heart); Tests.Check(game.Hearts==2,"heart");
            PickupTest(game,Prize.Heart); Tests.Check(game.Hearts==2 && game.Score==25,"max health");
            PickupTest(game,Prize.Rainbow); PickupTest(game,Prize.Star);
            Tests.Check(game.Score==75,"double");
            PickupTest(game,Prize.Trampoline); Tests.Check(game.PadWidth>198,"wide");
            PickupTest(game,Prize.Feather); Tests.Check(game.Slow>4,"slow");
            game.X=450; game.Y=game.Surface-1; game.Vy=500; game.Aim(520);
            game.Tick(0); Tests.Check(game.Chain==1 && game.Vx<0 && game.Vy<0,"steer left");
            game.Contact=0; game.Y=game.Surface-1; game.Vy=500; game.Aim(380);
            game.Tick(0); Tests.Check(game.Chain==2 && game.Vx>0 && game.Vy<0,"steer right");
            game.Contact=0; game.Y=game.Surface+5; game.Vy=500;
            game.Tick(0); Tests.Check(game.Chain==2 && game.Vy>0,"no catch below pad");
            Simulate(game,35,false);
            Tests.Check(game.Hearts==1 && game.Chain==0 && game.Longest==2,"miss breaks chain");
            Simulate(game,59,true);
            Tests.Check(game.Mounting && game.Y==game.Ground && game.Angle==0,"miss relaunch from ground");
            Simulate(game,800,true);
            Tests.Check(game.Wide==0 && game.Slow==0 && game.Double==0,"bonuses expire");
            game.Start(); Simulate(game,136,true);
            for(int i=0;i<100;i++) game.Tick(-1);
            Tests.Check(game.Pad==game.PadWidth/2,"keyboard left");
            game.Start(); Simulate(game,136,true);
            for(int i=0;i<110;i++) game.Tick(1);
            Tests.Check(game.Pad==game.Width-game.PadWidth/2,"keyboard right");
            int passes=0,hits=0,withHits=0;
            for(int seed=0;seed<50;seed++)
            {
                var g=new Round(new Random(seed),960+seed*34,640+seed*11);
                g.Start();
                int passed=0,bumped=0;
                for(int frame=0;frame<45*120+113+130;frame++)
                {
                    var last=g.Bird;
                    bool touched=last!=null && last.SinceHit>=0;
                    double x=g.X,vx=g.Vx;
                    g.Aim(g.X);
                    g.Tick(0);
                    if(g.Bird==null) continue;
                    if(last!=g.Bird) passed++;
                    if(!touched && g.Bird.SinceHit>=0)
                    {
                        bumped++;
                        // Wall reflection precedes the bird impulse on the same tick.
                        double nextX=x+vx*Round.Step*(g.Slow>0 ? .72 : 1);
                        if(nextX<Round.Radius || nextX>g.Width-Round.Radius) vx=-vx;
                        Tests.Check(g.Hearts==2 && (g.Vx-vx)*g.Bird.Direction>0,"contact pushes horizontally, seed "+seed);
                    }
                }
                Tests.Check(passed>=3 && passed<=4 && bumped<=passed,"occasional birds");
                passes+=passed; hits+=bumped;
                if(bumped>0) withHits++;
                Tests.Check(g.Screen==Phase.Results && g.StartPad>g.PadWidth/2 && g.StartPad<g.Width-g.PadWidth/2,"settled "+seed);
                Tests.Check(g.Hearts==2 && g.Catches>=23 && g.Catches<=32 && g.Score==g.Best,"full round "+seed);
            }
            Console.WriteLine("50 rounds: passes="+passes+", bumps="+hits+", rounds with bumps="+withHits);
        }
    }
}
