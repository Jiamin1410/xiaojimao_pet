using System;
using System.Collections.Generic;
namespace XiaoJiMaoDesktopPet
{
    internal enum PetMode { Idle, StartingWalk, Walking, Stopping, Returning, Sitting, Sleeping, Waking, Interacting, BeingDragged, Falling }
    internal sealed class PetBehaviorController
    {
        private const double HungerNoticeInterval = 120;
        private readonly Random random;
        private readonly PetAttributes attributes;
        private readonly Dictionary<string,double> cooldown=new Dictionary<string,double>();
        private double clock,decisionIn=2,remaining,inactivity,decisionTick;
        private double nextHungerNotice;
        private double desiredVelocity;
        private double walkDuration,walkSpeed;
        private double? callTarget;
        internal bool IsCalling {get{return callTarget.HasValue;}}
        private string queuedAction;
        private string mealReaction;
        private double queuedDuration;
        public PetMode State {get;private set;}
        public double Velocity {get;private set;}
        public bool FacingLeft {get;private set;}
        public string Animation {get;private set;}
        public bool Locomotion {get{return State==PetMode.StartingWalk||State==PetMode.Walking||State==PetMode.Stopping;}}
        public bool IsAsleep {get{return State==PetMode.Sleeping;}}
        public event Action<string,int,bool> AnimationRequested;
        public Func<string,double> AnimationDuration {get;set;}
        public PetBehaviorController(PetAttributes attributes,int seed)
        {this.attributes=attributes;random=new Random(seed);State=PetMode.Idle;Animation="Idle";FacingLeft=true;}
        private Personality Profile {get{return attributes.Personality;}}
        private bool peeked,approach;
        private double lastDrag=-20, inviteUntil, followAfter=300;
        private bool followup;
        public Invitation Request {get;private set;}
        public event Action<string> Speech;
        private void Say(string text) { if(Speech!=null) Speech(text); }

        public void CancelRequest()
        {
            Request=Invitation.None;
            followup=false;
            if(approach)
            {
                approach=false;
                if(Locomotion) StopWalking();
            }
        }

        private void ShowRequest()
        {
            inviteUntil=clock+16;
            followup=true;
            if(Request==Invitation.Play)
            {
                Enter(PetMode.Interacting,"Jump",0,20);
                Say(Profile.FavouriteHour==DateTime.Now.Hour?Lang.T("到我们一起玩的时间啦！"):Lang.T("一起玩嘛！点点我～"));
            }
            else if(Request==Invitation.Snack)
            {
                Enter(PetMode.Interacting,"Expect",0,20);
                int snack=attributes.Food.RequestedSnack();
                Say(snack==0?Lang.T("想吃一小口……真的只吃一口！"):Lang.T("想吃一口")+FoodCatalog.Names[snack]+Lang.T("，可以吗？"));
            }
            else
            {
                Enter(PetMode.Interacting,"Wave",0,20);
                Say(Lang.T("忙完了吗？摸摸我好不好～"));
            }
        }

        internal void Ask(Invitation kind)
        {
            if(kind==Invitation.None || Profile.Quiet || attributes.Trip.Away || attributes.Trip.HasGift ||
               State!=PetMode.Idle) return;
            Request=kind;
            ShowRequest();
        }

        // Cursor coordinates are in work-area DIPs relative to the pet's centre.
        // Stop short of the pointer and never use the user's unlocked call command.
        private bool Approach(double offset,double x,double minX,double maxX)
        {
            if(!attributes.Roaming || attributes.IsTired || Math.Abs(offset)<145) return false;
            bool left=offset<0;
            double gap=Math.Min(Math.Abs(offset)-118,left?x-minX:maxX-x);
            if(gap<14) return false;
            approach=true;
            StartWalk(left,Math.Min(5,(gap-3)/16),16);
            return true;
        }

        public void Consider(DateTime utc,bool night,bool busy,double still,double offset,double x,double minX,double maxX)
        {
            if(Profile.Quiet || attributes.Trip.Away || attributes.Trip.HasGift)
            {
                if(approach || Request!=Invitation.None) CancelRequest();
                return;
            }
            if(approach && (!attributes.Roaming || Math.Abs(offset)<118 || (offset<0)!=FacingLeft))
            {
                if(State==PetMode.Walking || State==PetMode.StartingWalk) StopWalking();
            }
            if(State!=PetMode.Idle) return;
            if(Request!=Invitation.None)
            {
                if(clock>=inviteUntil)
                {
                    CancelRequest();
                    if(!busy && attributes.Roaming && !attributes.IsTired && Math.Abs(offset)>5)
                    {
                        bool left=offset>0;
                        if((left?x-minX:maxX-x)>45) StartWalk(left,2,14);
                    }
                }
                return;
            }
            if(busy || inactivity<60 || Profile.Upset(utc) || attributes.Hunger<PetAttributes.LowHunger) return;
            if(utc>=Profile.NextRequestUtc)
            {
                Profile.Schedule(utc,random);
                if(night) return;
                var kind=Profile.Choose(attributes,random);
                if(kind==Invitation.Pet && still>=3 && Approach(offset,x,minX,maxX))
                {
                    Request=kind;
                    return;
                }
                Ask(kind);
                return;
            }
            if(!night && clock>=followAfter && still>=4 && Math.Abs(offset)>=145)
            {
                followAfter=clock+300+random.Next(300);
                if(random.Next(100)<20+Math.Min(65,Profile.Score(Trait.Proud)+Profile.Score(Trait.Clingy)))
                    Approach(offset,x,minX,maxX);
            }
        }

