using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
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

        private FluentScrollList _deviceListPanel;
        private readonly List<DeviceSlotEditor> _slotEditors = new List<DeviceSlotEditor>();
        private FluentButton _btnAddDevice;
        private RoundedCard _setCard;
        private FluentButton _btnTest;
        private FluentButton _btnOk;
        private FluentButton _btnCancel;

        private FluentSwitch _tglShowWidget;
        private FluentSwitch _tglCompact;
        private FluentSlider _sldIconSize;
        private Label _lblIconSizeTitle;
        private Label _lblIconSizeVal;
        private FluentSwitch _tglAutoPos;
        private FluentSlider _sldOffset;
        private Label _lblOffsetTitle;
        private Label _lblOffsetVal;
        private FluentSwitch _tglShowTray;
        private FluentSwitch _tglAutoStart;
        private FluentTextBox _txtHotkeyBox;

        private bool _origShowWidget;
        private bool _origCompact;
        private int _origIconSizePx;
        private bool _origAutoPos;
        private int _origOffsetPx;
        private bool _origShowTray;
        private bool _loading;
        private bool _guardingToggles;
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

        private class DeviceSlotEditor
        {
            public RoundedCard Card;
            public Label TitleLabel;
            public FluentButton BtnUp;
            public FluentButton BtnDown;
            public FluentButton BtnRemove;
            public FluentDropdown DevDropdown;
            public FluentIconPickerButton IconPicker;
            public FluentTextBox LabelInput;
            public DeviceIconKind LastAutoIcon;
        }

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

            try
            {
                using (Stream icoStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
                {
                    if (icoStream != null) Icon = new Icon(icoStream);
                }
            }
            catch { }
            if (Icon == null)
            {
                try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
                catch { }
            }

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
            const int formW = 588;
            const int padX = 20;
            const int contentW = formW - padX * 2; // 548

            int y = 14;
            HeaderBanner banner = new HeaderBanner(_dark, _accentColor, _textColor, _mutedTextColor)
            {
                Location = new Point(padX, y),
                Size = new Size(contentW, 44)
            };
            Controls.Add(banner);
            y += 50;

            _deviceListPanel = new FluentScrollList(_dark, _bgColor, _cardBorderColor)
            {
                Location = new Point(padX, y),
                Size = new Size(contentW, 208)
            };
            Controls.Add(_deviceListPanel);
            y += _deviceListPanel.Height + 8;

            _btnAddDevice = CreateFluentButton("Добавить устройство", new Point(padX, y), new Size(contentW, 30), false);
            _btnAddDevice.Click += (s, e) => AddNewDeviceSlot();
            Controls.Add(_btnAddDevice);
            y += 40;

            const int rowH0 = 38;
            const int rowH1 = 38;
            const int rowHSize = 42;
            const int rowH2 = 42;
            const int rowH3 = 38;
            const int rowH4 = 38;
            const int rowH5 = 42;
            int setCardH = rowH0 + 1 + rowH1 + 1 + rowHSize + 1 + rowH2 + 1 + rowH3 + 1 + rowH4 + 1 + rowH5;

            _setCard = new RoundedCard(_cardBgColor, _cardBorderColor, 9f)
            {
                Location = new Point(padX, y),
                Size = new Size(contentW, setCardH)
            };
            RoundedCard setCard = _setCard;

            int sy = 0;
            AddSettingText(setCard, "Виджет на панели задач", "Кнопка переключения слева от трея", 14, sy, 360, rowH0);
            _tglShowWidget = new FluentSwitch(_dark, _accentColor)
            {
                Location = new Point(contentW - 14 - 38, sy + (rowH0 - 20) / 2),
                Size = new Size(38, 20)
            };
            _tglShowWidget.CheckedChanged += (s, e) =>
            {
                if (_loading || _guardingToggles) return;
                _guardingToggles = true;
                try
                {
                    if (!_tglShowWidget.Checked && !_tglShowTray.Checked)
                    {
                        _tglShowTray.Checked = true;
                    }
                    UpdateWidgetControlsEnabled();
                }
                finally
                {
                    _guardingToggles = false;
                }
                PushLivePreview();
            };
            setCard.Controls.Add(_tglShowWidget);
            sy += rowH0;
            setCard.AddDivider(sy, 14, contentW - 28, _dividerColor);
            sy += 1;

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

            _lblIconSizeTitle = new Label
            {
                Text = "Размер иконки",
                Location = new Point(14, sy + 11),
                Size = new Size(124, 20),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = _textColor,
                BackColor = Color.Transparent
            };
            _sldIconSize = new FluentSlider(_dark)
            {
                Location = new Point(140, sy + 8),
                Size = new Size(284, 26),
                Minimum = ConfigManager.MinWidgetIconSizePx,
                Maximum = ConfigManager.MaxWidgetIconSizePx
            };
            _sldIconSize.ValueChanged += (s, e) =>
            {
                _lblIconSizeVal.Text = _sldIconSize.Value + " px";
                PushLivePreview();
            };

            _lblIconSizeVal = new Label
            {
                Location = new Point(428, sy + 11),
                Size = new Size(58, 20),
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 9.0f, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = _accentColor,
                BackColor = Color.Transparent,
                Text = "16 px"
            };
            setCard.Controls.AddRange(new Control[] { _lblIconSizeTitle, _sldIconSize, _lblIconSizeVal });
            sy += rowHSize;
            setCard.AddDivider(sy, 14, contentW - 28, _dividerColor);
            sy += 1;

            _lblOffsetTitle = new Label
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
                Size = new Size(284, 26),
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
                Location = new Point(428, sy + 11),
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
                UpdateWidgetControlsEnabled();
                PushLivePreview();
            };
            setCard.Controls.AddRange(new Control[] { _lblOffsetTitle, _sldOffset, _lblOffsetVal, _tglAutoPos });
            sy += rowH2;
            setCard.AddDivider(sy, 14, contentW - 28, _dividerColor);
            sy += 1;

            AddSettingText(setCard, "Значок в системном трее", "Дополнительная иконка рядом с часами", 14, sy, 420, rowH3);
            _tglShowTray = new FluentSwitch(_dark, _accentColor)
            {
                Location = new Point(contentW - 14 - 38, sy + (rowH3 - 20) / 2),
                Size = new Size(38, 20)
            };
            _tglShowTray.CheckedChanged += (s, e) =>
            {
                if (_loading || _guardingToggles) return;
                _guardingToggles = true;
                try
                {
                    if (!_tglShowTray.Checked && !_tglShowWidget.Checked)
                    {
                        _tglShowWidget.Checked = true;
                        UpdateWidgetControlsEnabled();
                    }
                }
                finally
                {
                    _guardingToggles = false;
                }
                PushLivePreview();
            };
            setCard.Controls.Add(_tglShowTray);
            sy += rowH3;
            setCard.AddDivider(sy, 14, contentW - 28, _dividerColor);
            sy += 1;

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
                Size = new Size(278, 29)
            };
            _txtHotkeyBox.InnerTextBox.KeyDown += OnHotkeyKeyDown;

            FluentButton btnClearHot = CreateFluentButton("Сброс", new Point(contentW - 14 - 86, sy + 6), new Size(86, 29), false);
            btnClearHot.Click += (s, e) => { _hotkeyMods = 0; _hotkeyVk = 0; _txtHotkeyBox.TextValue = "Нет"; };

            setCard.Controls.AddRange(new Control[] { lblHot, _txtHotkeyBox, btnClearHot });

            Controls.Add(_setCard);
            y += _setCard.Height + 14;

            _btnTest = CreateFluentButton("\u21C4  Следующее устройство", new Point(padX, y), new Size(198, 34), false);
            _btnTest.Click += (s, e) => { SaveToOwner(); _ownerBtn.ToggleAudioDevice(); };

            _btnCancel = CreateFluentButton("Отмена", new Point(padX + contentW - 98, y), new Size(98, 34), false);
            _btnCancel.Click += (s, e) => Close();

            _btnOk = CreateFluentButton("Сохранить", new Point(padX + contentW - 98 - 10 - 118, y), new Size(118, 34), true);
            _btnOk.Click += (s, e) => { SaveToOwner(); Close(); };

            Controls.AddRange(new Control[] { _btnTest, _btnOk, _btnCancel });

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

        private DeviceSlotEditor CreateSlotEditor(DeviceSlot slot)
        {
            const int cardH = 100;
            const int innerPad = 14;
            int cardW = _deviceListPanel.CardWidth;
            int innerW = cardW - innerPad * 2;

            RoundedCard card = new RoundedCard(_cardBgColor, _cardBorderColor, 9f)
            {
                Size = new Size(cardW, cardH)
            };

            Label lblTitle = new Label
            {
                Location = new Point(innerPad, 8),
                Size = new Size(innerW - 96, 18),
                Font = new Font("Segoe UI", 8.0f, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = _mutedTextColor,
                BackColor = Color.Transparent
            };

            int btnY = 5;
            FluentButton btnUp = CreateMiniCardButton("\u2191", new Point(cardW - innerPad - 82, btnY), false);
            FluentButton btnDown = CreateMiniCardButton("\u2193", new Point(cardW - innerPad - 54, btnY), false);
            FluentButton btnRem = CreateMiniCardButton("\u2715", new Point(cardW - innerPad - 26, btnY), true);

            FluentDropdown cmbDev = new FluentDropdown(_dark, _inputBgColor, _inputHoverColor, _inputBorderColor, _accentColor, _textColor)
            {
                Location = new Point(innerPad, 29),
                Size = new Size(innerW, 29)
            };
            PopulateDeviceCombo(cmbDev, slot);

            DeviceIconKind initKind = ConfigManager.ClampIconKind(slot.IconKind);
            FluentIconPickerButton iconBtn = new FluentIconPickerButton(_dark, _inputBgColor, _inputHoverColor, _inputBorderColor, _accentColor, _textColor)
            {
                Location = new Point(innerPad, 64),
                Size = new Size(162, 28),
                SelectedIcon = initKind
            };

            Label lblCap = new Label
            {
                Text = "Название:",
                Location = new Point(innerPad + 170, 67),
                Size = new Size(76, 22),
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = _mutedTextColor,
                BackColor = Color.Transparent
            };

            int txtX = innerPad + 170 + 78;
            int txtW = (innerPad + innerW) - txtX;
            FluentTextBox txtLbl = new FluentTextBox(_inputBgColor, _inputBorderColor, _accentColor, _textColor, false, false)
            {
                Location = new Point(txtX, 64),
                Size = new Size(txtW, 28),
                TextValue = slot.Label
            };

            card.Controls.AddRange(new Control[] { lblTitle, btnUp, btnDown, btnRem, cmbDev, iconBtn, lblCap, txtLbl });

            DeviceSlotEditor ed = new DeviceSlotEditor
            {
                Card = card,
                TitleLabel = lblTitle,
                BtnUp = btnUp,
                BtnDown = btnDown,
                BtnRemove = btnRem,
                DevDropdown = cmbDev,
                IconPicker = iconBtn,
                LabelInput = txtLbl,
                LastAutoIcon = initKind
            };

            iconBtn.SelectedIconChanged += (s, e) =>
            {
                DeviceIconKind nextK = iconBtn.SelectedIcon;
                string curLbl = txtLbl.TextValue.Trim();
                string prevDefault = IconRenderer.GetIconDefaultLabel(ed.LastAutoIcon);
                if (string.IsNullOrEmpty(curLbl) ||
                    string.Equals(curLbl, prevDefault, StringComparison.OrdinalIgnoreCase) ||
                    curLbl.StartsWith("Устр.", StringComparison.OrdinalIgnoreCase))
                {
                    txtLbl.TextValue = IconRenderer.GetIconDefaultLabel(nextK);
                }
                ed.LastAutoIcon = nextK;
            };

            btnUp.Click += (s, e) => MoveSlot(ed, -1);
            btnDown.Click += (s, e) => MoveSlot(ed, 1);
            btnRem.Click += (s, e) => RemoveSlot(ed);

            return ed;
        }

        private void RebuildDeviceListLayout(bool scrollToBottom)
        {
            List<Control> cards = new List<Control>();
            int count = _slotEditors.Count;
            for (int i = 0; i < count; i++)
            {
                DeviceSlotEditor ed = _slotEditors[i];
                ed.TitleLabel.Text = "УСТРОЙСТВО #" + (i + 1) + "  В ЦИКЛЕ";
                ed.BtnUp.Enabled = (i > 0);
                ed.BtnDown.Enabled = (i < count - 1);
                ed.BtnRemove.Enabled = (count > 2);
                cards.Add(ed.Card);
            }

            // Expand window vertically so newly added cards appear immediately without scrolling
            // unless screen height forces a scrollbar clamp.
            int neededListH = count * 100 + Math.Max(0, count - 1) * 8;
            Rectangle wa = IsHandleCreated
                ? Screen.FromHandle(Handle).WorkingArea
                : Screen.PrimaryScreen.WorkingArea;
            int nonListH = 64 + 40 + _setCard.Height + 14 + 34 + 18 + 44;
            int maxListH = Math.Max(208, wa.Height - nonListH - 20);
            int targetListH = Math.Min(neededListH, maxListH);

            SuspendLayout();
            _deviceListPanel.Height = targetListH;

            int y = _deviceListPanel.Bottom + 8;
            _btnAddDevice.Top = y;
            y += 40;
            _setCard.Top = y;
            y += _setCard.Height + 14;
            _btnTest.Top = y;
            _btnOk.Top = y;
            _btnCancel.Top = y;

            ClientSize = new Size(588, y + 34 + 18);

            _deviceListPanel.SetCards(cards, scrollToBottom);
            for (int i = 0; i < count; i++)
            {
                _slotEditors[i].Card.Width = _deviceListPanel.CardWidth;
                ResizeEditorCardWidth(_slotEditors[i], _deviceListPanel.CardWidth);
            }
            ResumeLayout();

            if (IsHandleCreated && Visible)
            {
                if (Bottom > wa.Bottom - 8)
                {
                    Top = Math.Max(wa.Top + 8, wa.Bottom - 8 - Height);
                }
            }
        }

        private static void ResizeEditorCardWidth(DeviceSlotEditor ed, int cardW)
        {
            const int innerPad = 14;
            int innerW = cardW - innerPad * 2;
            ed.TitleLabel.Width = innerW - 96;
            ed.BtnUp.Left = cardW - innerPad - 82;
            ed.BtnDown.Left = cardW - innerPad - 54;
            ed.BtnRemove.Left = cardW - innerPad - 26;
            ed.DevDropdown.Width = innerW;
            int txtX = innerPad + 170 + 78;
            ed.LabelInput.Width = Math.Max(60, (innerPad + innerW) - txtX);
        }

        private void MoveSlot(DeviceSlotEditor ed, int delta)
        {
            int idx = _slotEditors.IndexOf(ed);
            int target = idx + delta;
            if (idx < 0 || target < 0 || target >= _slotEditors.Count) return;

            _slotEditors[idx] = _slotEditors[target];
            _slotEditors[target] = ed;
            RebuildDeviceListLayout(false);
        }

        private void RemoveSlot(DeviceSlotEditor ed)
        {
            if (_slotEditors.Count <= 2) return;
            _slotEditors.Remove(ed);
            RebuildDeviceListLayout(false);
            ed.Card.Dispose();
        }

        private void AddNewDeviceSlot()
        {
            HashSet<string> usedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DeviceSlotEditor ed in _slotEditors)
            {
                AudioDeviceInfo sel = ed.DevDropdown.SelectedTag as AudioDeviceInfo;
                if (sel != null && !string.IsNullOrEmpty(sel.Id)) usedIds.Add(sel.Id);
            }

            AudioDeviceInfo candidate = null;
            foreach (AudioDeviceInfo d in _devices)
            {
                if (!usedIds.Contains(d.Id))
                {
                    candidate = d;
                    break;
                }
            }
            if (candidate == null && _devices.Count > 0)
            {
                candidate = _devices[0];
            }

            DeviceIconKind guessedIcon = candidate != null
                ? GuessIconForDeviceName(candidate.FriendlyName)
                : DeviceIconKind.Tv;

            DeviceSlot newSlot = new DeviceSlot
            {
                DeviceId = candidate != null ? candidate.Id : string.Empty,
                DeviceName = candidate != null ? candidate.FriendlyName : string.Empty,
                IconKind = (int)guessedIcon,
                Label = IconRenderer.GetIconDefaultLabel(guessedIcon)
            };

            DeviceSlotEditor editor = CreateSlotEditor(newSlot);
            _slotEditors.Add(editor);
            RebuildDeviceListLayout(true);
        }

        private static DeviceIconKind GuessIconForDeviceName(string name)
        {
            if (string.IsNullOrEmpty(name)) return DeviceIconKind.Tv;
            string low = name.ToLowerInvariant();
            if (low.Contains("projector") || low.Contains("epson") || low.Contains("benq") || low.Contains("optoma") || low.Contains("проектор"))
                return DeviceIconKind.Projector;
            if (low.Contains("tv") || low.Contains("телевиз") || low.Contains("lg") || low.Contains("samsung") || low.Contains("sony") || low.Contains("tcl") || low.Contains("hisense"))
                return DeviceIconKind.Tv;
            if (low.Contains("vr") || low.Contains("oculus") || low.Contains("quest") || low.Contains("pico") || low.Contains("vive"))
                return DeviceIconKind.VrHeadset;
            if (low.Contains("nvidia") || low.Contains("amd") || low.Contains("hdmi") || low.Contains("display") || low.Contains("hfcw") || low.Contains("монитор"))
                return DeviceIconKind.Monitor;
            if (low.Contains("bluetooth") || low.Contains("airpods") || low.Contains("buds"))
                return DeviceIconKind.Earbuds;
            if (low.Contains("headset") || low.Contains("гарнитур"))
                return DeviceIconKind.Headset;
            if (low.Contains("mic") || low.Contains("микроф"))
                return DeviceIconKind.Microphone;
            if (low.Contains("headphone") || low.Contains("наушник"))
                return DeviceIconKind.Headphones;
            if (low.Contains("spdif") || low.Contains("optical") || low.Contains("digital"))
                return DeviceIconKind.Optical;
            if (low.Contains("dac") || low.Contains("fiio") || low.Contains("topping") || low.Contains("focusrite") || low.Contains("schiit") || low.Contains("amp"))
                return DeviceIconKind.HiFiAmp;
            if (low.Contains("voicemeeter") || low.Contains("vb-audio") || low.Contains("virtual") || low.Contains("mixer"))
                return DeviceIconKind.Mixer;
            if (low.Contains("soundbar") || low.Contains("bar"))
                return DeviceIconKind.Soundbar;
            return DeviceIconKind.Speakers;
        }

        private FluentButton CreateMiniCardButton(string text, Point loc, bool danger)
        {
            Color fill = _btnBgColor;
            Color hover = danger ? (_dark ? Color.FromArgb(118, 42, 46) : Color.FromArgb(248, 214, 216)) : _btnHoverColor;
            Color border = _inputBorderColor;
            return new FluentButton(text, fill, hover, border, _textColor, 5f)
            {
                Location = loc,
                Size = new Size(24, 20)
            };
        }

        private FluentButton CreateFluentButton(string text, Point loc, Size size, bool accent)
        {
            Color fill = accent ? Color.FromArgb(0, 120, 212) : _btnBgColor;
            Color hover = accent ? Color.FromArgb(24, 134, 224) : _btnHoverColor;
            Color border = accent ? Color.FromArgb(40, 148, 232) : _inputBorderColor;
            Color fg = accent ? Color.White : _textColor;

            return new FluentButton(text, fill, hover, border, fg, 7f)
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
                ConfigManager.NormalizeDevices(cfg);
                _slotEditors.Clear();
                foreach (DeviceSlot slot in cfg.Devices)
                {
                    _slotEditors.Add(CreateSlotEditor(slot));
                }
                RebuildDeviceListLayout(false);

                int off = cfg.OffsetFromTrayPx;
                if (off < 0) off = 0;
                if (off > 600) off = 600;
                int iconSz = ConfigManager.ClampWidgetIconSize(cfg.WidgetIconSizePx);

                _origShowWidget = cfg.ShowWidget;
                _origCompact = cfg.CompactMode;
                _origIconSizePx = iconSz;
                _origAutoPos = cfg.AutoPosition;
                _origOffsetPx = off;
                _origShowTray = cfg.ShowTrayIcon;

                _tglShowWidget.Checked = cfg.ShowWidget;
                _tglCompact.Checked = cfg.CompactMode;
                _sldIconSize.Value = iconSz;
                _lblIconSizeVal.Text = iconSz + " px";
                _tglAutoPos.Checked = cfg.AutoPosition;
                _sldOffset.Value = off;
                _lblOffsetVal.Text = off + " px";
                _tglShowTray.Checked = cfg.ShowTrayIcon || !cfg.ShowWidget;
                _tglAutoStart.Checked = ConfigManager.IsAutoStartEnabled();
                _txtHotkeyBox.TextValue = FormatHotkey(_hotkeyMods, _hotkeyVk);
                UpdateWidgetControlsEnabled();
            }
            finally
            {
                _loading = false;
            }
        }

        private void UpdateWidgetControlsEnabled()
        {
            bool wOn = _tglShowWidget.Checked;
            _tglCompact.Enabled = wOn;
            _sldIconSize.Enabled = wOn;
            _lblIconSizeTitle.ForeColor = wOn ? _textColor : _mutedTextColor;
            _lblIconSizeVal.ForeColor = wOn ? _accentColor : _mutedTextColor;
            _tglAutoPos.Enabled = wOn;
            _sldOffset.Enabled = wOn && _tglAutoPos.Checked;
            _lblOffsetTitle.ForeColor = wOn ? _textColor : _mutedTextColor;
            _lblOffsetVal.ForeColor = (wOn && _tglAutoPos.Checked) ? _accentColor : _mutedTextColor;
        }

        private void PushLivePreview()
        {
            if (_loading || _ownerBtn == null || _ownerBtn.IsDisposed) return;
            _ownerBtn.PreviewWidgetPlacement(
                _tglShowWidget.Checked,
                _tglCompact.Checked,
                _tglAutoPos.Checked,
                _sldOffset.Value,
                _sldIconSize.Value,
                _tglShowTray.Checked);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_savedOrApplied && _ownerBtn != null && !_ownerBtn.IsDisposed)
            {
                _ownerBtn.PreviewWidgetPlacement(_origShowWidget, _origCompact, _origAutoPos, _origOffsetPx, _origIconSizePx, _origShowTray);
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
                    Tag = _devices[i]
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
                cmb.Items.Add(new DropdownItem { Label = offline.FriendlyName, Tag = offline });
                selected = cmb.Items.Count - 1;
            }
            if (selected >= 0) cmb.SelectedIndex = selected;
            else if (cmb.Items.Count > 0) cmb.SelectedIndex = 0;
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
            List<DeviceSlot> nextList = new List<DeviceSlot>();

            for (int i = 0; i < _slotEditors.Count; i++)
            {
                DeviceSlotEditor ed = _slotEditors[i];
                AudioDeviceInfo info = ed.DevDropdown.SelectedTag as AudioDeviceInfo;
                DeviceIconKind kind = ed.IconPicker.SelectedIcon;
                string lbl = string.IsNullOrWhiteSpace(ed.LabelInput.TextValue)
                    ? IconRenderer.GetIconDefaultLabel(kind)
                    : ed.LabelInput.TextValue.Trim();

                nextList.Add(new DeviceSlot
                {
                    DeviceId = info != null ? info.Id : string.Empty,
                    DeviceName = info != null ? info.FriendlyName : string.Empty,
                    IconKind = (int)kind,
                    Label = lbl
                });
            }

            cfg.Devices = nextList;
            cfg.ShowWidget = _tglShowWidget.Checked;
            cfg.CompactMode = _tglCompact.Checked;
            cfg.WidgetIconSizePx = _sldIconSize.Value;
            cfg.AutoPosition = _tglAutoPos.Checked;
            cfg.OffsetFromTrayPx = _sldOffset.Value;
            cfg.ShowTrayIcon = _tglShowTray.Checked || !cfg.ShowWidget;
            cfg.HotkeyModifiers = _hotkeyMods;
            cfg.HotkeyKey = _hotkeyVk;

            ConfigManager.NormalizeDevices(cfg);

            _origShowWidget = cfg.ShowWidget;
            _origCompact = cfg.CompactMode;
            _origIconSizePx = cfg.WidgetIconSizePx;
            _origAutoPos = cfg.AutoPosition;
            _origOffsetPx = cfg.OffsetFromTrayPx;
            _origShowTray = cfg.ShowTrayIcon;
            _savedOrApplied = true;

            ConfigManager.SetAutoStart(_tglAutoStart.Checked);
            _ownerBtn.ApplyNewConfig(cfg);
        }
    }

    internal class FluentScrollList : Panel
    {
        private readonly bool _dark;
        private readonly Color _bg;
        private readonly Color _thumbCol;
        private readonly List<Control> _cards = new List<Control>();
        private int _scrollY;
        private int _totalH;

        public bool HasOverflow { get { return _totalH > Height; } }
        public int CardWidth { get { return HasOverflow ? (Width - 10) : Width; } }

        public FluentScrollList(bool dark, Color bg, Color thumbCol)
        {
            _dark = dark;
            _bg = bg;
            _thumbCol = thumbCol;
            BackColor = bg;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public void SetCards(List<Control> cards, bool scrollToBottom)
        {
            SuspendLayout();
            Controls.Clear();
            _cards.Clear();
            _cards.AddRange(cards);

            const int gap = 8;
            _totalH = 0;
            for (int i = 0; i < _cards.Count; i++)
            {
                _totalH += _cards[i].Height;
                if (i < _cards.Count - 1) _totalH += gap;
            }

            int maxScroll = Math.Max(0, _totalH - Height);
            if (scrollToBottom) _scrollY = maxScroll;
            else if (_scrollY > maxScroll) _scrollY = maxScroll;
            if (_scrollY < 0) _scrollY = 0;

            foreach (Control c in _cards)
            {
                Controls.Add(c);
            }
            PositionCards();
            ResumeLayout();
            Invalidate();
        }

        private void PositionCards()
        {
            const int gap = 8;
            int y = -_scrollY;
            int w = CardWidth;
            for (int i = 0; i < _cards.Count; i++)
            {
                _cards[i].Location = new Point(0, y);
                _cards[i].Width = w;
                y += _cards[i].Height + gap;
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int maxScroll = Math.Max(0, _totalH - Height);
            if (maxScroll <= 0) return;

            int delta = e.Delta > 0 ? -36 : 36;
            int next = Math.Max(0, Math.Min(maxScroll, _scrollY + delta));
            if (next != _scrollY)
            {
                _scrollY = next;
                PositionCards();
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_totalH <= Height) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float ratioH = Height / (float)_totalH;
            float thumbH = Math.Max(28f, Height * ratioH);
            int maxScroll = Math.Max(1, _totalH - Height);
            float trackAvail = Math.Max(1f, Height - thumbH - 4f);
            float thumbY = 2f + (_scrollY / (float)maxScroll) * trackAvail;
            float thumbX = Width - 5f;

            using (GraphicsPath gp = IconRenderer.CreateRoundedRect(new RectangleF(thumbX, thumbY, 4f, thumbH), 2f))
            using (Brush b = new SolidBrush(_dark ? Color.FromArgb(110, 114, 124) : Color.FromArgb(168, 172, 182)))
            {
                g.FillPath(b, gp);
            }
        }
    }

    internal class HeaderBanner : Control
    {
        private readonly bool _dark;
        private readonly Color _accent;
        private readonly Color _fg;
        private readonly Color _muted;
        private readonly Image _logoImage;

        public HeaderBanner(bool dark, Color accent, Color fg, Color muted)
        {
            _dark = dark;
            _accent = accent;
            _fg = fg;
            _muted = muted;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            try
            {
                Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app_icon.png");
                if (s != null)
                {
                    using (s)
                    {
                        _logoImage = Image.FromStream(s);
                    }
                }
            }
            catch { }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _logoImage != null)
            {
                _logoImage.Dispose();
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            if (_logoImage != null)
            {
                g.DrawImage(_logoImage, new RectangleF(0f, 2f, 40f, 40f));
            }
            else
            {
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
            }

            using (Font fTitle = new Font("Segoe UI", 15f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Font fSub = new Font("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Brush bFg = new SolidBrush(_fg))
            using (Brush bMuted = new SolidBrush(_muted))
            {
                g.DrawString("Переключатель звука", fTitle, bFg, 48f, 3f);
                g.DrawString("Цикл из 2 и более устройств: 1-й клик, 2-й клик, 3-й клик...", fSub, bMuted, 48f, 24f);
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
        private readonly float _radius;
        private bool _hovered;
        private bool _pressed;

        public FluentButton(string text, Color fill, Color hoverFill, Color border, Color fg, float radius)
        {
            Text = text;
            _fill = fill;
            _hoverFill = hoverFill;
            _border = border;
            _fg = fg;
            _radius = radius;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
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
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; _pressed = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (Enabled && e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (_pressed) { _pressed = false; Invalidate(); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color bg = !Enabled ? Color.FromArgb(120, _fill.R, _fill.G, _fill.B)
                : (_pressed ? ControlPaint.Dark(_hoverFill, 0.04f) : (_hovered ? _hoverFill : _fill));
            Color fg = Enabled ? _fg : Color.FromArgb(100, _fg.R, _fg.G, _fg.B);
            Color bd = Enabled ? _border : Color.FromArgb(90, _border.R, _border.G, _border.B);

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath gp = IconRenderer.CreateRoundedRect(rect, _radius))
            using (Brush fb = new SolidBrush(bg))
            using (Pen bp = new Pen(bd, 1f))
            {
                g.FillPath(fb, gp);
                g.DrawPath(bp, gp);
            }

            using (Font font = new Font("Segoe UI", 12.6f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Brush tb = new SolidBrush(fg))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(Text, font, tb, new RectangleF(2f, 0f, Width - 4f, Height), sf);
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

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            if (!Enabled) _hovered = false;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); if (Enabled) { _hovered = true; Invalidate(); } }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; Invalidate(); }
        protected override void OnClick(EventArgs e) { base.OnClick(e); if (Enabled) Checked = !_checked; }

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
                    Color fill = Enabled
                        ? (_hovered ? ControlPaint.Light(_accent, 0.1f) : _accent)
                        : (_dark ? Color.FromArgb(62, 86, 98) : Color.FromArgb(165, 200, 224));
                    using (Brush fb = new SolidBrush(fill))
                    {
                        g.FillPath(fb, gp);
                    }
                }
                else
                {
                    Color offFill = Enabled
                        ? (_dark
                            ? (_hovered ? Color.FromArgb(66, 66, 74) : Color.FromArgb(54, 54, 60))
                            : (_hovered ? Color.FromArgb(220, 222, 228) : Color.FromArgb(232, 234, 238)))
                        : (_dark ? Color.FromArgb(44, 44, 48) : Color.FromArgb(238, 240, 244));
                    Color offBorder = Enabled
                        ? (_dark ? Color.FromArgb(132, 134, 144) : Color.FromArgb(136, 138, 148))
                        : (_dark ? Color.FromArgb(74, 76, 82) : Color.FromArgb(196, 198, 204));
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
            Color knobColor = Enabled
                ? (_checked
                    ? (_dark ? Color.FromArgb(18, 22, 26) : Color.White)
                    : (_dark ? Color.FromArgb(212, 214, 222) : Color.FromArgb(95, 98, 106)))
                : (_dark ? Color.FromArgb(130, 132, 138) : Color.FromArgb(175, 178, 184));
            using (Brush kb = new SolidBrush(knobColor))
            {
                g.FillEllipse(kb, kx, ky, knob, knob);
            }
        }
    }

    internal class FluentIconPickerButton : Control
    {
        private readonly bool _dark;
        private readonly Color _bg;
        private readonly Color _hoverBg;
        private readonly Color _border;
        private readonly Color _accent;
        private readonly Color _fg;
        private DeviceIconKind _selectedIcon = DeviceIconKind.Headphones;
        private bool _hovered;
        private bool _open;
        private FluentIconGridPopup _popup;

        public event EventHandler SelectedIconChanged;

        public DeviceIconKind SelectedIcon
        {
            get { return _selectedIcon; }
            set
            {
                if (_selectedIcon != value)
                {
                    _selectedIcon = value;
                    Invalidate();
                    if (SelectedIconChanged != null) SelectedIconChanged(this, EventArgs.Empty);
                }
            }
        }

        public FluentIconPickerButton(bool dark, Color bg, Color hoverBg, Color border, Color accent, Color fg)
        {
            _dark = dark;
            _bg = bg;
            _hoverBg = hoverBg;
            _border = border;
            _accent = accent;
            _fg = fg;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; Invalidate(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            if (_popup != null && !_popup.IsDisposed)
            {
                _popup.Close();
                return;
            }
            _open = true;
            Invalidate();
            _popup = new FluentIconGridPopup(_dark, _accent, _fg, _selectedIcon, chosen =>
            {
                SelectedIcon = chosen;
            });
            _popup.FormClosed += (s, args) =>
            {
                _open = false;
                _popup = null;
                Invalidate();
            };
            Point screenLoc = PointToScreen(new Point(0, Height + 3));
            _popup.ShowAt(screenLoc);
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

            Color icAc = IconRenderer.GetAccentColor(_selectedIcon, _dark, false);
            IconRenderer.DrawDeviceGlyph(g, _selectedIcon, new RectangleF(10f, (Height - 16f) / 2f, 16f, 16f), _fg, icAc, true);

            string name = IconRenderer.GetIconDisplayName(_selectedIcon);
            using (Font f = new Font("Segoe UI", 12.6f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Brush tb = new SolidBrush(_fg))
            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(name, f, tb, new RectangleF(32f, 0f, Math.Max(10f, Width - 54f), Height), sf);
            }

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

    internal class FluentIconGridPopup : Form
    {
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_BORDER_COLOR = 34;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly bool _dark;
        private readonly Color _accent;
        private readonly Color _fg;
        private readonly DeviceIconKind _selected;
        private readonly Action<DeviceIconKind> _onPick;
        private int _hoverIdx = -1;
        private bool _closing;
        private bool _dwmRounded;

        private const int Cols = 6;
        private const int CellW = 90;
        private const int CellH = 62;
        private const int Gap = 5;
        private const int Pad = 10;

        public FluentIconGridPopup(
            bool dark,
            Color accent,
            Color fg,
            DeviceIconKind selected,
            Action<DeviceIconKind> onPick)
        {
            _dark = dark;
            _accent = accent;
            _fg = fg;
            _selected = selected;
            _onPick = onPick;

            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            BackColor = dark ? Color.FromArgb(40, 40, 44) : Color.White;

            int rows = Math.Max(1, (IconRenderer.AllIconKinds.Length + Cols - 1) / Cols);
            int w = Pad * 2 + Cols * CellW + (Cols - 1) * Gap;
            int h = Pad * 2 + 24 + rows * CellH + (rows - 1) * Gap;
            ClientSize = new Size(w, h);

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

        public void ShowAt(Point loc)
        {
            Rectangle wa = Screen.FromPoint(loc).WorkingArea;
            int x = loc.X;
            int y = loc.Y;
            if (x + Width > wa.Right - 8) x = wa.Right - 8 - Width;
            if (x < wa.Left + 8) x = wa.Left + 8;
            if (y + Height > wa.Bottom - 8) y = loc.Y - 32 - Height;
            if (y < wa.Top + 8) y = wa.Top + 8;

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

        private Rectangle GetCellRect(int index)
        {
            int col = index % Cols;
            int row = index / Cols;
            return new Rectangle(
                Pad + col * (CellW + Gap),
                Pad + 24 + row * (CellH + Gap),
                CellW,
                CellH);
        }

        private int HitTestCell(Point pt)
        {
            int total = IconRenderer.AllIconKinds.Length;
            for (int i = 0; i < total; i++)
            {
                if (GetCellRect(i).Contains(pt)) return i;
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = HitTestCell(e.Location);
            if (idx != _hoverIdx)
            {
                _hoverIdx = idx;
                Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            int idx = HitTestCell(e.Location);
            if (idx >= 0 && idx < IconRenderer.AllIconKinds.Length)
            {
                DeviceIconKind chosen = IconRenderer.AllIconKinds[idx];
                CloseSafely();
                if (_onPick != null) _onPick(chosen);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color bg = _dark ? Color.FromArgb(40, 40, 44) : Color.White;
            Color cellBg = _dark ? Color.FromArgb(50, 50, 56) : Color.FromArgb(245, 246, 248);
            Color hoverBg = _dark ? Color.FromArgb(62, 62, 70) : Color.FromArgb(234, 238, 244);
            Color selBg = _dark ? Color.FromArgb(48, 60, 74) : Color.FromArgb(228, 240, 252);
            Color border = _dark ? Color.FromArgb(66, 66, 74) : Color.FromArgb(216, 218, 224);
            Color muted = _dark ? Color.FromArgb(164, 166, 174) : Color.FromArgb(98, 100, 108);

            g.Clear(bg);
            if (!_dwmRounded)
            {
                using (Pen p = new Pen(border, 1f)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            }

            using (Font fHdr = new Font("Segoe UI", 10.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (Brush bh = new SolidBrush(muted))
            {
                g.DrawString("ВЫБЕРИТЕ ЗНАЧОК УСТРОЙСТВА", fHdr, bh, Pad, Pad + 3f);
            }

            using (Font fCell = new Font("Segoe UI", 11.0f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Brush bFg = new SolidBrush(_fg))
            using (Brush bMuted = new SolidBrush(muted))
            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisCharacter;

                for (int i = 0; i < IconRenderer.AllIconKinds.Length; i++)
                {
                    DeviceIconKind k = IconRenderer.AllIconKinds[i];
                    Rectangle r = GetCellRect(i);
                    bool isSel = (k == _selected);
                    bool isHov = (i == _hoverIdx);

                    RectangleF rf = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1f, r.Height - 1f);
                    using (GraphicsPath gp = IconRenderer.CreateRoundedRect(rf, 7f))
                    using (Brush cb = new SolidBrush(isSel ? selBg : (isHov ? hoverBg : cellBg)))
                    using (Pen cp = new Pen(isSel ? _accent : (isHov ? border : Color.Transparent), isSel ? 1.4f : 1f))
                    {
                        g.FillPath(cb, gp);
                        if (isSel || isHov) g.DrawPath(cp, gp);
                    }

                    Color icAc = IconRenderer.GetAccentColor(k, _dark, false);
                    IconRenderer.DrawDeviceGlyph(
                        g,
                        k,
                        new RectangleF(r.X + (r.Width - 24f) / 2f, r.Y + 11f, 24f, 24f),
                        _fg,
                        icAc,
                        true);

                    g.DrawString(
                        IconRenderer.GetIconDisplayName(k),
                        fCell,
                        isSel || isHov ? bFg : bMuted,
                        new RectangleF(r.X + 3f, r.Y + 38f, r.Width - 6f, 20f),
                        sf);
                }
            }
        }
    }

    internal class DropdownItem
    {
        public string Label;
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

        public FluentDropdown(bool dark, Color bg, Color hoverBg, Color border, Color accent, Color fg)
        {
            _dark = dark;
            _bg = bg;
            _hoverBg = hoverBg;
            _border = border;
            _accent = accent;
            _fg = fg;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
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
            _open = true;
            Invalidate();
            _popup = new FluentDropdownPopup(_dark, _accent, _fg, Items, _selectedIndex, idx => { SelectedIndex = idx; });
            _popup.FormClosed += (s, args) => { _open = false; _popup = null; Invalidate(); };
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
                float tw = Math.Max(10f, Width - 36f);
                using (Font font = new Font("Segoe UI", 12.6f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Brush tb = new SolidBrush(_fg))
                using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
                {
                    sf.LineAlignment = StringAlignment.Center;
                    sf.Trimming = StringTrimming.EllipsisCharacter;
                    g.DrawString(item.Label, font, tb, new RectangleF(10f, 0f, tw, Height), sf);
                }
            }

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
            List<DropdownItem> items,
            int selectedIdx,
            Action<int> onSelect)
        {
            _dark = dark;
            _accent = accent;
            _fg = fg;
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

            using (Font f = new Font("Segoe UI", 12.6f, FontStyle.Regular, GraphicsUnit.Pixel))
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

                    g.DrawString(_items[i].Label, f, tb, new RectangleF(row.X + 11f, row.Y, row.Width - 16f, row.Height), sf);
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
