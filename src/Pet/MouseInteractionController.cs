using System;
using System.Windows;
namespace XiaoJiMaoDesktopPet
{
    internal enum Gesture { None, Pending, Stroking, Dragging }
    internal sealed class MouseInteractionController
    {
        private Point origin,previous;
        private double began,lastMove,lastStroke=-10,lastClick=-10,burstStart=-10;
        private bool head;
        private int clicks;
        public Gesture Current {get;private set;}
        public event Action DragStarted,DragEnded,Stroked;
        public event Action<Point> DragDelta;
        public event Action<bool> Clicked;
        public void Down(Point position,bool onHead,double now)
        {origin=previous=position;began=lastMove=now;head=onHead;Current=Gesture.Pending;}
        public void Move(Point position,double now)
        {
            if(Current==Gesture.None)return;
            Vector total=position-origin,step=position-previous;
            double speed=step.Length/Math.Max(0.016,now-lastMove);
            if(Current!=Gesture.Dragging && total.Length>7)
            {
                bool stroke=head&&Math.Abs(total.Y)<24&&Math.Abs(total.X)<52&&speed<240&&now-began>0.12;
                if(stroke)Current=Gesture.Stroking;
                else if(!head||total.Length>40||Math.Abs(total.Y)>24||speed>300)
                {Current=Gesture.Dragging;if(DragStarted!=null)DragStarted();if(DragDelta!=null)DragDelta(new Point(total.X,total.Y));step=new Vector();}
            }
            if(Current==Gesture.Dragging&&DragDelta!=null)DragDelta(new Point(step.X,step.Y));
            if(Current==Gesture.Stroking&&step.Length>1&&now-lastStroke>0.8)
            {lastStroke=now;if(Stroked!=null)Stroked();}
            previous=position;lastMove=now;
        }
        public void Up(double now)
        {
            Gesture finished=Current;Current=Gesture.None;
            if(finished==Gesture.Dragging){if(DragEnded!=null)DragEnded();return;}
            if(finished!=Gesture.Pending||now-lastClick<0.12)return;
            lastClick=now;if(now-burstStart>1.2){burstStart=now;clicks=0;}clicks++;
            if(Clicked!=null)Clicked(clicks>=3);
        }
        public void Cancel(){if(Current==Gesture.Dragging&&DragEnded!=null)DragEnded();Current=Gesture.None;}
    }
}
