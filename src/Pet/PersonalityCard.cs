using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XiaoJiMaoDesktopPet
{
    internal static class PersonalityCard
    {
        static Brush Paint(string hex) { return (Brush)new BrushConverter().ConvertFromString(hex); }
        static TextBlock Label(string text,double size,string color,bool bold=false)
        {
            return new TextBlock {Text=text,FontSize=size,Foreground=Paint(color),
                FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,
                VerticalAlignment=VerticalAlignment.Center};
        }
        static Border Panel(UIElement child,string color,Thickness pad)
        {
            return new Border {Child=child,CornerRadius=new CornerRadius(14),Padding=pad,Background=Paint(color)};
        }

        internal static FrameworkElement Build(PetAttributes state)
        {
            var p=state.Personality;
            var top=p.Top();
            var content=new StackPanel {Margin=new Thickness(24,20,24,22)};
            var header=new DockPanel();
            var sheet=new BitmapImage(new Uri(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","motion","B02-sheet.png")));
            var icon=new Image {Source=new CroppedBitmap(sheet,new Int32Rect(4*144,0,144,144)),Width=78,Height=78};
            RenderOptions.SetBitmapScalingMode(icon,BitmapScalingMode.NearestNeighbor);
            DockPanel.SetDock(icon,Dock.Right);
            header.Children.Add(icon);
            var title=new StackPanel {VerticalAlignment=VerticalAlignment.Center};
            title.Children.Add(Label(Lang.T("小鸡毛的性格档案"),21,"#473423",true));
            var caption=Label(Lang.T("相伴 ")+p.Days+Lang.T(" 天   ·   摸摸 ")+p.Pets+Lang.T(" 次   ·   探险 ")+p.Trips+Lang.T(" 次"),12,"#796140");
            caption.Margin=new Thickness(0,6,0,0);
            title.Children.Add(caption);
            header.Children.Add(title);
            content.Children.Add(header);

            var note=new StackPanel();
            string main=top.Length>0?Personality.Labels[(int)top[0]]+Lang.T("型"):Lang.T("养成中");
            string secondary=top.Length>1?Personality.Labels[(int)top[1]]+Lang.T("型"):Lang.T("待发现");
            note.Children.Add(Label(Lang.T("主要性格   ")+main+Lang.T("       次要性格   ")+secondary,14,"#35573B",true));
            string voice=top.Length==0?Lang.T("多陪我玩几天，看看我会养成什么习惯吧。"):
                p.Has(Trait.Curious)&&p.Has(Trait.Clingy)?Lang.T("我喜欢去冒险，也喜欢回到你身边。"):
                Personality.Descriptions[(int)top[0]];
            var quote=Label(voice,13,"#465F48");
            quote.Margin=new Thickness(0,7,0,0);
            note.Children.Add(quote);
            var summary=Panel(note,"#E4EFD8",new Thickness(16,13,16,13));
            summary.Margin=new Thickness(0,12,0,12);
            content.Children.Add(summary);

            var bars=new StackPanel();
            string[] tips={Lang.T("轻轻摸头或点按身体"),Lang.T("一起玩耍"),Lang.T("喂食"),Lang.T("让它睡到自然醒"),Lang.T("完成探险"),Lang.T("独处一阵后再互动")};
            string[] colors={"#CB7354","#DB993E","#B27B41","#847AA4","#568571","#B36372"};
            for(int i=0;i<6;i++)
            {
                int score=p.Score((Trait)i);
                var row=new DockPanel {Height=34,ToolTip=tips[i]};
                var name=Label(Personality.Labels[i],14,"#533924",true);
                name.Width=56;
                row.Children.Add(name);
                var number=Label(score.ToString(),14,"#654E34",true);
                number.TextAlignment=TextAlignment.Right;
                number.Width=44;DockPanel.SetDock(number,Dock.Right);
                row.Children.Add(number);
                var track=new Grid {Height=10};
                track.Children.Add(new Border {Background=Paint("#F0E7D7"),CornerRadius=new CornerRadius(5)});
                var fill=new Border {Background=Paint(colors[i]),CornerRadius=new CornerRadius(5),HorizontalAlignment=HorizontalAlignment.Left};
                track.SizeChanged+=delegate {fill.Width=track.ActualWidth*score/100.0;};
                track.Children.Add(fill);
                row.Children.Add(track);
                bars.Children.Add(row);
            }
            content.Children.Add(Panel(bars,"#FFFEF9",new Thickness(16,9,16,9)));
            string habit=p.FavouriteHour<0?Lang.T("还在记住你常来找我的时间。"):Lang.T("你常在 ")+p.FavouriteHour.ToString("00")+Lang.T(" 点左右陪我玩。");
            var memory=Label(habit,13,"#765738",true);
            memory.Margin=new Thickness(2,15,0,6);
            content.Children.Add(memory);
            var tip=Label(Lang.T("悬停在性格条上查看养成方式。每项满分 100，达到 5 点后参与主次性格排序。"),12,"#786750");
            tip.LineHeight=19;
            content.Children.Add(tip);
            return new Border {Width=410,Background=Paint("#FFF7E7"),Child=content};
        }
    }
}
