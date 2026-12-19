using System;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet
{
    internal sealed partial class TravelBook
    {
        static void Seal(Canvas c,Destination route,int x,int y)
        {
            // A stepped postmark with a different central motif for each place.
            for(int inset=0;inset<=2;inset+=2)
            {
                int w=58-2*inset;
                string color=inset==0?Red:White;
                for(int i=0;i<5;i++){
                    int a=new[]{17,11,6,3,0}[i], b=new[]{0,3,6,11,17}[i];
                    Block(c,x+a+inset,y+b+inset,w-2*a,w-2*b,color);
                }
            }
            Photo(c,TreasureIcon.Frame(route.Souvenirs[route.IsCape?0:1]),x+15,y+5,28,28);
            Words(c,Lang.T("已到访"),x+3,y+31,52,18,12,Red,true);
        }

        void DrawAlbum()
        {
            Words(Surface,Lang.T("旅行印章  ")+StampTotal,46,78,232,35,22);
            Words(Surface,Lang.T("纪念品  ")+trip.Counts.Count(n=>n>0)+" / "+trip.Counts.Length,340,81,170,32,16,Pine);
            for(int i=0;i<routes.Length;i++)
            {
                int n=i;
                var place=routes[i];
                int x=(i<4?40:99)+i%4*117,y=120+i/4*164;
                var c=Hit(place.Name,x,y,108,153,()=>Select(n,Page.Place),Lang.T("查看")+place.Name+Lang.T("的纪念品和特产"));
                Block(c,0,0,108,153,Wood);Block(c,2,2,104,149,White);
                Photo(c,Card(i),6,6,96,54,false);
                if(trip.Record(place).Visits>0) Seal(c,place,25,64);
                else
                {
                    for(int k=0;k<7;k++){
                        Block(c,26+k*8,65,5,2,Tan);Block(c,26+k*8,118,5,2,Tan);
                        Block(c,26,65+k*8,2,5,Tan);Block(c,79,65+k*8,2,5,Tan);
                    }
                    Words(c,Lang.T("未到访"),26,70,56,46,14,Muted,true);
                }
                Words(c,place.Name,0,121,108,28,16,Ink,true);
            }
        }

        void Sheet()
        {
            Block(Surface,32,92,476,360,Wood);
            Block(Surface,32,88,476,362,Dark);
            Block(Surface,34,90,472,358,White);
            for(int i=0;i<27;i++)Block(Surface,44+17*i,436,10,4,i%2==0?"#d46451":"#62919a");
        }
        void DrawPlace()
        {
            Sheet();
            Photo(Surface,Card(index),48,104,144,81,false);
            Words(Surface,Place.Name,208,100,146,35,24);
            Words(Surface,Duration(),358,103,122,30,16,Pine,true);
            string visits=Record.Visits==0?Lang.T("未到访 · 完整旅行一次即可盖章"):
                Lang.T("到访 ")+Record.Visits+Lang.T(" 次 · 首访 ")+Record.FirstVisit.ToString("yyyy.MM.dd");
            Words(Surface,visits,208,136,285,24,15,Muted);
            Words(Surface,Lang.T("特产 ")+FoodCatalog.Names[Place.Specialty]+Lang.T("  ·  点心 ")+FoodCatalog.Names[Place.Snack],
                208,162,288,24,15,Pine);
            string[] colors={Muted,Green,"#4369a0","#99530d"};
            for(int i=0;i<4;i++)
            {
                int id=Place.Souvenirs[i], count=trip.Counts[id];
                string title=count>0?Expedition.Names[id]:Lang.T("未知");
                string label=count>0?title:Expedition.Ranks[i]+Lang.T(" · 未知");
                var c=Hit(label,49+i*112,198,106,112,()=>{chosen=id;Render();});
                string edge=chosen==id?Pine:Tan;
                Block(c,0,0,106,112,edge);Block(c,2,2,102,108,chosen==id?"#e4f2d7":Paper);
                Words(c,Expedition.Ranks[i]+(count>0?" ×"+count:""),2,3,102,22,14,colors[i],true);
                BitmapSource icon=TreasureIcon.Frame(id);
                Photo(c,count>0?icon:FoodBook.Mask(icon),29,24,48,48).Opacity=count>0?1:.42;
                Words(c,title,3,70,100,38,title.Length>=7?12:14,count>0?Ink:Muted,true);
            }
            string note=chosen<0?(Place.Souvenirs.Any(id=>trip.Counts[id]>0)
                ?Lang.T("点一下已收藏的纪念品，听听小鸡毛的故事。"):Lang.T("收下小鸡毛带回的礼物，就能点亮剪影。")):
                trip.Counts[chosen]>0?Expedition.Stories[chosen]:
                trip.HasGift && trip.Last==chosen?Lang.T("这件礼物还在我头顶，记得点一下收好哦。"):
                Lang.T("还没找到这件纪念品，去")+Place.Name+Lang.T("看看吧。");
            Words(Surface,note,52,315,436,51,16,Ink,true);
            Block(Surface,52,370,436,1,Tan);
            if(Place.IsCape && Record.Visits>0)
            {
                SmallButton(Lang.T("小白的来信"),53,384,120,()=>ReadCapeLetter(false));
                if(Record.Visits>=10)
                    SmallButton(Lang.T("第十次的信"),184,384,132,()=>ReadCapeLetter(true));
                else Words(Surface,Record.Visits<3?Lang.T("再去 ")+(3-Record.Visits)+Lang.T(" 次，小白有个惊喜"):
                    Record.Visits<5?Lang.T("第 5 次解锁合影明信片"):Lang.T("第 10 次还有一封信"),184,380,300,40,16,Pine);
                if(Together && Record.Visits>=10)
                    SmallButton(Lang.T("看合影"),332,384,148,()=>{duo=true;ShowPage(Page.Cards);});
            }
            else
            {
                var snack=FoodBook.FoodIcon(null,Place.Snack);
                Photo(Surface,snack,57,380,44,44);
                Words(Surface,Lang.T("完整旅行有 30% 机会带回「")+FoodCatalog.Names[Place.Snack]+Lang.T("」"),112,379,374,44,16,Pine);
            }
        }

        void ReadCapeLetter(bool special)
        {
            specialLetter=special;
            ShowPage(Page.Letter);
        }
        void DrawLetter()
        {
            Sheet();
            Words(Surface,specialLetter?Lang.T("第十次见面"):Lang.T("初次到访"),60,111,212,36,22,Pine);
            Photo(Surface,Card(specialLetter?7:index),362,103,120,68,false);
            string[] lines=specialLetter?new[]{
                Lang.T("小鸡毛，"),
                Lang.T("石墙上并排坐着的两个小印子，你发现了吗？"),
                Lang.T("一个是你的，一个是我的。"),
                Lang.T("今天你走后，我又在那儿坐了一会儿。"),
                Lang.T("等第十一次见面，我们就去看灯塔亮起来吧。")
            }:new[]{
                Lang.T("小鸡毛，"),
                Lang.T("还没看见你，我就听见你的小铃铛啦。"),
                Lang.T("本来想藏到花田里，结果一高兴就跑出来了。"),
                Lang.T("下次来，记得在白色灯塔那儿等我。"),
                Lang.T("我会带两颗最甜的橘子。")
            };
            for(int i=0;i<lines.Length;i++)
            {
                Words(Surface,lines[i],61,174+i*38,425,35,17);
                Block(Surface,60,207+i*38,417,1,Tan);
            }
            Words(Surface,Lang.T("你的朋友  小白"),304,371,185,46,18,Muted,true);
        }
        void DrawReturn()
        {
            Sheet();
            var place=trip.LastRoute;
            bool postcard=place!=null && place.HasCard;
            int n=postcard?trip.Record(place).Visits:0;
            Words(Surface,(place==null?Lang.T("旅行"):place.Name)+Lang.T(" · 归来记录"),46,103,448,42,24,Ink,true);
            if(trip.Last>=0)
            {
                Photo(Surface,TreasureIcon.Frame(trip.Last),230,149,80,80);
                Words(Surface,Lang.T("「")+Expedition.Names[trip.Last]+Lang.T("」")+(trip.HasGift?Lang.T("待领取"):Lang.T("已收藏")),56,232,428,32,18,Pine,true);
                Words(Surface,Expedition.Stories[trip.Last],60,268,420,54,16,Ink,true);
            }
            else Words(Surface,trip.Report,60,166,420,102,18,Pine,true);
            Words(Surface,trip.FoodReport,56,318,428,64,15,Muted,true);
            if(postcard && trip.Last>=0)
            {
                if(place.IsCape && (n==1 || n==10))
                    SmallButton(n==1?Lang.T("收到了新印章和小白的来信"):Lang.T("小白寄来了第十次的信"),124,386,292,()=>{index=Array.IndexOf(routes,place);ReadCapeLetter(n==10);});
                else if(place.IsCape && n==5)
                    SmallButton(Lang.T("查看合影明信片"),155,386,230,()=>Select(Array.IndexOf(routes,place),Page.Cards));
                else Words(Surface,n==1?Lang.T("盖上了第一枚「")+place.Name+Lang.T("」印章！"):Lang.T("第 ")+n+Lang.T(" 次到访 ")+place.Name,50,384,440,38,16,Red,true);
            }
        }
    }
}
