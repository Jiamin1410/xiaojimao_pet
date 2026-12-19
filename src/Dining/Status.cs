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
        internal const int Tile=69, Gap=4, Inset=7, Step=Tile+Gap, Width=2*Inset+4*Tile+3*Gap;
        internal static readonly string[] Names={"喂食","玩耍","探险","状态"};
        internal static readonly int[] Icons={0,10,14,11};
        internal static readonly int[] Fills={0xFFE9B6,0xFFE2DC,0xD9EEDB,0xF7EFD9};
    }

    internal sealed partial class DiningPanel
    {
        static readonly string[] Stats={"饱腹","亲密","心情","精力","好奇"};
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
            System.Windows.Documents.TextElement.SetFontFamily(c,new FontFamily("Microsoft YaHei UI"));
            return c;
        }

        internal static Canvas StatusCard(PetAttributes pet,string hint,bool night,string bond)
        {
            var k=pet.Kitchen;
            var values=Values(pet);
            int lines=(k.Warm>0?1:0)+(pet.Trip.Boost!=0?1:0);
            int h=253+(lines>0?35+lines*27:0);
            var c=Widget(272,h+4);
            Box(c,1,4,270,h,"#35755045","Transparent",18);
            Box(c,0,0,272,h,"#FFFDF4","#D5B988",17);
            Write(c,"小鸡毛的今天",19,8,155,40,19,Ink,true);
            if(bond!="")Write(c,bond,143,11,46,34,12,Pine,true);
            Pic(c,marks[night?13:6],194,16,20);
            Write(c,night?"夜晚":"白天",219,10,42,34,13,Muted,true);
            Rule(c,19,51,234);
            for(int i=0;i<5;i++){
                int row=62+i*29;
                Pic(c,marks[i],18,row+4,19);
                Write(c,Stats[i],45,row,41,26,14,Ink,true);
                Box(c,86,row+7,122,12,"#F0E6CE","Transparent",5);
                int n=i==0?pet.DisplayHunger:(int)Math.Round(values[i]);
                if(n>0)Box(c,86,row+7,Math.Max(3,(int)Math.Round(n*1.22)),12,Colors[i],"Transparent",5);
                for(int j=1;j<=9;j++)Box(c,86+(int)Math.Round(12.2*j),row+7,2,12,"#BFFFFDF4","Transparent",0);
                Write(c,n+"%",213,row,44,26,13,Muted,true,true);
            }
            int effect=209;
            if(lines>0){
                Rule(c,19,effect,234);
                Write(c,"料理效果",19,effect+4,200,25,13,Muted,true);
                effect+=31;
                if(pet.Trip.Boost!=0){
                    bool quick=pet.Trip.Boost>0;
                    int tier=Math.Abs(pet.Trip.Boost);
                    EffectRow(c,effect,quick?1:2,tier,quick?"探险缩短 "+(30*tier)+" 分钟":
                        tier==3?"普通、稀有各多 1 份":"多带 "+tier+" 份普通食物");
                    effect+=27;
                }
                if(k.Warm>0)EffectRow(c,effect,3,k.Warm,"回应邀请还剩 "+k.Warm+" 次");
            }
            Box(c,11,h-42,250,32,"#F9EDD4","Transparent",9);
            Write(c,hint,11,h-42,250,32,hint.Length>18?12:13,Muted,true,true);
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
            var c=Widget(ShortcutBar.Width,51);
            Box(c,0,3,ShortcutBar.Width,48,"#47735244","Transparent",22);
            Box(c,0,0,ShortcutBar.Width,48,White,"#D4BC95",22);
            for(int i=0;i<actions.Length;i++){
                string title=ShortcutBar.Names[i];
                bool selected=i==3 && status;
                var tile=new Canvas();
                Pic(tile,marks[ShortcutBar.Icons[i]],7,8,18);
                Write(tile,title,29,0,35,34,14,selected?White:Ink,true);
                if((i==0 && unclaimed) || (i==2 && pet.Trip.HasGift)) Dot(tile,56,0);
                else if(i==2 && pet.Trip.Boost!=0) Pic(tile,marks[pet.Trip.Boost>0?5:7],56,-1,12);
                if(i==3 && !status && pet.Kitchen.Warm>0) Pic(tile,marks[1],56,-1,12);
                var button=ActionTile(c,title,tile,ShortcutBar.Inset+i*ShortcutBar.Step,6,ShortcutBar.Tile,36,
                    actions[i],selected?Pine:"#"+ShortcutBar.Fills[i].ToString("X6"));
                if(i==2) button.ToolTip=pet.Trip.HasGift?"旅行手帐 · 有礼物待领取":
                    pet.Trip.Boost==0?"打开旅行手帐":"旅行手帐 · "+pet.Trip.Benefit;
            }
            return c;
        }
    }
}