        private void FinishApproach()
        {
            approach=false;
            if(Request!=Invitation.None) ShowRequest();
            else
            {
                Enter(PetMode.Interacting,"Expect",0,20);
                if(Profile.Has(Trait.Proud) && !Profile.Quiet) Say(Lang.T("我才没有跟着你呢……"));
            }
        }

        public void NudgeAwake()
        {
            if(Animation=="Sleep" && !peeked && Profile.Has(Trait.Sleepy) && random.Next(2)==0)
            {
                peeked=true;
                Enter(PetMode.Sleeping,"Peek",0,30);
                if(!Profile.Quiet) Say(Lang.T("再睡五分钟嘛……"));
            }
            else Wake();
        }

        public string Touch(bool annoyed,DateTime utc)
        {
            if(annoyed)
            {
                Profile.Tease(utc);
                attributes.Mood=PetAttributes.Clamp(attributes.Mood-2);
                Interact("Pout",0);
                return Lang.T("哼，轻一点嘛！");
            }
            if(inactivity>=1200) Profile.Learn(Trait.Proud,utc,false);
            bool upset=Profile.Upset(utc);
            if(!Profile.Soothe(utc))
            {
                Interact("Pout",0);
                return Lang.T("……再摸一下就原谅你。");
            }
            bool asked=Request==Invitation.Pet;
            if(asked)attributes.AnswerInvitation();
            Profile.Learn(Trait.Clingy,utc);
            attributes.Mood=PetAttributes.Clamp(attributes.Mood+(asked?4:1));
            Interact("Petting",0);
            return upset?Lang.T("好啦，不生气了～"):asked?Lang.T("等到你的摸摸啦 ♡"):null;
        }

