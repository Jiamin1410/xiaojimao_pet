using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using XiaoJiMaoDesktopPet.Kitchen;

namespace XiaoJiMaoDesktopPet.Combined
{
    // Shared by the live desktop buttons and the animation into the game picker.
    internal static class ShortcutBar
    {
        internal const int Tile=92, Gap=6, Inset=7, Step=Tile+Gap, Width=2*Inset+2*Tile+Gap;
        internal const int RowHeight=36, RowStep=RowHeight+Gap, Height=2*Inset+2*RowHeight+Gap;
        internal static Rect Bounds(int index)
        {
            return new Rect(Inset+index%2*Step,Inset+index/2*RowStep,Tile,RowHeight);
        }
        static readonly Lang.Catalog NamesText=new Lang.Catalog("喂食","玩耍","探险","状态");
        internal static string[] Names { get { return NamesText.Current; } }
        internal static readonly int[] Icons={0,10,14,11};
        internal static readonly int[] Fills={0xFFE9B6,0xFFE2DC,0xD9EEDB,0xF7EFD9};
    }

    internal sealed partial class DiningPanel
    {
        static readonly Lang.Catalog StatsText=new Lang.Catalog("饱腹","亲密","心情","精力","好奇");
        static string[] Stats { get { return StatsText.Current; } }
        static readonly string[] Colors={"#E99C41","#E57378","#F1BF40","#62AACD","#AE8BCB"};

        internal static double[] Values(PetAttributes pet)
        {
            return new[]{pet.Hunger,pet.Affection,pet.Mood,pet.Energy,pet.Curiosity};
        }
        internal static string Changes(double[] before,PetAttributes pet)
        {
            var after=Values(pet);
            var delta=new System.Collections.Generic.List<string>();
            for(int i=0;i<after.Length;i++){
                double difference=Math.Round(after[i]-before[i],1);
                if(difference!=0)delta.Add(Stats[i]+" "+(difference>0?"+":"")+difference.ToString("0.#"));
            }
            return string.Join("   ",delta);
        }
        static Canvas Widget(int width,int height)
        {
            var c=new Canvas {Width=width,Height=height,SnapsToDevicePixels=true};
            PetTypography.Apply(c);
            return c;
        }

        internal static Canvas StatusCard(PetAttributes pet,string hint,bool night,string bond,Action switchLanguage=null)
        {
            var k=pet.Kitchen;
            var values=Values(pet);
            int lines=(k.Warm>0?1:0)+(pet.Trip.Boost!=0?1:0);
            int h=253+(lines>0?35+lines*27:0)+(switchLanguage==null?0:36);
            var c=Widget(272,h+4);
            Box(c,1,4,270,h,"#35755045","Transparent",18);
            Box(c,0,0,272,h,"#FFFDF4","#D5B988",17);
            Write(c,Lang.T("小鸡毛的今天"),19,8,155,40,19,Ink,true);
            if(bond!="")Write(c,bond,143,11,46,34,12,Pine,true);
            Pic(c,marks[night?13:6],194,16,20);
            Write(c,night?Lang.T("夜晚"):Lang.T("白天"),219,10,42,34,13,Muted,true);
            Rule(c,19,51,234);
            for(int i=0;i<5;i++){
                int row=62+i*29;
                Pic(c,marks[i],18,row+4,19);
                Write(c,Stats[i],45,row,Lang.English?57:41,26,14,Ink,true);
                int left=Lang.English?105:86;
                int bar=208-left;
                Box(c,left,row+7,bar,12,"#F0E6CE","Transparent",5);
                int n=i==0?pet.DisplayHunger:(int)Math.Round(values[i]);
                if(n>0)Box(c,left,row+7,Math.Max(3,(int)Math.Round(n*bar/100.0)),12,Colors[i],"Transparent",5);
                for(int j=1;j<=9;j++)Box(c,left+(int)Math.Round(bar*j/10.0),row+7,2,12,"#BFFFFDF4","Transparent",0);
                Write(c,n+"%",213,row,44,26,13,Muted,true,true);
            }
            int effect=209;
            if(lines>0){
                Rule(c,19,effect,234);
                Write(c,Lang.T("料理效果"),19,effect+4,200,25,13,Muted,true);
                effect+=31;
                if(pet.Trip.Boost!=0){
                    bool quick=pet.Trip.Boost>0;
                    int tier=Math.Abs(pet.Trip.Boost);
                    EffectRow(c,effect,quick?1:2,tier,quick?Lang.T("探险缩短 ")+(30*tier)+Lang.T(" 分钟"):
                        tier==3?Lang.T("普通、稀有各多 1 份"):Lang.T("多带 ")+tier+Lang.T(" 份普通食物"));
                    effect+=27;
                }
                if(k.Warm>0)EffectRow(c,effect,3,k.Warm,Lang.T("回应邀请还剩 ")+k.Warm+Lang.T(" 次"));
            }
            int hintY=h-42-(switchLanguage==null?0:36);
            Box(c,11,hintY,250,32,"#F9EDD4","Transparent",9);
            Write(c,hint,11,hintY,250,32,hint.Length>18?12:13,Muted,true,true);
            if(switchLanguage!=null)Btn(c,Lang.SwitchLabel,11,h-39,250,30,switchLanguage,Mint,Pine,true,13);
            return c;
        }
        static void EffectRow(Canvas c,int y,int kind,int tier,string detail)
        {
            string color=kind==3?"#AE4149":Pine;
            Pic(c,marks[EffectIcon(kind)],18,y+4,18);
            Write(c,Cooking.Effects[kind]+Cooking.Grades[tier],45,y,60,26,14,color,true);
            Write(c,detail,107,y,155,26,13,Muted);
        }
        internal static Canvas Shortcuts(PetAttributes pet,bool status,bool unclaimed,
            Action feed,Action play,Action travel,Action toggle)
        {
            var actions=new[]{feed,play,travel,toggle};
            var c=Widget(ShortcutBar.Width,ShortcutBar.Height+3);
            Box(c,0,3,ShortcutBar.Width,ShortcutBar.Height,"#47735244","Transparent",16);
            Box(c,0,0,ShortcutBar.Width,ShortcutBar.Height,White,"#D4BC95",16);
            for(int i=0;i<actions.Length;i++){
                string title=ShortcutBar.Names[i];
                bool selected=i==3 && status;
                var tile=new Canvas();
                Pic(tile,marks[ShortcutBar.Icons[i]],Lang.English?6:12,7,20);
                Write(tile,title,Lang.English?28:37,0,Lang.English?58:43,34,Lang.English?16:18,selected?White:Ink,false,true);
                if((i==0 && unclaimed) || (i==2 && pet.Trip.HasGift)) Dot(tile,80,0);
                else if(i==2 && pet.Trip.Boost!=0) Pic(tile,marks[pet.Trip.Boost>0?5:7],78,-1,12);
                if(i==3 && !status && pet.Kitchen.Warm>0) Pic(tile,marks[1],78,-1,12);
                var box=ShortcutBar.Bounds(i);
                var button=ActionTile(c,title,tile,(int)box.X,(int)box.Y,ShortcutBar.Tile,ShortcutBar.RowHeight,
                    actions[i],selected?Pine:"#"+ShortcutBar.Fills[i].ToString("X6"));
                if(i==2) button.ToolTip=pet.Trip.HasGift?Lang.T("旅行手帐 · 有礼物待领取"):
                    pet.Trip.Boost==0?Lang.T("打开旅行手帐"):Lang.T("旅行手帐 · ")+pet.Trip.Benefit;
            }
            return c;
        }
    }
}
