using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet
{
    internal static class Tests
    {
        private static int checks;
        internal static void Check(bool value,string label) { if(!value)throw new Exception(label); checks++; }

        [STAThread] private static void Main()
        {
            try { Run(); }
            catch(Exception ex) { Console.WriteLine("FAIL: "+ex); Environment.ExitCode=1; }
        }

        private static void Run()
        {
            using(AssetManager assets=new AssetManager(AppDomain.CurrentDomain.BaseDirectory))
            {
                Check(assets.Cell==144&&assets.Anchor==new Point(72,130)&&!assets.Mirror,"approved canvas and orientation");
                Check(assets.BlinkOverlays.Length==3&&assets.BlinkBounds==new Int32Rect(45,47,42,8),"eye overlay metadata");
                Check(Object.ReferenceEquals(assets["Idle"].Frames[0],assets["Dragged"].Frames[0]),"shared frame cache");
                Check(Same(Last(assets["WakeUp"]),assets["Idle"].Frames[0]),"wake ends at idle");
                Check(Same(Last(assets["Land"]),assets["Idle"].Frames[0]),"land ends at idle");
                Check(Same(Last(assets["Fall"]),assets["Land"].Frames[0]),"fall meets land");
                Check(Same(assets["Sleep"].Frames[0],assets["WakeUp"].Frames[0]),"sleep meets wake");
                Check(Same(Last(assets["LieDown"]),assets["Sleep"].Frames[0]),"closing eyes meets sleep");
                Check(Same(Last(assets["WalkEnd"]),assets["Idle"].Frames[0]),"walk ends at idle");

                int baselineStride=144*4;
                byte[] soles=Pixels(assets["Idle"].Frames[0]).Skip(116*baselineStride).ToArray();
                foreach(string name in new[]{"Idle","Walk","Sleep","WakeUp","Petting","Feed","Fall","Land","Cry"})
                    foreach(BitmapSource frame in assets[name].Frames)
                        Check(Pixels(frame).Skip(116*baselineStride).SequenceEqual(soles),"same feet in "+name);
                CheckCryArt(assets);
                Catch.CatchTests.Run(assets);
                Catch.RunnerTests.Run(assets);
                CheckPassiveNeeds(assets);
                CheckCareAndBond(assets);
                CheckTravelArt(assets);
                CheckPersonality(assets);
                var napMeal=NewBehavior(assets);
                napMeal.Sleep();
                napMeal.Eat("Jump",MealMotion.Approach);
                Check(napMeal.Animation=="WakeUp","queued meal wakes the pet before eating");
                for(int step=0;step<100 && napMeal.Animation=="WakeUp";step++)
                    napMeal.Update(.05,false,100,0,800,true);
                Check(napMeal.Animation=="Feed","start food delivery after wake up");
                for(int step=0;step<28;step++) napMeal.Update(.05,false,100,0,800,true);
                Check(napMeal.Animation=="Feed","allow approach time before jump");
                for(int step=0;step<4;step++) napMeal.Update(.05,false,100,0,800,true);
                Check(napMeal.Animation=="Jump","jump after approach and feed");

                AnimationController animation=new AnimationController(assets,new Random(7));
                int calls=0;
                animation.Play("Feed",60,delegate{calls++;},true);
                Check(!animation.Play("Idle",0,null,false),"priority blocks idle");
                animation.Update(10);animation.Update(10);
                Check(calls==1,"completion once");
                animation.Play("Feed",60,delegate{calls++;},true);
                animation.Play("Dragged",100,null,true);animation.Update(10);
                Check(calls==1,"interrupted callback cancelled");
                animation.Play("Fall",100,null,true);
                animation.Update(0.099);
                Check(Object.ReferenceEquals(animation.Frame,assets["Fall"].Frames[0]),"fall holds first expression");
                animation.Update(0.002);
                Check(Object.ReferenceEquals(animation.Frame,assets["Fall"].Frames[1]),"fall advances at authored timing");
                animation.Update(30);
                Check(animation.Finished&&Object.ReferenceEquals(animation.Frame,Last(assets["Fall"])),"fall holds until contact");
                animation.Play("Walk",0,null,true);animation.Update(1000);
                Check(!animation.Finished&&animation.Frame.PixelWidth==144,"walk loops across big delta");

                animation.Play("Idle",0,null,true);
                int blinkCount=0;
                bool blinking=false;
                double lastBlink=-10;
                for(int time=0;time<2200;time++)
                {
                    animation.Update(0.01);
                    double nominal=(time+1)*0.01;
                    AnimationClip idle=assets["Idle"];
                    int earlier=idle.FrameIndex((nominal-0.000001)%idle.Duration);
                    int later=idle.FrameIndex((nominal+0.000001)%idle.Duration);
                    Check(animation.Frame==idle.Frames[earlier]||animation.Frame==idle.Frames[later],"blink does not restart idle");
                    if(animation.Eyes!=null&&!blinking)
                    {
                        double now=(time+1)*0.01;
                        Check(now-lastBlink>=2.1,"blink uses a cooldown");
                        lastBlink=now;
                        blinkCount++;
                    }
                    blinking=animation.Eyes!=null;
                }
                Check(blinkCount>=3&&blinkCount<=10,"idle blinks periodically");
                animation.Play("Sleep",0,null,true);
                Check(animation.Eyes==null,"idle blink is cleared on sleep");

                SpriteRenderer renderer=new SpriteRenderer();
                renderer.Configure(assets);
                renderer.SetFrame(assets["Idle"].Frames[0]);
                Check(!renderer.OpaqueAt(new Point(0,0))&&renderer.OpaqueAt(new Point(96,120)),"sprite alpha hit testing");
                Check(!renderer.OpaqueAt(new Point(-0.1,120)),"negative coordinates pass through");
                Check(!renderer.OpaqueAt(new Point(35,120))&&!renderer.OpaqueAt(new Point(96,64))&&
                    renderer.OpaqueAt(new Point(96,72)),"smaller sprite hit area stays centered above the ground");
                Check(renderer.OpaqueAt(new Point(96,167.5))&&!renderer.OpaqueAt(new Point(96,168.2)),"ground anchor matches hit test");
                Check(renderer.IsHead(new Point(96,90))&&!renderer.IsHead(new Point(96,141)),"scaled head and body interaction bounds");
                CheckWalkMirror(animation,renderer);
                renderer.Release();

                PetBehaviorController walking=NewBehavior(assets);
                walking.Walk(0,0,800);
                Check(walking.State==PetMode.StartingWalk&&walking.Velocity==0&&!walking.FacingLeft,"walk starts inward");
                Advance(walking,10,true);
                Check(walking.State==PetMode.StartingWalk&&walking.Velocity==0,"toolbar suspends locomotion");
                Advance(walking,6);
                Check(walking.State==PetMode.Walking&&walking.Velocity>0&&walking.Velocity<18,"walking accelerates");
                double before=walking.Velocity;
                walking.Observe();
                Check(walking.State==PetMode.Stopping&&walking.Velocity==before,"approach requests soft stop");
                Advance(walking,1);
                Check(walking.Velocity>0&&walking.Velocity<before,"walk slows before stop");
                Advance(walking,19);
                Check(walking.State==PetMode.Idle&&walking.Velocity==0,"walk returns to idle");

                var sleeper=new PetAttributes();
                PetBehaviorController waking=NewBehavior(assets,sleeper);
                waking.Sleep();
                Advance(waking,7,true);
                Check(waking.Animation=="Sleep","sleep is allowed with toolbar active");
                waking.Interact("Feed",0);
                waking.Interact("Petting",0);
                Advance(waking,36,true);
                Check(waking.Animation=="WakeUp","wake plays full authored duration");
                Advance(waking,2,true);
                Check(waking.Animation=="Petting","latest wake interaction plays");
                Advance(waking,20,true);
                waking.Interact("Petting",0);
                Advance(waking,20,true);
                Check(waking.State==PetMode.Idle,"continuous strokes do not restart a playing clip");
                Check(sleeper.Personality.Score(Trait.Sleepy)==0,"interrupted sleep doesn't train sleepy");
                waking.Sleep();Advance(waking,1600,true);
                Check(sleeper.Personality.Score(Trait.Sleepy)==1,"natural waking trains sleepy");
                waking.Sleep();Advance(waking,1600,true);
                Check(sleeper.Personality.Score(Trait.Sleepy)==1,"sleep lessons respect the cooldown");

                PetBehaviorController timed=NewBehavior(assets);
                timed.Interact("Feed",0);
                Advance(timed,23,true);
                Check(timed.Animation=="Feed","feed plays full authored timing under mouse");
                Advance(timed,3,true);
                Check(timed.Animation=="Idle","feed returns to idle while toolbar remains open");
                timed.Sleep();
                Advance(timed,10);
                timed.Wake();
                Advance(timed,40,true);
                Check(timed.Animation=="Idle","wake command goes directly to idle");
                timed.BeginDrag();
                timed.BeginFall();
                timed.Land();
                timed.Interact("Feed",0);
                Advance(timed,10,true);
                Check(timed.Animation=="Land","landing plays before queued interaction");
                Advance(timed,10,true);
                Check(timed.Animation=="Feed","queued feed starts after landing");
            }
            PetAttributes attributes=new PetAttributes();PetBehaviorController behavior=new PetBehaviorController(attributes,42);
            HashSet<string> seen=new HashSet<string>();behavior.AnimationRequested+=delegate(string name,int priority,bool force){seen.Add(name);};
            double position=400;
            for(int i=0;i<30*60*30;i++){behavior.Update(1.0/30,true,position,0,800);position=Math.Max(0,Math.Min(800,position+behavior.Velocity/30));}
            Check(seen.Contains("Walk")&&seen.Contains("Sleep")&&seen.Contains("WakeUp")&&seen.Count>=5,"30 minute weighted simulation");
            Check(attributes.Energy>=0&&attributes.Energy<=100&&!double.IsNaN(position),"bounded simulation attributes");
            behavior.BeginDrag();for(int i=0;i<1000;i++)behavior.Update(0.03,false,position,0,800);
            Check(behavior.State==PetMode.BeingDragged&&behavior.Velocity==0,"drag locks autonomy");
            behavior.BeginFall();behavior.Interact("Happy",1);Check(behavior.State==PetMode.Falling,"fall locks interaction");behavior.Land();behavior.Update(0.1,false,position,0,800);Check(behavior.Animation=="Land","landing lock");
            MouseInteractionController mouse=new MouseInteractionController();int drags=0,strokes=0,annoyed=0;
            mouse.DragStarted+=delegate{drags++;};mouse.Stroked+=delegate{strokes++;};mouse.Clicked+=delegate(bool angry){if(angry)annoyed++;};
            mouse.Down(new Point(0,0),true,0);mouse.Move(new Point(12,1),0.3);mouse.Move(new Point(20,1),1.2);mouse.Up(1.3);
            Check(strokes==2&&drags==0,"slow head strokes do not drag");
            mouse.Down(new Point(0,0),false,2);mouse.Move(new Point(10,0),2.1);Check(drags==1&&mouse.Current==Gesture.Dragging,"body drag threshold");mouse.Cancel();
            for(int i=0;i<3;i++){mouse.Down(new Point(),true,4+i*0.2);mouse.Up(4.05+i*0.2);}Check(annoyed==1,"rapid click reaction");
            string temporary=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"xiaojimao-test-"+Guid.NewGuid()+".txt");
            try
            {
                Check(PetAttributes.Load(temporary).DesktopCalls,"desktop calls default on for old saves");
                PetAttributes saved=new PetAttributes();saved.Affection=63;saved.Energy=31;saved.Roaming=false;saved.DesktopCalls=false;saved.Save(temporary);saved.Mood=21;saved.Save(temporary);
                PetAttributes loaded=PetAttributes.Load(temporary);Check(loaded.Affection==63&&loaded.Energy==31&&loaded.Mood==21&&!loaded.Roaming&&!loaded.DesktopCalls,"atomic progress roundtrip");
                System.IO.File.WriteAllText(temporary,"Hunger=NaN\nEnergy=Infinity\nAffection=-12\nLeft=Infinity\nTop=NaN");
                loaded=PetAttributes.Load(temporary);Check(loaded.Hunger>=0&&loaded.Hunger<=100&&loaded.Energy==50&&loaded.Affection==0&&double.IsNaN(loaded.Left),"invalid save values bounded");
                Check(!loaded.Trip.Away && loaded.Trip.Last==Expedition.None && loaded.Trip.Counts.Sum()==0,"legacy save starts at home");
                CheckExpedition(temporary);
                JournalTests.Run(temporary);
                PetWindow.CheckFestivals(temporary);
                PetWindow.CheckLanguage(temporary);
                PetWindow.CheckAppFeatures(temporary);
                CheckPersonalitySave(temporary);
                FoodTests.Run(temporary);
                KitchenTests.Run(temporary);
                DiningTests.Run(temporary);
                PetWindow.CheckPlay(temporary);
            }
            finally{if(System.IO.File.Exists(temporary))System.IO.File.Delete(temporary);}
            Console.WriteLine("PASS: "+checks+" checks");
        }
        private static void CheckPersonality(AssetManager assets)
        {
            string[] names={"Expect","Pout","Wave","Jump","Yawn","Peek"};
            int[] ms={1910,2010,1830,1230,2400,1950};
            for(int i=0;i<names.Length;i++)
            {
                var clip=assets[names[i]];
                Check(!clip.Loop && Math.Abs(clip.Duration*1000-ms[i])<0.01,"authored timing "+names[i]);
                var rest=names[i]=="Peek"?assets["Sleep"].Frames[5]:assets["Idle"].Frames[0];
                Check(Same(rest,clip.Frames[0]) && Same(rest,Last(clip)),"seamless return "+names[i]);
            }
            DateTime now=DateTime.UtcNow;
            var pet=new PetAttributes {Roaming=false};
            var p=pet.Personality;
            Check(p.Top().Length==0,"no fabricated personality on a fresh save");
            for(int i=0;i<20;i++) p.Learn(Trait.Clingy,now);
            Check(p.Pets==20 && p.Score(Trait.Clingy)==1,"throttle repeated lessons");
            for(int i=1;i<=5;i++) p.Learn(Trait.Clingy,now.AddMinutes(i*3));
            p.Learn(Trait.Curious,now,false);
            p.Learn(Trait.Curious,now.AddHours(13),false);
            Check(p.Top().Length==2 && p.Has(Trait.Curious) && p.Has(Trait.Clingy),"primary and secondary habits");
            var random=new Random(9);
            for(int n=0;n<60;n++)
            {
                p.Schedule(now,random);
                double min=(p.NextRequestUtc-now).TotalMinutes;
                Check(min>=15 && min<=30,"request spacing");
            }
            var b=NewBehavior(assets,pet);
            int sent=0;b.Speech+=delegate{sent++;};
            b.Ask(Invitation.Pet);
            Check(b.Animation=="Wave","ask starts with wave");
            Advance(b,39);
            Check(b.Animation=="Expect","wave flows into expect");
            Check(b.Touch(false,now)!=null && b.Animation=="Petting" && b.Request==Invitation.None,"pet request answered");
            Advance(b,42);
            b.Ask(Invitation.Play);
            Check(b.Animation=="Jump","invitation starts with jump");
            Advance(b,28);
            Check(b.Animation=="Jump","two jumps");
            double mood=pet.Mood;
            Check(pet.Play(true)==6 && pet.Mood==mood+6 && pet.Hunger==72 && pet.Energy<76,"play invitation bonus");
            b.Interact("Petting",0);Advance(b,50);
            b.Ask(Invitation.Snack);
            Advance(b,340);
            b.Consider(now,false,false,4,200,400,0,800);
            Check(sent==3 && b.Request==Invitation.None && b.State==PetMode.Idle,"timeout without repeat or forced roaming");
            b.Touch(true,now);
            Check(b.Animation=="Pout" && p.Upset(now),"rapid click pout");
            b.Touch(false,now);
            Check(!p.Upset(now) && b.Animation=="Petting","gentle touch soothes");
            b.BeginDrag(); b.Land(); b.BeginDrag(); b.BeginFall(); b.Land();
            Check(b.Animation=="Land","drag must land first");
            Advance(b,20);
            Check(b.Animation=="Pout" && !p.Upset(now.AddMinutes(1)),"repeated drag and natural calming");
            p.Read("Traits","600,700,400,500,600,900");
            b.Touch(true,now);b.Touch(false,now);
            Check(p.Upset(now),"proud pet wants second stroke");
            b.Touch(false,now);Check(!p.Upset(now),"second stroke clears pout");
            bool peek=false;
            for(int i=0;i<20 && !peek;i++)
            {
                b.Sleep();Advance(b,8);b.NudgeAwake();
                peek=b.Animation=="Peek";
            }
            Check(peek && b.IsAsleep,"sleepy peek");
            Advance(b,42);
            Check(b.Animation=="Sleep","peek resumes sleep");
            b.NudgeAwake();Check(b.Animation=="WakeUp","second call always wakes");
            p.Quiet=true;
            pet.Hunger=10;
            var quiet=NewBehavior(assets,pet);
            Check(!quiet.TryHungerNotice(false) && p.Choose(pet,random)==Invitation.None,"quiet hunger");
            pet.Hunger=72;pet.Curiosity=100;
            Check(!pet.Trip.Invite(pet,now) && p.Choose(pet,random)==Invitation.None,"quiet requests and travel");
            p.Quiet=false;pet.Curiosity=72;
            Check(pet.Trip.Invite(pet,now) && !pet.Trip.Invite(pet,now.AddHours(11)),"curious invitation still respects travel interval");
            pet.Energy=33;pet.Hunger=90;
            for(int i=0;i<20;i++) Check(p.Choose(pet,random)==Invitation.Pet,"no food when full or play when tired");
            pet.Energy=80;pet.Roaming=true;
            var approach=NewBehavior(assets,pet);
            Advance(approach,1250,true);
            pet.Energy=30;
            p.NextRequestUtc=now;
            approach.Consider(now,false,true,4,170,400,0,800);
            Check(approach.Request==Invitation.None,"no requests over active UI");
            pet.Energy=45;
            approach.Consider(now,false,false,4,170,400,0,800);
            Check(approach.State==PetMode.StartingWalk && !approach.FacingLeft,"approach still cursor");
            double x=400;
            for(int i=0;i<110;i++)
            {
                approach.Update(0.05,false,x,0,800);
                x+=approach.Velocity*0.05;
                approach.Consider(now,false,false,4,570-x,x,0,800);
            }
            Check(x>400 && x<460 && approach.Request==Invitation.Pet,"stop short and invite");
            CheckInvitationSchedule(assets);
            var card=PersonalityCard.Build(pet);
            card.Measure(new Size(410,double.PositiveInfinity));
            card.Arrange(new Rect(0,0,410,card.DesiredSize.Height));
            Check(card.ActualHeight>300 && card.ActualHeight<620,"trait card layout");
        }

        private static void CheckInvitationSchedule(AssetManager assets)
        {
            var pet=new PetAttributes {Roaming=false};
            var now=DateTime.UtcNow;
            var b=NewBehavior(assets,pet);
            pet.Personality.Schedule(now,new Random(23));
            var times=new List<int>();
            int step=0;
            b.Speech+=delegate {times.Add(step);};
            // Two hours without input. Sleep and other clips may postpone the next request.
            for(;step<72000;step++)
            {
                b.Update(0.1,false,400,0,800);
                b.Consider(now.AddMilliseconds(step*100),false,false,8,300,400,0,800);
                if(b.Locomotion) throw new Exception("roaming off during passive simulation");
            }
            Check(times.Count>=3 && times.Count<=8 && times[0]>=9000,"two hours of invitations");
            for(int i=1;i<times.Count;i++) Check(times[i]-times[i-1]>=9000,"shared invitation cooldown");
            pet.Personality.Quiet=true;
            int before=times.Count;
            for(;step<108000;step++)
            {
                b.Update(0.1,false,400,0,800);
                b.Consider(now.AddMilliseconds(step*100),false,false,8,300,400,0,800);
            }
            Check(times.Count==before && b.Request==Invitation.None,"one hour quiet simulation");
            var milestone=new Personality();
            for(int i=6;i>0;i--) milestone.Visit(DateTime.Today.AddDays(-i));
            Check(milestone.Visit(DateTime.Today) && !milestone.Visit(DateTime.Today),"one anniversary greeting");
        }

        private static void CheckPersonalitySave(string file)
        {
            var pet=new PetAttributes();
            var now=DateTime.UtcNow;
            var p=pet.Personality;
            p.Visit(DateTime.Today.AddDays(-2)); p.Visit(DateTime.Today); p.Visit(DateTime.Today);
            p.Quiet=true;
            for(int i=1;i<=6;i++) p.Learn(Trait.Clingy,now.AddDays(i-7));
            p.Tease(now);p.Schedule(now,new Random(3));
            Check(pet.Save(file),"personality save");
            var loaded=PetAttributes.Load(file).Personality;
            Check(loaded.Days==2 && loaded.Quiet && loaded.Pets==6 && loaded.Has(Trait.Clingy),"restore personality");
            Check(loaded.FavouriteHour==now.ToLocalTime().Hour && loaded.NextRequestUtc==p.NextRequestUtc && loaded.Upset(now),"restore memory");
            System.IO.File.WriteAllText(file,"Traits=-40,x,6000,10\nNextRequestUtc=9223372036854775807\nHabitHours=oops");
            var bad=PetAttributes.Load(file).Personality;
            Check(bad.Top().Length==0 && bad.FavouriteHour==-1 && bad.NextRequestUtc==DateTime.MinValue,"ignore bad personality fields");
        }

        private static void CheckTravelArt(AssetManager assets)
        {
            TravelArt art=new TravelArt();
            Check(art.Standing.PixelWidth==176 && art.Standing.PixelHeight==176 && art.Steps.Length==6,"travel dimensions");
            Check(TravelArt.FootY==assets.Anchor.Y+32,"backpack headroom keeps the foot anchor");
            int[] offsets={0,0,1,0,-2,-2,-1};
            for(int i=-1;i<6;i++)
            {
                int bob=offsets[i+1];
                byte[] original=Pixels(i<0?assets["Idle"].Frames[0]:assets["Walk"].Frames[i]);
                byte[] equipped=Pixels(i<0?art.Standing:art.Steps[i]);
                int newPixels=0,changed=0;
                for(int y=0;y<144;y++)
                    for(int x=0;x<144;x++)
                    {
                        int src=4*(y*144+x), dst=4*((y+32)*176+x+16);
                        if(original[src+3]==0)
                        {
                            if(equipped[dst+3]>0) newPixels++;
                            continue;
                        }
                        if(y-bob>=73 && y-bob<82 && ((x>=24 && x<40)||(x>=98 && x<121))) continue;
                        if(y-bob>=82 && y-bob<106 && ((x>=27 && x<45)||(x>=93 && x<111))) continue;
                        for(int c=0;c<4;c++) if(Math.Abs(original[src+c]-equipped[dst+c])>1) changed++;
                    }
                Check(changed==0 && newPixels>300,"original character outside straps, frame "+i+" diff "+changed);
                // Each step must overlap the next, including the untouched strap below it.
                Func<int,int,bool> green=delegate(int x,int y) {
                    int p=4*((y+bob)*176+x);
                    return equipped[p+3]==255 && equipped[p]==87 && equipped[p+1]==120 && equipped[p+2]==90;
                };
                bool joined=true;
                for(int y=105;y<114;y++)
                {
                    int step=(y-105)/3;
                    for(int x=42+step*3;x<=45+step*3;x++) joined &= green(x,y);
                    for(int x=128-step*6;x<=134-step*6;x++) joined &= green(x,y);
                }
                Check(joined && green(51,114) && green(116,114) && green(57,124) && green(112,124),
                    "continuous dark green straps, frame "+i);
                int above=0,west=0,east=0;
                for(int y=0;y<176;y++)
                    for(int x=0;x<176;x++)
                        if(equipped[(y*176+x)*4+3]>128)
                        {
                            if(y<38) above++;
                            if(y>=102 && y<140 && x<33) west++;
                            if(y>=102 && y<140 && x>152) east++;
                        }
                Check(above>800 && west>90 && east>90,"pack visible above and behind both shoulders "+i);
            }
        }

        private static void CheckExpedition(string path)
        {
            DateTime now=DateTime.UtcNow.AddHours(-13);
            var pet=new PetAttributes();
            var random=new Random(9);
            Check(!pet.Trip.Invite(pet,now),"curiosity threshold");
            pet.Curiosity=85;
            Check(pet.Trip.Invite(pet,now) && !pet.Trip.Away && !pet.Trip.Invite(pet,now.AddHours(1)),"ask first, with cooldown");
            Check(pet.Trip.Start(pet,now,random) && pet.Curiosity==0,"pack for a trip");
            pet.LastUpdated=now;
            pet.Hunger=15;
            pet.ApplyElapsed(now.AddHours(7));
            Check(pet.Hunger==15 && pet.Affection==28,"packed food prevents hunger and bond loss while away");
            pet.ApplyElapsed(now.AddHours(13));
            Check(Math.Abs(pet.Hunger-12.7)<0.001 && Math.Abs(pet.Affection-27.68)<0.001,"only time after arrival consumes hunger");
            Check(!pet.Trip.Start(pet,now.AddHours(1),random) && pet.Trip.DueUtc==now.AddHours(12),"cannot restart or extend pending trip");
            Check(pet.Save(path),"save departure");
            var reload=PetAttributes.Load(path);
            Check(reload.Trip.Away && !reload.Trip.Finish(now.AddMinutes(719),false),"stay away while offline");
            Check(reload.Trip.Finish(now.AddHours(12),false) && reload.Trip.HasGift && reload.Trip.Counts.Sum()==0,"return without auto-claim");
            Check(pet.Trip.Finish(now.AddHours(13),true) && pet.Trip.Last==reload.Trip.Last,"late recall and restart keep gift");
            reload.Save(path);
            reload=PetAttributes.Load(path);
            Check(!reload.Trip.Finish(DateTime.UtcNow,false) && reload.Trip.HasGift && reload.Trip.Counts.Sum()==0,"wait for click across restarts");
            reload.Curiosity=100;
            Check(!reload.Trip.Start(reload,now,random) && !reload.Trip.Invite(reload,now.AddDays(2)),"prevent replacing a gift");
            Check(!reload.Trip.Claim(delegate{return false;}) && reload.Trip.Counts.Sum()==0 && reload.Trip.HasGift,"keep gift on save failure");
            Check(reload.Trip.Claim(delegate{return reload.Save(path);}) && reload.Trip.Counts[pet.Trip.Last]==1,"claim after click");
            Check(!reload.Trip.Claim(delegate{return true;}) && !reload.Trip.HasGift && reload.Trip.Counts.Sum()==1,"ignore double-click");
            reload=PetAttributes.Load(path);
            Check(!reload.Trip.HasGift && reload.Trip.Counts.Sum()==1 && !reload.Trip.Claim(delegate{return true;}),"collected gift stays collected");
            reload.Trip.Start(reload,now,random);
            Check(reload.Trip.Finish(now.AddMinutes(2),true) && reload.Trip.Last==Expedition.Recalled &&
                !reload.Trip.HasGift && reload.Trip.Counts.Sum()==1,"early return without another gift");
            var outcomes=new HashSet<int>();
            for(int i=0;i<2000;i++)
            {
                reload.Trip.Start(reload,now,random);
                reload.Trip.Finish(now.AddHours(12),false);
                outcomes.Add(reload.Trip.Last);
                if(reload.Trip.HasGift) reload.Trip.Claim(delegate{return true;});
            }
            Check(outcomes.Count==12 && outcomes.Contains(Expedition.Empty),"all eleven treasures and empty return reachable");
            reload.Save(path);
            Check(PetAttributes.Load(path).Trip.Counts.SequenceEqual(reload.Trip.Counts),"preserve all counts");
            System.IO.File.WriteAllText(path,"TripUtc=0\nTripGift=-1\nLastGift=0\nTreasure=1");
            var legacy=PetAttributes.Load(path).Trip;
            Check(!legacy.HasGift && legacy.Counts[0]==1,"legacy auto-awards are never offered twice");
            for(int id=0;id<Expedition.Names.Length;id++)
            {
                var icon=TreasureIcon.Frame(id);
                Check(icon.PixelWidth==48 && icon.PixelHeight==48 &&
                    Pixels(icon).Where((v,k)=>k%4==3 && v>0).Count()>250,"approved treasure "+id);
                var reward=new TreasureReward();
                reward.Present(id,0);
                reward.Tick(86400);
                Check(reward.Active && reward.IsHitTestVisible && !reward.Fast,"wait indefinitely for gift "+id);
                reward.Collect(86400);
                Check(!reward.IsHitTestVisible && reward.Fast,"disable input during sparkle burst");
                reward.Tick(86401);
                Check(!reward.Active,"hide after collection");
            }
            System.IO.File.WriteAllText(path,"TripUtc=9223372036854775807\nTripGift=88\nLastGift=72\nTreasure=1,-2,oops,2147483648");
            var invalid=PetAttributes.Load(path).Trip;
            Check(!invalid.Away && invalid.Counts.Sum()==1 && invalid.Last==Expedition.None,"handle corrupted travel data");
        }
        private static void CheckCryArt(AssetManager assets)
        {
            AnimationClip crying=assets["Cry"];
            BitmapSource idle=assets["Idle"].Frames[0];
            Check(crying.Frames.Length==6,"six authored cry poses");
            Check(!crying.Loop&&Same(crying.Frames[0],idle)&&Same(Last(crying),idle),"cry begins and finishes at idle");
            Check(crying.FrameIndex(0.56)==3&&crying.FrameIndex(0.58)==4&&
                crying.FrameIndex(2.86)==4&&crying.FrameIndex(2.88)==5,"hold the crying face and connected tears for 2.3 seconds");
            byte[] standing=Pixels(idle);
            int[] firstTear={0,0,54,54,54,0};
            int[] lastTear={-1,-1,59,65,69,-1};
            for(int pose=0;pose<crying.Frames.Length;pose++)
            {
                byte[] pixels=Pixels(crying.Frames[pose]);
                bool faceOnly=true;
                bool straightTears=true;
                for(int y=0;y<144;y++)
                {
                    for(int x=0;x<144;x++)
                    {
                        int index=(y*144+x)*4;
                        bool face=x>=44&&x<=85&&y>=46&&y<=74;
                        if(pixels[index+3]!=standing[index+3] ||
                           (!face&&(pixels[index]!=standing[index]||pixels[index+1]!=standing[index+1]||pixels[index+2]!=standing[index+2])))
                            faceOnly=false;
                        bool blue=face&&pixels[index]>pixels[index+1]+24&&pixels[index+1]>125&&pixels[index+2]<130;
                        bool expected=((x>=46&&x<=49)||(x>=80&&x<=83))&&y>=firstTear[pose]&&y<=lastTear[pose];
                        if(blue!=expected) straightTears=false;
                    }
                }
                Check(faceOnly,"cry changes only the face");
                Check(straightTears,"tears form two constant-width vertical lines");
            }
        }

        private static void CheckPassiveNeeds(AssetManager assets)
        {
            var hungry=new PetAttributes { Hunger=PetAttributes.LowHunger, Roaming=false };
            var notice=NewBehavior(assets,hungry);
            Check(!notice.TryHungerNotice(false),"no notice at the hunger threshold");
            hungry.Hunger=15;
            Check(!notice.TryHungerNotice(true),"hunger does not interrupt current speech");
            Check(notice.TryHungerNotice(false),"idle hunger triggers speech");
            Advance(notice,2380,true);
            Check(!notice.TryHungerNotice(false),"hunger reminder cooldown");
            Advance(notice,40,true);
            Check(notice.TryHungerNotice(false),"hungry pet can remind again");
            hungry.Hunger=25;
            Check(!notice.TryHungerNotice(false),"feeding clears reminder cooldown");
            hungry.Hunger=15;
            notice.Sleep();
            Check(!notice.TryHungerNotice(false),"hunger waits until awake and idle");
            notice.Wake();
            Advance(notice,40,true);
            Check(notice.TryHungerNotice(false),"hunger reminder resumes after wake");

            var shy=new PetAttributes { Affection=10, Mood=30, Roaming=false };
            var reactions=NewBehavior(assets,shy);
            var cries=new List<int>();
            int step=0;
            reactions.AnimationRequested+=delegate(string clip,int priority,bool force)
            {
                if(clip=="Cry") cries.Add(step);
            };
            for(;step<12000;step++) reactions.Update(0.05,false,400,0,800);
            Check(cries.Count>=2&&cries[0]>=240,"low affection occasionally cries after inactivity");
            for(int i=1;i<cries.Count;i++)
                Check(cries[i]-cries[i-1]>=1799,"cry reactions have a cooldown");
            int before=cries.Count;
            shy.Affection=PetAttributes.LowAffection;
            for(;step<18000;step++) reactions.Update(0.05,false,400,0,800);
            Check(cries.Count==before,"crying stops once affection recovers");
        }

        private static void CheckWalkMirror(AnimationController animation,SpriteRenderer renderer)
        {
            foreach(string name in new[]{"WalkStart","Walk","WalkEnd"})
            {
                animation.Play(name,0,null,true);
                Check(!animation.ShouldMirror(true)&&animation.ShouldMirror(false),name+" mirrors only when facing right");
            }
            foreach(string name in new[]{"Idle","Sleep","WakeUp","Petting","Feed","Cry","Fall","Land","Dragged"})
            {
                animation.Play(name,0,null,true);
                Check(!animation.ShouldMirror(true)&&!animation.ShouldMirror(false),name+" keeps the approved orientation");
            }

            animation.Play("Walk",0,null,true);
            renderer.Measure(new Size(renderer.Width,renderer.Height));
            renderer.Arrange(new Rect(0,0,renderer.Width,renderer.Height));
            renderer.SetFrame(animation.Frame,null,animation.ShouldMirror(true));
            byte[] left=RenderSprite(renderer);
            renderer.SetFrame(animation.Frame,null,animation.ShouldMirror(false));
            byte[] right=RenderSprite(renderer);
            int width=(int)renderer.Width;
            bool reflects=true;
            for(int y=0;y<(int)renderer.Height;y++)
                for(int x=0;x<width;x++)
                    for(int channel=0;channel<4;channel++)
                        if(left[(y*width+x)*4+channel]!=right[(y*width+width-1-x)*4+channel]) reflects=false;
            Check(reflects&&!left.SequenceEqual(right),"right walk renders as a horizontal reflection of the left walk");
            Check(renderer.OpaqueAt(new Point(96,167.5))&&!renderer.OpaqueAt(new Point(96,168.2)),
                "mirroring preserves the ground anchor");
            // The cone sits on the crown. Fitted hats cover the upper forehead.
            int crown=(int)Math.Ceiling(renderer.StandingBounds.Top);
            int belowHat=(crown+30)*width*4;
            foreach(var day in new[]{Festival.Spring,Festival.XiaoBai,Festival.Birthday,Festival.Christmas})
            {
                renderer.Dress(day);
                foreach(bool mirror in new[]{false,true})
                {
                    renderer.SetFrame(animation.Frame,null,mirror);
                    var dressed=RenderSprite(renderer);
                    var plain=mirror?right:left;
                    Check(!plain.Take(belowHat).SequenceEqual(dressed.Take(belowHat)) &&
                        plain.Skip(belowHat).SequenceEqual(dressed.Skip(belowHat)),
                        "only the hat changes during a walk "+day.Name);
                    int forehead=((crown+10)*width+width/2)*4;
                    if(day==Festival.Birthday)
                        Check(plain.Skip((crown+5)*width*4).SequenceEqual(dressed.Skip((crown+5)*width*4)),
                            "party hat leaves the forehead clear");
                    else Check(plain[forehead]!=dressed[forehead],"brim sits on the forehead "+day.Name);
                    for(int y=crown+25;y<crown+30;y++)
                    {
                        int start=(y*width+width/2-23)*4;
                        for(int j=start;j<start+46*4;j++)
                            if(plain[j]!=dressed[j])throw new Exception("brim covers the eyes "+day.Name);
                    }
                }
            }
            renderer.Dress(null);
            Check(RenderSprite(renderer).SequenceEqual(right),"taking off the hat restores the original frame");
        }

        internal static byte[] RenderSprite(SpriteRenderer renderer)
        {
            renderer.UpdateLayout();
            var bitmap=new RenderTargetBitmap((int)renderer.Width,(int)renderer.Height,96,96,PixelFormats.Pbgra32);
            bitmap.Render(renderer);
            return Pixels(bitmap);
        }

        private static void CheckCareAndBond(AssetManager assets)
        {
            var needs=new PetAttributes { Hunger=84.9, Energy=35, Roaming=false };
            Check(!needs.IsFull&&needs.PlayAffectionGain==4,"fed and rested pet gets full play reward");
            needs.Hunger=85;
            Check(needs.IsFull,"pet declines feeding at 85 satiety");
            needs.Hunger=39;
            Check(needs.PlayAffectionGain==2,"peckish pet gets less from play");
            needs.Energy=34.9;
            Check(needs.IsTired&&needs.PlayAffectionGain==1,"tired pet gets only one affection point");
            needs.Hunger=19.9;
            Check(needs.PlayAffectionGain==0,"very hungry pet declines play even when tired");

            var tired=NewBehavior(assets,new PetAttributes {Energy=20, Mood=30, Roaming=false});
            var rested=NewBehavior(assets,new PetAttributes {Energy=75, Mood=30, Roaming=false});
            bool earlyNap=false, restedNap=false;
            tired.AnimationRequested+=delegate(string clip,int priority,bool force){if(clip=="LieDown")earlyNap=true;};
            rested.AnimationRequested+=delegate(string clip,int priority,bool force){if(clip=="LieDown")restedNap=true;};
            for(int i=0;i<1400;i++)
            {
                tired.Update(0.05,false,400,0,800);
                rested.Update(0.05,false,400,0,800);
            }
            Check(earlyNap&&!restedNap,"tired pet can nap earlier during the day");

            var bond=new PetAttributes {Affection=29.9, Roaming=false};
            var approach=NewBehavior(assets,bond);
            Check(bond.Bond==BondStage.Wary&&!approach.Call(400,460,0,800),"calling is locked for wary pets");
            bond.Affection=30;
            Check(bond.Bond==BondStage.Familiar,"familiar stage begins at 30");
            bond.Affection=60;
            Check(bond.Bond==BondStage.Close,"close stage begins at 60");
            bond.Affection=79.9;
            Check(!approach.Call(400,460,0,800),"calling remains locked below 80");
            bond.Affection=80;
            Check(bond.Bond==BondStage.Trusted&&approach.Call(400,460,0,800)&&!approach.FacingLeft,
                "trusted pet starts walking toward the call even with roaming off");
            Advance(approach,10,true);
            Check(approach.State==PetMode.StartingWalk&&approach.Velocity==0,"menu pauses the call walk");
            double position=400;
            for(int i=0;i<110;i++)
            {
                approach.Update(0.05,false,position,0,800);
                position+=approach.Velocity*0.05;
                approach.Observe();
            }
            Check(Math.Abs(position-460)<1&&approach.State==PetMode.Idle,
                "call reaches the click even when the cursor is nearby");
            CheckCalls(assets);

            approach.Sleep();
            Check(approach.Call(14,-40,0,800)&&approach.Animation=="WakeUp","calling a sleeping pet starts wake animation");
            position=14;
            int wakeSteps=(int)(assets["WakeUp"].Duration/0.05);
            for(int i=0;i<wakeSteps;i++)
            {
                approach.Update(0.05,false,position,0,800);
                position+=approach.Velocity*0.05;
            }
            Check(approach.Animation=="WakeUp"&&position==14,"calling preserves the full wake animation");
            for(int i=0;i<80;i++)
            {
                approach.Update(0.05,false,position,0,800);
                position=Math.Max(0,position+approach.Velocity*0.05);
            }
            Check(position<=2&&approach.FacingLeft&&approach.State==PetMode.Idle,"call resumes after waking and stops at the screen edge");
        }

        private static void CheckCalls(AssetManager assets)
        {
            Check(DesktopPopup.ShellSurface("WorkerW","SysListView32")&&DesktopPopup.ShellSurface("Progman","SHELLDLL_DefView"),
                "desktop surfaces");
            Check(!DesktopPopup.ShellSurface("CabinetWClass","SysListView32")&&!DesktopPopup.ShellSurface("Shell_TrayWnd","ToolbarWindow32"),
                "apps and taskbar excluded");
            Check(DesktopPopup.IsBlank(0,0x21)&&!DesktopPopup.IsBlank(1,0x21)&&!DesktopPopup.IsBlank(0,0x22)&&!DesktopPopup.IsBlank(null,null),
                "icons and unknown elements excluded");
            Check(DesktopPopup.NearMenu(new Rect(-915,10,300,450),new Point(-900,20),1.5)&&
                !DesktopPopup.NearMenu(new Rect(600,10,320,450),new Point(180,20),1.5),"only nearby menus");
            foreach(var menu in new[]{new Rect(500,80,276,420),new Rect(8,4,260,515),new Rect(1090,180,270,530),
                new Rect(4,0,302,715),new Rect(1056,0,300,718),new Rect(400,0,326,720)}){
                var screen=new Size(1366,720);
                var slot=DesktopCall.Place(menu,menu.TopLeft,screen);
                Check(!slot.IsEmpty&&new Rect(screen).Contains(slot)&&!slot.IntersectsWith(menu),"call row stays beside menu and on screen");
            }
            int calls=0;
            var button=DesktopCall.CreateRow(()=>calls++);
            button.Measure(new Size(230,44));button.Arrange(new Rect(0,0,230,44));
            Check(calls==0&&button.IsEnabled,"opening menu does not call");
            button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent,button));
            Check(calls==1,"only the call option invokes the command");

            var p=new PetAttributes {Affection=99,Roaming=false};
            double referenceTime=0;
            foreach(double dt in new[]{1.0/144,1.0/120,1.0/60,.016,.033,.066,.1}){
                foreach(double target in new[]{-500.0,-18.0,80.0,100.0,250.0,1412.0,2700.0}){
                    double x=85,goal=Math.Max(-300,Math.Min(1600,target));
                    var b=NewBehavior(assets,p);
                    Check(b.Call(x,target,-300,1600)&&b.IsCalling,"call accepted with roaming off");
                    double elapsed=0,peak=0;
                    bool overshot=false;
                    while(elapsed<6&&b.IsCalling){
                        double before=goal-x;
                        b.Update(dt,false,x,-300,1600);
                        x+=b.Velocity*dt;
                        peak=Math.Max(peak,Math.Abs(b.Velocity));
                        overshot|=before*(goal-x)<-0.001;
                        b.Observe();
                        elapsed+=dt;
                    }
                    Check(!b.IsCalling&&b.State==PetMode.Idle&&Math.Abs(x-goal)<1&&!overshot,
                        "reaches clamped click without overshoot "+target+" dt "+dt+" at "+x);
                    if(target>=1400)Check(peak>380&&peak<=448&&elapsed<5,"moderated long-distance call");
                    if(target==1412&&dt<=.033){
                        if(referenceTime==0)referenceTime=elapsed;
                        Check(Math.Abs(elapsed-referenceTime)<.12,"call duration stays stable across refresh rates");
                    }
                }
            }
            var mover=NewBehavior(assets,p);
            double position=600;
            mover.Call(position,1200,0,1600);
            for(int i=0;i<22;i++){
                mover.Update(.05,false,position,0,1600);position+=mover.Velocity*.05;
            }
            Check(position>700,"accelerates promptly");
            mover.Call(position,1500,0,1600);
            Check(mover.State==PetMode.Walking&&mover.Velocity>0,"does not replay the start on same-direction update");
            mover.Call(position,25,0,1600);
            for(int i=0;i<120&&mover.IsCalling;i++){
                mover.Update(.05,false,position,0,1600);position+=mover.Velocity*.05;
            }
            Check(Math.Abs(position-25)<1&&mover.FacingLeft&&!mover.IsCalling,"new click replaces the previous target");
            Check(mover.Call(position,position,0,1600)&&mover.Animation=="Wave"&&!mover.IsCalling,
                "same horizontal position gets a visible greeting");
            mover.Land();
            Check(mover.Call(position,400,0,1600)&&mover.Animation=="Land","call queues through landing");
            for(int i=0;i<20;i++)mover.Update(.05,false,position,0,1600);
            Check(mover.IsCalling,"resumes after landing");
            mover.BeginDrag();
            Check(!mover.IsCalling&&!mover.Call(400,50,0,1600),"dragging cancels and blocks calls");
            mover.BeginFall();
            Check(!mover.Call(400,50,0,1600),"no call while falling");
        }

        private static PetBehaviorController NewBehavior(AssetManager assets,PetAttributes attributes=null)
        {
            PetBehaviorController behavior=new PetBehaviorController(attributes??new PetAttributes(),7);
            behavior.AnimationDuration=delegate(string name){AnimationClip clip=assets[name];return clip.Loop?0:clip.Duration;};
            return behavior;
        }

        private static void Advance(PetBehaviorController behavior,int steps,bool suspended=false)
        {
            for(int i=0;i<steps;i++) behavior.Update(0.05,true,400,0,800,suspended);
        }

        private static BitmapSource Last(AnimationClip clip) { return clip.Frames[clip.Frames.Length-1]; }
        private static bool Same(BitmapSource first,BitmapSource second) { return Pixels(first).SequenceEqual(Pixels(second)); }
        private static byte[] Pixels(BitmapSource source)
        {
            FormatConvertedBitmap bitmap=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);
            byte[] pixels=new byte[source.PixelWidth*source.PixelHeight*4];
            bitmap.CopyPixels(pixels,source.PixelWidth*4,0);
            return pixels;
        }
    }
}
