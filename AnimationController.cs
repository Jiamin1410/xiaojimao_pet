using System;
using System.Windows.Media.Imaging;
namespace XiaoJiMaoDesktopPet
{
    internal sealed class AnimationController
    {
        private readonly AssetManager assets;
        private readonly Random random;
        private AnimationClip clip;
        private double elapsed;
        private double blinkTime;
        private double nextBlink;
        private Action completed;
        private bool finished;
        public int Priority { get; private set; }
        public string Name { get { return clip.Name; } }
        public bool Finished { get { return finished; } }
        public bool Looping { get { return clip.Loop; } }
        public bool BlinkDue { get { return Name=="Idle"&&assets.BlinkOverlays!=null&&(blinkTime>=0||nextBlink<=0.07); } }
        public BitmapSource Frame { get { return clip.Frames[clip.FrameIndex(elapsed)]; } }
        public BitmapSource Eyes { get { return blinkTime>=0?assets.BlinkOverlays[assets["Blink"].FrameIndex(blinkTime)]:null; } }
        public bool ShouldMirror(bool facingLeft) { return !facingLeft&&clip.MirrorRight; }
        public AnimationController(AssetManager assets, Random random=null)
        {
            this.assets=assets;
            this.random=random??new Random();
            Play("Idle",0,null,true);
        }
        public bool Play(string name,int priority,Action onComplete,bool force)
        {
            if(!force && !finished && priority<Priority) return false;
            if(!force && clip!=null && clip.Name==name && !finished) return true;
            clip=assets[name]; Priority=Math.Max(priority,clip.Priority); elapsed=0; finished=false; completed=onComplete;
            blinkTime=-1;
            if(name=="Idle"&&assets.BlinkOverlays!=null) nextBlink=RandomBlinkDelay();
            return true;
        }
        public void Update(double dt)
        {
            if(finished) return;
            dt=Math.Max(0,dt);
            if(Name=="Idle"&&assets.BlinkOverlays!=null) UpdateBlink(dt);
            elapsed+=dt; double duration=clip.Duration;
            if(elapsed<duration) return;
            if(clip.Loop) { elapsed%=duration; return; }
            elapsed=duration; finished=true;
            Action callback=completed; completed=null; if(callback!=null) callback();
        }

        private double RandomBlinkDelay() { return 2.1+3.7*random.NextDouble(); }

        private void UpdateBlink(double dt)
        {
            if(blinkTime>=0) blinkTime+=dt;
            else
            {
                nextBlink-=dt;
                if(nextBlink<=0) blinkTime=-nextBlink;
            }
            if(blinkTime>=assets["Blink"].Duration)
            {
                blinkTime=-1;
                nextBlink=RandomBlinkDelay();
            }
        }
    }
}
