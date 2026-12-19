using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace XiaoJiMaoDesktopPet
{
    // A separate row on the transparent desktop canvas, outside the native shell menu.
    // WM_INPUT is a copy of the button notification. We never consume or replay a click.
    internal sealed class DesktopCall : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Device {public ushort Page,Usage; public uint Flags; public IntPtr Window;}
        [StructLayout(LayoutKind.Sequential)]
        struct MousePacket {
            public uint Kind,Length;
            public IntPtr Device,Param;
            public ushort Flags,Padding,Buttons,Data;
            public uint Raw;
            public int X,Y;
            public uint Extra;
        }
        [DllImport("user32.dll",SetLastError=true)]
        static extern bool RegisterRawInputDevices(ref Device input,uint count,uint size);
        [DllImport("user32.dll")]
        static extern uint GetRawInputData(IntPtr handle,uint command,out MousePacket data,ref uint length,uint header);

        readonly Window window;
        readonly HwndSource source;
        readonly Canvas host;
        readonly Button row;
        readonly Action<Point> call;
        readonly Func<bool> ready;
        readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(32)};
        readonly Stopwatch elapsed=Stopwatch.StartNew();
        readonly uint packetSize=(uint)Marshal.SizeOf(typeof(MousePacket));
        readonly uint headerSize=(uint)(8+2*IntPtr.Size);
        Point anchor;
        IntPtr popup;
        Rect lastRect=Rect.Empty;
        bool tracking,pressed,disposed;
        double scale=1;

        internal DesktopCall(Window owner,Func<bool> ready,Action<Point> call)
        {
            window=owner;host=(Canvas)owner.Content;
            this.call=call;this.ready=ready;
            source=(HwndSource)PresentationSource.FromVisual(owner);
            row=CreateRow(Choose);
            row.Visibility=Visibility.Collapsed;
            timer.Tick+=Update;
            if(!Listen(source.Handle))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            host.Children.Add(row);
            source.AddHook(OnMessage);
        }
        static bool Listen(IntPtr handle)
        {
            // Generic desktop mouse, RIDEV_INPUTSINK while visible, RIDEV_REMOVE on close.
            var input=new Device{Page=1,Usage=2,Flags=handle==IntPtr.Zero?1u:0x100u,Window=handle};
            return RegisterRawInputDevices(ref input,1,(uint)Marshal.SizeOf(typeof(Device)));
        }
        internal static Button CreateRow(Action choose)
        {
            var icon=FoodBook.Picture(Kitchen.Sprites.Idle[0],32);
            icon.Margin=new Thickness(0,0,9,0);
            var content=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
            content.Children.Add(icon);
            content.Children.Add(new TextBlock{Text=Lang.T("呼唤小鸡毛"),FontFamily=new FontFamily("Microsoft YaHei UI"),
                VerticalAlignment=VerticalAlignment.Center,FontSize=14,FontWeight=FontWeights.SemiBold,
                Foreground=new SolidColorBrush(Color.FromRgb(62,49,35))});
            var button=FoodBook.ActionButton(Lang.T("呼唤小鸡毛"),content,choose,"#FFF9EA","#D9C09A",true);
            button.Focusable=false;
            button.SnapsToDevicePixels=true;
            button.HorizontalContentAlignment=HorizontalAlignment.Center;
            return button;
        }
        // Use a full-width row at the closest free edge. A tall menu can use a side tab.
        internal static Rect Place(Rect menu,Point point,Size area)
        {
            const double height=44,gap=4,pad=4;
            double width=Math.Min(area.Width-2*pad,Math.Max(168,Math.Min(360,menu.Width)));
            double left=Math.Max(pad,Math.Min(area.Width-width-pad,menu.Left+(menu.Width-width)/2));
            bool above=menu.Top>=height+gap+pad,below=area.Height-menu.Bottom>=height+gap+pad;
            if(above||below){
                bool top=above&&(!below||point.Y<menu.Top+menu.Height/2);
                return new Rect(left,top?menu.Top-height-gap:menu.Bottom+gap,width,height);
            }
            width=168;
            double x=area.Width-menu.Right>=width+gap+pad?menu.Right+gap:menu.Left-gap-width;
            if(x<pad)return Rect.Empty;
            return new Rect(x,Math.Max(pad,Math.Min(area.Height-height-pad,point.Y-height/2)),width,height);
        }
        IntPtr OnMessage(IntPtr hwnd,int message,IntPtr w,IntPtr data,ref bool handled)
        {
            if(message!=0x00ff||disposed)return IntPtr.Zero;
            uint length=packetSize;
            MousePacket packet;
            if(GetRawInputData(data,0x10000003,out packet,ref length,headerSize)!=packetSize||packet.Kind!=0)
                return IntPtr.Zero;
            int buttons=packet.Buttons;
            if((buttons&15)==0)return IntPtr.Zero;
            if((buttons&4)!=0){
                Clear();
                if(!ready())return IntPtr.Zero;
                Point pt=DesktopPopup.Cursor();
                if(double.IsNaN(pt.X)||!new Rect(window.RenderSize).Contains(window.PointFromScreen(pt)))return IntPtr.Zero;
                if(!DesktopPopup.Background(pt))return IntPtr.Zero;
                anchor=pt;tracking=true;scale=source.CompositionTarget.TransformToDevice.M11;
                elapsed.Restart();timer.Start();
            }
            if(!tracking)return IntPtr.Zero;
            if((buttons&8)!=0&&popup==IntPtr.Zero){
                elapsed.Restart();
                Update(null,EventArgs.Empty);
            }
            if((buttons&1)!=0&&row.IsVisible){
                pressed=InsideRow();
                if(pressed)elapsed.Restart();
                else Clear();
            }
            if((buttons&2)!=0&&pressed){
                if(InsideRow())Choose();
                else Clear();
            }
            return IntPtr.Zero;
        }
        bool InsideRow()
        {
            var cursor=DesktopPopup.Cursor();
            return !double.IsNaN(cursor.X)&&new Rect(row.RenderSize).Contains(row.PointFromScreen(cursor));
        }
        void Update(object sender,EventArgs args)
        {
            if(disposed||!tracking)return;
            if(pressed){
                if(elapsed.ElapsedMilliseconds>3000)Clear();
                return;
            }
            if(popup==IntPtr.Zero){
                if(elapsed.ElapsedMilliseconds>1550){Clear();return;}
                popup=DesktopPopup.Find(anchor,scale);
                if(popup==IntPtr.Zero)return;
            }
            Rect bounds=DesktopPopup.Bounds(popup);
            if(bounds.IsEmpty){Clear();return;}
            if(bounds==lastRect)return;
            lastRect=bounds;
            Rect menu=new Rect(window.PointFromScreen(bounds.TopLeft),window.PointFromScreen(bounds.BottomRight));
            Rect slot=Place(menu,window.PointFromScreen(anchor),window.RenderSize);
            if(slot.IsEmpty){Clear();return;}
            Canvas.SetLeft(row,slot.Left);Canvas.SetTop(row,slot.Top);
            row.Width=slot.Width;row.Height=slot.Height;
            row.Visibility=Visibility.Visible;
        }
        void Choose()
        {
            if(disposed||!tracking||!row.IsVisible)return;
            var target=anchor;
            Clear();
            window.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(delegate{if(!disposed)call(target);}));
        }
        void Clear()
        {
            timer.Stop();
            popup=IntPtr.Zero;tracking=pressed=false;lastRect=Rect.Empty;
            row.Visibility=Visibility.Collapsed;
        }
        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            Clear();
            source.RemoveHook(OnMessage);
            Listen(IntPtr.Zero);
            host.Children.Remove(row);
        }
    }
}
