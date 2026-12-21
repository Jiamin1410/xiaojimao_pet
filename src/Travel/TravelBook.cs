using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Linq;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet
{
    internal sealed class TravelArt
    {
        internal const int Width=176, Height=176, TopMargin=32;
        internal const int FootY=130+TopMargin;
        internal readonly BitmapSource Standing;
        internal readonly BitmapSource[] Steps=new BitmapSource[6];
        internal TravelArt()
        {
            string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","expedition");
            Standing=Read(Path.Combine(folder,"standing.png"));
            BitmapSource walk=Read(Path.Combine(folder,"walk.png"));
            for(int i=0;i<Steps.Length;i++)
            {
                Steps[i]=new CroppedBitmap(walk,new Int32Rect(i*Width,0,Width,Height));
                Steps[i].Freeze();
            }
        }
        internal static BitmapImage Read(string path)
        {
            var source=new BitmapImage();
            source.BeginInit();
            source.CacheOption=BitmapCacheOption.OnLoad;
            source.UriSource=new Uri(path);
            source.EndInit();
            source.Freeze();
            return source;
        }
    }

    internal sealed partial class TravelBook : Window
    {
        enum Page { Cards, Album, Place, Letter, Return }
        static readonly Destination[] routes=Destination.Routes;
        readonly Expedition trip;
        readonly BitmapSource standing;
        readonly Action<bool,Destination> change;
        readonly Random random=new Random();
        readonly BitmapSource[] cards=new BitmapSource[8];
        internal readonly Canvas Surface=new Canvas {Width=540,Height=664,SnapsToDevicePixels=true};
        Page page;
        int index,chosen=-1;
        bool back,confirmRecall,duo,specialLetter,picked;
        TextBlock journey;
        Border progress;
        Destination Place {get{return routes[index];}}
        VisitRecord Record {get{return trip.Record(Place);}}
        string StampTotal {get{return routes.Count(r=>trip.Record(r).Visits>0)+"/"+routes.Length;}}
        bool Together {get{return Place.IsCape && Record.Visits>=5;}}
        string HomeTime {get{return trip.DueUtc.ToLocalTime().ToString("M/d HH:mm");}}

        internal TravelBook(Expedition trip,BitmapSource standing,Action<bool,Destination> change)
        {
            this.trip=trip;
            this.standing=standing;
            this.change=change;
            Title=Lang.T("小鸡毛的旅行手帐");
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            WindowStyle=WindowStyle.None;
            AllowsTransparency=true;
            Background=Brushes.Transparent;
            ResizeMode=ResizeMode.NoResize;
            Topmost=true;
            var area=SystemParameters.WorkArea;
            double scale=Math.Min(1,Math.Min((area.Width-12)/540,(area.Height-12)/664));
            Width=540*scale; Height=664*scale;
            Content=new Viewbox {Child=Surface};
            TextOptions.SetTextFormattingMode(Surface,TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(Surface,TextRenderingMode.Grayscale);
            PreviewKeyDown+=delegate(object sender,KeyEventArgs e) {
                if(e.Key==Key.Escape){
                    if(confirmRecall){confirmRecall=false;Render();}
                    else if(page!=Page.Cards) GoBack();
                    else Close();
                }
                else if(page==Page.Cards && (e.Key==Key.Left || e.Key==Key.Right)) Turn(e.Key==Key.Left?-1:1);
                else return;
                e.Handled=true;
            };
            MouseWheel+=delegate(object sender,MouseWheelEventArgs e){
                if(page==Page.Cards && !confirmRecall) Turn(e.Delta<0?1:-1);
            };
            Refresh();
        }

        BitmapSource Card(int i)
        {
            if(cards[i]==null)
            {
                string baseDir=AppDomain.CurrentDomain.BaseDirectory;
                string assetPath=Path.Combine(baseDir,"assets","expedition","postcards",string.Format("{0:D2}.jpg",i+1));
                string sourcePath=assetPath;
                if(!File.Exists(sourcePath))
                {
                    string artDir=Path.Combine(baseDir,"art","expedition","postcards");
                    if(Directory.Exists(artDir))
                    {
                        string[] matches=Directory.GetFiles(artDir,string.Format("{0:D2}-*.png",i+1));
                        if(matches.Length>0) sourcePath=matches[0];
                    }
                }
                if(!File.Exists(sourcePath))
                    throw new FileNotFoundException(Lang.T("缺少动画配置，请保留完整的 assets 文件夹"),assetPath);
                var image=new BitmapImage();
                image.BeginInit();
                image.CacheOption=BitmapCacheOption.OnLoad;
                image.DecodePixelWidth=796;
                image.UriSource=new Uri(Path.GetFullPath(sourcePath));
                image.EndInit();
                image.Freeze();
                cards[i]=image;
            }
            return cards[i];
        }

        internal void Refresh()
        {
            index=Math.Max(0,Array.IndexOf(routes,trip.Route??trip.LastRoute));
            duo=Together;
            picked=false;
            ShowPage(trip.HasGift?Page.Return:Page.Cards);
        }
        internal void RefreshBenefit() { Render(); }
        internal void Preview(Destination route)
        {
            if(!trip.Away && route.HasCard) Select(Array.IndexOf(routes,route),Page.Cards);
        }
        void ShowPage(Page target)
        {
            page=target;
            if(target==Page.Cards && trip.Away && Place!=trip.Route)
            {
                index=Math.Max(0,Array.IndexOf(routes,trip.Route));
                duo=Together;
            }
            chosen=-1;
            confirmRecall=back=false;
            Render();
        }
        void GoBack()
        {
            ShowPage(page==Page.Place?Page.Album:page==Page.Letter?Page.Place:Page.Cards);
        }
        void Select(int i,Page target,bool byPet=false)
        {
            index=(i+routes.Length)%routes.Length;
            picked=byPet;
            duo=Together;
            ShowPage(target);
        }
        void Turn(int delta) { if(!trip.Away) Select(index+delta,Page.Cards); }
        void Pick()
        {
            // Prefer a fresh stamp, but keep every other postcard in the draw.
            int[] pool=Enumerable.Range(0,routes.Length).Where(i=>i!=index)
                .SelectMany(i=>Enumerable.Repeat(i,trip.Record(routes[i]).Visits==0?3:1)).ToArray();
            Select(pool[random.Next(pool.Length)],Page.Cards,true);
        }
        void Render()
        {
            journey=null;
            progress=null;
            Surface.Children.Clear();
            Frame();
            switch(page){
                case Page.Cards: DrawCards();break;
                case Page.Album: DrawAlbum();break;
                case Page.Place: DrawPlace();break;
                case Page.Letter: DrawLetter();break;
                case Page.Return: DrawReturn();break;
            }
            Portrait();
            Dispatch();
        }

        void Dispatch()
        {
            string state=trip.Away?Lang.T("旅途中"):trip.HasGift?Lang.T("礼物待领取"):page==Page.Cards?Lang.T("准备出发"):Lang.T("翻看手帐");
            Block(Surface,414,503,8,8,trip.Away?"#459cc0":trip.HasGift?"#e98f2b":Pine);
            Words(Surface,state,427,494,78,24,14,Muted);
            if(confirmRecall)
            {
                Words(Surface,Lang.T("现在回来就没有纪念品、食物和印章了。"),136,520,360,40);
                ActionButton(Lang.T("继续旅行"),false,()=>{confirmRecall=false;Render();});
                ActionButton(Lang.T("确认叫回"),true,()=>change(true,trip.Route));
                return;
            }
            if(trip.Away)
            {
                journey=Words(Surface,"",136,515,362,42,15);
                Block(Surface,136,558,354,5,Cream);
                progress=Block(Surface,136,558,1,5,Green);
                UpdateClock();
                ActionButton(Lang.T("提前叫回"),false,()=>{confirmRecall=true;Render();});
                ActionButton(Lang.T("继续旅行"),true,Close);
                return;
            }
            string message=trip.HasGift && page==Page.Place?Lang.T("点一下我头顶的礼物，就能把它收进手帐啦！"):
                trip.HasGift?Lang.T("点一下我头顶的「")+Expedition.Names[trip.Last]+Lang.T("」，收下礼物吧！"):
                page==Page.Album?(routes.All(r=>trip.Record(r).Visits>0)?Lang.T("七枚印章都集齐啦！"):Lang.T("点开一枚印章，看看我们带回来的宝贝吧。")):
                page==Page.Letter?Lang.T("小白的信，我一封也舍不得扔。"):
                page==Page.Return?(trip.Last<0?trip.Report:Lang.T("礼物收好啦，下一趟想去哪儿？")):page==Page.Place?Place.TrailNote:
                picked?Lang.T("我选")+Place.Name+Lang.T("，就去这儿吧！"):
                duo && Together?Lang.T("这次我们一起入镜啦！"):Place.TrailNote;
            if(trip.Boost!=0 && page==Page.Cards && !trip.HasGift) message+="\n"+trip.Benefit;
            Words(Surface,message,136,517,361,45,16);
            if(trip.HasGift)
            {
                bool receipt=page==Page.Return;
                ActionButton(receipt?Lang.T("看明信片"):Lang.T("归来记录"),false,()=>{if(receipt)ShowPage(Page.Cards);else Refresh();});
                ActionButton(Lang.T("去找小鸡毛"),true,()=>change(false,null));
            }
            else if(page==Page.Album)
            {
                if(trip.Last!=Expedition.None)
                    ActionButton(Lang.T("归来记录"),false,()=>ShowPage(Page.Return));
                else ActionButton(Lang.T("让它选"),false,Pick,true);
                ActionButton(Lang.T("返回明信片"),true,()=>ShowPage(Page.Cards));
            }
            else if(page==Page.Letter || page==Page.Return)
            {
                ActionButton(Lang.T("印章册"),false,()=>ShowPage(Page.Album));
                ActionButton(Lang.T("看明信片"),true,()=>ShowPage(Page.Cards));
            }
            else
            {
                if(page==Page.Place) ActionButton(Lang.T("看明信片"),false,()=>ShowPage(Page.Cards));
                else ActionButton(Lang.T("让它选"),false,Pick,true);
                ActionButton(Lang.T("出发去旅行"),true,()=>change(false,Place));
            }
        }
        internal void UpdateClock()
        {
            if(journey==null || !trip.Away) return;
            var left=trip.DueUtc-DateTime.UtcNow;
            int mins=Math.Max(0,(int)Math.Ceiling(left.TotalMinutes));
            double fraction=Math.Max(0,Math.Min(1,1-left.TotalHours/trip.DurationHours));
            progress.Width=Math.Round(354*fraction);
            string where=trip.Route==null?Lang.T("旅行中"):trip.Route.Name;
            journey.Text=where+Lang.T("  还剩 ")+mins/60+Lang.T("时")+mins%60+Lang.T("分  ·  ")+HomeTime+Lang.T(" 到家\n")+
                (trip.Benefit!=""?trip.Benefit:fraction>.8?Lang.T("我已经在回家的路上了！"):fraction<.2?Lang.T("刚出门，背包还是轻轻的。"):Lang.T("我在路边歇一会儿。"));
            Lang.Fit(journey,362,42);
        }

        void Arrow(int x,int delta)
        {
            var c=Raised(delta<0?Lang.T("上一张明信片"):Lang.T("下一张明信片"),x,209,36,44,Gold,()=>Turn(delta));
            for(int j=0;j<5;j++)
            {
                int left=15+delta*(j*2-4);
                Block(c,left,11+j*2,6,4,Ink);
                Block(c,left,27-j*2,6,4,Ink);
            }
        }
        string Duration()
        {
            double hours=trip.Away && trip.Route!=Place?Place.Hours:trip.HoursFor(Place);
            return hours<1?Lang.T("30 分钟"):hours.ToString("0.#")+Lang.T(" 小时");
        }
        void DrawCards()
        {
            if(trip.Away && (trip.Route==null || !trip.Route.HasCard))
            {
                Sheet();
                Photo(Surface,standing,182,122,176,176);
                Words(Surface,trip.Route==null?Lang.T("小鸡毛还在旅途中"):Lang.T("小鸡毛正在")+trip.Route.Name,50,308,440,42,24,Ink,true);
                Words(Surface,Lang.T("这趟旅行按原计划回家，下次就能选明信片啦。"),50,368,440,40,16,Pine,true);
                return;
            }
            Block(Surface,65,97,416,296,"#307f4e26");
            Block(Surface,62,94,416,296,Wood);
            Block(Surface,62,92,416,296,"#da975d");
            var c=Hit(back?Lang.T("翻回正面"):Lang.T("翻面读信"),62,90,416,296,()=>{back=!back;Render();});
            double down=0;
            ((Button)c.Parent).PreviewMouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e){down=e.GetPosition(Surface).X;};
            ((Button)c.Parent).PreviewMouseLeftButtonUp+=delegate(object s,MouseButtonEventArgs e){
                double dx=e.GetPosition(Surface).X-down;
                if(Math.Abs(dx)<45) return;
                e.Handled=true;
                ((Button)s).ReleaseMouseCapture();
                Turn(dx<0?1:-1);
            };
            Block(c,0,0,416,296,Dark);Block(c,2,2,412,292,White);
            if(!back)
            {
                Photo(c,Card(duo && Together?7:index),9,9,398,224,false);
                if(Record.Visits>0) Seal(c,Place,341,167);
            }
            else
            {
                Block(c,9,9,398,224,Tan);Block(c,10,10,396,222,Paper);
                for(int j=0;j<2;j++) Block(c,32,119+j*35,352,1,Tan);
                Words(c,Lang.T("给小鸡毛"),32,42,210,32,19,Pine);
                var lines=Place.Greeting.Split('\n');
                for(int j=0;j<lines.Length;j++) Words(c,lines[j],32,86+j*35,352,32,17);
                Words(c,Place.IsCape?Lang.T("—— 小白"):Lang.T("寄自  ")+Place.Name,248,168,143,32,16,Muted,true);
                Block(c,325,27,58,48,Tan);
                for(int j=0;j<6;j++){
                    Block(c,328+j*10,25,5,52,Tan);
                    if(j<5)Block(c,323,29+j*10,62,5,Tan);
                }
                Photo(c,Card(index),329,31,50,40,false);
                for(int j=0;j<3;j++)
                    for(int i=0;i<20;i++) Block(c,263+4*i,44+j*6+(int)(3*Math.Sin(i*.6)),4,2,Red);
            }
            Words(c,Place.Name,14,235,125,49,24);
            Cut(c,135,250,18,18,Muted,4);Cut(c,137,252,14,14,White,3);
            Block(c,143,254,2,6,Muted);Block(c,143,258,5,2,Muted);
            Words(c,Duration(),160,236,100,46,16,Muted);
            Photo(c,TreasureIcon.Frame(back?8:10),295,246,26,26);
            Words(c,back?Lang.T("翻回正面"):Lang.T("翻面读信"),325,236,82,46,16,Pine);
            for(int i=0;i<24;i++)Block(c,7+17*i,286,10,4,i%2==0?"#d46451":"#62919a");
            if(!trip.Away){Arrow(18,-1);Arrow(486,1);}
            if(back) SmallButton(Lang.T("特产与纪念品"),94,263,128,()=>ShowPage(Page.Place));
            if(Together && !back) SmallButton(duo?Lang.T("看原图"):Lang.T("看合影"),81,108,86,()=>{duo=!duo;Render();});
            for(int i=0;i<routes.Length;i++)
            {
                int n=i,x=40+i*67,y=i==index?405:407;
                if(i==index)
                {
                    Block(Surface,x-3,y-3,64,49,Dark);
                    Block(Surface,x-2,y-2,62,47,"#fff0a3");
                    for(int j=0;j<4;j++)Block(Surface,x+22+j*2,y-12+j*2,14-j*4,2,Dark);
                }
                var thumb=Hit(routes[i].Name,x,y,58,43,()=>Select(n,Page.Cards),routes[i].Name+" · "+routes[i].Hours+Lang.T(" 小时"));
                if(trip.Away){
                    ((Button)thumb.Parent).IsEnabled=false;
                    if(i!=index) thumb.Opacity=.5;
                }
                Block(thumb,0,0,58,43,i==index?Pine:Wood);Block(thumb,2,2,54,39,White);
                Photo(thumb,Card(i),4,4,50,35,false);
            }
        }
    }
}
