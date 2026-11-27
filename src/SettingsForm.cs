using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AudioSwitcher
{
    public class SettingsForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly TaskbarButtonForm _ownerBtn;
        private readonly List<AudioDeviceInfo> _devices;
        private readonly bool _dark;

        private ComboBox _cmbDevA;
        private ComboBox _cmbIconA;
        private TextBox _txtLabelA;

        private ComboBox _cmbDevB;
        private ComboBox _cmbIconB;
        private TextBox _txtLabelB;

        private CheckBox _chkCompact;
        private CheckBox _chkAutoPos;
        private NumericUpDown _numOffset;
        private CheckBox _chkShowTray;
        private CheckBox _chkAutoStart;
        private TextBox _txtHotkey;

        private int _hotkeyMods;
        private int _hotkeyVk;

        private Color _bgColor;
        private Color _cardBgColor;
        private Color _cardBorderColor;
        private Color _inputBgColor;
        private Color _inputBorderColor;
        private Color _textColor;
        private Color _mutedTextColor;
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
            Text = "Настройки переключателя звука";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);

            if (_dark)
            {
                _bgColor = Color.FromArgb(32, 32, 32);
                _cardBgColor = Color.FromArgb(41, 41, 41);
                _cardBorderColor = Color.FromArgb(68, 68, 68);
                _inputBgColor = Color.FromArgb(53, 53, 53);
                _inputBorderColor = Color.FromArgb(84, 84, 84);
                _textColor = Color.FromArgb(242, 242, 242);
                _mutedTextColor = Color.FromArgb(185, 185, 185);
                _btnBgColor = Color.FromArgb(55, 55, 55);
                _btnHoverColor = Color.FromArgb(72, 72, 72);
            }
            else
            {
                _bgColor = Color.FromArgb(243, 243, 243);
                _cardBgColor = Color.FromArgb(251, 251, 251);
                _cardBorderColor = Color.FromArgb(215, 215, 215);
                _inputBgColor = Color.White;
                _inputBorderColor = Color.FromArgb(180, 180, 180);
                _textColor = Color.FromArgb(28, 28, 28);
                _mutedTextColor = Color.FromArgb(96, 96, 96);
                _btnBgColor = Color.FromArgb(238, 238, 238);
                _btnHoverColor = Color.FromArgb(225, 225, 225);
            }

            BackColor = _bgColor;
            ForeColor = _textColor;

            BuildUi();
            LoadValues(cfg);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (_dark)
            {
                int val = 1;
                DwmSetWindowAttribute(Handle, 20, ref val, sizeof(int));
            }
        }

        private void BuildUi()
        {
            const int formW = 560;
            const int padX = 18;
            const int contentW = formW - padX * 2; // 524

            int y = 14;
            Label hdr = new Label
            {
                Text = "Выберите два аудиовыхода для переключения одним кликом по виджету на панели задач:",
                Location = new Point(padX, y),
                Size = new Size(contentW, 38),
                ForeColor = _mutedTextColor
            };
            Controls.Add(hdr);
            y += 42;

            Panel cardA = CreateDeviceCard("Устройство 1", new Point(padX, y), contentW, out _cmbDevA, out _cmbIconA, out _txtLabelA);
            Controls.Add(cardA);
            y += cardA.Height + 10;

            Button btnSwap = CreateStyledButton("Поменять устройства местами", new Point((formW - 250) / 2, y), new Size(250, 30), false);
            btnSwap.Click += OnSwapClick;
            Controls.Add(btnSwap);
            y += 40;

            Panel cardB = CreateDeviceCard("Устройство 2", new Point(padX, y), contentW, out _cmbDevB, out _cmbIconB, out _txtLabelB);
            Controls.Add(cardB);
            y += cardB.Height + 14;

            _chkCompact = new CheckBox
            {
                Text = "Компактный виджет (только иконка без текста)",
                Location = new Point(padX + 2, y),
                Size = new Size(contentW - 4, 24),
                ForeColor = _textColor
            };
            Controls.Add(_chkCompact);
            y += 28;

            _chkAutoPos = new CheckBox
            {
                Text = "Автопозиция слева от трея, отступ (px):",
                Location = new Point(padX + 2, y),
                Size = new Size(320, 24),
                ForeColor = _textColor
            };
            _chkAutoPos.CheckedChanged += (s, e) => { _numOffset.Enabled = _chkAutoPos.Checked; };

            _numOffset = new NumericUpDown
            {
                Location = new Point(padX + 328, y - 1),
                Size = new Size(78, 25),
                Minimum = 0,
                Maximum = 600,
                BackColor = _inputBgColor,
                ForeColor = _textColor,
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(_chkAutoPos);
            Controls.Add(_numOffset);
            y += 28;

            _chkShowTray = new CheckBox
            {
                Text = "Дополнительно показывать значок в системном трее",
                Location = new Point(padX + 2, y),
                Size = new Size(contentW - 4, 24),
                ForeColor = _textColor
            };
            Controls.Add(_chkShowTray);
            y += 28;

            _chkAutoStart = new CheckBox
            {
                Text = "Запускать вместе с Windows",
                Location = new Point(padX + 2, y),
                Size = new Size(contentW - 4, 24),
                ForeColor = _textColor
            };
            Controls.Add(_chkAutoStart);
            y += 32;

            Label lblHot = new Label
            {
                Text = "Горячая клавиша:",
                Location = new Point(padX + 2, y + 3),
                Size = new Size(140, 22),
                ForeColor = _textColor
            };

            _txtHotkey = new TextBox
            {
                Location = new Point(padX + 148, y + 1),
                Size = new Size(258, 25),
                BackColor = _inputBgColor,
                ForeColor = _textColor,
                BorderStyle = BorderStyle.FixedSingle,
                ReadOnly = true,
                TextAlign = HorizontalAlignment.Center
            };
            _txtHotkey.KeyDown += OnHotkeyKeyDown;

            Button btnClearHot = CreateStyledButton("Сброс", new Point(padX + contentW - 104, y), new Size(104, 27), false);
            btnClearHot.Click += (s, e) => { _hotkeyMods = 0; _hotkeyVk = 0; _txtHotkey.Text = "Нет"; };

            Controls.AddRange(new Control[] { lblHot, _txtHotkey, btnClearHot });
            y += 44;

            Button btnTest = CreateStyledButton("Переключить сейчас", new Point(padX, y), new Size(180, 34), false);
            btnTest.Click += (s, e) => { SaveToOwner(); _ownerBtn.ToggleAudioDevice(); };

            Button btnCancel = CreateStyledButton("Отмена", new Point(padX + contentW - 100, y), new Size(100, 34), false);
            btnCancel.Click += (s, e) => Close();

            Button btnOk = CreateStyledButton("Сохранить", new Point(padX + contentW - 100 - 10 - 116, y), new Size(116, 34), true);
            btnOk.Click += (s, e) => { SaveToOwner(); Close(); };

            Controls.AddRange(new Control[] { btnTest, btnOk, btnCancel });

            ClientSize = new Size(formW, y + 34 + 18);
        }

        private Panel CreateDeviceCard(
            string title,
            Point loc,
            int width,
            out ComboBox cmbDevice,
            out ComboBox cmbIcon,
            out TextBox txtLabel)
        {
            const int cardH = 104;
            const int innerPad = 14;
            int innerW = width - innerPad * 2;

            Panel card = new Panel
            {
                Location = loc,
                Size = new Size(width, cardH),
                BackColor = _cardBgColor
            };
            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF rect = new RectangleF(0.5f, 0.5f, card.Width - 1.5f, card.Height - 1.5f);
                using (GraphicsPath path = IconRenderer.CreateRoundedRect(rect, 6f))
                using (Pen borderPen = new Pen(_cardBorderColor, 1f))
                {
                    e.Graphics.DrawPath(borderPen, path);
                }
            };

            Label lblTitle = new Label
            {
                Text = title,
                Location = new Point(innerPad, 8),
                Size = new Size(innerW, 18),
                Font = new Font("Segoe UI", 9.0f, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = _mutedTextColor
            };

            cmbDevice = CreateThemedCombo(new Point(innerPad, 30), new Size(innerW, 27));
            cmbIcon = CreateIconCombo(new Point(innerPad, 65), new Size(142, 27));

            Label lblCap = new Label
            {
                Text = "Название:",
                Location = new Point(innerPad + 152, 67),
                Size = new Size(88, 23),
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = _textColor
            };

            int txtX = innerPad + 152 + 88 + 6;
            int txtW = (innerPad + innerW) - txtX;
            txtLabel = new TextBox
            {
                Location = new Point(txtX, 66),
                Size = new Size(txtW, 25),
                BackColor = _inputBgColor,
                ForeColor = _textColor,
                BorderStyle = BorderStyle.FixedSingle
            };

            card.Controls.AddRange(new Control[] { lblTitle, cmbDevice, cmbIcon, lblCap, txtLabel });
            return card;
        }

        private ComboBox CreateThemedCombo(Point loc, Size size)
        {
            ComboBox c = new ComboBox
            {
                Location = loc,
                Size = size,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 21,
                BackColor = _inputBgColor,
                ForeColor = _textColor
            };
            c.DrawItem += OnComboDrawItem;
            return c;
        }

        private ComboBox CreateIconCombo(Point loc, Size size)
        {
            ComboBox c = CreateThemedCombo(loc, size);
            c.Items.Add("Наушники");
            c.Items.Add("Колонки");
            return c;
        }

        private void OnComboDrawItem(object sender, DrawItemEventArgs e)
        {
            ComboBox cmb = sender as ComboBox;
            if (cmb == null) return;

            bool isEditBox = (e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit;
            bool selected = !isEditBox && (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color bg = selected ? Color.FromArgb(0, 120, 212) : _inputBgColor;
            Color fg = selected ? Color.White : _textColor;

            using (Brush b = new SolidBrush(bg))
            {
                e.Graphics.FillRectangle(b, e.Bounds);
            }

            if (e.Index >= 0 && e.Index < cmb.Items.Count)
            {
                string text = cmb.Items[e.Index].ToString();
                Rectangle textRect = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, Math.Max(1, e.Bounds.Width - 10), e.Bounds.Height);
                TextRenderer.DrawText(
                    e.Graphics,
                    text,
                    cmb.Font,
                    textRect,
                    fg,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private Button CreateStyledButton(string text, Point loc, Size size, bool accent)
        {
            Button btn = new Button
            {
                Text = text,
                Location = loc,
                Size = size,
                FlatStyle = FlatStyle.Flat,
                BackColor = accent ? Color.FromArgb(0, 120, 212) : _btnBgColor,
                ForeColor = accent ? Color.White : _textColor,
                UseVisualStyleBackColor = false
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = accent ? Color.FromArgb(24, 138, 226) : _inputBorderColor;
            btn.FlatAppearance.MouseOverBackColor = accent ? Color.FromArgb(20, 134, 224) : _btnHoverColor;
            return btn;
        }

        private void LoadValues(AppConfig cfg)
        {
            PopulateDeviceCombo(_cmbDevA, cfg.DeviceA);
            PopulateDeviceCombo(_cmbDevB, cfg.DeviceB);

            _cmbIconA.SelectedIndex = cfg.DeviceA.IconKind == 0 ? 0 : 1;
            _cmbIconB.SelectedIndex = cfg.DeviceB.IconKind == 0 ? 0 : 1;
            _txtLabelA.Text = cfg.DeviceA.Label;
            _txtLabelB.Text = cfg.DeviceB.Label;

            _chkCompact.Checked = cfg.CompactMode;
            _chkAutoPos.Checked = cfg.AutoPosition;
            int off = cfg.OffsetFromTrayPx;
            if (off < 0) off = 0;
            if (off > 600) off = 600;
            _numOffset.Value = off;
            _numOffset.Enabled = cfg.AutoPosition;
            _chkShowTray.Checked = cfg.ShowTrayIcon;
            _chkAutoStart.Checked = ConfigManager.IsAutoStartEnabled();
            _txtHotkey.Text = FormatHotkey(_hotkeyMods, _hotkeyVk);
        }

        private void PopulateDeviceCombo(ComboBox cmb, DeviceSlot slot)
        {
            cmb.Items.Clear();
            int selected = -1;
            for (int i = 0; i < _devices.Count; i++)
            {
                cmb.Items.Add(_devices[i]);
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
                cmb.Items.Add(offline);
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
                object itemA = _cmbDevA.Items[idxA];
                object itemB = _cmbDevB.Items[idxB];
                int newIdxA = _cmbDevA.Items.IndexOf(itemB);
                int newIdxB = _cmbDevB.Items.IndexOf(itemA);
                if (newIdxA >= 0) _cmbDevA.SelectedIndex = newIdxA;
                if (newIdxB >= 0) _cmbDevB.SelectedIndex = newIdxB;
            }

            int icA = _cmbIconA.SelectedIndex;
            _cmbIconA.SelectedIndex = _cmbIconB.SelectedIndex;
            _cmbIconB.SelectedIndex = icA;

            string lblA = _txtLabelA.Text;
            _txtLabelA.Text = _txtLabelB.Text;
            _txtLabelB.Text = lblA;
        }

        private void OnHotkeyKeyDown(object sender, KeyEventArgs e)
        {
            e.SuppressKeyPress = true;
            if (e.KeyCode == Keys.Back || e.KeyCode == Keys.Escape)
            {
                _hotkeyMods = 0;
                _hotkeyVk = 0;
                _txtHotkey.Text = "Нет";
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
            _txtHotkey.Text = FormatHotkey(_hotkeyMods, _hotkeyVk);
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
            AudioDeviceInfo dA = _cmbDevA.SelectedItem as AudioDeviceInfo;
            AudioDeviceInfo dB = _cmbDevB.SelectedItem as AudioDeviceInfo;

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
            cfg.DeviceA.Label = string.IsNullOrWhiteSpace(_txtLabelA.Text) ? "Устр. 1" : _txtLabelA.Text.Trim();
            cfg.DeviceB.Label = string.IsNullOrWhiteSpace(_txtLabelB.Text) ? "Устр. 2" : _txtLabelB.Text.Trim();

            cfg.CompactMode = _chkCompact.Checked;
            cfg.AutoPosition = _chkAutoPos.Checked;
            cfg.OffsetFromTrayPx = (int)_numOffset.Value;
            cfg.ShowTrayIcon = _chkShowTray.Checked;
            cfg.HotkeyModifiers = _hotkeyMods;
            cfg.HotkeyKey = _hotkeyVk;

            ConfigManager.SetAutoStart(_chkAutoStart.Checked);
            _ownerBtn.ApplyNewConfig(cfg);
        }
    }
}
