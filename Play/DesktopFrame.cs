using System;
using System.Windows;
using System.Windows.Input;
using Forms = System.Windows.Forms;

namespace XiaoJiMaoDesktopPet.Catch
{
    internal sealed partial class Board
    {
        const double MaxGameFrame=4*Round.Step;
        double last=double.NaN, remaining, previousMouse=double.NaN;
        Point previousFeet;
        double previousAngle;
        bool interpolate;

        internal void ResetClock()
        {
            last=double.NaN;
            previousMouse=double.NaN;
            if(game.Screen!=Phase.Running && game.Screen!=Phase.Paused)
            {
                remaining=0;
                interpolate=false;
            }
        }

        // Only the drawing samples between ticks. Collisions and score always
        // use the fixed 120 Hz simulation, including on high refresh displays.
        internal Point DisplayFeet
        {
            get
            {
                var current=new Point(game.X,game.Y);
                return interpolate ? previousFeet+(current-previousFeet)*(remaining/Round.Step) : current;
            }
        }
        double DisplayAngle
        {
            get { return interpolate ? previousAngle+(game.Angle-previousAngle)*(remaining/Round.Step) : game.Angle; }
        }

        // Transparent desktop pixels pass input through. Sample the pointer in the
        // board's own coordinates so the trampoline also works over other windows.
        internal void RenderFrame(double now)
        {
            if(game.Screen==Phase.Paused || (game.Screen==Phase.Results && game.Age>.3)) return;
            if(double.IsNaN(last) || now<last) { last=now; return; }
            if(now==last) return;
            double dt=now-last;
            if(game.Screen==Phase.Title && !Animating && dt<1.0/22) return;
            last=now;
            // Drop excess time after a stall. Never fast-forward through a
            // landing or run down the timer while the player cannot react.
            dt=Math.Min(game.Screen==Phase.Running ? MaxGameFrame : .15,dt);
            int direction=0;
            if(IsVisible && (game.Screen==Phase.Running || game.Screen==Phase.Title))
            {
                var raw=Forms.Cursor.Position;
                Point cursor=PointFromScreen(new Point(raw.X,raw.Y));
                if(game.Screen==Phase.Title) Track(cursor);
                else
                {
                    if(Keyboard.IsKeyDown(Key.Left)||Keyboard.IsKeyDown(Key.A)) direction--;
                    if(Keyboard.IsKeyDown(Key.Right)||Keyboard.IsKeyDown(Key.D)) direction++;
                    if(!game.Mounting && game.Contact<=0 && game.Rest<=0 && !OverControl(cursor))
                    {
                        if(cursor.X!=previousMouse) game.Aim(cursor.X);
                        previousMouse=cursor.X;
                    }
                }
            }
            remaining+=dt;
            while(remaining+1e-10>=Round.Step)
            {
                previousFeet=new Point(game.X,game.Y);
                previousAngle=game.Angle;
                game.Tick(direction);
                interpolate=game.Screen==Phase.Running && game.Rest<=0 && game.Contact<=0;
                remaining=Math.Max(0,remaining-Round.Step);
            }
            Advance(dt);
        }
    }
}
