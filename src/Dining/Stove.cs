using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using XiaoJiMaoDesktopPet.Kitchen;

namespace XiaoJiMaoDesktopPet.Combined
{
    internal sealed partial class DiningPanel
    {
        void PutInPot(int food)
        {
            if(Locked||pet.Trip.Away||Raw(food)<0)return;
            receipt=null;tab=Tab.Stove;offset=filter=variant=0;
            note=k.Add(Raw(food))?"":k.Count==4?Lang.T("锅里已经放满了，取回一份就能换食材。"):Lang.T("这份食材已经在锅里了。");
            Render();
        }
        void Shuffle()
        {
            if(Locked)return;
            int length=random.Next(2,5);
            var ids=new List<int>();
            for(int j=0;j<length;j++){
                var available=Enumerable.Range(0,Cooking.Names.Length)
                    .Where(i=>k.Unlimited(i)||ids.Count(v=>v==i)<k.Quantity(i)).ToArray();
                ids.Add(available[random.Next(available.Length)]);
            }
            receipt=null;k.Pick(ids.ToArray());note="";Render();
        }
        void Start()
        {
            if(Locked||!k.Begin())return;
            receipt=null;started=clock;note="";scene.Elapsed=0;
            AnimateCooking("Expect");Render();
        }
        void Decide(bool keep)
        {
            var cooked=result;
            if(cooked==null)return;
            if(!k.Decide(keep)){note=k.Feedback;Render();return;}
            if(keep){
                receipt=cooked;
                note=Lang.T("可以继续做下一锅，或到食物篮喂食。");
            }else note=Lang.T("已丢弃「")+cooked.Name+Lang.T("」，图鉴已更新。");
            Render();
        }
        void DecisionButton(bool keep,int x,int width)
        {
            string label=keep?Lang.T("保留"):Lang.T("丢弃");
            var tile=new Canvas();
            Pic(tile,marks[keep?7:12],(width-68)/2,14,24);
            Write(tile,label,(width-68)/2+32,0,44,52,17,keep?White:Rust,true);
            var b=ActionTile(body,label,tile,x,551,width,54,()=>Decide(keep),
                keep?Pine:"#FFF1E8",keep?"Transparent":"#EBCAB4");
            b.ToolTip=keep?Lang.T("放入食物篮，稍后再喂"):Lang.T("丢弃这一份，保留图鉴进度");
        }
        void Reveal()
        {
            var r=result;
            int made=k.Made(r.Id);
            string stamp=made==1?Lang.T("首次出锅"):Lang.T("做过 ")+made+Lang.T(" 次");
            Box(body,R+26,108,86,27,White,"Transparent",9);
            Write(body,stamp,R+26,108,86,27,13,r.Bad?Rust:Pine,true,true);
            if(r.Loves>0){
                Box(body,R+273,108,99,27,"#FFF5EA","Transparent",9);
                Pic(body,Sprites.Heart,R+280,114,15);
                Write(body,Lang.T("最爱 +")+r.Loves*25+"%",R+299,108,74,27,12,Heart,true);
            }
            Write(body,r.Name,R+17,327,364,46,25,r.Bad?Rust:Ink,true,true);
            Write(body,Cooking.ListFood(r.Items),R+18,370,362,27,14,Muted,false,true);
            Box(body,R+20,409,358,125,r.Bad?"#F6ECF4":"#EFF5E5");
            int first=r.Bonus==0?R+145:R+76;
            Pic(body,marks[0],first,423,22);
            Write(body,Lang.T("饱腹 +")+r.Hunger,first+30,416,106,36,17,Pine,true);
            if(r.Bonus!=0){
                int symbol=Array.IndexOf(Stats,Lang.T(r.Attribute));
                Pic(body,marks[symbol],R+220,423,22);
                Write(body,Lang.T(r.Attribute)+(r.Bonus<0?" ":" +")+r.Bonus,R+250,416,112,36,17,r.Bad?Rust:Pine,true);
            }
            Rule(body,R+38,459,322);
            if(r.Kind>0){
                Pic(body,marks[EffectIcon(r.Kind)],R+151,471,20);
                Write(body,r.Effect,R+179,465,103,32,16,Pine,true);
            }else Write(body,r.Bad?r.Detail:Lang.T("无额外效果"),R+25,465,348,32,15,r.Bad?Rust:Muted,true,true);
            Write(body,r.Bad?Lang.T("吃下才会扣心情，丢弃没有惩罚。"):r.Kind==0&&!r.Cancelled?
                Lang.T("从食物篮喂给小鸡毛后生效。"):r.Detail,R+24,496,350,27,13,Muted,false,true);
            DecisionButton(true,R+20,212);DecisionButton(false,R+244,134);
        }
        void Stove()
        {
            scene.Active=k.Busy&&result==null?k.Items:null;scene.Result=result;
            Put(body,scene,R+16,98,366,222);
            scene.InvalidateVisual();
            if(result!=null){Reveal();return;}
            Write(body,Lang.T("锅中食材"),R+20,331,100,36,19,Ink,true);
            Box(body,R+112,336,58,26,Mint,"Transparent",8);
            Write(body,k.Count+" / 4",R+112,335,58,27,14,Pine,true,true);
            Btn(body,Lang.T("清空"),R+311,333,67,32,()=>{k.Clear();note="";Render();},Cream,Muted,!Locked&&k.Count>0,13);
            for(int i=0;i<4;i++){
                int x=R+20+92*i,index=i;
                if(i>=k.Count){
                    Box(body,x,380,82,88,"#FAF3E5",Line);
                    Write(body,"+",x,377,82,88,29,"#BB9F70",false,true);
                }else{
                    int id=k.Items[i];var t=new Canvas();
                    Pic(t,Sprites.Food[id],15,5,50);
                    Write(t,Cooking.Names[id],0,56,80,24,13,Ink,true,true);
                    if(!k.Busy)Write(t,"×",61,0,19,19,13,Muted,true,true);
                    ActionTile(body,Lang.T("取回第")+(i+1)+Lang.T("份"),t,x,380,82,88,()=>{
                        k.Remove(index);note="";Render();
                    },"#FFF2D5","#E7BE7A",!k.Busy);
                }
            }
            if(receipt!=null){
                Box(body,R+20,480,358,56,Mint);
                Pic(body,Sprites.Meals[receipt.Id],R+27,485,46);
                Write(body,receipt.Name,R+82,484,170,23,15,Pine,true);
                Write(body,Lang.T("已放入食物篮"),R+82,508,166,22,13,Muted);
                Btn(body,Lang.T("去食物篮"),R+268,490,99,36,()=>Open(Tab.Basket),White,Pine,true,14);
            }else if(k.Busy){
                Write(body,Lang.T("咕嘟咕嘟……"),R+20,475,358,33,14,Pine,true,true);
                Box(body,R+22,513,354,10,Cream,"Transparent",5);
                progress=Box(body,R+22,513,0,10,"#E99544","Transparent",5);
            }else{
                string words=k.Warn?Lang.T("上次这锅煮出了糟糕的料理，换一样试试？"):
                    k.Count<2?Lang.T("每锅放 2～4 份食材，同一种可以放好几份。"):Lang.T("食材已就位，开锅后揭晓！");
                if(k.Warn)Box(body,R+20,483,358,48,"#FFE4D8","Transparent",10);
                Write(body,words,R+20,483,358,48,14,k.Warn?Rust:Muted,k.Warn,true);
            }
            Btn(body,k.Busy?Lang.T("烹饪中…"):k.Warn?Lang.T("还是要煮"):Lang.T("开始烹饪"),R+20,551,358,54,Start,k.Warn?Rust:Pine,White,!k.Busy&&k.Count>=2,17);
        }

