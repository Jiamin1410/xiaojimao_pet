using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using XiaoJiMaoDesktopPet.Kitchen;

namespace XiaoJiMaoDesktopPet.Combined
{
    internal sealed partial class DiningPanel : Canvas
    {
        internal const int PanelWidth=888,H=680;
        const int L=20,R=470;
        const string Paper="#FFF8E9", White="#FFFDF7", Ink="#442F23", Muted="#80624B",
            Line="#E7D3B1", Cream="#F8EDD5", Pine="#30694F", Mint="#E4F1D9",
            Amber="#FFD881",Rust="#A94731", Grey="#EFE7D8", Heart="#C74B48";
        internal enum Tab {Basket,Stove,Guide,Supply}
        readonly BitmapSource[] icons=new BitmapSource[FoodCatalog.Count], masks=new BitmapSource[FoodCatalog.Count];
        static readonly BitmapSource[] marks=Enumerable.Range(0,15).Select(i=>new Sign().Draw(i)).ToArray();
        static readonly BitmapSource table=new Tablecloth().Draw();
        readonly Counter scene=new Counter();
        Border progress;
        readonly Random random;
        readonly Stopwatch watch=Stopwatch.StartNew();
        readonly Canvas body=new Canvas();
        PetAttributes pet;
        PetKitchen k {get{return pet.Kitchen;}}
        FoodViewState view;
        Tab tab;
        int pick,filter,offset,variant;
        bool recipes;
        HashSet<int> fresh {get{return k.Fresh;}}
        Recipe result {get{return pet.Trip.Away?null:k.Pending;}}
        Recipe receipt;
        string note;
        double clock,started;
        DateTime day;
        bool Locked {get{return k.Busy||result!=null;}}
        const int FirstDish=FoodCatalog.Count;
        bool Cooked(int n) {return n>=FirstDish;}
        int Raw(int n) {return Array.IndexOf(FoodCatalog.Ingredients,n);}
        BitmapSource Picture(int n) {return Cooked(n)?Sprites.Meals[n-FirstDish]:icons[n];}
        bool Seen(int n) {return Cooked(n)?k.Made(n-FirstDish)>0:view.Discovered(n);}
        string NameOf(int n) {return Cooked(n)?Cooking.Dishes[n-FirstDish]:FoodCatalog.Names[n];}
        int Count(int n) {return Cooked(n)?k.Left(n-FirstDish):view.Stock[n];}
        static Brush Paint(string hex)
        {
            Brush b=(Brush)new BrushConverter().ConvertFromString(hex); b.Freeze();return b;
        }
        static T Put<T>(Canvas c,T view,double x,double y,double w,double h) where T:FrameworkElement
        {
            SetLeft(view,x);SetTop(view,y);view.Width=w;view.Height=h;c.Children.Add(view);return view;
        }
        static Border Box(Canvas c,int x,int y,int w,int h,string fill,string edge="Transparent",int radius=12)
        {
            return Put(c,new Border {CornerRadius=new CornerRadius(radius),BorderThickness=new Thickness(edge=="Transparent"?0:1),
                Background=Paint(fill),BorderBrush=Paint(edge)},x,y,w,h);
        }
        static TextBlock Write(Canvas c,string words,int x,int y,int w,int h,double size=14,
            string color=Ink,bool bold=false,bool center=false)
        {
            var t=new TextBlock { Text=words,Foreground=Paint(color),FontFamily=PetTypography.Pixel,FontSize=size<14?Math.Max(12,size+1):size,
                FontWeight=bold?FontWeights.Bold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,
                HorizontalAlignment=center?HorizontalAlignment.Center:HorizontalAlignment.Left,
                TextAlignment=center?TextAlignment.Center:TextAlignment.Left };
            TextOptions.SetTextFormattingMode(t,TextFormattingMode.Display);
            if(Lang.English && h>=40 && words!=null && words.Length>30)t.TextWrapping=TextWrapping.Wrap;
            Lang.Fit(t,w,h);
            Put(c,new Border {Child=t},x,y,w,h);return t;
        }
        static Image Pic(Canvas c,BitmapSource icon,int x,int y,int size)
        {
            return Put(c,FoodBook.Picture(icon,size),x,y,size,size);
        }
        static Button ActionTile(Canvas c,string label,UIElement tile,int x,int y,int w,int h,Action click,
            string fill,string edge="Transparent",bool enabled=true)
        {
            var b=FoodBook.ActionButton(label,tile,click,fill,edge,true);
            b.IsEnabled=enabled;
            if(!enabled)b.Cursor=Cursors.Arrow;
            return Put(c,b,x,y,w,h);
        }
        static Button Btn(Canvas c,string text,int x,int y,int w,int h,Action click,string bg=Pine,
            string fg="#FFFFFF",bool enabled=true,double size=15,string edge="Transparent")
        {
            var tile=new Canvas();
            Write(tile,text,0,-1,w-2,h,size,enabled?fg:Muted,true,true);
            return ActionTile(c,text,tile,x,y,w,h,click,enabled?bg:Grey,edge,enabled);
        }
        static void Dot(Canvas c,int x,int y)
        {
            Box(c,x,y,10,10,"#ED6144",White,5).IsHitTestVisible=false;
        }
        static void Rule(Canvas c,int x,int y,int w){Box(c,x,y,w,1,Line,"Transparent",0);}
        void InitializePanel(int inset)
        {
            Width=PanelWidth+inset;Height=H;Background=Paint(Paper);SnapsToDevicePixels=true;ClipToBounds=true;
            PetTypography.Apply(this);
            var atlas=new BitmapImage();
            using(var stream=typeof(DiningPanel).Assembly.GetManifestResourceStream("Food")){
                atlas.BeginInit();atlas.CacheOption=BitmapCacheOption.OnLoad;atlas.StreamSource=stream;atlas.EndInit();atlas.Freeze();
            }
            for(int i=0;i<icons.Length;i++){
                icons[i]=FoodBook.FoodIcon(atlas,i);masks[i]=FoodBook.Mask(icons[i]);
            }
            Put(this,body,inset,0,PanelWidth,H);
        }
        internal void RefreshLanguage()
        {
            note="";
            Render();
        }
        void Render()
        {
            day=DateTime.Today;
            view=pet.Food.View(pet,DateTime.Now);
            body.Children.Clear();progress=null;
            UpdateHost();
            Pic(body,Sprites.Meals[18],L,13,54);
            Write(body,Lang.T("小鸡毛的小厨房"),L+62,10,202,57,25,Ink,true);
            string[] names={Lang.T("食物篮"),Lang.T("做菜"),Lang.T("美食图鉴"),Lang.T("每日补给")};
            int[] xx={392,510,615,743},ww={110,97,120,125},symbols={7,0,8,9};
            for(int i=0;i<4;i++){
                var target=(Tab)i;
                bool selected=target==tab;
                var tile=new Canvas();
                Pic(tile,marks[symbols[i]],11,10,22);
                Write(tile,names[i],39,0,ww[i]-40,41,15,selected?White:Muted,true);
                if((i==3&&!view.Claimed)||(i==2&&fresh.Count>0))Dot(tile,ww[i]-15,3);
                if(i==1&&k.Count>0&&!Locked){
                    Box(tile,73,10,19,21,selected?Amber:Mint,"Transparent",6);
                    Write(tile,k.Count.ToString(),73,10,19,21,13,selected?Ink:Pine,true,true);
                }
                ActionTile(body,names[i],tile,xx[i],18,ww[i],44,()=>Open(target),
                    selected?Pine:"Transparent","Transparent",!Locked&&!(i==1&&view.Away));
            }
            if(tab==Tab.Supply)Supplies();
            else{
                Box(body,L,82,436,542,White,Line,17);
                Box(body,R,82,398,542,White,Line,17);
                DrawGrid();
                if(tab==Tab.Stove)Stove();
                else if(tab==Tab.Guide)Guide();
                else Basket();
            }
            string tip=note!=""?note:tab==Tab.Basket?(view.Away?Lang.T("小鸡毛正在探险，回家后再喂吧。"):Lang.T("按住食物拖给小鸡毛，也可以选中后直接喂食。")):
                tab==Tab.Stove?Lang.T("每锅做出一份料理，出锅后可选择保留或丢弃。"):
                tab==Tab.Guide?Lang.T("获得食物或做出料理，就会点亮对应的图鉴。"):Lang.T("每天可以领一次补给，领取后直接放入食物篮。");
            Write(body,tip,L+2,627,595,48,13,note==""?Muted:Pine,note!="");
            RenderFooter();
        }
        internal void Open(Tab t)
        {
            if(Locked||(t==Tab.Stove&&pet.Trip.Away)||tab==t)return;
            if(t==Tab.Basket&&receipt!=null){
                pick=FirstDish+receipt.Id;
                variant=Array.FindIndex(k.Stock(receipt.Id),x=>x.Matches(receipt));
                filter=3;receipt=null;tab=t;note=Lang.T("已选中刚做好的料理。");
                Locate();Render();return;
            }
            receipt=null;tab=t;variant=offset=filter=0;note="";
            if(tab==Tab.Guide){
                if(fresh.Count>0)pick=FirstDish+fresh.Min();
                recipes=Cooked(pick);
                if(result==null&&!pet.Trip.Away&&!k.Acknowledge())note=Lang.T("新料理提醒未能保存。");
            }
            if(tab==Tab.Basket&&(pick<0||!Seen(pick)||Count(pick)==0))pick=0;
            if(tab==Tab.Basket||tab==Tab.Guide)Locate();
            Render();
        }
        partial void AnimateCooking(string action);
        internal void Tick(double seconds)
        {
            clock=seconds;
            scene.Time=clock;scene.Elapsed=Math.Max(0,clock-started);
            if(progress!=null)progress.Width=Math.Min(354,354*scene.Elapsed/Counter.Duration);
            if(k.Busy&&scene.Elapsed>=Counter.Duration){
                var dish=k.Finish(true);
                started=clock;scene.Elapsed=0;
                note=dish==null?k.Feedback:Lang.T("保留后可以到食物篮喂食。丢弃也会记录做过次数。");
                if(dish!=null)AnimateCooking(dish.Bad?"Pout":"Jump");
                Render();
            }
            UpdateClock();
            if(tab==Tab.Stove)scene.InvalidateVisual();
        }

    }
}
