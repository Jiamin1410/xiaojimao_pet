using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XiaoJiMaoDesktopPet.Combined;

namespace XiaoJiMaoDesktopPet.Catch
{
    internal enum Button { None, Play, Pet, Feed, Travel, Stats, Back, Choose, Previous, Next, Start, Pause, Resume, Home, Exit }

    internal sealed partial class Board : FrameworkElement
    {
        readonly AssetManager assets;
        readonly Round game;
        internal readonly GamePicker Games=new GamePicker();
        internal bool Animating { get { return Games.Moving || (bar>0 && bar<1); } }
        bool fromPicker;
        readonly Dictionary<int,Brush> palette=new Dictionary<int,Brush>();
        readonly Dictionary<string,FormattedText> textCache=new Dictionary<string,FormattedText>();
        readonly Dictionary<FormattedText,DrawingGroup> outlines=new Dictionary<FormattedText,DrawingGroup>();
        static readonly Typeface chinese=new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
        static readonly Typeface number=new Typeface(new FontFamily("Consolas"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal);
        const int Ink=0x502D3F, Cream=0xFFF8DF, Gold=0xFFCE36, Slate=0x443453, White=0xFFFDF4;
        double clock;
        Button hover;
        DrawingContext dc;
        // Keep distant moving objects out of the same dirty rectangle on a
        // transparent desktop. The non-game screens still use OnRender.
        readonly DrawingVisual pickups=new DrawingVisual(), trampoline=new DrawingVisual(),
            player=new DrawingVisual(), effects=new DrawingVisual(), strip=new DrawingVisual();
        readonly VisualCollection layers;
        bool layersActive;
        protected override int VisualChildrenCount { get { return layers==null ? 0 : layers.Count; } }
        protected override Visual GetVisualChild(int index) { return layers[index]; }
        internal event Action Changed;
        internal event Action ExitRequested;
        internal event Action TravelRequested;
        internal Func<bool> CanStart { get; set; }
        internal string SummaryNote { get; set; }
        internal Vector BarOffset;
        internal double BarX { get {
            double half=ShortcutBar.Width*.5;
            double margin=4+(game.Screen==Phase.Title?half+(132-half)*PickerBlend:132);
            return Math.Max(margin,Math.Min(game.Width-margin,game.StartX+BarOffset.X));
        } }
        internal const int BarBottom=48;
        double PickerBlend { get { return Ease((Games.Progress-.04)/.82); } }
        internal double GridTop { get { return BarY+BarBottom-ShortcutBar.Height; } }
        internal double BarY { get { return game.Ground-155+BarOffset.Y; } }
        double Mid { get { return game.Center; } }
        Rect PauseBox { get { return new Rect(Mid+125,12,45,45); } }
        Rect ExitBox { get { return new Rect(Mid+178,12,45,45); } }
        double nearUntil=4,bar=1,reactionUntil,statsUntil;
        string reaction;
        bool near;
        Phase previous=Phase.Title;

        internal Board(AssetManager assets,Round game)
        {
            this.assets=assets; this.game=game;
            layers=new VisualCollection(this) { pickups,trampoline,player,effects,strip };
            Games.Register(Lang.T("接住小鸡毛"),Art.Beds[0],game.Prepare);
            Width=game.Width; Height=game.Height;
            ClipToBounds=true;
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.NearestNeighbor);
            MouseMove+=delegate(object sender,MouseEventArgs e)
            {
                Track(e.GetPosition(this));
                if(game.Screen==Phase.Title && bar<.05) bar=1;
            };
            MouseLeave+=delegate { hover=Button.None; Cursor=Cursors.Arrow; InvalidateVisual(); };
            MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e) { Press(e.GetPosition(this)); };
            MouseRightButtonDown+=delegate(object sender,MouseButtonEventArgs e) { e.Handled=true; BackOrExit(); };
            MouseWheel+=delegate(object sender,MouseWheelEventArgs e)
            {
                if(Games.Ready && Games.Count>1) Activate(e.Delta<0 ? Button.Next : Button.Previous);
            };
        }
        internal void Track(Point p)
        {
            near=Math.Abs(p.X-BarX)<156 && p.Y>GridTop-18 && p.Y<=game.Height;
            if(near) nearUntil=clock+.65;
            var b=Hit(p);
            if(hover==b) return;
            hover=b; Cursor=b!=Button.None ? Cursors.Hand : Cursors.Arrow;
            InvalidateVisual();
        }
        internal void Press(Point p) { Activate(Hit(p)); }
        internal bool OverControl(Point p) { return Hit(p)!=Button.None; }
        Button Hit(Point p)
        {
            switch(game.Screen)
            {
                case Phase.Title:
                    if(Games.Visible)
                    {
                        double x=p.X-BarX,y=p.Y-BarY;
                        if(y>=-4 && y<=47 && Math.Abs(x)<=131)
                        {
                            if(x<=-86) return Button.Back;
                            if(!Games.Ready) return Button.None;
                            if(Games.Count>1 && Math.Abs(x)>=60 && Math.Abs(x)<=85)
                                return x<0 ? Button.Previous : Button.Next;
                            return Button.Choose;
                        }
                        if(Math.Abs(p.X-game.StartX)<60 && p.Y>=game.Ground-103) return Button.Back;
                        break;
                    }
                    if(bar>.45)
                    {
                        var local=new Point(p.X-BarX+ShortcutBar.Width*.5,p.Y-GridTop);
                        for(int i=0;i<Shortcuts.Length;i++)
                            if(ShortcutBar.Bounds(i).Contains(local))return Shortcuts[i];
                    }
                    if(Math.Abs(p.X-game.StartX)<60 && p.Y>=game.Ground-103) return Button.Pet;
                    break;
                case Phase.Opening:
                case Phase.Waiting:
                    if(Math.Abs(p.X-game.StartX)<=61 && p.Y>=game.Ground-108) return Button.Home;
                    if((game.Screen==Phase.Waiting || game.Age>.48) &&
                       Math.Abs(p.X-game.Pad)<=game.PadWidth/2 && p.Y>=game.Ground-105) return Button.Start;
                    break;
                case Phase.Running:
                case Phase.Paused:
                    if(ExitBox.Contains(p)) return Button.Home;
                    if(PauseBox.Contains(p)) return game.Screen==Phase.Paused ? Button.Resume : Button.Pause;
                    break;
                case Phase.Results:
                    if(Math.Abs(p.X-BarX)<=107 && p.Y>=BarY+4 && p.Y<=BarY+43)
                        return p.X<BarX ? Button.Play : Button.Home;
                    break;
            }
            return Button.None;
        }

