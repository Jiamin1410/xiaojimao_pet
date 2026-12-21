using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;

namespace XiaoJiMaoDesktopPet
{
    internal static class FullscreenMonitor
    {
        private const uint MonitorDefaultToNearest = 2;
        private static readonly uint CurrentPid = (uint)Process.GetCurrentProcess().Id;

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo
        {
            public int Size;
            public NativeRect Monitor;
            public NativeRect Work;
            public uint Flags;
        }

        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] private static extern IntPtr GetDesktopWindow();
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, StringBuilder name, int max);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
        [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

        internal static bool CoversScreen(Rect windowRect, Rect monitorRect, string className, bool ownProcess, bool isShellOrDesktop)
        {
            if (ownProcess || isShellOrDesktop || windowRect.IsEmpty || monitorRect.IsEmpty) return false;
            if (windowRect.Width <= 0 || windowRect.Height <= 0 || monitorRect.Width <= 0 || monitorRect.Height <= 0) return false;
            if (className == "Progman" || className == "WorkerW" ||
                className == "Shell_TrayWnd" || className == "Shell_SecondaryTrayWnd")
                return false;
            const double tolerance = 2;
            return windowRect.Left <= monitorRect.Left + tolerance &&
                windowRect.Top <= monitorRect.Top + tolerance &&
                windowRect.Right >= monitorRect.Right - tolerance &&
                windowRect.Bottom >= monitorRect.Bottom - tolerance;
        }

        internal static bool IsFullscreenOnMonitor(Window owner)
        {
            if (owner == null) return false;
            IntPtr foreground = GetForegroundWindow();
            if (foreground == IntPtr.Zero || !IsWindowVisible(foreground) || IsIconic(foreground)) return false;

            bool isShell = foreground == GetShellWindow() || foreground == GetDesktopWindow();
            uint pid;
            GetWindowThreadProcessId(foreground, out pid);
            bool ownProcess = pid == CurrentPid;
            if (ownProcess || isShell) return false;

            IntPtr ownerHandle = new WindowInteropHelper(owner).Handle;
            IntPtr fgMonitor = MonitorFromWindow(foreground, MonitorDefaultToNearest);
            if (fgMonitor == IntPtr.Zero) return false;
            if (ownerHandle != IntPtr.Zero)
            {
                IntPtr ownerMonitor = MonitorFromWindow(ownerHandle, MonitorDefaultToNearest);
                if (ownerMonitor != IntPtr.Zero && ownerMonitor != fgMonitor) return false;
            }

            NativeRect rawWin;
            if (!GetWindowRect(foreground, out rawWin)) return false;
            MonitorInfo info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
            if (!GetMonitorInfo(fgMonitor, ref info)) return false;

            StringBuilder name = new StringBuilder(80);
            string className = GetClassName(foreground, name, name.Capacity) > 0 ? name.ToString() : "";
            Rect winRect = new Rect(rawWin.Left, rawWin.Top, Math.Max(0, rawWin.Right - rawWin.Left), Math.Max(0, rawWin.Bottom - rawWin.Top));
            Rect monRect = new Rect(info.Monitor.Left, info.Monitor.Top, Math.Max(0, info.Monitor.Right - info.Monitor.Left), Math.Max(0, info.Monitor.Bottom - info.Monitor.Top));
            return CoversScreen(winRect, monRect, className, ownProcess, isShell);
        }
    }
}