        private void Enter(PetMode mode,string animation,double duration,int priority)
        {
            if(AnimationDuration!=null)
            {
                double clipDuration=AnimationDuration(animation);
                bool transition=mode==PetMode.StartingWalk||mode==PetMode.Returning||mode==PetMode.Waking||
                    animation=="LieDown"||animation=="Land";
                duration=transition?clipDuration:Math.Max(duration,clipDuration);
            }
            State=mode;remaining=duration;Animation=animation;
            if(mode!=PetMode.Walking)desiredVelocity=0;
            if(AnimationRequested!=null)AnimationRequested(animation,priority,true);
        }
        private void Rest()
        { callTarget=null; Enter(PetMode.Idle,"Idle",0,0); decisionIn=2.5+random.NextDouble()*5; }
        public void Walk(double x,double minX,double maxX)
        {
            if(State==PetMode.BeingDragged||State==PetMode.Falling||Locomotion||State==PetMode.Returning)return;
            if(IsAsleep||State==PetMode.Waking){Wake();return;}
            CancelRequest();
            queuedAction=null;callTarget=null;
            bool left=x>(minX+maxX)/2?random.NextDouble()<0.7:random.NextDouble()<0.3;
            if(x<minX+60)left=false;if(x>maxX-60)left=true;
            StartWalk(left,3+random.NextDouble()*3,14+random.NextDouble()*4);
        }
        public bool Call(double x,double target,double minX,double maxX)
        {
            if(!attributes.CanCall||State==PetMode.BeingDragged||State==PetMode.Falling)return false;
            CancelRequest();
            callTarget=Math.Max(minX,Math.Min(maxX,target));
            inactivity=0;queuedAction=null;mealReaction=null;
            if(IsAsleep)Wake();
            else if(State!=PetMode.Waking&&Animation!="Land")StartCallWalk(x);
            return true;
        }
        private void StartCallWalk(double x)
        {
            double offset=callTarget.Value-x;
            if(Math.Abs(offset)<=1)
            {
                // A click directly above the pet still gets a visible answer.
                callTarget=null;Velocity=0;
                Enter(PetMode.Interacting,"Wave",0,20);
                return;
            }
            // Aim for about two seconds of travel, with a slower cap for long runs.
            double speed=Math.Max(72,Math.Min(448,Math.Abs(offset)/2.05));
            if((State==PetMode.Walking||State==PetMode.StartingWalk)&&FacingLeft==(offset<0))
            {
                walkSpeed=offset<0?-speed:speed;
                walkDuration=double.PositiveInfinity;
                if(State==PetMode.Walking)remaining=walkDuration;
                return;
            }
            StartWalk(offset<0,double.PositiveInfinity,speed);
        }
        private void StartWalk(bool left,double duration,double speed)
        {
            Velocity=0;FacingLeft=left;
            walkDuration=duration;walkSpeed=(left?-1:1)*speed;
            Enter(PetMode.StartingWalk,"WalkStart",0.4,0);
        }
        private void StopWalking(){State=PetMode.Stopping;remaining=0.45;desiredVelocity=0;}
        public void Pause()
        {
            if(IsAsleep||State==PetMode.Waking||State==PetMode.BeingDragged||State==PetMode.Falling)return;
            CancelRequest();
            Velocity=0;
            queuedAction=null;callTarget=null;
            Enter(PetMode.Sitting,"Idle",5+random.Next(5),0);
        }
        public void Sleep()
        {
            if(State==PetMode.BeingDragged||State==PetMode.Falling)return;
            CancelRequest();
            peeked=false;
            Velocity=0;queuedAction=null;callTarget=null;
            Enter(PetMode.Sleeping,"LieDown",0.8,30);
        }
        public void Wake()
        {
            if(!IsAsleep) return;
            inactivity=0;
            Enter(PetMode.Waking,"WakeUp",1,50);
        }
        internal void Eat(string reaction,double approach=0)
        {
            Interact("Feed",approach>0 && AnimationDuration!=null?approach+AnimationDuration("Feed"):0);
            mealReaction=reaction;
        }
        public void Interact(string animation,double seconds)
        {
            if(State==PetMode.BeingDragged || State==PetMode.Falling)return;
            mealReaction=null;
            CancelRequest();
            inactivity=0;Velocity=0;callTarget=null;
            if(State==PetMode.Interacting&&Animation=="Petting"&&animation=="Petting")return;
            if(Animation=="Land")
            {
                queuedAction=animation;queuedDuration=seconds;return;
            }
            if(State==PetMode.Sleeping||State==PetMode.Waking)
            {
                queuedAction=animation;queuedDuration=seconds;
                if(State!=PetMode.Waking)Enter(PetMode.Waking,"WakeUp",1,60);
            }
            else{queuedAction=null;Enter(PetMode.Interacting,animation,seconds,60);}
        }
        public void BeginDrag()
        {
            CancelRequest();
            queuedAction=null;callTarget=null;Velocity=0;inactivity=0;
            if(clock-lastDrag<10)
            {
                Profile.Tease(DateTime.UtcNow);
                queuedAction="Pout";queuedDuration=0;
            }
            lastDrag=clock;
            Enter(PetMode.BeingDragged,"Dragged",double.PositiveInfinity,100);
        }
        public void BeginFall(){Enter(PetMode.Falling,"Fall",double.PositiveInfinity,100);}
        public void ArriveHome()
        {
            CancelRequest();
            queuedAction=null;
            Velocity=0;
            inactivity=0;
            Rest();
        }
        public void Land(){Enter(PetMode.Interacting,"Land",0.35,100);}
        public void Observe()
        {
            if(State==PetMode.Sleeping)NudgeAwake();
            if(State==PetMode.Walking&&!callTarget.HasValue)
            {
                StopWalking();
            }
        }

        public bool TryHungerNotice(bool speechVisible)
        {
            if(attributes.Hunger>=PetAttributes.LowHunger)
            {
                nextHungerNotice=0;
                return false;
            }
            if(Profile.Quiet||attributes.Trip.HasGift||State!=PetMode.Idle||speechVisible||clock<nextHungerNotice) return false;
            nextHungerNotice=clock+HungerNoticeInterval;
            return true;
        }