        internal void Activate(Button b)
        {
            if((b==Button.Start || (b==Button.Play && game.Screen==Phase.Results)) &&
                CanStart!=null && !CanStart()) b=Button.Home;
            switch(b)
            {
                case Button.Pet:
                case Button.Feed:
                    reaction=b==Button.Pet ? "Petting" : "Feed";
                    reactionUntil=clock+assets[reaction].Duration; statsUntil=0; break;
                case Button.Stats: statsUntil=statsUntil>clock ? 0 : clock+3; break;
                case Button.Travel: if(TravelRequested!=null)TravelRequested(); return;
                case Button.Play:
                    reactionUntil=statsUntil=0;
                    if(game.Screen==Phase.Results) { fromPicker=false; game.Prepare(); }
                    else Games.Show();
                    break;
                case Button.Back: Games.Back(); nearUntil=clock+1.5; break;
                case Button.Previous: Games.Browse(-1); break;
                case Button.Next: Games.Browse(1); break;
                case Button.Choose: if(Games.Ready) { fromPicker=true; Games.Choose(); } break;
                case Button.Start: game.Start(); break;
                case Button.Home: game.Return(false); break;
                case Button.Pause: game.Pause(); break;
                case Button.Resume: game.Resume(); break;
                case Button.Exit: if(ExitRequested!=null) ExitRequested(); return;
                default: return;
            }
            hover=Button.None; Cursor=Cursors.Arrow;
            if(Changed!=null) Changed();
            InvalidateVisual();
        }

        void BackOrExit()
        {
            Activate(Games.Visible ? Button.Back : game.Screen==Phase.Title ? Button.Exit : Button.Home);
        }
        internal void KeyPress(Key key)
        {
            if(key==Key.Escape) { BackOrExit(); return; }
            if(Games.Visible)
            {
                if(key==Key.Left) Activate(Button.Previous);
                if(key==Key.Right) Activate(Button.Next);
                if(key==Key.Space || key==Key.Enter) Activate(Button.Choose);
                return;
            }
            if(key!=Key.Space && key!=Key.Enter && key!=Key.P) return;
            switch(game.Screen)
            {
                case Phase.Running: Activate(Button.Pause); break;
                case Phase.Paused: Activate(Button.Resume); break;
                case Phase.Waiting: Activate(Button.Start); break;
                case Phase.Title:
                case Phase.Results: Activate(Button.Play); break;
            }
        }

        internal void Advance(double dt)
        {
            if(game.Screen==Phase.Paused) return;
            clock+=dt;
            if(game.Screen==Phase.Title)
            {
                Games.Advance(dt);
                if(previous!=Phase.Title) { nearUntil=clock+3; bar=1; }
                bar=Math.Max(0,Math.Min(1,bar+dt*((Games.Visible||near||clock<nearUntil) ? 8 : -6)));
            }
            previous=game.Screen;
            if(layersActive && game.Screen==Phase.Running) Running();
            else InvalidateVisual();
        }

