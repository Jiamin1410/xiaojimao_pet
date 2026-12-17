using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace XiaoJiMaoDesktopPet
{
    // The tile keeps its native click until the pointer crosses the system drag threshold.
    internal sealed class FoodDrag
    {
        readonly FrameworkElement book;
        readonly Func<int,bool> canDrag,offer;
        readonly MealMotion motion;
        readonly Func<Point,Point> project;
        readonly Func<bool> ready;
        readonly Action redraw;
        Button tile;
        int id;
        Point pressed;
        internal bool Active {get;private set;}
        internal bool Holding {get {return tile!=null;}}

        internal FoodDrag(FrameworkElement surface,Func<int,bool> canDrag,Func<int,bool> offer,
            MealMotion motion,Func<Point,Point> project,
            Func<bool> ready,Action redraw)
        {
            book=surface;this.canDrag=canDrag;this.offer=offer;
            this.motion=motion;
            this.project=project;
            this.ready=ready;
            this.redraw=redraw;
            book.PreviewMouseMove+=Move;
            book.PreviewMouseLeftButtonUp+=Release;
            book.LostMouseCapture+=delegate(object sender,MouseEventArgs e) {
                if(Active && e.OriginalSource==book && !book.IsMouseCaptured) Cancel();
                else if(!Active && e.OriginalSource==tile) tile=null;
            };
            book.PreviewMouseWheel+=delegate(object sender,MouseWheelEventArgs e) {if(Active) e.Handled=true;};
            book.PreviewKeyDown+=delegate(object sender,KeyEventArgs e) {
                if(!Active) return;
                if(e.Key==Key.Escape) Cancel();
                e.Handled=true;
            };
        }
        internal void Press(Button button,int food,MouseButtonEventArgs e)
        {
            if(!ready()||!canDrag(food))return;
            tile=button;id=food;pressed=e.GetPosition(book);
        }

        internal static bool BeyondThreshold(Vector distance)
        {
            return Math.Abs(distance.X)>=SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(distance.Y)>=SystemParameters.MinimumVerticalDragDistance;
        }

        void Move(object sender,MouseEventArgs e)
        {
            if(!Holding) return;
            if(e.LeftButton!=MouseButtonState.Pressed) {Cancel();return;}
            Point cursor=e.GetPosition(book);
            if(!Active)
            {
                if(!BeyondThreshold(cursor-pressed)) return;
                if(!ready() || !canDrag(id)) {tile=null;return;}
                Point source=tile.PointToScreen(new Point(tile.ActualWidth/2,tile.ActualHeight/2-9));
                // Transferring capture from the tile to the whole panel cancels the button's pending click.
                Active=true;
                if(!book.CaptureMouse()) {Active=false;tile=null;return;}
                tile.Opacity=.44;
                book.Cursor=Cursors.Hand;
                motion.BeginDelivery(id,project(source));
            }
            motion.Move(project(book.PointToScreen(cursor)));
            redraw();
            e.Handled=true;
        }

        void Release(object sender,MouseButtonEventArgs e)
        {
            if(!Active) {tile=null;return;}
            e.Handled=true;
            motion.Move(project(book.PointToScreen(e.GetPosition(book))));
            Finish(false);
        }

        internal void Cancel() {Finish(true);}
        void Finish(bool cancel)
        {
            if(!Active) {tile=null;return;}
            Active=false;
            tile.Opacity=1;
            tile=null;
            book.ClearValue(FrameworkElement.CursorProperty);
            if(book.IsMouseCaptured) book.ReleaseMouseCapture();
            Complete(motion,cancel,canDrag,offer);
            redraw();
        }

        internal static void Complete(MealMotion motion,bool cancel,Func<int,bool> canDrag,Func<int,bool> offer)
        {
            if(motion.State!=Phase.Drag) return;
            if(cancel || !motion.Near || !canDrag(motion.Food) || !offer(motion.Food))
                motion.Cancel();
        }
    }
}
