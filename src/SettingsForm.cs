using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AudioSwitcher
{
    public class SettingsForm : Form
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly TaskbarButtonForm _ownerBtn;
        private readonly List<AudioDeviceInfo> _devices;
        private readonly bool _dark;

        private FluentDropdown _cmbDevA;
        private FluentDropdown _cmbIconA;
        private FluentTextBox _txtLabelA;

        private FluentDropdown _cmbDevB;
        private FluentDropdown _cmbIconB;
        private FluentTextBox _txtLabelB;

        private FluentSwitch _tglCompact;
        private FluentSwitch _tglAutoPos;
        private FluentSlider _sldOffset;
        private Label _lblOffsetVal;
        private FluentSwitch _tglShowTray;
        private FluentSwitch _tglAutoStart;
        private FluentTextBox _txtHotkeyBox;

        private bool _origCompact;
        private bool _origAutoPos;
        private int _origOffsetPx;
        private bool _origShowTray;
        private bool _loading;
        private bool _savedOrApplied;

        private int _hotkeyMods;
        private int _hotkeyVk;

        private Color _bgColor;
        private Color _cardBgColor;
        private Color _cardBorderColor;
        private Color _dividerColor;
        private Color _inputBgColor;
        private Color _inputHoverColor;
        private Color _inputBorderColor;
        private Color _textColor;
        private Color _mutedTextColor;
        private Color _accentColor;
        private Color _btnBgColor;
        private Color _btnHoverColor;

        public SettingsForm(AppConfig cfg, TaskbarButtonForm ownerBtn)
        {
            _ownerBtn = ownerBtn;
            _devices = CoreAudio.GetActiveRenderDevices();
            _hotkeyMods = cfg.HotkeyModifiers;
            _hotkeyVk = cfg.HotkeyKey;
            _dark = ThemeHelper.IsDarkAppsTheme();

            AutoScaleMode = AutoScaleMode.None;
            Text = "Настройки AudioSwitcher";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
            DoubleBuffered = true;

            if (_dark)
            {
                _bgColor = Color.FromArgb(28, 28, 31);
                _cardBgColor = Color.FromArgb(40, 40, 44);
                _cardBorderColor = Color.FromArgb(58, 58, 64);
                _dividerColor = Color.FromArgb(52, 52, 58);
                _inputBgColor = Color.FromArgb(50, 50, 55);
                _inputHoverColor = Color.FromArgb(58, 58, 64);
                _inputBorderColor = Color.FromArgb(72, 72, 80);
                _textColor = Color.FromArgb(244, 244, 248);
                _mutedTextColor = Color.FromArgb(168, 170, 178);
                _accentColor = Color.FromArgb(96, 205, 255);
                _btnBgColor = Color.FromArgb(50, 50, 55);
                _btnHoverColor = Color.FromArgb(62, 62, 68);
            }
            else
            {
                _bgColor = Color.FromArgb(243, 244, 247);
                _cardBgColor = Color.FromArgb(255, 255, 255);
                _cardBorderColor = Color.FromArgb(222, 224, 230);
                _dividerColor = Color.FromArgb(234, 236, 240);
                _inputBgColor = Color.FromArgb(250, 250, 252);
                _inputHoverColor = Color.FromArgb(242, 244, 248);
                _inputBorderColor = Color.FromArgb(204, 206, 214);
                _textColor = Color.FromArgb(24, 24, 28);
                _mutedTextColor = Color.FromArgb(100, 102, 110);
                _accentColor = Color.FromArgb(0, 120, 212);
                _btnBgColor = Color.FromArgb(250, 250, 252);
                _btnHoverColor = Color.FromArgb(236, 238, 242);
            }

            BackColor = _bgColor;
            ForeColor = _textColor;

            BuildUi();
            LoadValues(cfg);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                if (_dark)
                {
                    int val = 1;
                    DwmSetWindowAttribute(Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref val, sizeof(int));
                }
                int corner = DWMWCP_ROUND;
                DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));
            }
            catch { }
        }

        private void BuildUi()
        {
            const int formW = 580;
            const int padX = 20;
            const int contentW = formW - padX * 2; // 540

            int y = 14;
            HeaderBanner banner = new HeaderBanner(_dark, _accentColor, _textColor, _mutedTextColor)
            {
                Location = new Point(padX, y),
                Size = new Size(contentW, 44)
            };
            Controls.Add(banner);
            y += 50;

            RoundedCard cardA = CreateDeviceCard("УСТРОЙСТВО 1", new Point(padX, y), contentW, out _cmbDevA, out _cmbIconA, out _txtLabelA);
            Controls.Add(cardA);
            y += cardA.Height + 8;

            FluentButton btnSwap = CreateFluentButton("Поменять устройства местами", new Point((formW - 246) / 2, y), new Size(246, 28), false, true);
            btnSwap.Click += OnSwapClick;
            Controls.Add(btnSwap);
            y += 36;

            RoundedCard cardB = CreateDeviceCard("УСТРОЙСТВО 2", new Point(padX, y), contentW, out _cmbDevB, out _cmbIconB, out _txtLabelB);
            Controls.Add(cardB);
            y += cardB.Height + 12;

            // Grouped Fluent settings card
            const int rowH1 = 38;
            const int rowH2 = 42;
            const int rowH3 = 38;
            const int rowH4 = 38;
            const int rowH5 = 42;
            int setCardH = rowH1 + 1 + rowH2 + 1 + rowH3 + 1 + rowH4 + 1 + rowH5;

            RoundedCard setCard = new RoundedCard(_cardBgColor, _cardBorderColor, 9f)
            {
                Location = new Point(padX, y),
                Size = new Size(contentW, setCardH)
            };

            int sy = 0;
            // Row 1: Compact mode
            AddSettingText(setCard, "Компактный виджет", "Только иконка на панели задач", 14, sy, 360, rowH1);
            _tglCompact = new FluentSwitch(_dark, _accentColor)
            {
                Location = new Point(contentW - 14 - 38, sy + (rowH1 - 20) / 2),
                Size = new Size(38, 20)
            };
            _tglCompact.CheckedChanged += (s, e) => PushLivePreview();
            setCard.Controls.Add(_tglCompact);
            sy += rowH1;
            setCard.AddDivider(sy, 14, contentW - 28, _dividerColor);
            sy += 1;

            // Row 2: Auto position + live Fluent slider + toggle
            Label lblOffsetTitle = new Label
            {
                Text = "Отступ от трея",
                Location = new Point(14, sy + 11),
                Size = new Size(124, 20),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = _textColor,
                BackColor = Color.Transparent
            };
            _sldOffset = new FluentSlider(_dark)
            {
                Location = new Point(140, sy + 8),
                Size = new Size(276, 26),
                Minimum = 0,
                Maximum = 600
            };
            _sldOffset.ValueChanged += (s, e) =>
            {
                _lblOffsetVal.Text = _sldOffset.Value + " px";
                PushLivePreview();
            };

            _lblOffsetVal = new Label
            {
                Location = new Point(420, sy + 11),
                Size = new Size(58, 20),
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 9.0f, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = _accentColor,
                BackColor = Color.Transparent,
                Text = "6 px"
            };

            _tglAutoPos = new FluentSwitch(_dark, _accentColor)
            {
                Location = new Point(contentW - 14 - 38, sy + (rowH2 - 20) / 2),
                Size = new Size(38, 20)
            };
            _tglAutoPos.CheckedChanged += (s, e) =>
            {
                _sldOffset.Enabled = _tglAutoPos.Checked;
                _lblOffsetVal.ForeColor = _tglAutoPos.Checked ? _accentColor : _mutedTextColor;
                PushLivePreview();
            };
            setCard.Controls.AddRange(new Control[] { lblOffsetTitle, _sldOffset, _lblOffsetVal, _tglAutoPos });
            sy += rowH2;
            setCard.AddDivider(sy, 14, contentW - 28, _dividerColor);
            sy += 1;

            // Row 3: Tray icon
            AddSettingText(setCard, "Значок в системном трее", "Дополнительная иконка рядом с часами", 14, sy, 420, rowH3);
            _tglShowTray = new FluentSwitch(_dark, _accentColor)
            {
                Location = new Point(contentW - 14 - 38, sy + (rowH3 - 20) / 2),
                Size = new Size(38, 20)
            };
            _tglShowTray.CheckedChanged += (s, e) => PushLivePreview();
            setCard.Controls.Add(_tglShowTray);
            sy += rowH3;
            setCard.AddDivider(sy, 14, contentW - 28, _dividerColor);
            sy += 1;

            // Row 4: AutoStart
            AddSettingText(setCard, "Запускать вместе с Windows", "Автоматический старт при входе в систему", 14, sy, 420, rowH4);
            _tglAutoStart = new FluentSwitch(_dark, _accentColor)
            {
                Location = new Point(contentW - 14 - 38, sy + (rowH4 - 20) / 2),
                Size = new Size(38, 20)
            };
            setCard.Controls.Add(_tglAutoStart);
            sy += rowH4;
            setCard.AddDivider(sy, 14, contentW - 28, _dividerColor);
            sy += 1;

            // Row 5: Hotkey
            Label lblHot = new Label
            {
                Text = "Горячая клавиша",
                Location = new Point(14, sy + 11),
                Size = new Size(140, 20),
                ForeColor = _textColor,
                BackColor = Color.Transparent
            };
            _txtHotkeyBox = new FluentTextBox(_inputBgColor, _inputBorderColor, _accentColor, _textColor, true, true)
            {
                Location = new Point(162, sy + 6),
                Size = new Size(270, 29)
            };
            _txtHotkeyBox.InnerTextBox.KeyDown += OnHotkeyKeyDown;

            FluentButton btnClearHot = CreateFluentButton("Сброс", new Point(contentW - 14 - 86, sy + 6), new Size(86, 29), false, false);
            btnClearHot.Click += (s, e) => { _hotkeyMods = 0; _hotkeyVk = 0; _txtHotkeyBox.TextValue = "Нет"; };

            setCard.Controls.AddRange(new Control[] { lblHot, _txtHotkeyBox, btnClearHot });

            Controls.Add(setCard);
            y += setCard.Height + 14;

            // Footer buttons
            FluentButton btnTest = CreateFluentButton("Переключить сейчас", new Point(padX, y), new Size(184, 34), false, true);
            btnTest.Click += (s, e) => { SaveToOwner(); _ownerBtn.ToggleAudioDevice(); };

            FluentButton btnCancel = CreateFluentButton("Отмена", new Point(padX + contentW - 98, y), new Size(98, 34), false, false);
            btnCancel.Click += (s, e) => Close();

            FluentButton btnOk = CreateFluentButton("Сохранить", new Point(padX + contentW - 98 - 10 - 118, y), new Size(118, 34), true, false);
            btnOk.Click += (s, e) => { SaveToOwner(); Close(); };

            Controls.AddRange(new Control[] { btnTest, btnOk, btnCancel });

            ClientSize = new Size(formW, y + 34 + 18);
        }

        private void AddSettingText(Panel host, string title, string sub, int x, int y, int w, int h)
        {
            Label l1 = new Label
            {
                Text = title,
                Location = new Point(x, y + 4),
                Size = new Size(w, 17),
                Font = new Font("Segoe UI", 9.3f, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = _textColor,
                BackColor = Color.Transparent
            };
            Label l2 = new Label
            {
                Text = sub,
                Location = new Point(x, y + 20),
                Size = new Size(w, 15),
                Font = new Font("Segoe UI", 7.9f, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = _mutedTextColor,
                BackColor = Color.Transparent
            };
            host.Controls.Add(l1);
            host.Controls.Add(l2);
        }

        private RoundedCard CreateDeviceCard(
            string title,
            Point loc,
            int width,
            out FluentDropdown cmbDevice,
            out FluentDropdown cmbIcon,
            out FluentTextBox txtLabel)
        {
            const int cardH = 104;
            const int innerPad = 14;
            int innerW = width - innerPad * 2;

            RoundedCard card = new RoundedCard(_cardBgColor, _cardBorderColor, 9f)
            {
                Location = loc,
                Size = new Size(width, cardH)
            };

            Label lblTitle = new Label
            {
                Text = title,
                Location = new Point(innerPad, 9),
                Size = new Size(innerW, 16),
                Font = new Font("Segoe UI", 8.0f, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = _mutedTextColor,
                BackColor = Color.Transparent
            };

            cmbDevice = new FluentDropdown(_dark, _inputBgColor, _inputHoverColor, _inputBorderColor, _accentColor, _textColor, false)
            {
                Location = new Point(innerPad, 29),
                Size = new Size(innerW, 30)
            };

            cmbIcon = new FluentDropdown(_dark, _inputBgColor, _inputHoverColor, _inputBorderColor, _accentColor, _textColor, true)
            {
                Location = new Point(innerPad, 65),
                Size = new Size(156, 29)
            };
            cmbIcon.Items.Add(new DropdownItem { Label = "Наушники", IconKind = DeviceIconKind.Headphones, Tag = 0 });
            cmbIcon.Items.Add(new DropdownItem { Label = "Колонки", IconKind = DeviceIconKind.Speakers, Tag = 1 });

            Label lblCap = new Label
            {
                Text = "Название:",
                Location = new Point(innerPad + 166, 68),
                Size = new Size(80, 22),
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = _mutedTextColor,
                BackColor = Color.Transparent
            };

            int txtX = innerPad + 166 + 82;
            int txtW = (innerPad + innerW) - txtX;
            txtLabel = new FluentTextBox(_inputBgColor, _inputBorderColor, _accentColor, _textColor, false, false)
            {
                Location = new Point(txtX, 65),
                Size = new Size(txtW, 29)
            };

            card.Controls.AddRange(new Control[] { lblTitle, cmbDevice, cmbIcon, lblCap, txtLabel });
            return card;
        }

        private FluentButton CreateFluentButton(string text, Point loc, Size size, bool accent, bool withSwapIcon)
        {
            Color fill = accent ? Color.FromArgb(0, 120, 212) : _btnBgColor;
            Color hover = accent ? Color.FromArgb(24, 134, 224) : _btnHoverColor;
            Color border = accent ? Color.FromArgb(40, 148, 232) : _inputBorderColor;
            Color fg = accent ? Color.White : _textColor;

            return new FluentButton(text, fill, hover, border, fg, withSwapIcon)
            {
                Location = loc,
                Size = size
            };
        }

        private void LoadValues(AppConfig cfg)
        {
            _loading = true;
            try
            {
                PopulateDeviceCombo(_cmbDevA, cfg.DeviceA);
                PopulateDeviceCombo(_cmbDevB, cfg.DeviceB);

                _cmbIconA.SelectedIndex = cfg.DeviceA.IconKind == 0 ? 0 : 1;
                _cmbIconB.SelectedIndex = cfg.DeviceB.IconKind == 0 ? 0 : 1;
                _txtLabelA.TextValue = cfg.DeviceA.Label;
                _txtLabelB.TextValue = cfg.DeviceB.Label;

                int off = cfg.OffsetFromTrayPx;
                if (off < 0) off = 0;
                if (off > 600) off = 600;

                _origCompact = cfg.CompactMode;
                _origAutoPos = cfg.AutoPosition;
                _origOffsetPx = off;
                _origShowTray = cfg.ShowTrayIcon;

                _tglCompact.Checked = cfg.CompactMode;
                _tglAutoPos.Checked = cfg.AutoPosition;
                _sldOffset.Value = off;
                _sldOffset.Enabled = cfg.AutoPosition;
                _lblOffsetVal.Text = off + " px";
                _lblOffsetVal.ForeColor = cfg.AutoPosition ? _accentColor : _mutedTextColor;
                _tglShowTray.Checked = cfg.ShowTrayIcon;
                _tglAutoStart.Checked = ConfigManager.IsAutoStartEnabled();
                _txtHotkeyBox.TextValue = FormatHotkey(_hotkeyMods, _hotkeyVk);
            }
            finally
            {
                _loading = false;
            }
        }

        private void PushLivePreview()
        {
            if (_loading || _ownerBtn == null || _ownerBtn.IsDisposed) return;
            _ownerBtn.PreviewWidgetPlacement(
                _tglCompact.Checked,
                _tglAutoPos.Checked,
                _sldOffset.Value,
                _tglShowTray.Checked);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_savedOrApplied && _ownerBtn != null && !_ownerBtn.IsDisposed)
            {
                _ownerBtn.PreviewWidgetPlacement(_origCompact, _origAutoPos, _origOffsetPx, _origShowTray);
            }
            base.OnFormClosing(e);
        }

        private void PopulateDeviceCombo(FluentDropdown cmb, DeviceSlot slot)
        {
            cmb.Items.Clear();
            int selected = -1;
            for (int i = 0; i < _devices.Count; i++)
            {
                cmb.Items.Add(new DropdownItem
                {
                    Label = _devices[i].FriendlyName,
                    Tag = _devices[i],
                    IconKind = DeviceIconKind.Speakers
                });
                if (string.Equals(_devices[i].Id, slot.DeviceId, StringComparison.OrdinalIgnoreCase))
                {
                    selected = i;
                }
            }
            if (selected < 0 && !string.IsNullOrEmpty(slot.DeviceId))
            {
                AudioDeviceInfo offline = new AudioDeviceInfo
                {
                    Id = slot.DeviceId,
                    FriendlyName = (slot.DeviceName ?? slot.DeviceId) + " (отключено)"
                };
                cmb.Items.Add(new DropdownItem { Label = offline.FriendlyName, Tag = offline, IconKind = DeviceIconKind.Speakers });
                selected = cmb.Items.Count - 1;
            }
            if (selected >= 0) cmb.SelectedIndex = selected;
            else if (cmb.Items.Count > 0) cmb.SelectedIndex = 0;
        }

        private void OnSwapClick(object sender, EventArgs e)
        {
            int idxA = _cmbDevA.SelectedIndex;
            int idxB = _cmbDevB.SelectedIndex;
            if (idxA >= 0 && idxB >= 0)
            {
                AudioDeviceInfo dA = _cmbDevA.SelectedTag as AudioDeviceInfo;
                AudioDeviceInfo dB = _cmbDevB.SelectedTag as AudioDeviceInfo;
                if (dA != null && dB != null)
                {
                    _cmbDevA.SelectByDeviceId(dB.Id);
                    _cmbDevB.SelectByDeviceId(dA.Id);
                }
            }

            int icA = _cmbIconA.SelectedIndex;
            _cmbIconA.SelectedIndex = _cmbIconB.SelectedIndex;
            _cmbIconB.SelectedIndex = icA;

            string lblA = _txtLabelA.TextValue;
            _txtLabelA.TextValue = _txtLabelB.TextValue;
            _txtLabelB.TextValue = lblA;
        }

        private void OnHotkeyKeyDown(object sender, KeyEventArgs e)
        {
            e.SuppressKeyPress = true;
            if (e.KeyCode == Keys.Back || e.KeyCode == Keys.Escape)
            {
                _hotkeyMods = 0;
                _hotkeyVk = 0;
                _txtHotkeyBox.TextValue = "Нет";
                return;
            }
            if (e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.ShiftKey || e.KeyCode == Keys.Menu ||
                e.KeyCode == Keys.LWin || e.KeyCode == Keys.RWin)
            {
                return;
            }

            int mods = 0;
            if (e.Alt) mods |= 1;
            if (e.Control) mods |= 2;
            if (e.Shift) mods |= 4;

            _hotkeyMods = mods;
            _hotkeyVk = (int)e.KeyCode;
            _txtHotkeyBox.TextValue = FormatHotkey(_hotkeyMods, _hotkeyVk);
        }

        private static string FormatHotkey(int mods, int vk)
        {
            if (vk == 0) return "Нет";
            List<string> parts = new List<string>();
            if ((mods & 2) != 0) parts.Add("Ctrl");
            if ((mods & 1) != 0) parts.Add("Alt");
            if ((mods & 4) != 0) parts.Add("Shift");
            parts.Add(((Keys)vk).ToString());
            return string.Join("+", parts.ToArray());
        }

        private void SaveToOwner()
        {
            AppConfig cfg = ConfigManager.Load();
            AudioDeviceInfo dA = _cmbDevA.SelectedTag as AudioDeviceInfo;
            AudioDeviceInfo dB = _cmbDevB.SelectedTag as AudioDeviceInfo;

            if (dA != null)
            {
                cfg.DeviceA.DeviceId = dA.Id;
                cfg.DeviceA.DeviceName = dA.FriendlyName;
            }
            if (dB != null)
            {
                cfg.DeviceB.DeviceId = dB.Id;
                cfg.DeviceB.DeviceName = dB.FriendlyName;
            }

            cfg.DeviceA.IconKind = _cmbIconA.SelectedIndex == 0 ? 0 : 1;
            cfg.DeviceB.IconKind = _cmbIconB.SelectedIndex == 0 ? 0 : 1;
            cfg.DeviceA.Label = string.IsNullOrWhiteSpace(_txtLabelA.TextValue) ? "Устр. 1" : _txtLabelA.TextValue.Trim();
            cfg.DeviceB.Label = string.IsNullOrWhiteSpace(_txtLabelB.TextValue) ? "Устр. 2" : _txtLabelB.TextValue.Trim();

            cfg.CompactMode = _tglCompact.Checked;
            cfg.AutoPosition = _tglAutoPos.Checked;
            cfg.OffsetFromTrayPx = _sldOffset.Value;
            cfg.ShowTrayIcon = _tglShowTray.Checked;
            cfg.HotkeyModifiers = _hotkeyMods;
            cfg.HotkeyKey = _hotkeyVk;

            _origCompact = cfg.CompactMode;
            _origAutoPos = cfg.AutoPosition;
            _origOffsetPx = cfg.OffsetFromTrayPx;
            _origShowTray = cfg.ShowTrayIcon;
            _savedOrApplied = true;

            ConfigManager.SetAutoStart(_tglAutoStart.Checked);
            _ownerBtn.ApplyNewConfig(cfg);
        }
    }

    internal class HeaderBanner : Control
    {
        private readonly bool _dark;
        private readonly Color _accent;
        private readonly Color _fg;
        private readonly Color _muted;

        public HeaderBanner(bool dark, Color accent, Color fg, Color muted)
        {
            _dark = dark;
            _accent = accent;
            _fg = fg;
            _muted = muted;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color badgeBg = _dark ? Color.FromArgb(44, 52, 64) : Color.FromArgb(228, 240, 252);
            Color badgeBorder = _dark ? Color.FromArgb(68, 86, 108) : Color.FromArgb(180, 212, 244);
            RectangleF badgeRect = new RectangleF(1f, 4f, 36f, 36f);
            using (GraphicsPath gp = IconRenderer.CreateRoundedRect(badgeRect, 8f))
            using (Brush bg = new SolidBrush(badgeBg))
            using (Pen bp = new Pen(badgeBorder, 1f))
            {
                g.FillPath(bg, gp);
                g.DrawPath(bp, gp);
            }

            IconRenderer.DrawDeviceGlyph(g, DeviceIconKind.Headphones, new RectangleF(9f, 12f, 20f, 20f), _fg, _accent, true);

            using (Font fTitle = new Font("Segoe UI", 15f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font fSub = new Font("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Brush bFg = new SolidBrush(_fg))
            using (Brush bMuted = new SolidBrush(_muted))
            {
                g.DrawString("Переключатель звука", fTitle, bFg, 48f, 3f);
                g.DrawString("Выберите два аудиовыхода для переключения в один клик", fSub, bMuted, 48f, 24f);
            }
        }
    }

    internal class RoundedCard : Panel
    {
        private readonly Color _fill;
        private readonly Color _border;
        private readonly float _radius;
        private readonly List<int[]> _dividers = new List<int[]>();
        private Color _divCol;

        public RoundedCard(Color fill, Color border, float radius)
        {
            _fill = fill;
            _border = border;
            _radius = radius;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = fill;
        }

        public void AddDivider(int y, int x, int w, Color col)
        {
            _divCol = col;
            _dividers.Add(new int[] { x, y, w });
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color parentBg = Parent != null ? Parent.BackColor : _fill;
            e.Graphics.Clear(parentBg);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath gp = IconRenderer.CreateRoundedRect(rect, _radius))
            using (Brush fb = new SolidBrush(_fill))
            using (Pen bp = new Pen(_border, 1f))
            {
                g.FillPath(fb, gp);
                g.DrawPath(bp, gp);
            }

            if (_dividers.Count > 0)
            {
                using (Pen dp = new Pen(_divCol, 1f))
                {
                    foreach (int[] d in _dividers)
                    {
                        g.DrawLine(dp, d[0], d[1], d[0] + d[2], d[1]);
                    }
                }
            }
        }
    }

    internal class FluentTextBox : Panel
    {
        private readonly Color _fill;
        private readonly Color _border;
        private readonly Color _accent;
        private bool _focused;
        public readonly TextBox InnerTextBox;

        public string TextValue
        {
            get { return InnerTextBox.Text; }
            set { InnerTextBox.Text = value ?? string.Empty; }
        }

        public FluentTextBox(Color fill, Color border, Color accent, Color fg, bool readOnly, bool centerText)
        {
            _fill = fill;
            _border = border;
            _accent = accent;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            InnerTextBox = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = fill,
                ForeColor = fg,
                ReadOnly = readOnly,
                TextAlign = centerText ? HorizontalAlignment.Center : HorizontalAlignment.Left,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point),
                Location = new Point(10, 6),
                Width = 100
            };
            InnerTextBox.GotFocus += (s, e) => { _focused = true; Invalidate(); };
            InnerTextBox.LostFocus += (s, e) => { _focused = false; Invalidate(); };
            Controls.Add(InnerTextBox);
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (InnerTextBox != null)
            {
                InnerTextBox.Width = Math.Max(20, Width - 20);
                InnerTextBox.Top = Math.Max(2, (Height - InnerTextBox.Height) / 2);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            InnerTextBox.Focus();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color parentBg = Parent != null ? Parent.BackColor : _fill;
            e.Graphics.Clear(parentBg);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath gp = IconRenderer.CreateRoundedRect(rect, 6f))
            using (Brush fb = new SolidBrush(_fill))
            using (Pen bp = new Pen(_focused ? _accent : _border, _focused ? 1.4f : 1f))
            {
                g.FillPath(fb, gp);
                g.DrawPath(bp, gp);
            }
        }
    }

    internal class FluentButton : Control
    {
        private readonly Color _fill;
        private readonly Color _hoverFill;
        private readonly Color _border;
        private readonly Color _fg;
        private readonly bool _withSwapGlyph;
        private bool _hovered;
        private bool _pressed;

        public FluentButton(string text, Color fill, Color hoverFill, Color border, Color fg, bool withSwapGlyph)
        {
            Text = text;
            _fill = fill;
            _hoverFill = hoverFill;
            _border = border;
            _fg = fg;
            _withSwapGlyph = withSwapGlyph;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; _pressed = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (_pressed) { _pressed = false; Invalidate(); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color bg = _pressed ? ControlPaint.Dark(_hoverFill, 0.04f) : (_hovered ? _hoverFill : _fill);
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath gp = IconRenderer.CreateRoundedRect(rect, 7f))
            using (Brush fb = new SolidBrush(bg))
            using (Pen bp = new Pen(_border, 1f))
            {
                g.FillPath(fb, gp);
                g.DrawPath(bp, gp);
            }

            using (Font font = new Font("Segoe UI", 12.8f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Brush tb = new SolidBrush(_fg))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                if (_withSwapGlyph)
                {
                    string display = "\u21C4  " + Text;
                    g.DrawString(display, font, tb, new RectangleF(4f, 0f, Width - 8f, Height), sf);
                }
                else
                {
                    g.DrawString(Text, font, tb, new RectangleF(4f, 0f, Width - 8f, Height), sf);
                }
            }
        }
    }

    internal class FluentSwitch : Control
    {
        private readonly bool _dark;
        private readonly Color _accent;
        private bool _checked;
        private bool _hovered;

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    Invalidate();
                    if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
                }
            }
        }

        public FluentSwitch(bool dark, Color accent)
        {
            _dark = dark;
            _accent = accent;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; Invalidate(); }
        protected override void OnClick(EventArgs e) { base.OnClick(e); Checked = !_checked; }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float w = Width - 2f;
            float h = Height - 2f;
            RectangleF track = new RectangleF(1f, 1f, w, h);
            using (GraphicsPath gp = IconRenderer.CreateRoundedRect(track, h / 2f))
            {
                if (_checked)
                {
                    Color fill = _hovered ? ControlPaint.Light(_accent, 0.1f) : _accent;
                    using (Brush fb = new SolidBrush(fill))
                    {
                        g.FillPath(fb, gp);
                    }
                }
                else
                {
                    Color offFill = _dark
                        ? (_hovered ? Color.FromArgb(66, 66, 74) : Color.FromArgb(54, 54, 60))
                        : (_hovered ? Color.FromArgb(220, 222, 228) : Color.FromArgb(232, 234, 238));
                    Color offBorder = _dark ? Color.FromArgb(132, 134, 144) : Color.FromArgb(136, 138, 148);
                    using (Brush fb = new SolidBrush(offFill))
                    using (Pen bp = new Pen(offBorder, 1.2f))
                    {
                        g.FillPath(fb, gp);
                        g.DrawPath(bp, gp);
                    }
                }
            }

            float knob = h - 6f;
            float pad = 3f;
            float kx = _checked ? (1f + w - pad - knob) : (1f + pad);
            float ky = 1f + (h - knob) / 2f;
            Color knobColor = _checked
                ? (_dark ? Color.FromArgb(18, 22, 26) : Color.White)
                : (_dark ? Color.FromArgb(212, 214, 222) : Color.FromArgb(95, 98, 106));
            using (Brush kb = new SolidBrush(knobColor))
            {
                g.FillEllipse(kb, kx, ky, knob, knob);
            }
        }
    }

    internal class DropdownItem
    {
        public string Label;
        public DeviceIconKind IconKind;
        public object Tag;
    }

    internal class FluentDropdown : Control
    {
        private readonly bool _dark;
        private readonly Color _bg;
        private readonly Color _hoverBg;
        private readonly Color _border;
        private readonly Color _accent;
        private readonly Color _fg;
        private readonly bool _showIcon;

        public readonly List<DropdownItem> Items = new List<DropdownItem>();
        private int _selectedIndex = -1;
        private bool _hovered;
        private bool _open;
        private FluentDropdownPopup _popup;

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set { _selectedIndex = value; Invalidate(); }
        }

        public object SelectedTag
        {
            get { return (_selectedIndex >= 0 && _selectedIndex < Items.Count) ? Items[_selectedIndex].Tag : null; }
        }

        public FluentDropdown(bool dark, Color bg, Color hoverBg, Color border, Color accent, Color fg, bool showIcon)
        {
            _dark = dark;
            _bg = bg;
            _hoverBg = hoverBg;
            _border = border;
            _accent = accent;
            _fg = fg;
            _showIcon = showIcon;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        public void SelectByDeviceId(string id)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                AudioDeviceInfo info = Items[i].Tag as AudioDeviceInfo;
                if (info != null && string.Equals(info.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    SelectedIndex = i;
                    return;
                }
            }
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; Invalidate(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || Items.Count == 0) return;
            if (_popup != null && !_popup.IsDisposed)
            {
                _popup.Close();
                return;
            }
            OpenPopup();
        }

        private void OpenPopup()
        {
            _open = true;
            Invalidate();
            _popup = new FluentDropdownPopup(_dark, _accent, _fg, _showIcon, Items, _selectedIndex, idx =>
            {
                SelectedIndex = idx;
            });
            _popup.FormClosed += (s, e) =>
            {
                _open = false;
                _popup = null;
                Invalidate();
            };
            Point screenLoc = PointToScreen(new Point(0, Height + 3));
            _popup.ShowAt(screenLoc, Width);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath gp = IconRenderer.CreateRoundedRect(rect, 6f))
            using (Brush fb = new SolidBrush(_hovered || _open ? _hoverBg : _bg))
            using (Pen bp = new Pen(_open ? _accent : _border, _open ? 1.4f : 1f))
            {
                g.FillPath(fb, gp);
                g.DrawPath(bp, gp);
            }

            if (_selectedIndex >= 0 && _selectedIndex < Items.Count)
            {
                DropdownItem item = Items[_selectedIndex];
                float tx = 10f;
                if (_showIcon)
                {
                    Color icAccent = item.IconKind == DeviceIconKind.Headphones
                        ? _accent
                        : (_dark ? Color.FromArgb(96, 214, 108) : Color.FromArgb(16, 124, 16));
                    IconRenderer.DrawDeviceGlyph(g, item.IconKind, new RectangleF(10f, (Height - 15f) / 2f, 15f, 15f), _fg, icAccent, true);
                    tx = 32f;
                }

                float tw = Math.Max(10f, Width - tx - 26f);
                using (Font font = new Font("Segoe UI", 12.8f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Brush tb = new SolidBrush(_fg))
                using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
                {
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    g.DrawString(item.Label, font, tb, new RectangleF(tx, 0f, tw, Height), sf);
                }
            }

            // Modern downward chevron (no native white box arrow!)
            float cx = Width - 15f;
            float cy = Height / 2f - 1.5f;
            using (Pen cp = new Pen(_dark ? Color.FromArgb(192, 194, 202) : Color.FromArgb(96, 98, 106), 1.5f))
            {
                cp.StartCap = LineCap.Round;
                cp.EndCap = LineCap.Round;
                cp.LineJoin = LineJoin.Round;
                g.DrawLines(cp, new PointF[]
                {
                    new PointF(cx - 4f, cy),
                    new PointF(cx, cy + 4f),
                    new PointF(cx + 4f, cy)
                });
            }
        }
    }

    internal class FluentDropdownPopup : Form
    {
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_BORDER_COLOR = 34;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly bool _dark;
        private readonly Color _accent;
        private readonly Color _fg;
        private readonly bool _showIcon;
        private readonly List<DropdownItem> _items;
        private readonly int _selectedIdx;
        private readonly Action<int> _onSelect;
        private int _hoverIdx = -1;
        private bool _closing;
        private bool _dwmRounded;

        private const int ItemH = 30;
        private const int Pad = 5;

        public FluentDropdownPopup(
            bool dark,
            Color accent,
            Color fg,
            bool showIcon,
            List<DropdownItem> items,
            int selectedIdx,
            Action<int> onSelect)
        {
            _dark = dark;
            _accent = accent;
            _fg = fg;
            _showIcon = showIcon;
            _items = items;
            _selectedIdx = selectedIdx;
            _onSelect = onSelect;

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            BackColor = dark ? Color.FromArgb(44, 44, 48) : Color.White;

            Deactivate += (s, e) => CloseSafely();
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) CloseSafely(); };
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
                int c = 2;
                _dwmRounded = (DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref c, sizeof(int)) == 0);
                int bc = _dark ? 0x00484542 : 0x00D8D4D0;
                DwmSetWindowAttribute(Handle, DWMWA_BORDER_COLOR, ref bc, sizeof(int));
            }
            catch { }
        }

        public void ShowAt(Point loc, int w)
        {
            int h = Pad * 2 + _items.Count * ItemH;
            ClientSize = new Size(Math.Max(120, w), Math.Max(40, h));

            Rectangle wa = Screen.FromPoint(loc).WorkingArea;
            int x = loc.X;
            int y = loc.Y;
            if (y + Height > wa.Bottom - 8) y = loc.Y - 32 - Height;
            if (x + Width > wa.Right - 8) x = wa.Right - 8 - Width;
            if (x < wa.Left + 8) x = wa.Left + 8;

            Location = new Point(x, y);
            Show();
            Activate();
        }

        private void CloseSafely()
        {
            if (_closing || IsDisposed) return;
            _closing = true;
            try { Hide(); Close(); } catch { }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = (e.Y - Pad) / ItemH;
            if (e.Y < Pad || idx < 0 || idx >= _items.Count) idx = -1;
            if (idx != _hoverIdx) { _hoverIdx = idx; Invalidate(); }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            int idx = (e.Y - Pad) / ItemH;
            if (e.Y >= Pad && idx >= 0 && idx < _items.Count)
            {
                CloseSafely();
                if (_onSelect != null) _onSelect(idx);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color bg = _dark ? Color.FromArgb(44, 44, 48) : Color.White;
            Color hoverBg = _dark ? Color.FromArgb(58, 58, 64) : Color.FromArgb(236, 238, 242);
            Color selBg = _dark ? Color.FromArgb(52, 56, 64) : Color.FromArgb(234, 242, 252);
            Color border = _dark ? Color.FromArgb(68, 68, 76) : Color.FromArgb(216, 218, 224);

            g.Clear(bg);
            if (!_dwmRounded)
            {
                using (Pen p = new Pen(border, 1f)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            }

            using (Font f = new Font("Segoe UI", 12.8f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Brush tb = new SolidBrush(_fg))
            using (Brush ab = new SolidBrush(_accent))
            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;

                for (int i = 0; i < _items.Count; i++)
                {
                    int iy = Pad + i * ItemH;
                    Rectangle row = new Rectangle(Pad, iy, Width - Pad * 2, ItemH - 2);
                    if (i == _hoverIdx || i == _selectedIdx)
                    {
                        using (GraphicsPath gp = IconRenderer.CreateRoundedRect(new RectangleF(row.X, row.Y, row.Width, row.Height), 5f))
                        using (Brush rb = new SolidBrush(i == _hoverIdx ? hoverBg : selBg))
                        {
                            g.FillPath(rb, gp);
                        }
                    }

                    if (i == _selectedIdx)
                    {
                        using (GraphicsPath igp = IconRenderer.CreateRoundedRect(new RectangleF(row.X + 3f, row.Y + 6f, 3f, row.Height - 12f), 1.5f))
                        {
                            g.FillPath(ab, igp);
                        }
                    }

                    float tx = row.X + 11f;
                    if (_showIcon)
                    {
                        Color icAc = _items[i].IconKind == DeviceIconKind.Headphones
                            ? _accent
                            : (_dark ? Color.FromArgb(96, 214, 108) : Color.FromArgb(16, 124, 16));
                        IconRenderer.DrawDeviceGlyph(g, _items[i].IconKind, new RectangleF(tx, row.Y + (row.Height - 15f) / 2f, 15f, 15f), _fg, icAc, true);
                        tx += 22f;
                    }
                    g.DrawString(_items[i].Label, f, tb, new RectangleF(tx, row.Y, row.Right - tx - 6f, row.Height), sf);
                }
            }
        }
    }

    internal class FluentSlider : Control
    {
        private readonly bool _dark;
        private int _min = 0;
        private int _max = 600;
        private int _val = 6;
        private bool _dragging;
        private bool _hovered;

        public event EventHandler ValueChanged;

        public int Minimum
        {
            get { return _min; }
            set { _min = value; if (_val < _min) Value = _min; Invalidate(); }
        }

        public int Maximum
        {
            get { return _max; }
            set { _max = Math.Max(_min + 1, value); if (_val > _max) Value = _max; Invalidate(); }
        }

        public int Value
        {
            get { return _val; }
            set
            {
                int clamped = Math.Max(_min, Math.Min(_max, value));
                if (clamped != _val)
                {
                    _val = clamped;
                    Invalidate();
                    if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
                }
            }
        }

        public FluentSlider(bool dark)
        {
            _dark = dark;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; Invalidate(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left) return;
            Focus();
            _dragging = true;
            SetFromMouseX(e.X);
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging && Enabled) SetFromMouseX(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging) { _dragging = false; Invalidate(); }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!Enabled) return;
            Value = _val + (e.Delta > 0 ? 4 : -4);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Left || keyData == Keys.Right || keyData == Keys.Up || keyData == Keys.Down) return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (!Enabled) return;
            int step = e.Shift ? 10 : 1;
            if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) Value = _val - step;
            else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) Value = _val + step;
        }

        private void SetFromMouseX(int x)
        {
            const int pad = 9;
            int trackW = Math.Max(1, Width - pad * 2);
            double ratio = (x - pad) / (double)trackW;
            if (ratio < 0.0) ratio = 0.0;
            if (ratio > 1.0) ratio = 1.0;
            Value = _min + (int)Math.Round(ratio * (_max - _min));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            const float pad = 9f;
            float trackW = Math.Max(4f, Width - pad * 2f);
            float cy = Height / 2f;
            float trackH = 4f;

            double ratio = (_max > _min) ? (_val - _min) / (double)(_max - _min) : 0.0;
            float thumbX = pad + (float)(ratio * trackW);

            Color accent = Enabled
                ? (_dark ? Color.FromArgb(96, 205, 255) : Color.FromArgb(0, 120, 212))
                : (_dark ? Color.FromArgb(88, 92, 98) : Color.FromArgb(170, 174, 180));
            Color trackBg = _dark ? Color.FromArgb(78, 80, 86) : Color.FromArgb(204, 206, 212);
            Color outerThumb = _dark ? Color.FromArgb(62, 64, 70) : Color.White;
            Color thumbBorder = _dark ? Color.FromArgb(96, 98, 104) : Color.FromArgb(196, 198, 204);

            RectangleF fullTrack = new RectangleF(pad, cy - trackH / 2f, trackW, trackH);
            using (GraphicsPath gp = IconRenderer.CreateRoundedRect(fullTrack, trackH / 2f))
            using (Brush bg = new SolidBrush(trackBg))
            {
                g.FillPath(bg, gp);
            }

            float activeW = thumbX - pad;
            if (activeW > 1f)
            {
                RectangleF activeTrack = new RectangleF(pad, cy - trackH / 2f, activeW, trackH);
                using (GraphicsPath gp = IconRenderer.CreateRoundedRect(activeTrack, trackH / 2f))
                using (Brush fg = new SolidBrush(accent))
                {
                    g.FillPath(fg, gp);
                }
            }

            float outerR = _dragging ? 8.5f : (_hovered && Enabled ? 8f : 7.5f);
            using (Brush ob = new SolidBrush(outerThumb))
            using (Pen op = new Pen(thumbBorder, 1f))
            {
                g.FillEllipse(ob, thumbX - outerR, cy - outerR, outerR * 2f, outerR * 2f);
                g.DrawEllipse(op, thumbX - outerR, cy - outerR, outerR * 2f, outerR * 2f);
            }

            float innerR = _dragging ? 5.2f : (_hovered && Enabled ? 4.8f : 4.2f);
            using (Brush ib = new SolidBrush(accent))
            {
                g.FillEllipse(ib, thumbX - innerR, cy - innerR, innerR * 2f, innerR * 2f);
            }
        }
    }
}
