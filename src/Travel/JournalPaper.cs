using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace XiaoJiMaoDesktopPet
{
    internal sealed partial class TravelBook
    {
        const string Ink="#492e21", Dark="#512f20", Wood="#9c6440", Tan="#d6aa76",
            Paper="#fff7e4", White="#fffdf2", Gold="#ffda7d", Pine="#235b43",
            Red="#b74232", Muted="#775038", Cream="#ffebbd", Green="#316c50";
        static readonly Dictionary<string,Brush> colors=new Dictionary<string,Brush>();
        static readonly FontFamily PixelFont=JournalFont();
        static readonly ControlTemplate ButtonFace=CreateFace();

        static FontFamily JournalFont()
        {
            string path=System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","expedition","font");
            return Directory.Exists(path)
                ? new FontFamily(new Uri(path+System.IO.Path.DirectorySeparatorChar),"./#Fusion Pixel 12px Prop zh-Hans")
                : new FontFamily("Microsoft YaHei UI");
        }

        static Brush Paint(string hex)
        {
            Brush brush;
            if(!colors.TryGetValue(hex,out brush))
            {
                brush=(Brush)new BrushConverter().ConvertFromString(hex);
                brush.Freeze();
                colors.Add(hex,brush);
            }
            return brush;
        }

        static T Put<T>(Canvas page,T item,int x,int y,int w,int h) where T:FrameworkElement
        {
            item.Width=w; item.Height=h;
            Canvas.SetLeft(item,x); Canvas.SetTop(item,y);
            page.Children.Add(item);
            return item;
        }
        static Border Block(Canvas page,int x,int y,int w,int h,string fill)
        {
            return Put(page,new Border { Background=Paint(fill) },x,y,w,h);
        }
        static void Cut(Canvas c,int x,int y,int w,int h,string fill,int step=3)
        {
            Block(c,x+step,y,w-step*2,h,fill);
            Block(c,x,y+step,w,h-step*2,fill);
            if(step>=5) Block(c,x+step/2,y+step/2,w-2*(step/2),h-2*(step/2),fill);
        }
        static TextBlock Words(Canvas c,string text,int x,int y,int w,int h,int size=16,
            string color=Ink,bool center=false)
        {
            var label=new TextBlock {
                Text=text,FontFamily=PixelFont,FontSize=size,Foreground=Paint(color),
                TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center,
                TextAlignment=center?TextAlignment.Center:TextAlignment.Left
            };
            Lang.Fit(label,w,h);
            Put(c,new Border { Child=label },x,y,w,h);
            return label;
        }
        static Image Photo(Canvas c,BitmapSource source,int x,int y,int w,int h,bool pixel=true)
        {
            var image=new Image { Source=source,Stretch=Stretch.UniformToFill,ClipToBounds=true };
            RenderOptions.SetBitmapScalingMode(image,pixel?BitmapScalingMode.NearestNeighbor:BitmapScalingMode.HighQuality);
            return Put(c,image,x,y,w,h);
        }

        static ControlTemplate CreateFace()
        {
            var face=new FrameworkElementFactory(typeof(ContentPresenter));
            var template=new ControlTemplate(typeof(Button)) {VisualTree=face};
            var hover=new Trigger {Property=IsMouseOverProperty,Value=true};
            hover.Setters.Add(new Setter(RenderTransformProperty,new TranslateTransform(0,-2)));
            template.Triggers.Add(hover);
            var pressed=new Trigger {Property=Button.IsPressedProperty,Value=true};
            pressed.Setters.Add(new Setter(RenderTransformProperty,new TranslateTransform(0,2)));
            template.Triggers.Add(pressed);
            return template;
        }
        Canvas Hit(string label,int x,int y,int w,int h,Action click,string tip=null)
        {
            var tile=new Canvas {Width=w,Height=h,Background=Brushes.Transparent};
            var button=new Button {Content=tile,Template=ButtonFace,Cursor=Cursors.Hand,ToolTip=tip};
            AutomationProperties.SetName(button,label);
            button.Click+=delegate {click();};
            Put(Surface,button,x,y,w,h);
            return tile;
        }
        Canvas Raised(string label,int x,int y,int w,int h,string fill,Action click)
        {
            var c=Hit(label,x,y,w,h,click);
            Cut(c,0,0,w,h,Dark,5);
            Cut(c,2,2,w-4,h-6,fill==Green?"#709f77":fill==Gold?"#fff2b5":"#ffffff");
            Cut(c,5,5,w-7,h-9,fill==Green?"#204831":fill==Gold?"#e39b48":"#ebcc98");
            Cut(c,5,5,w-10,h-13,fill,2);
            return c;
        }
        void SmallButton(string text,int x,int y,int w,Action click)
        {
            var c=Raised(text,x,y,w,36,White,click);
            Words(c,text,3,0,w-6,32,15,Pine,true);
        }
        void ActionButton(string text,bool primary,Action click,bool dice=false)
        {
            int w=primary?304:164;
            var c=Raised(text,primary?206:30,586,w,50,primary?Green:Gold,click);
            int inset=dice?(Lang.English?54:24):0;
            Words(c,text,inset,0,primary?w-24:w-inset,46,20,primary?White:Ink,true);
            if(primary)
            {
                Block(c,224,22,19,4,White);
                for(int i=0;i<4;i++){
                    Block(c,232+i*3,13+i*3,4,4,White);
                    Block(c,232+i*3,31-i*3,4,4,White);
                }
            }
            if(dice){
                Cut(c,31,12,22,22,Dark);Cut(c,33,14,18,18,White,2);
                for(int j=0;j<4;j++) Block(c,35+j%2*10,16+j/2*10,4,4,Dark);
                Block(c,40,21,4,4,Red);
            }
        }
        void Frame()
        {
            var c=Surface;
            Cut(c,0,0,540,664,Dark,7);
            Cut(c,3,3,534,655,"#e6a35c",4);
            Block(c,7,3,526,3,"#ffe5a9");
            Block(c,7,655,526,3,"#aa603b");
            Block(c,8,8,524,645,Wood);
            Block(c,10,10,520,641,Paper);
            Block(c,10,69,520,399,Wood);
            var pattern=new DrawingGroup();
            using(var dc=pattern.Open()){
                dc.DrawRectangle(Paint(Cream),null,new Rect(0,0,44,44));
                dc.DrawRectangle(Paint("#50edbe75"),null,new Rect(0,0,22,44));
                dc.DrawRectangle(Paint("#50edbe75"),null,new Rect(0,0,44,22));
            }
            Put(c,new Border { Background=new DrawingBrush(pattern) {
                TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,44,44)
            }},10,71,520,395);
            Block(c,10,71,520,3,"#1fa55a24");

            // Suitcase with two leather straps, a handle and a luggage tag.
            Cut(c,36,21,18,12,Dark,2);Block(c,40,24,10,6,Paper);
            Cut(c,27,28,36,26,Dark);Cut(c,29,30,32,22,"#cf7433",2);
            Block(c,29,31,32,4,Gold);Block(c,29,36,32,2,Wood);
            foreach(int x in new[]{33,53}){
                Block(c,x,30,4,22,Dark);Block(c,x,30,2,21,"#88503a");
                Block(c,x-1,39,6,5,Dark);Block(c,x,40,4,3,Gold);
            }
            Block(c,41,40,8,6,White);Block(c,43,42,4,2,Red);
            Words(c,Title,74,16,240,44,24);
            var drag=Put(c,new Border { Background=Brushes.Transparent,Cursor=Cursors.SizeAll },12,10,316,58);
            drag.MouseLeftButtonDown+=delegate {DragMove();};

            bool main=page==Page.Cards;
            string label=main?Lang.T("印章册"):page==Page.Place?Lang.T("返回印章册"):page==Page.Letter?Lang.T("返回花岬"):Lang.T("返回手帐");
            var album=Raised(label,333,20,136,38,White,() => {
                if(main) ShowPage(Page.Album);
                else GoBack();
            });
            Block(album,14,9,16,18,Dark);Block(album,16,11,12,12,"#b35437");
            Block(album,18,11,2,12,Gold);Block(album,16,23,12,2,White);
            Block(album,22,13,4,4,White);
            Words(album,label,36,0,main?55:94,34,16);
            if(main) Words(album,StampTotal,89,0,38,34,16,Pine,true);
            var close=Raised(Lang.T("关闭手帐"),478,20,35,38,Gold,Close);
            for(int j=0;j<5;j++){
                Block(close,10+j*3,10+j*3,4,4,Dark);Block(close,22-j*3,10+j*3,4,4,Dark);
            }
        }

        void Portrait()
        {
            var c=Surface;
            Cut(c,30,480,480,94,Wood,6);
            Cut(c,32,482,476,90,"#f2d395",4);
            Block(c,35,485,470,84,White);
            var portrait=Put(c,new Canvas {ClipToBounds=true,Background=Paint("#fff2c2")},36,486,84,82);
            for(int i=0;i<14;i++)
            {
                double a=i*Math.PI/7;
                var ray=new Polygon {Fill=Paint("#ffd580")};
                ray.Points.Add(new Point(42,55));
                foreach(double t in new[]{a,a+Math.PI/14})
                    ray.Points.Add(new Point(42+80*Math.Cos(t),55+80*Math.Sin(t)));
                portrait.Children.Add(ray);
            }
            Photo(portrait,standing,0,-4,84,84);
            Block(portrait,10,8,2,10,Wood);Block(portrait,6,12,10,2,Wood);
            Block(portrait,73,62,2,10,White);Block(portrait,69,66,10,2,White);
            Block(c,120,485,2,84,Tan);
            Words(c,Lang.T("小鸡毛"),136,492,Lang.English?97:61,29,18,Pine);
            Photo(c,Kitchen.Sprites.Heart,Lang.English?236:192,493,25,25);
        }
    }
}
