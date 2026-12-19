using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet
{
    internal static class JournalTests
    {
        static void Check(bool ok,string message){Tests.Check(ok,"journal: "+message);}
        sealed class Lowest : Random
        {
            public override int Next(int max){return 0;}
        }
        internal static void Click(TravelBook book,params string[] labels)
        {
            foreach(string label in labels){
                Button b=DiningTests.Find(book.Surface,label);
                Check(b!=null && b.IsEnabled,"click "+label);
                b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,b));
            }
        }

        internal static void Run(string file)
        {
            var now=DateTime.UtcNow;
            var start=now.AddHours(-14);
            var routes=Destination.Routes;
            var cape=routes.Single(r=>r.IsCape);
            Check(routes.SelectMany(r=>r.Souvenirs).OrderBy(i=>i).SequenceEqual(Enumerable.Range(0,28)) &&
                Expedition.Stories.Length==28 && routes.Select(r=>r.Snack).Distinct().Count()==7,"all collectibles assigned once");
            for(int i=1;i<=3;i++){
                File.WriteAllText(file,"TripUtc="+start.Ticks+"\nTripRoute="+i+"\nTripGift=10\nTreasure=3,7\nFoodLast=18\nFoodStreak=2");
                var old=PetAttributes.Load(file);
                Check(old.Trip.DueUtc==start.AddHours(new[]{2,6,12}[i-1]) && old.FinishTrip(now,false)
                    && old.Trip.Last==10 && old.Trip.Counts[1]==7 && old.Trip.FoodFound[old.Trip.LastRoute.Specialty]>=1 &&
                    routes.All(r=>old.Trip.Record(r).Visits==0),"original route "+i);
                Check(old.Save(file) && File.ReadAllLines(file).Contains("LastDish=1"),"old dish streak migration");
            }
            var seed=new Random(57);
            foreach(var place in routes)
            {
                int snacks=0;
                var pantry=new Pantry();
                pantry.Read("FoodSeed","714");
                bool local=true;
                for(int i=0;i<500;i++){
                    var food=pantry.BringHome(start.AddSeconds(i),false,0,place);
                    int supplies=FoodCatalog.Common.Where(id=>id!=place.Specialty).Sum(id=>food[id]);
                    local &= food[place.Specialty]>=1 && food[place.Specialty]<=2 && supplies>=1 && supplies<=2 &&
                        food[place.Snack]<=1 && food.Sum()==food[place.Specialty]+supplies+food[place.Snack]+food[11];
                    snacks+=food[place.Snack];
                }
                Check(local && snacks>105 && snacks<195,"local supplies and snack probability "+place.Name);
                var p=new PetAttributes();
                p.Trip.Counts[place.Souvenirs[0]]=1;
                p.Trip.Start(p,start,new Lowest(),place);
                Check(p.FinishTrip(now,false) && p.Trip.Last==place.Souvenirs[1],"first visit prefers a missing souvenir");
                Check(p.Trip.Record(place).FirstVisit==start.AddHours(place.Hours).ToLocalTime().Date,"stamp date uses due date");
            }

            var pet=new PetAttributes();
            var first=routes[0];
            for(int i=0;i<5;i++)
            {
                pet.Trip.Start(pet,start,new Lowest(),first);
                Check(pet.FinishTrip(now,false) && pet.Trip.Last==first.Souvenirs[i==4?1:0],"pity on fourth repeat");
                Check(!pet.Trip.Claim(()=>false) && pet.Trip.HasGift && pet.Trip.Claim(()=>pet.Save(file)),"claim failure and retry");
                pet=PetAttributes.Load(file);
                Check(pet.Trip.Record(first).Visits==i+1 && !pet.FinishTrip(now,false),"persistent visits");
            }

            var art=new TravelArt();
            CheckSilhouettes(art);
            Destination selected=null;
            bool recall=false;
            var book=new TravelBook(pet.Trip,art.Standing,(call,route)=>{selected=route;recall=call;});
            pet.Trip.Boost=-3;
            Click(book,"星眠湖","翻面读信","特产与纪念品","看明信片");
            Capture(book,"harvest");
            pet.Trip.Boost=3;
            Click(book,"落樱溪谷");
            book.RefreshBenefit();
            Capture(book,"quick");
            pet.Trip.Boost=0;
            Click(book,"晚霞海岸");
            Capture(book,"travel");
            Click(book,"翻面读信");
            Capture(book,"letter");
            Click(book,"下一张明信片","上一张明信片","风铃花岬","出发去旅行");
            Check(selected==cape && !recall,"select cape");
            pet.Trip.Start(pet,now,seed,cape);
            book.Refresh();
            Capture(book,"away");
            Check(!DiningTests.Find(book.Surface,"落樱溪谷").IsEnabled && DiningTests.Find(book.Surface,"出发去旅行")==null,
                "trip destination locked");
            Click(book,"提前叫回","继续旅行","提前叫回","确认叫回");
            Check(recall && selected==cape && pet.FinishTrip(now,true) && pet.Trip.Record(cape).Visits==0,"early recall no stamp");
            book.Close();

            for(int visit=1;visit<=10;visit++)
            {
                Check(pet.Trip.Start(pet,start,seed,cape) && pet.Save(file),"pending trip");
                pet=PetAttributes.Load(file);
                Check(pet.FinishTrip(now,false) && pet.Trip.HasGift && !pet.FinishTrip(now,false) &&
                    pet.Trip.Record(cape).Visits==visit,"cape arrival exactly once");
                Check(visit>3 || (pet.Trip.Last==27)==(visit==3),"reserved photograph");
                if(visit==1){
                    book=new TravelBook(pet.Trip,art.Standing,(a,b)=>{});
                    Capture(book,"return");
                    Click(book,"收到了新印章和小白的来信");
                    Capture(book,"welcome");
                    Click(book,"返回花岬","返回印章册","风铃花岬","小白的来信");
                    book.Close();
                }
                Check(pet.Trip.Claim(()=>pet.Save(file)) && !pet.Trip.HasGift,"claim after arrival");
                if(visit==4 || visit==5){
                    book=new TravelBook(pet.Trip,art.Standing,(a,b)=>{});
                    Check((DiningTests.Find(book.Surface,"看原图")!=null)==(visit==5),"duo unlock visit");
                    if(visit==5){
                        Capture(book,"together");
                        Click(book,"看原图","看合影");
                    }
                    book.Close();
                }
            }
            pet=PetAttributes.Load(file);
            book=new TravelBook(pet.Trip,art.Standing,(a,b)=>{});
            Click(book,"印章册");
            Capture(book,"album");
            Click(book,"风铃花岬","双人拍立得");
            Capture(book,"place");
            Click(book,"第十次的信","返回花岬","看合影","让它选","印章册","归来记录");
            book.Close();

            var hungry=new PetAttributes();
            var empty=DiningTests.Open(hungry,file,(meal,text)=>{});
            book=new TravelBook(hungry.Trip,art.Standing,(a,b)=>{selected=b;});
            empty.PreviewTrip=book.Preview;
            DiningTests.Click(empty,"美食图鉴","未获得 19","查看晚霞海岸明信片");
            Click(book,"出发去旅行");
            Check(selected==routes[2] && !hungry.Trip.Away,"guide previews snack destination without departing");
            book.Close();
            empty.Close();

            var full=new Expedition();
            for(int i=0;i<full.Counts.Length;i++) full.Counts[i]=1;
            book=new TravelBook(full,art.Standing,(a,b)=>{});
            Click(book,"印章册");
            foreach(var route in routes){
                Click(book,route.Name);
                foreach(int id in route.Souvenirs){
                    Click(book,Expedition.Names[id]);
                    Capture(book,"gift"+id);
                }
                Click(book,"返回印章册");
            }
            book.Close();

            var stocked=new PetAttributes {Hunger=20};
            stocked.Food.Read("FoodStock",string.Join(",",Enumerable.Repeat(1,FoodCatalog.Count)));
            Meal eaten=null;
            var panel=DiningTests.Open(stocked,file,(meal,text)=>eaten=meal);
            DiningTests.Click(panel,"美食图鉴","济州蜜橘","食物篮","点心","济州蜜橘","直接喂食");
            Check(eaten!=null && eaten.Food==23 && stocked.Food.Quantity(23)==0,"travel snack feeding");
            panel.Close();
        }

        static void CheckSilhouettes(TravelArt art)
        {
            var trip=new Expedition();
            var book=new TravelBook(trip,art.Standing,(a,b)=>{});
            Click(book,"印章册","星眠湖");
            Capture(book,"unknown");
            foreach(string rank in Expedition.Ranks)
            {
                string label=rank+" · 未知";
                Click(book,label);
                var tile=(Canvas)DiningTests.Find(book.Surface,label).Content;
                Check(tile.Children.OfType<Image>().Single().Opacity<1 &&
                    tile.Children.OfType<Border>().Select(b=>b.Child).OfType<TextBlock>().Any(t=>t.Text=="未知"),
                    "unknown silhouette and caption "+rank);
                var text=book.Surface.Children.OfType<Border>().Select(b=>b.Child).OfType<TextBlock>().Select(t=>t.Text);
                foreach(int id in Destination.Find(106).Souvenirs)
                    Check(DiningTests.Find(book.Surface,Expedition.Names[id])==null &&
                        !text.Any(s=>s.Contains(Expedition.Names[id]) || s.Contains(Expedition.Stories[id])),"hidden item "+id);
            }
            trip.Read("LastGift","7");
            trip.Read("AwaitingClaim","1");
            Click(book,"史诗 · 未知");
            Check(trip.Claim(()=>true),"collect from silhouette");
            book.Refresh();
            Click(book,"印章册","星眠湖","星星碎片");
            Check(DiningTests.Find(book.Surface,"史诗 · 未知")==null && DiningTests.Find(book.Surface,"传说 · 未知")!=null,
                "only the claimed souvenir is revealed");
            Capture(book,"discovered");
            book.Close();
        }

        internal static void Capture(TravelBook book,string name)
        {
            Canvas root=book.Surface;
            root.Measure(new Size(540,664));
            root.Arrange(new Rect(0,0,540,664));
            root.UpdateLayout();
            foreach(Border box in root.Children.OfType<Border>()){
                var text=box.Child as TextBlock;
                if(text==null)continue;
                var probe=new TextBlock {Text=text.Text,FontFamily=text.FontFamily,FontSize=text.FontSize,TextWrapping=text.TextWrapping};
                TextOptions.SetTextFormattingMode(probe,TextFormattingMode.Display);
                probe.Measure(new Size(box.Width,double.PositiveInfinity));
                Check(probe.DesiredSize.Height<=box.Height+1,"text fits "+name+" / "+text.Text);
            }
            SaveProof(root,name,96);
        }

        internal static void SaveProof(Canvas root,string name,int dpi)
        {
            string dir=Environment.GetEnvironmentVariable("XJM_JOURNAL_PROOFS");
            if(string.IsNullOrEmpty(dir)) return;
            var image=new RenderTargetBitmap((int)Math.Ceiling(root.Width*dpi/96),(int)Math.Ceiling(root.Height*dpi/96),dpi,dpi,PixelFormats.Pbgra32);
            image.Render(root);
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(image));
            using(var stream=File.Create(Path.Combine(dir,name+".png")))png.Save(stream);
        }
    }
}
