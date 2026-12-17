using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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

    internal sealed class TravelBook : Window
    {
        readonly Expedition trip;
        readonly TextBlock title, detail, report, total;
        readonly ProgressBar meter=new ProgressBar();
        readonly Button action=new Button();
        readonly UniformGrid shelf=new UniformGrid {Columns=3};
        readonly Action<bool> change;
        bool confirmRecall;
        bool inspecting;
        static readonly Brush Ink=Paint("#493427"), Muted=Paint("#80694F"), Pine=Paint("#396849");

        static Brush Paint(string hex) {return (Brush)new BrushConverter().ConvertFromString(hex);}
        static TextBlock Label(string value,double size,Brush color)
        {
            return new TextBlock {Text=value,FontSize=size,Foreground=color,TextWrapping=TextWrapping.Wrap};
        }

        internal TravelBook(Expedition trip,BitmapSource standing,Action<bool> change)
        {
            this.trip=trip;
            this.change=change;
            Title="小鸡毛的旅行手帐";
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            Width=432;
            MaxHeight=SystemParameters.WorkArea.Height;
            SizeToContent=SizeToContent.Height;
            ResizeMode=ResizeMode.NoResize;
            Topmost=true;
            Background=Paint("#FFFAEF");
            FontFamily=new FontFamily("Microsoft YaHei UI");
            var page=new StackPanel { Margin=new Thickness(20,18,20,20) };
            Content=new ScrollViewer { Content=page,VerticalScrollBarVisibility=ScrollBarVisibility.Auto };
            var head=new DockPanel();
            var pet=new Image { Source=standing, Width=123,Margin=new Thickness(8,0,0,0) };
            RenderOptions.SetBitmapScalingMode(pet,BitmapScalingMode.NearestNeighbor);
            DockPanel.SetDock(pet,Dock.Right);
            head.Children.Add(pet);
            var info=new StackPanel { VerticalAlignment=VerticalAlignment.Center };
            title=Label("",20,Ink);
            title.FontWeight=FontWeights.Bold;
            detail=Label("",12,Muted);
            detail.Margin=new Thickness(0,7,0,0);
            info.Children.Add(title);
            info.Children.Add(detail);
            meter.Maximum=1;
            meter.Height=6;
            meter.Margin=new Thickness(0,10,0,0);
            meter.Foreground=Pine;
            info.Children.Add(meter);
            head.Children.Add(info);
            page.Children.Add(head);
            action.Padding=new Thickness(8,8,8,8);
            action.Margin=new Thickness(0,8,0,16);
            action.Background=Paint("#D8E9C7");
            action.Foreground=Pine;
            action.FontWeight=FontWeights.Bold;
            action.BorderThickness=new Thickness(0);
            action.FontSize=14;
            action.Click+=delegate {
                if(trip.Away && !confirmRecall)
                {
                    confirmRecall=true;
                    action.Content="确认提前回家（本次没有宝物和食物）";
                    return;
                }
                change(trip.Away);
            };
            page.Children.Add(action);
            report=Label("",13,Ink);
            page.Children.Add(new Border {Child=report,Padding=new Thickness(13,11,13,11),
                Background=Paint("#F6EAD2"),CornerRadius=new CornerRadius(9)});
            var heading=new DockPanel {Margin=new Thickness(2,19,2,8)};
            total=Label("",12,Pine);
            total.VerticalAlignment=VerticalAlignment.Center;
            DockPanel.SetDock(total,Dock.Right);
            heading.Children.Add(total);
            var name=Label("小鸡毛的百宝箱",16,Ink);
            name.FontWeight=FontWeights.Bold;
            heading.Children.Add(name);
            page.Children.Add(heading);
            page.Children.Add(shelf);
            var hint=Label("点击已收藏的宝物，听听它的来历。",12,Muted);
            hint.Margin=new Thickness(3,9,0,0);
            page.Children.Add(hint);
            Refresh();
        }

        internal void Refresh()
        {
            confirmRecall=false;
            inspecting=false;
            title.Text=trip.HasGift?"有一份礼物等你收下":trip.Away?"小鸡毛在路上":"背上小包，去寻宝";
            meter.Visibility=trip.Away?Visibility.Visible:Visibility.Collapsed;
            detail.Text=trip.HasGift?"点击小鸡毛头顶的宝物，\n收进百宝箱后就能再次出发。":
                "一趟约 "+trip.DurationHours+" 小时，关机也计时。\n"+(trip.Boost==0?"出门后可在系统托盘查看行程。":trip.Benefit);
            UpdateClock();
            action.Content=trip.HasGift?"去找小鸡毛":trip.Away?"提前叫回小鸡毛":"出发去探险";
            if(!trip.Away) report.Text=trip.Report+(trip.FoodReport.Length>0?"\n"+trip.FoodReport:"");
            shelf.Children.Clear();
            int found=0;
            string[] colors={"#766149","#39764D","#4369A0","#99530D"};
            for(int i=0;i<Expedition.Names.Length;i++)
            {
                int id=i, count=trip.Counts[i], rank=Expedition.Rank(i);
                if(count>0) found++;
                var labels=new StackPanel();
                labels.Children.Add(Label(Expedition.Ranks[rank]+(count>0?"  × "+count:""),11,Paint(colors[rank])));
                labels.Children.Add(Label(count>0?Expedition.Names[i]:"未发现",13,count>0?Ink:Muted));
                var row=new StackPanel {Orientation=Orientation.Horizontal};
                row.Children.Add(new TreasureIcon(count>0?id:-1));
                row.Children.Add(labels);
                var slot=new Button { Content=row,HorizontalContentAlignment=HorizontalAlignment.Left,
                    Padding=new Thickness(9,6,2,6),Margin=new Thickness(3),BorderThickness=new Thickness(1),
                    Background=Paint(count>0?"#FFF3D9":"#F6F2E9"),
                    BorderBrush=Paint(!trip.HasGift && i==trip.Last?"#CC9335":"#E9DDC8"),
                    IsHitTestVisible=count>0,Focusable=count>0 };
                slot.Click+=delegate {inspecting=true;report.Text="「"+Expedition.Names[id]+"」"+Expedition.Stories[id];};
                shelf.Children.Add(slot);
            }
            total.Text="已收藏  "+found+" / "+Expedition.Names.Length;
        }

        internal void UpdateClock()
        {
            if(!trip.Away) return;
            var left=trip.DueUtc-DateTime.UtcNow;
            int minutes=Math.Max(1,(int)Math.Ceiling(left.TotalMinutes));
            detail.Text="预计 "+trip.DueUtc.ToLocalTime().ToString("M 月 d 日 HH:mm")+" 到家\n还需 "+
                (minutes/60)+" 小时 "+(minutes%60)+" 分钟";
            meter.Value=Math.Max(0,Math.Min(1,1-left.TotalHours/trip.DurationHours));
            if(!inspecting) report.Text=meter.Value<0.3?"刚走上林间小路，背包里的点心还热乎着呢！":
                meter.Value<0.7?"我在小溪边歇脚，水里有小鱼在追我的影子。":
                "我认得回家的路，等我到家再讲给你听！";
        }
    }
}
