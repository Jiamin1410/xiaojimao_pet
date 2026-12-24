using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Media;

namespace XiaoJiMaoDesktopPet
{
    internal sealed class PerchTarget
    {
        public IntPtr Handle;
        public string Title;
        public Rect Bounds; // In WPF DIPs
        public bool OccluderOnly;
        public double Top { get { return Bounds.Top; } }
        public double Left { get { return Bounds.Left; } }
        public double Right { get { return Bounds.Right; } }
        public double Width { get { return Bounds.Width; } }
    }

    internal static class WindowScanner
    {
        private const int GwlExStyle = -20;
        private const long WsExToolWindow = 0x00000080L;
        private const int DwmwaExtendedFrameBounds = 9;
        private const int DwmwaCloaked = 14;
        private static readonly uint CurrentPid = (uint)Process.GetCurrentProcess().Id;

        private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
        [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] private static extern IntPtr GetDesktopWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hwnd, StringBuilder sb, int max);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hwnd, StringBuilder sb, int max);
        [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out int value, int size);
        [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out NativeRect rect, int size);

        internal static bool TryGetBounds(IntPtr hwnd, Matrix fromDevice, out Rect bounds)
        {
            bounds = Rect.Empty;
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd) || !IsWindowVisible(hwnd) || IsIconic(hwnd)) return false;
            int cloaked;
            if (DwmGetWindowAttribute(hwnd, DwmwaCloaked, out cloaked, sizeof(int)) == 0 && cloaked != 0) return false;
            NativeRect r;
            if (DwmGetWindowAttribute(hwnd, DwmwaExtendedFrameBounds, out r, Marshal.SizeOf(typeof(NativeRect))) != 0)
            {
                if (!GetWindowRect(hwnd, out r)) return false;
            }
            if (r.Right - r.Left < 140 || r.Bottom - r.Top < 80) return false;
            Point tl = fromDevice.Transform(new Point(r.Left, r.Top));
            Point br = fromDevice.Transform(new Point(r.Right, r.Bottom));
            bounds = new Rect(tl, br);
            return bounds.Width >= 120 && bounds.Height >= 60;
        }

        internal static PerchTarget CreateTarget(IntPtr hwnd, string title, Rect bounds, Rect workArea)
        {
            // Maximized windows still obscure windows behind them in Z order.
            return new PerchTarget {
                Handle = hwnd, Title = title, Bounds = bounds,
                OccluderOnly = bounds.Top < workArea.Top + 42 || bounds.Top > workArea.Bottom - 24
            };
        }

        internal static List<PerchTarget> Scan(Rect workArea, Matrix fromDevice)
        {
            List<PerchTarget> list = new List<PerchTarget>();
            IntPtr shell = GetShellWindow();
            IntPtr desktop = GetDesktopWindow();
            StringBuilder cls = new StringBuilder(80);
            StringBuilder title = new StringBuilder(120);

            EnumWindows(delegate(IntPtr hwnd, IntPtr unused)
            {
                if (hwnd == shell || hwnd == desktop) return true;
                uint pid;
                GetWindowThreadProcessId(hwnd, out pid);
                if (pid == CurrentPid) return true;
                if ((GetWindowLong(hwnd, GwlExStyle) & WsExToolWindow) != 0) return true;

                Rect bounds;
                if (!TryGetBounds(hwnd, fromDevice, out bounds)) return true;

                cls.Clear();
                string className = GetClassName(hwnd, cls, cls.Capacity) > 0 ? cls.ToString() : "";
                if (className == "Progman" || className == "WorkerW" ||
                    className == "Shell_TrayWnd" || className == "Shell_SecondaryTrayWnd" ||
                    className == "Windows.UI.Core.CoreWindow")
                    return true;

                if (!bounds.IntersectsWith(workArea)) return true;

                title.Clear();
                string text = GetWindowText(hwnd, title, title.Capacity) > 0 ? title.ToString().Trim() : "";
                if (string.IsNullOrEmpty(text)) return true;
                if (text.Length > 24) text = text.Substring(0, 24) + "…";

                list.Add(CreateTarget(hwnd, text, bounds, workArea));
                return true;
            }, IntPtr.Zero);

            return list;
        }

        internal static bool IsOccluded(IntPtr targetHandle, double footX, double topY, List<PerchTarget> zOrdered)
        {
            for (int i = 0; i < zOrdered.Count; i++)
            {
                PerchTarget other = zOrdered[i];
                if (other.Handle == targetHandle) return false;
                if (footX >= other.Left + 4 && footX <= other.Right - 4 &&
                    topY >= other.Top - 8 && topY <= other.Bounds.Bottom - 4)
                    return true;
            }
            return false;
        }

        internal static PerchTarget FindSnapTarget(double footX, double footY, double snapRange, List<PerchTarget> zOrdered, double minLeftMargin)
        {
            PerchTarget best = null;
            double bestDist = snapRange + 1;
            for (int i = 0; i < zOrdered.Count; i++)
            {
                PerchTarget w = zOrdered[i];
                if (w.OccluderOnly) continue;
                if (footX < w.Left + minLeftMargin || footX > w.Right - minLeftMargin) continue;
                double dist = Math.Abs(footY - w.Top);
                if (dist > snapRange) continue;
                if (IsOccluded(w.Handle, footX, w.Top, zOrdered)) continue;
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = w;
                }
            }
            return best;
        }

        internal static PerchTarget FindFallTarget(double footX, double prevFootY, double nextFootY, List<PerchTarget> zOrdered, double minLeftMargin, IntPtr ignoreHwnd)
        {
            PerchTarget best = null;
            double bestTop = double.PositiveInfinity;
            for (int i = 0; i < zOrdered.Count; i++)
            {
                PerchTarget w = zOrdered[i];
                if (w.OccluderOnly || w.Handle == ignoreHwnd) continue;
                if (footX < w.Left + minLeftMargin || footX > w.Right - minLeftMargin) continue;
                if (w.Top < prevFootY - 2 || w.Top > nextFootY + 4) continue;
                if (IsOccluded(w.Handle, footX, w.Top, zOrdered)) continue;
                if (w.Top < bestTop)
                {
                    bestTop = w.Top;
                    best = w;
                }
            }
            return best;
        }
    }
}