        private bool Ready(string action){return !cooldown.ContainsKey(action)||cooldown[action]<=clock;}
        public void Update(double dt,bool night,double x,double minX,double maxX,bool suspended=false)
        {
            dt=Math.Max(0,Math.Min(0.1,dt)); clock+=dt; inactivity+=dt;
            bool sleeping=State==PetMode.Sleeping;
            attributes.Energy=PetAttributes.Clamp(attributes.Energy+dt*(sleeping?0.32:-0.018));
            attributes.Mood=PetAttributes.Clamp(attributes.Mood+dt*(attributes.Hunger<PetAttributes.LowHunger?-0.025:0.003));
            attributes.Curiosity=PetAttributes.Clamp(attributes.Curiosity+dt*0.004);
            if(State==PetMode.BeingDragged||State==PetMode.Falling){Velocity=0;return;}
            if(suspended&&(Locomotion||State==PetMode.Returning))return;
            if(State==PetMode.Walking)
            {
                if(callTarget.HasValue)
                {
                    callTarget=Math.Max(minX,Math.Min(maxX,callTarget.Value));
                    double distance=(callTarget.Value-x)*Math.Sign(walkSpeed);
                    if(distance<=0.5)
                    {
                        Velocity=0;
                        Enter(PetMode.Returning,"WalkEnd",0.4,0);
                    }
                    else desiredVelocity=Math.Sign(walkSpeed)*Math.Min(Math.Abs(walkSpeed),distance*5);
                }
                else if((desiredVelocity<0&&x<=minX+5)||(desiredVelocity>0&&x>=maxX-5))remaining=0;
            }
            if(State!=PetMode.Idle)
            {
                remaining-=dt;
                if(remaining<=0)
                {
                    if(State==PetMode.StartingWalk){Enter(PetMode.Walking,"Walk",walkDuration,0);desiredVelocity=walkSpeed;}
                    else if(State==PetMode.Walking)StopWalking();
                    else if(State==PetMode.Stopping){Velocity=0;Enter(PetMode.Returning,"WalkEnd",0.4,0);}
                    else if(State==PetMode.Returning && approach) FinishApproach();
                    else if(Animation=="Feed" && mealReaction!=null)
                    {
                        string reaction=mealReaction;
                        mealReaction=null;
                        Enter(PetMode.Interacting,reaction,0,60);
                    }
                    else if(Animation=="Yawn") Sleep();
                    else if(Animation=="Peek") Enter(PetMode.Sleeping,"Sleep",12,0);
                    else if(followup && (Animation=="Wave" || Animation=="Jump"))
                    {
                        followup=false;
                        Enter(PetMode.Interacting,Request==Invitation.Play?"Jump":"Expect",0,20);
                    }
                    else if(sleeping&&Animation=="LieDown")Enter(PetMode.Sleeping,"Sleep",night?45+random.Next(30):25+random.Next(15),0);
                    else if(callTarget.HasValue&&(State==PetMode.Waking||Animation=="Land"))StartCallWalk(x);
                    else if(queuedAction!=null){string action=queuedAction;queuedAction=null;Enter(PetMode.Interacting,action,queuedDuration,60);}
                    else if(sleeping)
                    {
                        // Only a nap that finishes on its own counts. It isn't a player interaction.
                        Profile.Learn(Trait.Sleepy,DateTime.UtcNow,false);
                        Enter(PetMode.Waking,"WakeUp",1,50);
                    }
                    else Rest();
                }
            }
            Velocity+=(desiredVelocity-Velocity)*(1-Math.Exp(-7*dt));
            // Never step beyond a nearby stop, even after a slow frame.
            if(IsCalling&&State==PetMode.Walking&&dt>0&&Math.Abs(Velocity)*dt>Math.Abs(callTarget.Value-x))
                Velocity=(callTarget.Value-x)/dt;
            if(Math.Abs(Velocity)<0.05)Velocity=0;
            decisionTick+=dt;
            if(decisionTick<0.4)return;
            double elapsed=decisionTick;decisionTick=0;
            if(suspended||State!=PetMode.Idle||Request!=Invitation.None||attributes.Trip.HasGift)return;
            decisionIn-=elapsed;if(decisionIn>0)return;
            double walk=Ready("Walk")&&attributes.Roaming&&!attributes.Trip.HasGift&&inactivity>12&&attributes.Energy>25?18:0;
            double sleep=Ready("Sleep")&&inactivity>(attributes.IsTired?35:75)?
                (night?35:12)+(100-attributes.Energy)*0.3+(attributes.IsTired?20:0)+Profile.Score(Trait.Sleepy)*0.3:0;
            double happy=!Profile.Quiet&&Ready("Petting")&&attributes.Mood>65?attributes.Affection*0.04:0;
            double cry=!Profile.Quiet&&Ready("Cry")&&inactivity>12&&attributes.Affection<PetAttributes.LowAffection?10:0;
            double keepIdle=48;
            double sample=random.NextDouble()*(keepIdle+walk+sleep+happy+cry);
            if(sample<walk)
            {
                cooldown["Walk"]=clock+22;
                Walk(x,minX,maxX);
            }
            else if(sample<walk+sleep)
            {
                cooldown["Sleep"]=clock+100;
                Enter(PetMode.Interacting,"Yawn",0,20);
            }
            else if(sample<walk+sleep+happy)
            {
                cooldown["Petting"]=clock+8;
                Enter(PetMode.Interacting,Profile.Has(Trait.Playful)?"Jump":"Petting",0,20);
            }
            else if(sample<walk+sleep+happy+cry)
            {
                cooldown["Cry"]=clock+90+random.NextDouble()*60;
                Enter(PetMode.Interacting,"Cry",1.3,20);
            }
            else decisionIn=2+random.NextDouble()*3;
        }
    }
}
