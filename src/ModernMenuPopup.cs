using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AudioSwitcher
{
    public class ModernMenuPopup : Form
    {
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_BORDER_COLOR = 34;
        private const int DWMWCP_ROUND = 2;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        private enum RowKind
        {
            HeroSwitch,
            SectionHeader,
            DeviceItem,
            Divider,
            FooterButtons
        }

        private class MenuRow
        {
            public RowKind Kind;
            public Rectangle Bounds;
            public Rectangle BoundsAlt;
            public string Text;
            public string SubText;
            public string DeviceId;
            public bool Checked;
            public DeviceIconKind IconKind;
            public bool HasCustomIcon;
        }

        private readonly Func<AppConfig> _getConfig;
        private readonly Action _onToggle;
        private readonly Action<string> _onSelectDevice;
        private readonly Action _onOpenSettings;
        private readonly Action _onExit;

        private readonly List<MenuRow> _rows = new List<MenuRow>();
        private float _scale = 1.0f;
        private bool _dark = true;
        private int _hoverIdx = -1;
        private int _hoverAlt = 0;
        private bool _closing;
        private bool _dwmRounded;

        public ModernMenuPopup(
            Func<AppConfig> getConfig,
            Action onToggle,
            Action<string> onSelectDevice,
            Action onOpenSettings,
            Action onExit)
        {
            _getConfig = getConfig;
            _onToggle = onToggle;
            _onSelectDevice = onSelectDevice;
            _onOpenSettings = onOpenSettings;
            _onExit = onExit;

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            KeyPreview = true;
            DoubleBuffered = true;

            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);

            Deactivate += (s, e) => CloseSafely();
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    CloseSafely();
                }
            };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080 | 0x00000008;
                cp.ClassStyle |= 0x00020000;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int corner = DWMWCP_ROUND;
                int hr = DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));
                _dwmRounded = (hr == 0);
                int borderCol = _dark ? 0x00464240 : 0x00D8D4D0;
                DwmSetWindowAttribute(Handle, DWMWA_BORDER_COLOR, ref borderCol, sizeof(int));
            }
            catch { }
        }

        public void BuildLayout(float scale)
        {
            _scale = scale > 0.5f ? scale : 1.0f;
            _dark = ThemeHelper.IsDarkTaskbar();
            BackColor = _dark ? Color.FromArgb(32, 32, 35) : Color.FromArgb(248, 248, 250);

            _rows.Clear();
            AppConfig cfg = _getConfig();
            ConfigManager.NormalizeDevices(cfg);
            List<AudioDeviceInfo> devices = CoreAudio.GetActiveRenderDevices();
            string curDefault = CoreAudio.GetDefaultRenderDeviceId();

            DeviceSlot activeSlot = ConfigManager.FindSlotById(cfg, curDefault);
            DeviceSlot nextSlot = ConfigManager.GetNextSlot(cfg, curDefault, devices);

            string activeName = activeSlot != null ? activeSlot.Label : "Другое устройство";
            foreach (AudioDeviceInfo d in devices)
            {
                if (string.Equals(d.Id, curDefault, StringComparison.OrdinalIgnoreCase))
                {
                    activeName = activeSlot != null
                        ? (activeSlot.Label + " — " + d.FriendlyName)
                        : d.FriendlyName;
                    break;
                }
            }

            string nextTitle = nextSlot != null ? ("Переключить на: " + nextSlot.Label) : "Переключить устройство";
            DeviceIconKind nextKind = nextSlot != null
                ? ConfigManager.ClampIconKind(nextSlot.IconKind)
                : DeviceIconKind.Speakers;

            int width = (int)Math.Round(392 * _scale);
            int pad = (int)Math.Round(10 * _scale);
            int innerW = width - pad * 2;
            int y = pad;

            // 1. Hero quick switch card
            int heroH = (int)Math.Round(54 * _scale);
            _rows.Add(new MenuRow
            {
                Kind = RowKind.HeroSwitch,
                Bounds = new Rectangle(pad, y, innerW, heroH),
                Text = nextTitle,
                SubText = "Сейчас: " + activeName,
                IconKind = nextKind,
                HasCustomIcon = true
            });
            y += heroH + (int)Math.Round(8 * _scale);

            // 2. Section header
            int hdrH = (int)Math.Round(20 * _scale);
            int cycleCount = cfg.Devices != null ? cfg.Devices.Count : 2;
            _rows.Add(new MenuRow
            {
                Kind = RowKind.SectionHeader,
                Bounds = new Rectangle(pad + (int)Math.Round(6 * _scale), y, innerW, hdrH),
                Text = "УСТРОЙСТВА ВОСПРОИЗВЕДЕНИЯ  (ЦИКЛ: " + cycleCount + ")"
            });
            y += hdrH + (int)Math.Round(2 * _scale);

            // 3. Active render devices
            int devRowH = (int)Math.Round(32 * _scale);
            foreach (AudioDeviceInfo dev in devices)
            {
                int slotIdx = ConfigManager.FindSlotIndexById(cfg, dev.Id);
                bool hasCustom = slotIdx >= 0;
                DeviceSlot slot = hasCustom ? cfg.Devices[slotIdx] : null;
                DeviceIconKind kind = hasCustom
                    ? ConfigManager.ClampIconKind(slot.IconKind)
                    : DeviceIconKind.Speakers;

                string tagSuffix = hasCustom
                    ? ("  [" + (slotIdx + 1) + ": " + slot.Label + "]")
                    : string.Empty;

                _rows.Add(new MenuRow
                {
                    Kind = RowKind.DeviceItem,
                    Bounds = new Rectangle(pad, y, innerW, devRowH),
                    Text = dev.FriendlyName,
                    SubText = tagSuffix,
                    DeviceId = dev.Id,
                    Checked = dev.IsDefault,
                    IconKind = kind,
                    HasCustomIcon = hasCustom
                });
                y += devRowH + (int)Math.Round(2 * _scale);
            }

            y += (int)Math.Round(4 * _scale);
            _rows.Add(new MenuRow
            {
                Kind = RowKind.Divider,
                Bounds = new Rectangle(pad, y, innerW, 1)
            });
            y += (int)Math.Round(8 * _scale);

            // 4. Footer buttons: Settings & Exit
            int footH = (int)Math.Round(34 * _scale);
            int gap = (int)Math.Round(8 * _scale);
            int exitW = (int)Math.Round(100 * _scale);
            int setW = innerW - exitW - gap;
            _rows.Add(new MenuRow
            {
                Kind = RowKind.FooterButtons,
                Bounds = new Rectangle(pad, y, setW, footH),
                BoundsAlt = new Rectangle(pad + setW + gap, y, exitW, footH),
                Text = "Настройки",
                SubText = "Выход"
            });
            y += footH + pad;

            ClientSize = new Size(width, y);
            Invalidate();
        }

        public void ShowAt(Point anchorScreen, float scale)
        {
            BuildLayout(scale);

            Screen scr = Screen.FromPoint(anchorScreen);
            Rectangle wa = scr.WorkingArea;
            int margin = (int)Math.Round(10 * _scale);

            int x = anchorScreen.X - Width / 2;
            if (x + Width > wa.Right - margin) x = wa.Right - margin - Width;
            if (x < wa.Left + margin) x = wa.Left + margin;

            int y = anchorScreen.Y - Height - (int)Math.Round(12 * _scale);
            if (y < wa.Top + margin)
            {
                y = anchorScreen.Y + (int)Math.Round(14 * _scale);
            }
            if (y + Height > wa.Bottom - margin)
            {
                y = wa.Bottom - margin - Height;
            }

            Location = new Point(x, y);
            Show();
            SetForegroundWindow(Handle);
            Activate();
        }

        private void CloseSafely()
        {
            if (_closing || IsDisposed) return;
            _closing = true;
            try
            {
                Hide();
                Close();
            }
            catch { }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int newIdx = -1;
            int newAlt = 0;

            for (int i = 0; i < _rows.Count; i++)
            {
                MenuRow r = _rows[i];
                if (r.Kind == RowKind.SectionHeader || r.Kind == RowKind.Divider) continue;
                if (r.Kind == RowKind.FooterButtons)
                {
                    if (r.Bounds.Contains(e.Location)) { newIdx = i; newAlt = 1; break; }
                    if (r.BoundsAlt.Contains(e.Location)) { newIdx = i; newAlt = 2; break; }
                }
                else if (r.Bounds.Contains(e.Location))
                {
                    newIdx = i;
                    break;
                }
            }

            if (newIdx != _hoverIdx || newAlt != _hoverAlt)
            {
                _hoverIdx = newIdx;
                _hoverAlt = newAlt;
                Cursor = _hoverIdx >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverIdx != -1 || _hoverAlt != 0)
            {
                _hoverIdx = -1;
                _hoverAlt = 0;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;

            for (int i = 0; i < _rows.Count; i++)
            {
                MenuRow r = _rows[i];
                if (r.Kind == RowKind.FooterButtons)
                {
                    if (r.Bounds.Contains(e.Location))
                    {
                        CloseSafely();
                        if (_onOpenSettings != null) _onOpenSettings();
                        return;
                    }
                    if (r.BoundsAlt.Contains(e.Location))
                    {
                        CloseSafely();
                        if (_onExit != null) _onExit();
                        return;
                    }
                    continue;
                }

                if (!r.Bounds.Contains(e.Location)) continue;

                switch (r.Kind)
                {
                    case RowKind.HeroSwitch:
                        CloseSafely();
                        if (_onToggle != null) _onToggle();
                        return;

                    case RowKind.DeviceItem:
                        string devId = r.DeviceId;
                        CloseSafely();
                        if (_onSelectDevice != null) _onSelectDevice(devId);
                        return;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color bg = _dark ? Color.FromArgb(32, 32, 35) : Color.FromArgb(248, 248, 250);
            Color cardBg = _dark ? Color.FromArgb(43, 43, 47) : Color.FromArgb(255, 255, 255);
            Color cardHoverBg = _dark ? Color.FromArgb(53, 53, 58) : Color.FromArgb(238, 242, 248);
            Color rowHoverBg = _dark ? Color.FromArgb(48, 48, 53) : Color.FromArgb(234, 236, 240);
            Color rowActiveBg = _dark ? Color.FromArgb(45, 48, 55) : Color.FromArgb(232, 240, 250);
            Color cardBorder = _dark ? Color.FromArgb(62, 62, 68) : Color.FromArgb(218, 220, 226);
            Color dividerCol = _dark ? Color.FromArgb(52, 52, 57) : Color.FromArgb(224, 226, 232);
            Color fgPrimary = _dark ? Color.FromArgb(245, 245, 248) : Color.FromArgb(24, 24, 28);
            Color fgMuted = _dark ? Color.FromArgb(164, 166, 174) : Color.FromArgb(98, 100, 108);
            Color accent = _dark ? Color.FromArgb(96, 205, 255) : Color.FromArgb(0, 103, 192);
            Color exitHover = _dark ? Color.FromArgb(98, 36, 40) : Color.FromArgb(244, 214, 216);

            g.Clear(bg);

            if (!_dwmRounded)
            {
                using (Pen outerPen = new Pen(cardBorder, 1f))
                {
                    g.DrawRectangle(outerPen, 0, 0, Width - 1, Height - 1);
                }
            }

            float radSmall = 6f * _scale;
            float radHero = 8f * _scale;

            using (Font fBold = new Font("Segoe UI", 13.5f * _scale, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font fReg = new Font("Segoe UI", 12.8f * _scale, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font fSub = new Font("Segoe UI", 11.2f * _scale, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font fHdr = new Font("Segoe UI", 10.5f * _scale, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Brush bPrimary = new SolidBrush(fgPrimary))
            using (Brush bMuted = new SolidBrush(fgMuted))
            using (Brush bAccent = new SolidBrush(accent))
            {
                for (int i = 0; i < _rows.Count; i++)
                {
                    MenuRow r = _rows[i];
                    bool hovered = (i == _hoverIdx);

                    switch (r.Kind)
                    {
                        case RowKind.HeroSwitch:
                            {
                                RectangleF rect = new RectangleF(r.Bounds.X, r.Bounds.Y, r.Bounds.Width, r.Bounds.Height);
                                using (GraphicsPath gp = IconRenderer.CreateRoundedRect(rect, radHero))
                                using (Brush fb = new SolidBrush(hovered ? cardHoverBg : cardBg))
                                using (Pen bp = new Pen(hovered ? accent : cardBorder, 1f))
                                {
                                    g.FillPath(fb, gp);
                                    g.DrawPath(bp, gp);
                                }

                                float iconSz = 22f * _scale;
                                RectangleF icBox = new RectangleF(
                                    r.Bounds.X + 12f * _scale,
                                    r.Bounds.Y + (r.Bounds.Height - iconSz) / 2f,
                                    iconSz,
                                    iconSz);
                                Color icAccent = IconRenderer.GetAccentColor(r.IconKind, _dark, false);
                                IconRenderer.DrawDeviceGlyph(g, r.IconKind, icBox, fgPrimary, icAccent, true);

                                float tx = r.Bounds.X + 44f * _scale;
                                float tw = r.Bounds.Width - 70f * _scale;
                                using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
                                {
                                    sf.Trimming = StringTrimming.EllipsisCharacter;
                                    g.DrawString(r.Text, fBold, bPrimary, new RectangleF(tx, r.Bounds.Y + 8f * _scale, tw, 20f * _scale), sf);
                                    g.DrawString(r.SubText, fSub, bMuted, new RectangleF(tx, r.Bounds.Y + 29f * _scale, tw, 17f * _scale), sf);
                                }

                                DrawSwapArrows(g, new PointF(r.Bounds.Right - 18f * _scale, r.Bounds.Y + r.Bounds.Height / 2f), 5.5f * _scale, fgMuted);
                                break;
                            }

                        case RowKind.SectionHeader:
                            g.DrawString(r.Text, fHdr, bMuted, r.Bounds.X, r.Bounds.Y + 2f * _scale);
                            break;

                        case RowKind.Divider:
                            using (Pen dp = new Pen(dividerCol, 1f))
                            {
                                g.DrawLine(dp, r.Bounds.X, r.Bounds.Y, r.Bounds.Right, r.Bounds.Y);
                            }
                            break;

                        case RowKind.DeviceItem:
                            {
                                if (r.Checked || hovered)
                                {
                                    RectangleF bgRect = new RectangleF(r.Bounds.X, r.Bounds.Y, r.Bounds.Width, r.Bounds.Height);
                                    using (GraphicsPath gp = IconRenderer.CreateRoundedRect(bgRect, radSmall))
                                    using (Brush fb = new SolidBrush(hovered ? rowHoverBg : rowActiveBg))
                                    {
                                        g.FillPath(fb, gp);
                                    }
                                }

                                if (r.Checked)
                                {
                                    float indH = 16f * _scale;
                                    RectangleF indRect = new RectangleF(
                                        r.Bounds.X + 3f * _scale,
                                        r.Bounds.Y + (r.Bounds.Height - indH) / 2f,
                                        3.2f * _scale,
                                        indH);
                                    using (GraphicsPath igp = IconRenderer.CreateRoundedRect(indRect, 1.6f * _scale))
                                    {
                                        g.FillPath(bAccent, igp);
                                    }
                                }

                                float iconSz = 15f * _scale;
                                RectangleF icBox = new RectangleF(
                                    r.Bounds.X + 12f * _scale,
                                    r.Bounds.Y + (r.Bounds.Height - iconSz) / 2f,
                                    iconSz,
                                    iconSz);
                                if (r.HasCustomIcon)
                                {
                                    Color icAc = IconRenderer.GetAccentColor(r.IconKind, _dark, false);
                                    IconRenderer.DrawDeviceGlyph(g, r.IconKind, icBox, r.Checked ? fgPrimary : fgMuted, icAc, true);
                                }
                                else
                                {
                                    IconRenderer.DrawDeviceGlyph(g, DeviceIconKind.Speakers, icBox, fgMuted, fgMuted, true);
                                }

                                float tx = r.Bounds.X + 35f * _scale;
                                float tw = r.Bounds.Width - 44f * _scale;
                                Font rowFont = r.Checked ? fBold : fReg;
                                using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
                                {
                                    sf.LineAlignment = StringAlignment.Center;
                                    sf.Trimming = StringTrimming.EllipsisCharacter;
                                    g.DrawString(r.Text + r.SubText, rowFont, r.Checked ? bPrimary : bMuted,
                                        new RectangleF(tx, r.Bounds.Y, tw, r.Bounds.Height), sf);
                                }
                                break;
                            }

                        case RowKind.FooterButtons:
                            {
                                RectangleF setRect = new RectangleF(r.Bounds.X, r.Bounds.Y, r.Bounds.Width, r.Bounds.Height);
                                RectangleF exitRect = new RectangleF(r.BoundsAlt.X, r.BoundsAlt.Y, r.BoundsAlt.Width, r.BoundsAlt.Height);
                                bool hovSet = hovered && _hoverAlt == 1;
                                bool hovExit = hovered && _hoverAlt == 2;

                                using (GraphicsPath gp1 = IconRenderer.CreateRoundedRect(setRect, radSmall))
                                using (Brush b1 = new SolidBrush(hovSet ? cardHoverBg : cardBg))
                                using (Pen p1 = new Pen(cardBorder, 1f))
                                {
                                    g.FillPath(b1, gp1);
                                    g.DrawPath(p1, gp1);
                                }

                                using (GraphicsPath gp2 = IconRenderer.CreateRoundedRect(exitRect, radSmall))
                                using (Brush b2 = new SolidBrush(hovExit ? exitHover : cardBg))
                                using (Pen p2 = new Pen(hovExit ? Color.FromArgb(200, 90, 96) : cardBorder, 1f))
                                {
                                    g.FillPath(b2, gp2);
                                    g.DrawPath(p2, gp2);
                                }

                                using (StringFormat sfCenter = new StringFormat())
                                {
                                    sfCenter.Alignment = StringAlignment.Center;
                                    sfCenter.LineAlignment = StringAlignment.Center;
                                    g.DrawString(r.Text, fReg, bPrimary, setRect, sfCenter);
                                    g.DrawString(r.SubText, fReg, bPrimary, exitRect, sfCenter);
                                }
                                break;
                            }
                    }
                }
            }
        }

        private static void DrawSwapArrows(Graphics g, PointF center, float r, Color col)
        {
            using (Pen p = new Pen(col, Math.Max(1.3f, r * 0.28f)))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;
                float y1 = center.Y - r * 0.45f;
                float y2 = center.Y + r * 0.45f;
                g.DrawLine(p, center.X - r, y1, center.X + r, y1);
                g.DrawLine(p, center.X + r * 0.4f, y1 - r * 0.4f, center.X + r, y1);
                g.DrawLine(p, center.X + r * 0.4f, y1 + r * 0.4f, center.X + r, y1);

                g.DrawLine(p, center.X - r, y2, center.X + r, y2);
                g.DrawLine(p, center.X - r * 0.4f, y2 - r * 0.4f, center.X - r, y2);
                g.DrawLine(p, center.X - r * 0.4f, y2 + r * 0.4f, center.X - r, y2);
            }
        }
    }
}