        Brush ColorOf(int rgb)
        {
            Brush b;
            if(!palette.TryGetValue(rgb,out b))
            {
                b=new SolidColorBrush(Color.FromRgb((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb));
                b.Freeze(); palette.Add(rgb,b);
            }
            return b;
        }
        void Box(double x,double y,double w,double h,int color)
        {
            dc.DrawRectangle(ColorOf(color),null,new Rect(x,y,w,h));
        }
        void Slice(double x,double y,double w,double h,int color,int cut)
        {
            Box(x,y+cut,w,h-2*cut,color);
            for(int j=0;j<cut;j+=3)
            {
                Box(x+cut-j,y+j,w-2*(cut-j),3,color);
                Box(x+cut-j,y+h-3-j,w-2*(cut-j),3,color);
            }
        }
        void Plate(double x,double y,double w,double h,int fill= Cream)
        {
            Slice(x,y+3,w,h,0x613946,9);
            Slice(x,y,w,h,Ink,9);
            Slice(x+3,y+3,w-6,h-6,0xEEB685,6);
            Slice(x+3,y+3,w-6,h-10,fill,6);
        }
        void Picture(BitmapSource image,double center,double y,double w,double h)
        {
            dc.DrawImage(image,new Rect(Math.Round(center-w/2),Math.Round(y),w,h));
        }
        FormattedText TextRun(string value,int size,int color,bool digits,bool pixel=false)
        {
            string key=value+"|"+size+"|"+color+"|"+digits+"|"+pixel;
            FormattedText text;
            if(!textCache.TryGetValue(key,out text))
            {
                if(textCache.Count>=240) textCache.Clear();
                text=new FormattedText(value,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                    pixel ? shortcutFace : digits ? number : chinese,size,ColorOf(color),1.0);
                textCache.Add(key,text);
            }
            return text;
        }
        void Label(string value,double x,double y,int size,int color=Ink,bool digits=false)
        {
            var text=TextRun(value,size,color,digits);
            dc.DrawText(text,new Point(Math.Round(x-text.Width/2),Math.Round(y-text.Height/2)));
        }
        void Big(string value,double x,double y,int size,int fill)
        {
            var text=TextRun(value,size,fill,false);
            DrawingGroup drawing;
            if(!outlines.TryGetValue(text,out drawing))
            {
                if(outlines.Count>=96)outlines.Clear();
                var geo=text.BuildGeometry(new Point());
                drawing=new DrawingGroup();
                using(var ink=drawing.Open())
                {
                    ink.DrawGeometry(null,new Pen(ColorOf(Ink),5){LineJoin=PenLineJoin.Round},geo);
                    ink.DrawGeometry(ColorOf(fill),null,geo);
                }
                drawing.Freeze();
                outlines.Add(text,drawing);
            }
            dc.PushTransform(new TranslateTransform(Math.Round(x-text.Width/2),Math.Round(y-text.Height/2)));
            dc.DrawDrawing(drawing);
            dc.Pop();
        }
        void Spark(double x,double y,double r,int c)
        {
            if(r<1) return;
            r=Math.Round(r); x=Math.Round(x); y=Math.Round(y);
            Box(x-r,y-3*r,r*2,r*6,c); Box(x-3*r,y-r,6*r,r*2,c);
            Box(x-2*r,y-2*r,4*r,4*r,c); Box(x-r,y-r,2*r,2*r,White);
        }

        void Tool(Rect r,Button b)
        {
            double x=r.X,y=r.Y;
            Plate(x,y,r.Width,r.Height,hover==b ? 0xFFE083 : Cream);
            if(b==Button.Home)
            {
                for(int j=0;j<7;j++)
                {
                    Box(x+11+j*3,y+10+j*3,5,5,0xAD3D46);
                    Box(x+11+j*3,y+28-j*3,5,5,0xAD3D46);
                }
            }
            else if(b==Button.Pause)
            {
                Box(x+13,y+11,7,21,Ink); Box(x+25,y+11,7,21,Ink);
            }
            else for(int j=0;j<6;j++) Box(x+15+j*3,y+10+j*2,3,23-j*4,Ink);
        }
        void Dog(string clip,int index,double x,double feet,double size,double angle)
        {
            var sheet=assets[clip];
            dc.PushTransform(new RotateTransform(angle,x,feet-size*.42));
            Picture(sheet.Frames[index],x,feet-assets.Anchor.Y*size/assets.Cell,size,size);
            dc.Pop();
        }

        protected override void OnRender(DrawingContext context)
        {
            // No backdrop or screen-wide hit surface, even when paused.
            if(game.Screen==Phase.Running || game.Screen==Phase.Paused)
            {
                Running();
                return;
            }
            if(layersActive)
            {
                foreach(DrawingVisual layer in layers) layer.RenderOpen().Close();
                layersActive=false;
            }
            dc=context;
            Lobby();
            dc=null;
        }
    }
}