        void Guide()
        {
            if(!Seen(pick)){
                Plate(Cooked(pick)?Sprites.Lid:masks[pick]);
                DetailTitle(Cooked(pick)?Lang.T("未发现的料理"):Lang.T("未获得的食物"),"",false);
                if(!Cooked(pick))Field(0,Lang.T("获取途径"),Source(pick),7);
                Info(Cooked(pick)?Lang.T("第一次出锅后，就能查看这道菜的典型做法。"):Lang.T("获得后就能看到名字和图标，试喂后记录口味。"));
                if(!Cooked(pick) && TravelLink())return;
                Btn(body,Cooked(pick)?Lang.T("去做菜"):Lang.T("查看补给"),R+21,553,356,49,()=>Open(Cooked(pick)?Tab.Stove:Tab.Supply),Pine,White,!view.Away||!Cooked(pick));
                return;
            }
            Plate(Picture(pick));
            if(!Cooked(pick)){
                DetailTitle(NameOf(pick),view.Taste[pick]??Lang.T("尚未试喂"),view.Taste[pick]==Lang.T("最爱"));
                Field(0,Lang.T("喂食效果"),Direct(pick),0);Field(1,Lang.T("尝过次数"),view.Tasted[pick]+Lang.T(" 次"),8);
                Field(2,Lang.T("获取途径"),Source(pick),7);
                Info(view.Comments[pick]??Lang.T("还没尝过，试着喂一次吧。"));
                Btn(body,Lang.T("去食物篮"),R+21,553,356,49,()=>{tab=Tab.Basket;filter=0;Locate();Render();});
                return;
            }
            int id=pick-FirstDish;
            var r=k.Example(id);
            DetailTitle(r.Name,Lang.T("做过 ")+k.Made(id)+Lang.T(" 次"),false);
            Write(body,r.Bad?Lang.T("失败搭配示例"):Lang.T("典型做法"),R+22,350,342,28,14,Muted,true);
            int pos=0;
            foreach(var g in r.Items.GroupBy(v=>v)){
                int x=R+21+89*pos++;
                Box(body,x,381,82,83,Cream,"Transparent",10);
                Pic(body,Sprites.Food[g.Key],x+18,385,46);
                Write(body,Cooking.Names[g.Key]+(g.Count()>1?" ×"+g.Count():""),x,434,82,24,12,Ink,true,true);
            }
            Write(body,r.Stats,R+22,470,350,34,16,r.Bad?Rust:Pine,true);
            Write(body,(r.Kind>0?r.Effect+"   ":"")+r.Detail,R+22,502,358,32,13,Muted);
            Btn(body,k.Left(id)==0?Lang.T("暂无成品"):Lang.T("取用成品 · ")+k.Left(id)+Lang.T(" 份"),R+21,553,172,49,()=>{
                tab=Tab.Basket;filter=3;variant=0;Locate();note="";Render();
            },Mint,Pine,k.Left(id)>0);
            Btn(body,k.Available(r.Items)?Lang.T("复做"):Lang.T("缺少食材"),R+205,553,172,49,()=>{
                if(k.Pick(r.Items)){tab=Tab.Stove;offset=0;note=Lang.T("已放入典型做法的食材，可以继续调整。");Render();}
            },Pine,White,!view.Away&&k.Available(r.Items),16);
        }

