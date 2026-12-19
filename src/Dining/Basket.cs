using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XiaoJiMaoDesktopPet.Kitchen;

namespace XiaoJiMaoDesktopPet.Combined
{
    internal sealed partial class DiningPanel
    {
        int[] Choices()
        {
            if(tab==Tab.Stove)return FoodCatalog.Ingredients;
            var food=Enumerable.Range(0,FirstDish);
            var dishes=Enumerable.Range(1,Cooking.Dishes.Length).Select(i=>FirstDish+i%Cooking.Dishes.Length);
            if(tab==Tab.Guide)return (recipes?dishes:food).ToArray();
            var owned=dishes.Where(i=>Count(i)>0);
            switch(filter){
                case 1:return FoodCatalog.Ingredients;
                case 2:return food.Where(i=>Raw(i)<0).ToArray();
                case 3:return owned.ToArray();
                default:return food.Take(FoodCatalog.FirstTravelSnack).Concat(owned).Concat(food.Skip(FoodCatalog.FirstTravelSnack)).ToArray();
            }
        }
        void Locate()
        {
            var ids=Choices();
            if(!ids.Contains(pick))pick=ids.Length==0?-1:ids[0];
            offset=tab==Tab.Basket?Math.Max(0,Array.IndexOf(ids,pick))/20*20:0;
        }
        void Select(int n)
        {
            if(Locked)return;
            if(tab==Tab.Stove){PutInPot(n);return;}
            pick=n;variant=0;note="";Render();
        }
        void ChangeFilter(int n)
        {
            if(Locked)return;
            if(tab==Tab.Guide)recipes=n==1;
            else filter=n;
            note="";offset=variant=0;
            var ids=Choices();
            if(!ids.Contains(pick))pick=ids.Where(Seen).DefaultIfEmpty(ids.Length>0?ids[0]:-1).First();
            Locate();Render();
        }
        void SwitchPage(int amount)
        {
            int[] ids=Choices();
            offset=Math.Max(0,Math.Min((ids.Length-1)/20*20,offset+amount));
            pick=ids[offset];variant=0;note="";Render();
        }
        void DrawGrid()
        {
            bool stove=tab==Tab.Stove,guide=tab==Tab.Guide;
            if(stove){
                Write(body,Lang.T("食材篮"),L+19,97,105,34,20,Ink,true);
                Pic(body,Sprites.Heart,L+(Lang.English?139:101),106,16);
                Write(body,Lang.T("入锅最爱"),L+(Lang.English?161:123),97,102,34,13,Muted);
                Write(body,Lang.T("可重复添加"),L+333,97,98,34,13,Muted);
            }else{
                var names=guide?new[]{Lang.T("食物图鉴   ")+Enumerable.Range(0,FirstDish).Count(Seen)+"/"+FirstDish,
                    Lang.T("料理图鉴   ")+k.Discovered+"/21"}:new[]{Lang.T("全部"),Lang.T("原材料"),Lang.T("点心"),Lang.T("料理  ")+k.Left()};
                int w=guide?201:100;
                Box(body,L+15,98,406,41,"#F5ECDA","Transparent",11);
                for(int i=0;i<names.Length;i++){
                    int index=i;bool active=guide?i==(recipes?1:0):i==filter;
                    Btn(body,names[i],L+18+i*w,101,w-1,35,()=>ChangeFilter(index),
                        active?Pine:"Transparent",active?White:Muted,true,14);
                }
            }
            var ids=Choices();
            int cols=stove?4:guide?6:5;
            int step=cols==4?103:cols==6?69:82,rows=4,sy=stove?145:151;
            int perPage=cols*rows;
            for(int i=0;i<Math.Min(perPage,ids.Length-offset);i++){
                int id=ids[offset+i],x=L+(cols==5?16:14)+step*(i%cols),y=sy+(i/cols)*109;
                FoodTile(id,x,y,step-6,102,stove,guide);
            }
            if(stove){
                var tile=new Canvas();
                Write(tile,Lang.T("随手配一锅"),0,17,198,34,17,Pine,true,true);
                Write(tile,Lang.T("只选食材，开锅前可改"),0,53,198,25,12,Muted,false,true);
                ActionTile(body,Lang.T("随手配一锅"),tile,L+220,sy+327,200,102,Shuffle,Mint,"#C6DCB6",!Locked).Opacity=Locked?.5:1;
            }
            if(ids.Length==0){
                Pic(body,Sprites.Lid,L+170,258,96);
                Write(body,Lang.T("还没有收好的料理"),L+12,364,412,38,16,Muted,true,true);
                Btn(body,Lang.T("去做菜"),L+151,421,134,40,()=>Open(Tab.Stove),Pine,White,!view.Away);
            }
            if(tab==Tab.Basket&&ids.Length>perPage){
                Btn(body,Lang.T("上一页"),L+82,589,74,26,()=>SwitchPage(-20),Cream,Pine,offset>0,12);
                Write(body,(offset/20+1)+" / "+((ids.Length+19)/20),L+161,587,115,30,13,Muted,true,true);
                Btn(body,Lang.T("下一页"),L+281,589,74,26,()=>SwitchPage(20),Cream,Pine,offset+20<ids.Length,12);
            }else{
                string count=stove?(result!=null?Lang.T("绿色边框标出了这一锅用到的食材"):k.Busy?Lang.T("正在烹饪，请稍候…"):Lang.T("点击食材加入锅中，点击锅内食材取回")):guide?
                    (recipes?Lang.T("每道菜只收录一种典型做法"):Lang.T("获得后点亮，试喂后记录口味")):
                    filter==3?Lang.T("同一道菜可以切换不同效果"):Lang.T("共 ")+ids.Count(i=>Count(i)!=0)+Lang.T(" 种可用  ·  做好的料理也会放在这里");
                Write(body,count,L+5,585,426,31,12,Muted,false,true);
            }
        }
        void FoodTile(int id,int x,int y,int w,int h,bool stove,bool guide)
        {
            var tile=new Canvas();
            bool known=Seen(id),cooked=Cooked(id);
            bool loved=!cooked&&known&&(stove?k.Favourite(Raw(id)):view.Taste[id]==Lang.T("最爱"));
            bool chosen=stove?(result==null?k.Items:result.Items).Contains(Raw(id)):pick==id;
            int amount=stove?k.Free(Raw(id)):Count(id);
            string number=amount<0||amount==int.MaxValue?"∞":"×"+amount;
            string caption=known?NameOf(id):cooked?Lang.T("未发现"):Lang.T("未获得");
            if(!guide)Write(tile,number,w-43,1,42,20,12,Muted,true,true);
            if(loved)Pic(tile,Sprites.Heart,5,5,14);
            if(cooked&&known&&!guide)Pic(tile,marks[7],5,4,15);
            var img=known?Picture(id):cooked?Sprites.Lid:masks[id];
            int size=stove?57:52;
            var picture=Pic(tile,img,(w-size)/2-1,guide?11:17,size);
            if(!known||(!guide&&amount==0))picture.Opacity=.48;
            Write(tile,caption,0,guide?61:73,w-2,24,caption.Length>=5&&w<70?11:13,known?Ink:Muted,known,true);
            if(guide&&known)Write(tile,cooked?Lang.T("做过 ")+k.Made(id-FirstDish)+Lang.T(" 次"):view.Taste[id]??Lang.T("未试喂"),
                0,81,w-2,17,11,loved?Heart:Pine,true,true);
            var b=ActionTile(body,known?caption:caption+" "+id,tile,x,y,w,h,()=>Select(id),
                chosen?"#E6F2DA":known?"#FFFAEF":"#F4EDDE",chosen?Pine:Line,
                !stove||(!Locked&&amount>0&&k.Count<4));
            if(chosen)b.BorderThickness=new Thickness(2);
            if(stove&&(Locked||k.Count>=4))tile.Opacity=.55;
            b.ToolTip=!known?(cooked?Lang.T("做出这道料理后点亮"):Source(id)):
                stove?NameOf(id)+"  ·  "+Perk(id):guide?caption:caption+"  "+number+(amount==0?Lang.T("   已用完"):view.Away?"":Lang.T("   可拖给小鸡毛"));
            ToolTipService.SetShowOnDisabled(b,true);
            if(!stove&&!guide&&!view.Away&&known&&amount!=0)BindDrag(b,id);
        }
        internal Action<Destination> PreviewTrip;
        static Destination FoodRoute(int n)
        {
            return Array.Find(Destination.Routes,route=>n==route.Snack || (n==15 && n==route.Specialty));
        }
        static string Source(int n)
        {
            var route=FoodRoute(n);
            if(route!=null) return route.Name+Lang.T("旅行带回");
            return n==0?Lang.T("常备食物"):n==11?Lang.T("探险带回"):Lang.T("每日补给或探险获得");
        }
        bool TravelLink()
        {
            Destination route=FoodRoute(pick);
            if((route==null && pick!=11) || PreviewTrip==null) return false;
            Btn(body,route==null?Lang.T("查看旅行手帐"):Lang.T("查看")+route.Name+Lang.T("明信片"),R+21,553,356,49,
                ()=>PreviewTrip(route),Pine,White,!view.Away);
            return true;
        }
        string Perk(int n)
        {
            int id=Raw(n);
            if(id<0)return Lang.T("成品点心，可直接喂食");
            int kind=Cooking.Points[id];
            if(kind==0)return Lang.T("中性食材，不抵消其他效果");
            return new[]{"",Lang.T("轻快 +1   ·   缩短探险时间"),Lang.T("丰收 +1   ·   探险带回更多食物"),Lang.T("亲昵 +1   ·   回应邀请增加亲密")}[kind];
        }
        void Plate(BitmapSource image)
        {
            var art=FoodBook.Picture(table,366);
            art.Stretch=Stretch.Fill;
            art.Clip=new RectangleGeometry(new Rect(0,0,366,198),12,12);
            Put(body,art,R+16,98,366,198);
            Pic(body,image,R+130,125,138);
        }
        void DetailTitle(string title,string tag,bool positive)
        {
            Write(body,title,R+24,305,204,48,24,Ink,true);
            if(tag!=""){
                int width=Lang.English?Math.Min(140,tag.Length*9+26):tag.Length*14+26;
                Box(body,R+373-width,315,width,28,positive?"#FFE4DA":Mint,"Transparent",8);
                Write(body,tag,R+373-width,314,width,28,13,positive?Heart:Pine,true,true);
            }
        }
        void Field(int row,string label,string text,int icon)
        {
            int y=354+row*42;
            Pic(body,marks[icon],R+24,y+10,20);
            Write(body,label,R+53,y,Lang.English?63:80,40,14,Muted,true);
            Write(body,text,R+125,y,262,40,text.Length>17?13:14,Ink,true);
        }
        string Direct(int id)
        {
            if(view.Taste[id]==Lang.T("讨厌"))return Lang.T("小鸡毛不想吃这份食物");
            bool loved=view.Taste[id]==Lang.T("最爱");
            string gain=Lang.T("饱腹 +")+FoodCatalog.DirectNutrition(id);
            if(id==11)return gain+Lang.T("   ·   全属性提升");
            var gains=new List<string>{gain};
            int mood=FoodCatalog.DirectMood(id,loved);
            int energy=FoodCatalog.DirectEnergy(id);
            int curiosity=FoodCatalog.DirectCuriosity(id);
            if(mood>0)gains.Add(Lang.T("心情 +")+mood);
            if(energy>0)gains.Add(Lang.T("精力 +")+energy);
            if(curiosity>0)gains.Add(Lang.T("好奇 +")+curiosity);
            gains.Add(Lang.T("亲密 +")+(FoodCatalog.FeedingAffection+FoodCatalog.DirectExtraAffection(id,loved)));
            if(id==10&&!loved)gains.Add(Lang.T("随机反应"));
            return string.Join(" · ",gains);
        }
        void Info(string words)
        {
            Box(body,R+21,486,356,53,"#FAF0DD","Transparent",10);
            Write(body,words,R+32,487,334,50,words.Length>24?12:13,Muted,false,true);
        }
        void Basket()
        {
            if(pick<0){
                Plate(Sprites.Lid);DetailTitle(Lang.T("今天想做点什么？"),"",false);
                Write(body,Lang.T("试着把鸡蛋和大米放进锅里吧。"),R+25,358,340,46,15,Muted);return;
            }
            bool dish=Cooked(pick),known=Seen(pick),canEat=Count(pick)!=0&&!Acting&&!pet.IsFull&&!view.Away&&view.WaitSeconds==0;
            Plate(known?Picture(pick):masks[pick]);
            string feed=view.Away?Lang.T("探险中"):view.WaitSeconds>0?Lang.T("稍等 ")+view.WaitSeconds+Lang.T(" 秒"):pet.IsFull?Lang.T("已经吃饱"):Acting?Lang.T("稍等一下"):Count(pick)==0?Lang.T("暂无库存"):Lang.T("直接喂食");
            if(dish){
                var stacks=k.Stock(pick-FirstDish);
                variant%=stacks.Length;
                var item=stacks[variant];Recipe r=item.Food;
                DetailTitle(r.Name,r.Loves>0?Lang.T("最爱 +")+r.Loves*25+"%":Lang.T("已收好"),r.Loves>0);
                Field(0,Lang.T("喂食效果"),r.Stats,0);
                Field(1,Lang.T("料理效果"),r.Kind==0?Lang.T("无附加效果"):r.Effect,EffectIcon(r.Kind));
                if(stacks.Length>1){
                    Write(body,Lang.T("这份效果剩余 ")+item.Count+Lang.T(" 份"),R+24,439,200,36,14,Muted);
                    Btn(body,Lang.T("切换效果"),R+259,440,113,32,()=>{variant=(variant+1)%stacks.Length;Render();},Mint,Pine,true,13);
                }else Field(2,Lang.T("剩余份数"),item.Count+Lang.T(" 份"),7);
                Info(r.Bad?Lang.T("吃下才会扣心情，丢弃不影响图鉴。"):r.Detail);
                Btn(body,feed,R+21,553,218,49,FeedClicked,Pine,White,canEat,16);
                Btn(body,Lang.T("丢弃一份"),R+249,553,128,49,()=>UseDish(r,false),Cream,Rust,!Acting&&!view.Away);
                return;
            }
            bool loved=view.Taste[pick]==Lang.T("最爱");
            DetailTitle(known?NameOf(pick):Lang.T("未获得"),known?(loved?Lang.T("♥ 最爱"):view.Taste[pick]??Lang.T("尚未试喂")):Lang.T("剪影"),loved);
            if(!known){
                Field(0,Lang.T("获取途径"),Source(pick),7);
                Info(Lang.T("首次获得后，食物篮和图鉴会同时点亮。"));
                TravelLink();return;
            }
            int id=Raw(pick);
            Field(0,Lang.T("喂食效果"),Direct(pick),0);
            Field(1,Lang.T("入锅效果"),Perk(pick),id<0?7:EffectIcon(Cooking.Points[id]));
            Field(2,Lang.T("获取途径"),Source(pick),9);
            Info(view.Comments[pick]??Lang.T("还没尝过，试着喂给小鸡毛吧。"));
            bool reserved=id>=0&&Count(pick)>0&&k.Free(id)==0;
            Btn(body,reserved?Lang.T("已放入锅"):feed,R+21,553,id<0?356:173,49,FeedClicked,Pine,White,canEat&&!reserved,16);
            if(id>=0)Btn(body,reserved||k.Count==4?Lang.T("查看锅中"):Lang.T("放入锅中"),R+204,553,173,49,()=>PutInPot(pick),Amber,Ink,
                !view.Away&&!Acting&&(Count(pick)!=0||k.Count==4),16);
        }
        static int EffectIcon(int kind){return kind==1?5:kind==2?7:kind==3?1:8;}
    }
}
