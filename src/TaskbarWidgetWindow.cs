using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AudioSwitcher
{
    public class TaskbarWidgetWindow : NativeWindow, IDisposable
    {
        private const int GWL_STYLE = -16;
        private const int GWL_EXSTYLE = -20;

        private const uint WS_CHILD = 0x40000000;
        private const uint WS_POPUP = 0x80000000;
        private const uint WS_VISIBLE = 0x10000000;
        private const uint WS_CLIPSIBLINGS = 0x04000000;

        private const uint WS_EX_TOOLWINDOW = 0x00000080;
        private const uint WS_EX_TOPMOST = 0x00000008;
        private const uint WS_EX_LAYERED = 0x00080000;
        private const uint WS_EX_NOACTIVATE = 0x08000000;

        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_FRAMECHANGED = 0x0020;
        private const uint SWP_SHOWWINDOW = 0x0040;
        private const uint SWP_HIDEWINDOW = 0x0080;

        private static readonly IntPtr HWND_TOP = IntPtr.Zero;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        private const int WM_DESTROY = 0x0002;
        private const int WM_PAINT = 0x000F;
        private const int WM_ERASEBKGND = 0x0014;
        private const int WM_MOUSEACTIVATE = 0x0021;
        private const int WM_NCHITTEST = 0x0084;
        private const int WM_MOUSEMOVE = 0x0200;
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_RBUTTONUP = 0x0205;
        private const int WM_MOUSELEAVE = 0x02A3;
        private const int WM_TIMER = 0x0113;

        private const int MA_NOACTIVATE = 3;
        private const int HTCLIENT = 1;
        private const int HOVER_TIMER_ID = 101;
        private const uint TME_LEAVE = 0x00000002;
        private const uint ULW_ALPHA = 0x00000002;
        private const uint LWA_COLORKEY = 0x00000001;

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TRACKMOUSEEVENT
        {
            public uint cbSize;
            public uint dwFlags;
            public IntPtr hwndTrack;
            public uint dwHoverTime;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PAINTSTRUCT
        {
            public IntPtr hdc;
            public bool fErase;
            public int rcLeft, rcTop, rcRight, rcBottom;
            public bool fRestore;
            public bool fIncUpdate;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public byte[] rgbReserved;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UpdateLayeredWindow(
            IntPtr hwnd,
            IntPtr hdcDst,
            ref Point pptDst,
            ref Size psize,
            IntPtr hdcSrc,
            ref Point pptSrc,
            uint crKey,
            ref BLENDFUNCTION pblend,
            uint dwFlags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hObject);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool TrackMouseEvent(ref TRACKMOUSEEVENT lpEventTrack);

        [DllImport("user32.dll")]
        private static extern IntPtr SetCapture(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetCursorPos(out Point lpPoint);

        [DllImport("user32.dll")]
        private static extern IntPtr BeginPaint(IntPtr hWnd, out PAINTSTRUCT lpPaint);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EndPaint(IntPtr hWnd, ref PAINTSTRUCT lpPaint);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool InvalidateRect(IntPtr hWnd, IntPtr lpRect, bool bErase);

        [DllImport("user32.dll")]
        private static extern IntPtr SetTimer(IntPtr hWnd, IntPtr nIDEvent, uint uElapse, IntPtr lpTimerFunc);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool KillTimer(IntPtr hWnd, IntPtr uIDEvent);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        public event Action ToggleRequested;
        public event Action<Point> ContextMenuRequested;
        public event Action<Point> ManualMoved;
        public event Action<bool, Rectangle> HoverTooltipRequested;
        public event Action HostDestroyed;

        private IntPtr _parentTaskbarHwnd;
        private uint _explorerPid;
        private bool _attachedAsChild;
        private bool _fallbackGdiColorKey;

        private int _width = 40;
        private int _height = 36;
        private Point _dstPos;
        private Rectangle _lastScreenBounds;
        private float _dpiScale = 1.0f;
        private int _iconSizePx = ConfigManager.DefaultWidgetIconSizePx;

        private DeviceIconKind _kind = DeviceIconKind.Headphones;
        private string _label = string.Empty;
        private bool _compact = false;
        private bool _darkTaskbar = true;
        private bool _isFallbackDevice = false;
        private bool _allowDrag = false;

        private bool _hovered;
        private bool _pressed;
        private bool _trackingLeave;
        private bool _dragging;
        private Point _dragStartCursor;
        private Point _dragStartLocal;
        private Bitmap _cachedGdiBitmap;
        private bool _disposed;

        public IntPtr ParentTaskbarHwnd { get { return _parentTaskbarHwnd; } }
        public bool IsAttachedAsChild { get { return _attachedAsChild; } }
        public bool IsDragging { get { return _dragging; } }

        public TaskbarWidgetWindow()
        {
        }

        public bool EnsureCreatedAndAttached(TaskbarPlacement placement)
        {
            if (_disposed) return false;

            if (Handle != IntPtr.Zero && IsWindow(Handle))
            {
                if (_attachedAsChild && placement.IsValid && placement.ShellTrayHwnd == _parentTaskbarHwnd)
                {
                    return true;
                }
                DestroyHandle();
            }

            _attachedAsChild = false;
            _parentTaskbarHwnd = IntPtr.Zero;
            _explorerPid = 0;

            CreateParams cp = new CreateParams();
            cp.Caption = "AudioSwitcherWidget";
            cp.X = placement.IsValid ? placement.ButtonScreenRect.X : 100;
            cp.Y = placement.IsValid ? placement.ButtonScreenRect.Y : 100;
            cp.Width = _width;
            cp.Height = _height;
            cp.Style = unchecked((int)(WS_POPUP | WS_CLIPSIBLINGS));
            cp.ExStyle = unchecked((int)(WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE));
            if (!placement.IsValid)
            {
                cp.ExStyle |= unchecked((int)WS_EX_TOPMOST);
            }

            CreateHandle(cp);
            if (Handle == IntPtr.Zero) return false;

            if (placement.IsValid && placement.ShellTrayHwnd != IntPtr.Zero && IsWindow(placement.ShellTrayHwnd))
            {
                long style = GetWindowLongPtr(Handle, GWL_STYLE).ToInt64();
                style = (style & ~(long)WS_POPUP) | (long)WS_CHILD | (long)WS_CLIPSIBLINGS;
                SetWindowLongPtr(Handle, GWL_STYLE, new IntPtr(style));

                IntPtr prev = SetParent(Handle, placement.ShellTrayHwnd);
                if (prev != IntPtr.Zero)
                {
                    _attachedAsChild = true;
                    _parentTaskbarHwnd = placement.ShellTrayHwnd;
                    _explorerPid = placement.ExplorerPid;
                    _dstPos = placement.ParentClientPos;
                    SetWindowPos(
                        Handle,
                        HWND_TOP,
                        _dstPos.X,
                        _dstPos.Y,
                        _width,
                        _height,
                        SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_FRAMECHANGED);
                    return true;
                }
            }

            // Fallback: topmost floating window if Shell_TrayWnd parenting is unavailable
            long fallbackEx = GetWindowLongPtr(Handle, GWL_EXSTYLE).ToInt64() | (long)WS_EX_TOPMOST;
            SetWindowLongPtr(Handle, GWL_EXSTYLE, new IntPtr(fallbackEx));
            _dstPos = placement.IsValid ? placement.ButtonScreenRect.Location : new Point(100, 100);
            SetWindowPos(
                Handle,
                HWND_TOPMOST,
                _dstPos.X,
                _dstPos.Y,
                _width,
                _height,
                SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_FRAMECHANGED);
            return true;
        }

        public void UpdateVisual(
            TaskbarPlacement placement,
            DeviceIconKind kind,
            string label,
            bool compact,
            bool darkTaskbar,
            bool isFallbackDevice,
            bool allowDrag,
            int iconSizePx)
        {
            if (_disposed) return;
            EnsureCreatedAndAttached(placement);
            if (Handle == IntPtr.Zero) return;

            int clampedIconPx = ConfigManager.ClampWidgetIconSize(iconSizePx);
            Size newSize = placement.IsValid
                ? placement.ButtonScreenRect.Size
                : IconRenderer.MeasureWidgetSize(label, compact, placement.DpiScale > 0 ? placement.DpiScale : 1.0f, 48, clampedIconPx);

            Point newDst = _attachedAsChild
                ? placement.ParentClientPos
                : (placement.IsValid ? placement.ButtonScreenRect.Location : _dstPos);

            Rectangle newScreenBounds = placement.IsValid
                ? placement.ButtonScreenRect
                : new Rectangle(newDst, newSize);

            bool sizeChanged = newSize.Width != _width || newSize.Height != _height;
            bool posChanged = newDst.X != _dstPos.X || newDst.Y != _dstPos.Y;
            bool stateChanged =
                _kind != kind ||
                !string.Equals(_label, label, StringComparison.Ordinal) ||
                _compact != compact ||
                _darkTaskbar != darkTaskbar ||
                _isFallbackDevice != isFallbackDevice ||
                _iconSizePx != clampedIconPx ||
                Math.Abs(_dpiScale - (placement.DpiScale > 0 ? placement.DpiScale : 1.0f)) > 0.01f;

            _width = newSize.Width;
            _height = newSize.Height;
            _dstPos = newDst;
            _lastScreenBounds = newScreenBounds;
            _dpiScale = placement.DpiScale > 0 ? placement.DpiScale : 1.0f;
            _iconSizePx = clampedIconPx;
            _kind = kind;
            _label = label ?? string.Empty;
            _compact = compact;
            _darkTaskbar = darkTaskbar;
            _isFallbackDevice = isFallbackDevice;
            _allowDrag = allowDrag;

            bool needShow = !IsWindowVisible(Handle);
            if (sizeChanged || posChanged || needShow)
            {
                SetWindowPos(
                    Handle,
                    _attachedAsChild ? HWND_TOP : HWND_TOPMOST,
                    _dstPos.X,
                    _dstPos.Y,
                    _width,
                    _height,
                    SWP_NOACTIVATE | SWP_SHOWWINDOW);
            }

            if (sizeChanged || posChanged || stateChanged || needShow || _cachedGdiBitmap == null)
            {
                RedrawSurface();
            }
            else
            {
                EnsureZOrder();
            }
        }

        public void HideWidget()
        {
            if (_disposed || Handle == IntPtr.Zero || !IsWindow(Handle)) return;

            _hovered = false;
            _pressed = false;
            KillTimer(Handle, new IntPtr(HOVER_TIMER_ID));
            if (HoverTooltipRequested != null)
            {
                HoverTooltipRequested(false, _lastScreenBounds);
            }

            if (IsWindowVisible(Handle))
            {
                SetWindowPos(
                    Handle,
                    HWND_TOP,
                    0,
                    0,
                    0,
                    0,
                    SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_HIDEWINDOW);
            }
        }

        public void EnsureZOrder()
        {
            if (_disposed || Handle == IntPtr.Zero || !IsWindow(Handle) || !IsWindowVisible(Handle)) return;

            if (_attachedAsChild)
            {
                if (_parentTaskbarHwnd != IntPtr.Zero &&
                    TaskbarLocator.IsExplorerSiblingAbove(_parentTaskbarHwnd, _explorerPid, Handle))
                {
                    SetWindowPos(Handle, HWND_TOP, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
                }
            }
            else
            {
                SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            }
        }

        private void RedrawSurface()
        {
            if (_disposed || Handle == IntPtr.Zero || !IsWindow(Handle)) return;

            if (!_fallbackGdiColorKey)
            {
                using (Bitmap bmp = IconRenderer.RenderWidgetPill(
                    _width,
                    _height,
                    _kind,
                    _label,
                    _compact,
                    _hovered,
                    _pressed,
                    _darkTaskbar,
                    _isFallbackDevice,
                    _dpiScale,
                    _iconSizePx,
                    null))
                {
                    IntPtr screenDc = GetDC(IntPtr.Zero);
                    IntPtr memDc = CreateCompatibleDC(screenDc);
                    IntPtr hBmp = IntPtr.Zero;
                    IntPtr oldBmp = IntPtr.Zero;
                    try
                    {
                        hBmp = bmp.GetHbitmap(Color.FromArgb(0));
                        oldBmp = SelectObject(memDc, hBmp);
                        Point ptDst = _dstPos;
                        Point ptSrc = new Point(0, 0);
                        Size sz = new Size(_width, _height);
                        BLENDFUNCTION bf = new BLENDFUNCTION
                        {
                            BlendOp = 0,
                            BlendFlags = 0,
                            SourceConstantAlpha = 255,
                            AlphaFormat = 1
                        };
                        bool ok = UpdateLayeredWindow(Handle, screenDc, ref ptDst, ref sz, memDc, ref ptSrc, 0, ref bf, ULW_ALPHA);
                        if (!ok)
                        {
                            SwitchToColorKeyFallback();
                        }
                    }
                    finally
                    {
                        if (oldBmp != IntPtr.Zero) SelectObject(memDc, oldBmp);
                        if (hBmp != IntPtr.Zero) DeleteObject(hBmp);
                        DeleteDC(memDc);
                        ReleaseDC(IntPtr.Zero, screenDc);
                    }
                }
            }

            if (_fallbackGdiColorKey)
            {
                if (_cachedGdiBitmap != null)
                {
                    _cachedGdiBitmap.Dispose();
                    _cachedGdiBitmap = null;
                }
                _cachedGdiBitmap = IconRenderer.RenderWidgetPill(
                    _width,
                    _height,
                    _kind,
                    _label,
                    _compact,
                    _hovered,
                    _pressed,
                    _darkTaskbar,
                    _isFallbackDevice,
                    _dpiScale,
                    _iconSizePx,
                    Color.FromArgb(1, 1, 1));
                InvalidateRect(Handle, IntPtr.Zero, false);
            }
        }

        private void SwitchToColorKeyFallback()
        {
            _fallbackGdiColorKey = true;
            SetLayeredWindowAttributes(Handle, 0x010101, 255, LWA_COLORKEY);
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case WM_MOUSEACTIVATE:
                    m.Result = new IntPtr(MA_NOACTIVATE);
                    return;

                case WM_ERASEBKGND:
                    m.Result = new IntPtr(1);
                    return;

                case WM_NCHITTEST:
                    m.Result = new IntPtr(HTCLIENT);
                    return;

                case WM_PAINT:
                    if (_fallbackGdiColorKey)
                    {
                        PAINTSTRUCT ps;
                        IntPtr hdc = BeginPaint(Handle, out ps);
                        try
                        {
                            if (_cachedGdiBitmap != null && hdc != IntPtr.Zero)
                            {
                                using (Graphics g = Graphics.FromHdc(hdc))
                                {
                                    g.DrawImageUnscaled(_cachedGdiBitmap, 0, 0);
                                }
                            }
                        }
                        finally
                        {
                            EndPaint(Handle, ref ps);
                        }
                        m.Result = IntPtr.Zero;
                        return;
                    }
                    break;

                case WM_MOUSEMOVE:
                    if (!_trackingLeave)
                    {
                        TRACKMOUSEEVENT tme = new TRACKMOUSEEVENT
                        {
                            cbSize = (uint)Marshal.SizeOf(typeof(TRACKMOUSEEVENT)),
                            dwFlags = TME_LEAVE,
                            hwndTrack = Handle,
                            dwHoverTime = 0
                        };
                        TrackMouseEvent(ref tme);
                        _trackingLeave = true;
                    }
                    if (_pressed && _allowDrag)
                    {
                        Point cur;
                        GetCursorPos(out cur);
                        int dx = cur.X - _dragStartCursor.X;
                        int dy = cur.Y - _dragStartCursor.Y;
                        if (!_dragging && (Math.Abs(dx) > 6 || Math.Abs(dy) > 6))
                        {
                            _dragging = true;
                            HideTooltip();
                        }
                        if (_dragging)
                        {
                            _dstPos = new Point(_dragStartLocal.X + dx, _dragStartLocal.Y + dy);
                            SetWindowPos(
                                Handle,
                                _attachedAsChild ? HWND_TOP : HWND_TOPMOST,
                                _dstPos.X,
                                _dstPos.Y,
                                0,
                                0,
                                SWP_NOSIZE | SWP_NOACTIVATE);
                            m.Result = IntPtr.Zero;
                            return;
                        }
                    }
                    if (!_hovered)
                    {
                        _hovered = true;
                        RedrawSurface();
                        SetTimer(Handle, new IntPtr(HOVER_TIMER_ID), 550, IntPtr.Zero);
                    }
                    m.Result = IntPtr.Zero;
                    return;

                case WM_MOUSELEAVE:
                    _trackingLeave = false;
                    if (_hovered || _pressed)
                    {
                        _hovered = false;
                        if (!_pressed) RedrawSurface();
                    }
                    HideTooltip();
                    m.Result = IntPtr.Zero;
                    return;

                case WM_TIMER:
                    if (m.WParam.ToInt32() == HOVER_TIMER_ID)
                    {
                        KillTimer(Handle, new IntPtr(HOVER_TIMER_ID));
                        if (_hovered && !_pressed && !_dragging && HoverTooltipRequested != null)
                        {
                            HoverTooltipRequested(true, _lastScreenBounds);
                        }
                    }
                    break;

                case WM_LBUTTONDOWN:
                    HideTooltip();
                    _pressed = true;
                    _dragging = false;
                    GetCursorPos(out _dragStartCursor);
                    _dragStartLocal = _dstPos;
                    SetCapture(Handle);
                    RedrawSurface();
                    m.Result = IntPtr.Zero;
                    return;

                case WM_LBUTTONUP:
                    {
                        bool wasPressed = _pressed;
                        bool wasDragging = _dragging;
                        _pressed = false;
                        _dragging = false;
                        ReleaseCapture();
                        RedrawSurface();

                        if (wasDragging)
                        {
                            if (ManualMoved != null)
                            {
                                Point scrPt = _dstPos;
                                if (_attachedAsChild && _parentTaskbarHwnd != IntPtr.Zero && IsWindow(_parentTaskbarHwnd))
                                {
                                    Rectangle pr = TaskbarLocator.GetWindowRectangle(_parentTaskbarHwnd);
                                    scrPt = new Point(pr.Left + _dstPos.X, pr.Top + _dstPos.Y);
                                }
                                ManualMoved(scrPt);
                            }
                        }
                        else if (wasPressed)
                        {
                            int lx = unchecked((short)(m.LParam.ToInt64() & 0xFFFF));
                            int ly = unchecked((short)((m.LParam.ToInt64() >> 16) & 0xFFFF));
                            if (lx >= -4 && lx <= _width + 4 && ly >= -4 && ly <= _height + 4)
                            {
                                if (ToggleRequested != null) ToggleRequested();
                            }
                        }
                        m.Result = IntPtr.Zero;
                        return;
                    }

                case WM_RBUTTONUP:
                    {
                        HideTooltip();
                        Point screenPt;
                        GetCursorPos(out screenPt);
                        if (ContextMenuRequested != null) ContextMenuRequested(screenPt);
                        m.Result = IntPtr.Zero;
                        return;
                    }

                case WM_DESTROY:
                    KillTimer(Handle, new IntPtr(HOVER_TIMER_ID));
                    if (!_disposed && HostDestroyed != null)
                    {
                        HostDestroyed();
                    }
                    break;
            }

            base.WndProc(ref m);
        }

        private void HideTooltip()
        {
            KillTimer(Handle, new IntPtr(HOVER_TIMER_ID));
            if (HoverTooltipRequested != null)
            {
                HoverTooltipRequested(false, _lastScreenBounds);
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            HideTooltip();
            if (_cachedGdiBitmap != null)
            {
                _cachedGdiBitmap.Dispose();
                _cachedGdiBitmap = null;
            }
            if (Handle != IntPtr.Zero)
            {
                DestroyHandle();
            }
        }
    }

    public class HoverTooltipWindow : NativeWindow, IDisposable
    {
        private const uint WS_POPUP = 0x80000000;
        private const uint WS_EX_TOOLWINDOW = 0x00000080;
        private const uint WS_EX_TOPMOST = 0x00000008;
        private const uint WS_EX_LAYERED = 0x00080000;
        private const uint WS_EX_NOACTIVATE = 0x08000000;
        private const uint WS_EX_TRANSPARENT = 0x00000020;

        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_SHOWWINDOW = 0x0040;
        private const uint SWP_HIDEWINDOW = 0x0080;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UpdateLayeredWindow(
            IntPtr hwnd, IntPtr hdcDst, ref Point pptDst, ref Size psize,
            IntPtr hdcSrc, ref Point pptSrc, uint crKey, ref BLENDFUNCTION pblend, uint dwFlags);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hObject);

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeleteObject(IntPtr hObject);

        private bool _visible;
        private bool _disposed;

        public void ShowTooltip(string title, string subtitle, Rectangle anchorScreen, bool dark, float scale)
        {
            if (_disposed) return;
            if (Handle == IntPtr.Zero)
            {
                CreateParams cp = new CreateParams();
                cp.Style = unchecked((int)WS_POPUP);
                cp.ExStyle = unchecked((int)(WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST | WS_EX_TRANSPARENT));
                cp.Width = 10;
                cp.Height = 10;
                CreateHandle(cp);
            }
            if (Handle == IntPtr.Zero) return;

            float padX = 12f * scale;
            float padY = 8f * scale;
            int w;
            int h;
            SizeF titleSz;
            SizeF subSz;

            using (Bitmap probe = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(probe))
            using (Font fTitle = new Font("Segoe UI", 13.0f * scale, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font fSub = new Font("Segoe UI", 11.5f * scale, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                titleSz = g.MeasureString(title, fTitle, 420);
                subSz = string.IsNullOrEmpty(subtitle) ? SizeF.Empty : g.MeasureString(subtitle, fSub, 420);
                w = (int)Math.Ceiling(Math.Max(titleSz.Width, subSz.Width) + padX * 2f);
                h = (int)Math.Ceiling(titleSz.Height + (subSz.Height > 0 ? (3f * scale + subSz.Height) : 0f) + padY * 2f);
            }

            Screen scr = Screen.FromRectangle(anchorScreen);
            int x = anchorScreen.Left + (anchorScreen.Width - w) / 2;
            int y = anchorScreen.Top - h - (int)Math.Round(8 * scale);
            if (y < scr.Bounds.Top + 4) y = anchorScreen.Bottom + (int)Math.Round(8 * scale);
            if (x < scr.Bounds.Left + 8) x = scr.Bounds.Left + 8;
            if (x + w > scr.Bounds.Right - 8) x = scr.Bounds.Right - 8 - w;

            using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.Clear(Color.Transparent);

                    RectangleF rect = new RectangleF(0.75f, 0.75f, w - 1.5f, h - 1.5f);
                    Color fill = dark ? Color.FromArgb(242, 36, 36, 38) : Color.FromArgb(246, 250, 250, 250);
                    Color border = dark ? Color.FromArgb(255, 72, 72, 76) : Color.FromArgb(255, 200, 200, 204);
                    Color fg1 = dark ? Color.White : Color.FromArgb(24, 24, 24);
                    Color fg2 = dark ? Color.FromArgb(190, 190, 195) : Color.FromArgb(90, 90, 95);

                    using (GraphicsPath gp = IconRenderer.CreateRoundedRect(rect, 7f * scale))
                    using (Brush b = new SolidBrush(fill))
                    using (Pen p = new Pen(border, Math.Max(1f, scale)))
                    {
                        g.FillPath(b, gp);
                        g.DrawPath(p, gp);
                    }

                    using (Font fTitle = new Font("Segoe UI", 13.0f * scale, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (Font fSub = new Font("Segoe UI", 11.5f * scale, FontStyle.Regular, GraphicsUnit.Pixel))
                    using (Brush b1 = new SolidBrush(fg1))
                    using (Brush b2 = new SolidBrush(fg2))
                    {
                        g.DrawString(title, fTitle, b1, padX, padY);
                        if (!string.IsNullOrEmpty(subtitle))
                        {
                            g.DrawString(subtitle, fSub, b2, padX, padY + titleSz.Height + 2f * scale);
                        }
                    }
                }

                IntPtr screenDc = GetDC(IntPtr.Zero);
                IntPtr memDc = CreateCompatibleDC(screenDc);
                IntPtr hBmp = IntPtr.Zero;
                IntPtr oldBmp = IntPtr.Zero;
                try
                {
                    hBmp = bmp.GetHbitmap(Color.FromArgb(0));
                    oldBmp = SelectObject(memDc, hBmp);
                    Point ptDst = new Point(x, y);
                    Point ptSrc = new Point(0, 0);
                    Size sz = new Size(w, h);
                    BLENDFUNCTION bf = new BLENDFUNCTION { BlendOp = 0, BlendFlags = 0, SourceConstantAlpha = 255, AlphaFormat = 1 };
                    UpdateLayeredWindow(Handle, screenDc, ref ptDst, ref sz, memDc, ref ptSrc, 0, ref bf, 2);
                }
                finally
                {
                    if (oldBmp != IntPtr.Zero) SelectObject(memDc, oldBmp);
                    if (hBmp != IntPtr.Zero) DeleteObject(hBmp);
                    DeleteDC(memDc);
                    ReleaseDC(IntPtr.Zero, screenDc);
                }
            }

            SetWindowPos(Handle, HWND_TOPMOST, x, y, w, h, SWP_NOACTIVATE | SWP_SHOWWINDOW);
            _visible = true;
        }

        public void HideTooltip()
        {
            if (_visible && Handle != IntPtr.Zero)
            {
                SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOACTIVATE | SWP_HIDEWINDOW | 0x0001 | 0x0002);
                _visible = false;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (Handle != IntPtr.Zero) DestroyHandle();
        }
    }
}
