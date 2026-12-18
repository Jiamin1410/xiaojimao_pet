using System;

namespace XiaoJiMaoDesktopPet.Catch
{
    // WPF can deliver a late frame followed by a very short one. Spread that
    // variation over eight updates, leaving Race's fixed timestep untouched.
    internal sealed class FrameClock
    {
        readonly double[] deltas=new double[8];
        double last=double.NaN,stamp,total;
        int cursor;

        internal void Reset()
        {
            last=double.NaN;
            cursor=0;total=0;
        }
        internal double Sample(double now)
        {
            if(now==last)return stamp;
            double elapsed=now-last;
            if(double.IsNaN(last) || elapsed<0 || elapsed>.08)
            {
                // Preserve the real gap for RunSurface's interruption handling.
                stamp=double.IsNaN(last) || elapsed<0 ? now : stamp+elapsed;
                cursor=0;total=0;
            }
            else
            {
                double dt=Math.Min(4*Race.Step,elapsed);
                if(total==0)
                {
                    for(int i=0;i<deltas.Length;i++)deltas[i]=dt;
                    total=dt*deltas.Length;
                }
                total+=dt-deltas[cursor];
                deltas[cursor]=dt;
                cursor=(cursor+1)%deltas.Length;
                stamp+=total/deltas.Length;
            }
            last=now;
            return stamp;
        }
    }
}
