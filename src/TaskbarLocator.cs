using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace AudioSwitcher
{
    public struct TaskbarPlacement
    {
        public IntPtr ShellTrayHwnd;
        public uint ExplorerPid;
        public Rectangle TrayScreenRect;
        public Rectangle NotifyScreenRect;
        public Rectangle ButtonScreenRect;
        public Point ParentClientPos;
        public float DpiScale;
        public bool IsValid;
    }

    public static class TaskbarLocator
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X, Y;
        }

        private const uint GW_CHILD = 5;
        private const uint GW_HWNDNEXT = 2;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr parentHandle, IntPtr childAfter, string className, string windowTitle);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int MapWindowPoints(IntPtr hWndFrom, IntPtr hWndTo, ref POINT lpPoints, uint cPoints);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetTopWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        public static float GetScaleForHwnd(IntPtr hwnd)
        {
            try
            {
                if (hwnd != IntPtr.Zero && IsWindow(hwnd))
                {
                    uint dpi = GetDpiForWindow(hwnd);
                    if (dpi >= 96 && dpi <= 480) return dpi / 96.0f;
                }
            }
            catch { }

            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    if (g.DpiX >= 96f) return g.DpiX / 96.0f;
                }
            }
            catch { }

            return 1.0f;
        }

        public static Rectangle GetWindowRectangle(IntPtr hwnd)
        {
            RECT r;
            if (hwnd != IntPtr.Zero && IsWindow(hwnd) && GetWindowRect(hwnd, out r))
            {
                return Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
            }
            return Rectangle.Empty;
        }

        public static Point ScreenToParentClient(IntPtr parentHwnd, Point screenPt)
        {
            if (parentHwnd != IntPtr.Zero && IsWindow(parentHwnd))
            {
                POINT p = new POINT { X = screenPt.X, Y = screenPt.Y };
                MapWindowPoints(IntPtr.Zero, parentHwnd, ref p, 1);
                return new Point(p.X, p.Y);
            }
            return screenPt;
        }

        /// <summary>
        /// Checks whether an explorer.exe sibling child window sits above our widget inside Shell_TrayWnd
        /// (such as DesktopWindowContentBridge). Ignores unrelated non-explorer third-party windows.
        /// </summary>
        public static bool IsExplorerSiblingAbove(IntPtr hShellTray, uint explorerPid, IntPtr widgetHwnd)
        {
            if (hShellTray == IntPtr.Zero || widgetHwnd == IntPtr.Zero || !IsWindow(hShellTray))
                return false;

            IntPtr cur = GetTopWindow(hShellTray);
            int guard = 0;
            while (cur != IntPtr.Zero && cur != widgetHwnd && guard < 128)
            {
                uint pid;
                GetWindowThreadProcessId(cur, out pid);
                if (pid == explorerPid && IsWindowVisible(cur))
                {
                    return true;
                }
                cur = GetWindow(cur, GW_HWNDNEXT);
                guard++;
            }
            return false;
        }

        public static TaskbarPlacement ComputePlacement(AppConfig cfg, Size buttonSizePx)
        {
            TaskbarPlacement res = new TaskbarPlacement();
            IntPtr hTray = FindWindow("Shell_TrayWnd", null);
            if (hTray == IntPtr.Zero || !IsWindow(hTray))
            {
                return res;
            }

            Rectangle trayRect = GetWindowRectangle(hTray);
            if (trayRect.Width <= 0 || trayRect.Height <= 0)
            {
                return res;
            }

            uint expPid;
            GetWindowThreadProcessId(hTray, out expPid);
            float scale = GetScaleForHwnd(hTray);

            IntPtr hNotify = FindWindowEx(hTray, IntPtr.Zero, "TrayNotifyWnd", null);
            Rectangle notifyRect = GetWindowRectangle(hNotify);
            if (notifyRect.IsEmpty || notifyRect.Width <= 0 || !trayRect.IntersectsWith(notifyRect))
            {
                int estW = Math.Max(40, (int)Math.Round(180 * scale));
                notifyRect = new Rectangle(trayRect.Right - estW, trayRect.Top, estW, trayRect.Height);
            }

            int bw = buttonSizePx.Width;
            int bh = buttonSizePx.Height;
            int offsetScaled = (int)Math.Round(Math.Max(0, cfg.OffsetFromTrayPx) * scale);
            int margin = Math.Max(2, (int)Math.Round(4 * scale));

            int screenX;
            int screenY;

            if (cfg.AutoPosition || cfg.ManualOffsetX < 0)
            {
                if (trayRect.Width >= trayRect.Height)
                {
                    screenX = notifyRect.Left - offsetScaled - bw;
                    screenY = trayRect.Top + (trayRect.Height - bh) / 2;
                }
                else
                {
                    screenX = trayRect.Left + (trayRect.Width - bw) / 2;
                    screenY = notifyRect.Top - offsetScaled - bh;
                }
            }
            else
            {
                screenX = trayRect.Left + cfg.ManualOffsetX;
                screenY = (cfg.ManualY >= 0) ? (trayRect.Top + cfg.ManualY) : (trayRect.Top + (trayRect.Height - bh) / 2);
            }

            if (screenX < trayRect.Left + margin) screenX = trayRect.Left + margin;
            if (screenX + bw > trayRect.Right - margin) screenX = trayRect.Right - margin - bw;
            if (screenY < trayRect.Top + 1) screenY = trayRect.Top + 1;
            if (screenY + bh > trayRect.Bottom - 1) screenY = trayRect.Bottom - 1 - bh;

            Point clientPos = ScreenToParentClient(hTray, new Point(screenX, screenY));

            res.ShellTrayHwnd = hTray;
            res.ExplorerPid = expPid;
            res.TrayScreenRect = trayRect;
            res.NotifyScreenRect = notifyRect;
            res.ButtonScreenRect = new Rectangle(screenX, screenY, bw, bh);
            res.ParentClientPos = clientPos;
            res.DpiScale = scale;
            res.IsValid = true;
            return res;
        }
    }
}
