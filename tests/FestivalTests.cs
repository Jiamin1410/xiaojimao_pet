using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace XiaoJiMaoDesktopPet
{
    internal sealed partial class PetWindow
    {
        internal static void CheckFestivals(string file)
        {
            foreach(var date in new[]{new DateTime(2024,2,10),new DateTime(2025,1,29),
                new DateTime(2026,2,17),new DateTime(2027,2,6),new DateTime(2028,1,26)})
            {
                Tests.Check(Festival.On(date)==Festival.Spring && Festival.On(date.AddTicks(-1))==null &&
                    Festival.On(date.AddDays(1))==null,"lunar new year "+date.Year);
            }
            Tests.Check(Festival.On(new DateTime(1800,1,1))==null && Festival.On(new DateTime(2200,2,1))==null,
                "unsupported lunar years are ordinary days");
            var dates=new[]{new DateTime(2026,2,17),new DateTime(2026,9,27),new DateTime(2026,12,15),new DateTime(2026,12,25)};
            var days=new[]{Festival.Spring,Festival.XiaoBai,Festival.Birthday,Festival.Christmas};
            for(int i=0;i<days.Length;i++)
            {
                var date=dates[i];
                var day=days[i];
                var p=new PetAttributes();
                var profile=p.Personality;
                profile.UpdateFestival(date.AddTicks(-1));
                Tests.Check(!profile.GreetingDue && profile.UpdateFestival(date) && profile.Today==day,"midnight "+day.Name);
                profile.Quiet=true;
                Tests.Check(!profile.TryGreet(),"quiet greeting deferred");
                profile.Quiet=false;
                Tests.Check(profile.TryGreet() && !profile.TryGreet(),"one greeting when free");
                Tests.Check(p.Save(file),"store greeting");
                profile=PetAttributes.Load(file).Personality;
                profile.UpdateFestival(date.AddHours(22));
                Tests.Check(profile.Today==day && !profile.TryGreet(),"restart keeps outfit without repeating greeting");
                Tests.Check(profile.UpdateFestival(date.AddDays(1)) && profile.Today==null && !profile.GreetingDue,"outfit expires");
                if(i>0)
                {
                    profile.UpdateFestival(date.AddYears(1));
                    Tests.Check(profile.Today==day && profile.TryGreet(),"annual return "+day.Name);
                }
            }

            File.WriteAllText(file,"DesktopCalls=false\nQuiet=1\nFestivalGreeting=9223372036854775807");
            var pet=new PetWindow(file);
            try
            {
                // Start from an ordinary day even when this test runs on a holiday.
                pet.UpdateFestival(dates[0].AddDays(-1));
                pet.sprite.Dress(null);
                for(int i=0;i<days.Length;i++)
                {
                    pet.state.Personality.Quiet=false;
                    pet.controller.Behavior.Sleep();
                    pet.UpdateFestival(dates[i]);
                    pet.CheckIdleEvents();
                    Tests.Check(pet.controller.Behavior.IsAsleep && !pet.sprite.ChangingHat &&
                        pet.state.Personality.GreetingDue,"sleep through midnight without losing the welcome");
                    pet.controller.Behavior.Wake();
                    pet.FinishFestivalPose();
                    pet.CheckIdleEvents();
                    Tests.Check(pet.sprite.ChangingHat && pet.sprite.Worn==days[i],"wake before changing hats");
                    pet.sprite.AdvanceHat(.8);
                    pet.CheckIdleEvents();
                    Tests.Check(!pet.messageTimer.IsEnabled && pet.state.Personality.GreetingDue,"finish dressing before greeting");
                    pet.sprite.AdvanceHat(1);
                    pet.CheckIdleEvents();
                    Tests.Check(pet.speech.Text==days[i].Greeting && pet.controller.Behavior.Animation==days[i].Action,
                        "desktop greeting and animation "+days[i].Name);
                    var saved=PetAttributes.Load(file).Personality;
                    saved.UpdateFestival(dates[i]);
                    Tests.Check(!saved.GreetingDue,"desktop saves the welcome before exit");
                    pet.FinishFestivalPose();
                    pet.CheckIdleEvents();
                    Tests.Check(!pet.messageTimer.IsEnabled && !pet.sprite.ChangingHat,"no repeated greeting or outfit change");
                    pet.state.Personality.Quiet=true;
                    pet.RefreshStatus();
                    pet.controller.Mouse.Down(new Point(),true,10*i);
                    pet.controller.Mouse.Up(10*i+.1);
                    Tests.Check(pet.speech.Text==days[i].Reply(i+1) && days[i].Reply(i+1)!=days[i].Reply(i+2),
                        "quiet mode still answers head pats");
                    Tests.Check(pet.modeText.Text==days[i].Name && pet.sprite.DecorationRise>0 &&
                        Canvas.GetTop(pet.speechBubble)+pet.speechBubble.DesiredSize.Height<=
                        pet.controller.StandingBounds.Top-pet.sprite.DecorationRise,"room for hat and dialogue");
                    pet.UpdateFestival(dates[i].AddDays(1));
                    pet.CheckIdleEvents();
                    Tests.Check(!pet.sprite.ChangingHat,"wait for the pat to finish before removing hat");
                    pet.FinishFestivalPose();
                    pet.CheckIdleEvents();
                    Tests.Check(pet.sprite.ChangingHat,"remove hat after midnight");
                    pet.sprite.AdvanceHat(1.5);
                    Tests.Check(pet.sprite.Worn==null && pet.sprite.DecorationRise==0,"normal desktop returns");
                }
            }
            finally {pet.Close();}
            using(var assets=new AssetManager(AppDomain.CurrentDomain.BaseDirectory))
            {
                CheckHatMotion(assets,days);
                CheckOutfits(assets,days);
            }
        }

        private void FinishFestivalPose()
        {
            messageTimer.Stop();
            speechBubble.Visibility=Visibility.Collapsed;
            for(int step=0;step<60 && controller.Behavior.State!=PetMode.Idle;step++)
                controller.Behavior.Update(.1,false,100,0,800,true);
            Tests.Check(controller.Behavior.State==PetMode.Idle,"return to idle after a festival action");
        }

        private static void CheckHatMotion(AssetManager assets,Festival[] days)
        {
            var dog=new SpriteRenderer();
            dog.Configure(assets);
            dog.SetFrame(assets["Idle"].Frames[0]);
            dog.Measure(new Size(dog.Width,dog.Height));
            dog.Arrange(new Rect(0,0,dog.Width,dog.Height));
            var bare=Tests.RenderSprite(dog);
            int feet=(int)(dog.Height-32)*(int)dog.Width*4;
            foreach(var day in days)
            {
                dog.Dress(day);
                var still=Tests.RenderSprite(dog);
                dog.Dress(null);
                dog.ChangeHat(day);
                Tests.Check(dog.ChangingHat && !dog.OpaqueAt(new Point(96,49)),"no floating hat hit target");
                for(int i=0;i<36;i++)
                {
                    Tests.Check(dog.ChangingHat,"wear lasts 1.8 seconds");
                    var pose=Tests.RenderSprite(dog);
                    Tests.Check(pose.Skip(feet).SequenceEqual(bare.Skip(feet)),"feet planted during catch");
                    dog.AdvanceHat(.05);
                }
                Tests.Check(!dog.ChangingHat && dog.Worn==day && Tests.RenderSprite(dog).SequenceEqual(still),
                    "hat settles at the fitted position "+day.Name);
                dog.ChangeHat(null);
                for(int i=0;i<30;i++)
                {
                    Tests.Check(dog.ChangingHat,"removal lasts 1.5 seconds");
                    var pose=Tests.RenderSprite(dog);
                    Tests.Check(pose.Skip(feet).SequenceEqual(bare.Skip(feet)),"feet planted during head shake");
                    if(i==8 || i==16)Tests.Check(!pose.SequenceEqual(still) && !pose.SequenceEqual(bare),"shake and flight");
                    dog.AdvanceHat(.05);
                }
                Tests.Check(!dog.ChangingHat && dog.Worn==null && dog.DecorationRise==0 &&
                    Tests.RenderSprite(dog).SequenceEqual(bare),"remove without residual stars "+day.Name);
            }
            dog.ChangeHat(days[0]);dog.AdvanceHat(.71);dog.Dress(null);
            Tests.Check(!dog.ChangingHat && Tests.RenderSprite(dog).SequenceEqual(bare),"interrupt mid-air");
            dog.Release();
        }

        private static void CheckOutfits(AssetManager assets,Festival[] days)
        {
            var strip=new Canvas{Width=640,Height=194};
            string[] colors={"#FCE2D7","#DDEEF3","#FFEDCD","#E4EDCD"};
            var poses=new[]{assets["Wave"].Frames[4],assets["Petting"].Frames[3],
                assets["Jump"].Frames[4],assets["Idle"].Frames[0]};
            for(int i=0;i<days.Length;i++)
            {
                var tile=new Canvas{Width=160,Height=194,Background=Color(colors[i])};
                strip.Children.Add(tile);Canvas.SetLeft(tile,160*i);
                var dog=new SpriteRenderer();
                dog.Configure(assets);
                dog.SetFrame(poses[i]);
                var point=new Point(96,49);
                Tests.Check(!dog.OpaqueAt(point),"clear space before changing");
                dog.Dress(days[i]);
                Tests.Check(dog.OpaqueAt(point) && dog.IsHead(point) && !dog.OpaqueAt(new Point(60,32)),
                    "only solid hat pixels count as head "+days[i].Name);
                dog.SetFrame(poses[i],null,true);
                Tests.Check(dog.OpaqueAt(point),"mirrored hat");
                dog.SetFrame(poses[i]);
                tile.Children.Add(dog);Canvas.SetLeft(dog,-16);Canvas.SetTop(dog,-10);
                var label=new TextBlock{Text=days[i].Name,Foreground=Color("#543525"),FontWeight=FontWeights.Bold,
                    FontFamily=new FontFamily("Microsoft YaHei"),FontSize=14,Width=160,TextAlignment=TextAlignment.Center};
                tile.Children.Add(label);Canvas.SetTop(label,162);
            }
            strip.Measure(new Size(strip.Width,strip.Height));
            strip.Arrange(new Rect(strip.DesiredSize));
            strip.UpdateLayout();
            JournalTests.SaveProof(strip,"festivals",192);
        }
    }
}
