using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using Accessibility;

namespace XiaoJiMaoDesktopPet
{
    // Read the shell's geometry only. Explorer owns its menu, focus and mouse capture.
    internal static class DesktopPopup
    {
        [StructLayout(LayoutKind.Sequential)] struct XY {public int X,Y;}
        [StructLayout(LayoutKind.Sequential)] struct Edges {public int Left,Top,Right,Bottom;}
        delegate bool WindowCallback(IntPtr window,IntPtr argument);
        [DllImport("user32.dll")] static extern bool GetCursorPos(out XY point);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPhysicalPoint(XY point);
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr window,uint flags);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr window,StringBuilder name,int count);
        [DllImport("user32.dll")] static extern bool EnumWindows(WindowCallback callback,IntPtr arg);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window,out Edges rect);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr window,int flag,out int value,int size);
        [DllImport("oleacc.dll")] static extern int AccessibleObjectFromWindow(IntPtr window,uint objectId,
            ref Guid id,[MarshalAs(UnmanagedType.Interface)] out IAccessible element);

        internal static Point Cursor()
        {
            XY pt;
            return GetCursorPos(out pt)?new Point(pt.X,pt.Y):new Point(double.NaN,double.NaN);
        }
        static uint ProcessId(IntPtr window)
        {
            uint id;
            GetWindowThreadProcessId(window,out id);
            return id;
        }
        internal static string ClassOf(IntPtr window)
        {
            var name=new StringBuilder(80);
            return GetClassName(window,name,name.Capacity)==0?"":name.ToString();
        }
        internal static bool ShellSurface(string root,string leaf)
        {
            return (root=="WorkerW"||root=="Progman")&&
                (leaf=="SysListView32"||leaf=="SHELLDLL_DefView"||leaf==root);
        }
        internal static bool IsBlank(object child,object role)
        {
            // ROLE_SYSTEM_LIST and CHILDID_SELF, never an icon or its label.
            return child is int&&(int)child==0&&role is int&&(int)role==0x21;
        }
        internal static bool Background(Point point)
        {
            IntPtr surface=WindowFromPhysicalPoint(new XY{X=(int)point.X,Y=(int)point.Y});
            if(surface==IntPtr.Zero||ProcessId(surface)!=ProcessId(GetShellWindow()))return false;
            string leaf=ClassOf(surface);
            if(!ShellSurface(ClassOf(GetAncestor(surface,2)),leaf))return false;
            if(leaf!="SysListView32")return true;
            IAccessible list=null;
            try {
                var id=typeof(IAccessible).GUID;
                if(AccessibleObjectFromWindow(surface,0xfffffffc,ref id,out list)!=0||list==null)return false;
                return IsBlank(list.accHitTest((int)point.X,(int)point.Y),list.get_accRole(0));
            }catch(COMException){return false;}
            finally {if(list!=null&&Marshal.IsComObject(list))Marshal.ReleaseComObject(list);}
        }
        internal static bool MenuClass(string name)
        {
            return name=="#32768"||name=="Xaml_WindowedPopupClass"||
                name=="Microsoft.UI.Content.PopupWindowSiteBridge"||name=="Windows.UI.Core.CoreWindow"||
                name=="XamlExplorerHostIslandWindow"||name=="Windows.UI.Composition.DesktopWindowContentBridge";
        }
        internal static Rect Bounds(IntPtr window)
        {
            Edges edges;int hidden;
            if(window==IntPtr.Zero||!IsWindowVisible(window)||!GetWindowRect(window,out edges)||
               edges.Right<=edges.Left||edges.Bottom<=edges.Top||
               (DwmGetWindowAttribute(window,14,out hidden,sizeof(int))==0&&hidden!=0))return Rect.Empty;
            return new Rect(edges.Left,edges.Top,edges.Right-edges.Left,edges.Bottom-edges.Top);
        }
        internal static bool NearMenu(Rect rect,Point click,double scale)
        {
            if(rect.IsEmpty||rect.Width<105*scale||rect.Height<86*scale||rect.Width>590*scale)return false;
            rect.Inflate(44*scale,48*scale);
            return rect.Contains(click);
        }
        internal static IntPtr Find(Point click,double scale)
        {
            uint shell=ProcessId(GetShellWindow());
            if(shell==0)return IntPtr.Zero;
            IntPtr match=IntPtr.Zero;
            EnumWindows(delegate(IntPtr hwnd,IntPtr unused){
                if(ProcessId(hwnd)!=shell||!IsWindowVisible(hwnd)||!MenuClass(ClassOf(hwnd)))return true;
                if(!NearMenu(Bounds(hwnd),click,scale))return true;
                match=hwnd;
                return false;
            },IntPtr.Zero);
            return match;
        }
    }
}