        void Supplies()
        {
            Box(body,L,82,848,542,White,Line,17);
            Write(body,Lang.T("今日的野餐篮"),L+18,98,812,41,22,Ink,true,true);
            Write(body,view.Claimed?Lang.T("今天的补给已放进食物篮。"):Lang.T("每天保底 5 份可入锅食材，还有机会获得额外奖励。"),L+18,141,812,30,14,Muted,false,true);
            var art=Enumerable.Range(0,FirstDish).Select(i=>Seen(i)?icons[i]:masks[i]).ToArray();
            Put(body,new Viewbox {Child=Picnic.Draw(art,view.Parcel)},L+154,183,540,213);
            var foods=Enumerable.Range(0,FirstDish).Where(i=>view.Parcel[i]>0).ToArray();
            int columns=4,step=186;
            int firstRowY=foods.Length>columns?398:424;
            for(int i=0;i<foods.Length;i++){
                int row=i/columns;
                int inRow=Math.Min(columns,foods.Length-row*columns);
                int x=L+424-step*inRow/2+i%columns*step;
                int y=firstRowY+row*53;
                int id=foods[i];
                Box(body,x,y,178,46,Cream,"Transparent",10);
                Pic(body,art[id],x+8,y+3,40);
                string name=Seen(id)?NameOf(id):Lang.T("未知食物");
                Write(body,name+" ×"+view.Parcel[id],x+56,y,116,46,14,Ink,true);
            }
            Btn(body,view.Claimed?Lang.T("去食物篮看看"):Lang.T("领取今日补给"),L+224,514,400,53,delegate{
                if(view.Claimed){if(foods.Length>0)pick=foods[0];Open(Tab.Basket);}
                else{
                    var now=DateTime.Now;
                    if(day!=now.Date)note=Lang.T("今天的补给已更新，请重新领取。");
                    else note=pet.Food.Claim(now,k.Save)?Lang.T("已收到 ")+view.Parcel.Sum()+Lang.T(" 份补给，食物篮和厨房已同步。"):Lang.T("未能保存，补给仍可领取。");
                    Render();
                }
            },Pine,White,true,16);
            Write(body,Lang.T("每日 00:00 更新"),L+27,573,794,32,13,Muted,false,true);
        }
    }
}
