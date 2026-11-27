using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AudioSwitcher
{
    public class TaskbarButtonForm : Form
    {
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private const int WM_HOTKEY = 0x0312;
        private const int WM_SETTINGCHANGE = 0x001A;
        private const int HOTKEY_ID = 0x4153;

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private AppConfig _config;
        private CoreAudio.AudioWatcher _audioWatcher;
        private ConfigManager.TrayPromoteWatcher _trayWatcher;
        private readonly NotifyIcon _trayIcon;
        private readonly ContextMenuStrip _menu;

        private string _activeDeviceId = string.Empty;
        private string _activeDeviceName = string.Empty;
        private DeviceIconKind _activeKind = DeviceIconKind.Speakers;
        private string _activeLabel = string.Empty;
        private bool _isFallbackDevice;
        private bool _hotkeyRegistered;
        private SettingsForm _openSettings;
        private Font _boldMenuFont;

        public TaskbarButtonForm(AppConfig config)
        {
            _config = config;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-32000, -32000);
            Size = new Size(1, 1);

            _menu = new ContextMenuStrip();
            _menu.Renderer = new DarkMenuRenderer();
            _menu.Opening += OnMenuOpening;

            _trayIcon = new NotifyIcon();
            _trayIcon.ContextMenuStrip = _menu;
            _trayIcon.MouseClick += OnTrayMouseClick;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void SetVisibleCore(bool value)
        {
            base.SetVisibleCore(false);
        }

        public void InitializeAndStart()
        {
            if (!IsHandleCreated) CreateHandle();
            ConfigManager.EnsureTrayIconPromoted();
            _trayWatcher = new ConfigManager.TrayPromoteWatcher();
            try
            {
                _audioWatcher = new CoreAudio.AudioWatcher(OnAudioChangedFromWorker);
            }
            catch { }

            RefreshAudioState();
            ApplyHotkey();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID)
            {
                ToggleAudioDevice();
                return;
            }
            if (m.Msg == WM_SETTINGCHANGE)
            {
                BeginInvoke((Action)(() => UpdateTrayIcon()));
            }
            base.WndProc(ref m);
        }

        private void OnAudioChangedFromWorker()
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((Action)(() => RefreshAudioState()));
            }
            catch { }
        }

        public void RefreshAudioState()
        {
            _activeDeviceId = CoreAudio.GetDefaultRenderDeviceId();
            List<AudioDeviceInfo> devices = CoreAudio.GetActiveRenderDevices();
            _activeDeviceName = string.Empty;
            foreach (AudioDeviceInfo d in devices)
            {
                if (string.Equals(d.Id, _activeDeviceId, StringComparison.OrdinalIgnoreCase))
                {
                    _activeDeviceName = d.FriendlyName;
                    break;
                }
            }

            if (string.Equals(_activeDeviceId, _config.DeviceA.DeviceId, StringComparison.OrdinalIgnoreCase))
            {
                _activeKind = (DeviceIconKind)_config.DeviceA.IconKind;
                _activeLabel = _config.DeviceA.Label;
                _isFallbackDevice = false;
                if (!string.IsNullOrEmpty(_activeDeviceName)) _config.DeviceA.DeviceName = _activeDeviceName;
            }
            else if (string.Equals(_activeDeviceId, _config.DeviceB.DeviceId, StringComparison.OrdinalIgnoreCase))
            {
                _activeKind = (DeviceIconKind)_config.DeviceB.IconKind;
                _activeLabel = _config.DeviceB.Label;
                _isFallbackDevice = false;
                if (!string.IsNullOrEmpty(_activeDeviceName)) _config.DeviceB.DeviceName = _activeDeviceName;
            }
            else
            {
                _activeKind = (DeviceIconKind)_config.DeviceA.IconKind;
                _activeLabel = "Другое";
                _isFallbackDevice = true;
            }

            UpdateTrayIcon();
            UpdateTooltipText();
        }

        private void UpdateTooltipText()
        {
            string current = string.IsNullOrEmpty(_activeDeviceName) ? _activeLabel : _activeDeviceName;
            string trayText = "Звук: " + _activeLabel + " (" + current + ")";
            if (trayText.Length > 60) trayText = trayText.Substring(0, 57) + "...";
            _trayIcon.Text = trayText;
        }

        private void UpdateTrayIcon()
        {
            _trayIcon.Visible = true;
            bool dark = ThemeHelper.IsDarkTaskbar();
            Icon newIcon = IconRenderer.CreateTrayIcon(_activeKind, dark, _isFallbackDevice);
            Icon oldIcon = _trayIcon.Icon;
            _trayIcon.Icon = newIcon;
            if (oldIcon != null) oldIcon.Dispose();
        }

        public void ToggleAudioDevice()
        {
            string currentId = CoreAudio.GetDefaultRenderDeviceId();
            string targetId = string.Equals(currentId, _config.DeviceA.DeviceId, StringComparison.OrdinalIgnoreCase)
                ? _config.DeviceB.DeviceId
                : _config.DeviceA.DeviceId;

            CoreAudio.SetDefaultRenderDevice(targetId);
            RefreshAudioState();
        }

        private void SwapLabelsAndIcons()
        {
            string tmpLabel = _config.DeviceA.Label;
            int tmpIcon = _config.DeviceA.IconKind;
            _config.DeviceA.Label = _config.DeviceB.Label;
            _config.DeviceA.IconKind = _config.DeviceB.IconKind;
            _config.DeviceB.Label = tmpLabel;
            _config.DeviceB.IconKind = tmpIcon;
            ConfigManager.Save(_config);
            RefreshAudioState();
        }

        public void ApplyNewConfig(AppConfig updated)
        {
            _config = updated;
            ConfigManager.Save(_config);
            ApplyHotkey();
            RefreshAudioState();
        }

        private void ApplyHotkey()
        {
            if (_hotkeyRegistered)
            {
                UnregisterHotKey(Handle, HOTKEY_ID);
                _hotkeyRegistered = false;
            }
            if (_config.HotkeyKey != 0)
            {
                _hotkeyRegistered = RegisterHotKey(Handle, HOTKEY_ID, (uint)_config.HotkeyModifiers, (uint)_config.HotkeyKey);
            }
        }

        public void OpenSettings()
        {
            if (_openSettings != null && !_openSettings.IsDisposed)
            {
                _openSettings.Activate();
                return;
            }
            _openSettings = new SettingsForm(_config, this);
            _openSettings.Show();
            _openSettings.Activate();
        }

        private void OnTrayMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ToggleAudioDevice();
            }
        }

        private void OnMenuOpening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _menu.Items.Clear();

            string currentId = CoreAudio.GetDefaultRenderDeviceId();
            bool isA = string.Equals(currentId, _config.DeviceA.DeviceId, StringComparison.OrdinalIgnoreCase);
            string targetLabel = isA ? _config.DeviceB.Label : _config.DeviceA.Label;

            ToolStripMenuItem toggleItem = new ToolStripMenuItem("Переключить на: " + targetLabel);
            if (_boldMenuFont == null) _boldMenuFont = new Font(_menu.Font, FontStyle.Bold);
            toggleItem.Font = _boldMenuFont;
            toggleItem.Click += (s, args) => ToggleAudioDevice();
            _menu.Items.Add(toggleItem);

            _menu.Items.Add(new ToolStripSeparator());

            List<AudioDeviceInfo> devices = CoreAudio.GetActiveRenderDevices();
            foreach (AudioDeviceInfo dev in devices)
            {
                string idCopy = dev.Id;
                ToolStripMenuItem devItem = new ToolStripMenuItem(dev.FriendlyName);
                devItem.Checked = dev.IsDefault;
                devItem.Click += (s, args) =>
                {
                    CoreAudio.SetDefaultRenderDevice(idCopy);
                    RefreshAudioState();
                };
                _menu.Items.Add(devItem);
            }

            _menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem swapItem = new ToolStripMenuItem("Поменять иконки/названия (Наушники <-> Колонки)");
            swapItem.Click += (s, args) => SwapLabelsAndIcons();
            _menu.Items.Add(swapItem);

            ToolStripMenuItem autoStartItem = new ToolStripMenuItem("Запускать вместе с Windows");
            autoStartItem.Checked = ConfigManager.IsAutoStartEnabled();
            autoStartItem.Click += (s, args) =>
            {
                ConfigManager.SetAutoStart(!ConfigManager.IsAutoStartEnabled());
            };
            _menu.Items.Add(autoStartItem);

            ToolStripMenuItem settingsItem = new ToolStripMenuItem("Настройки...");
            settingsItem.Click += (s, args) => OpenSettings();
            _menu.Items.Add(settingsItem);

            ToolStripMenuItem taskbarIconsItem = new ToolStripMenuItem("Закрепить иконку на панели задач...");
            taskbarIconsItem.Click += (s, args) =>
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:taskbar")
                    {
                        UseShellExecute = true
                    });
                }
                catch { }
            };
            _menu.Items.Add(taskbarIconsItem);

            _menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem exitItem = new ToolStripMenuItem("Выход");
            exitItem.Click += (s, args) =>
            {
                _trayIcon.Visible = false;
                Application.Exit();
            };
            _menu.Items.Add(exitItem);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_hotkeyRegistered && IsHandleCreated)
                {
                    UnregisterHotKey(Handle, HOTKEY_ID);
                }
                if (_audioWatcher != null) _audioWatcher.Dispose();
                if (_trayWatcher != null) _trayWatcher.Dispose();
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    if (_trayIcon.Icon != null) _trayIcon.Icon.Dispose();
                    _trayIcon.Dispose();
                }
                if (_menu != null) _menu.Dispose();
                if (_boldMenuFont != null) _boldMenuFont.Dispose();
            }
            base.Dispose(disposing);
        }

        private class DarkMenuRenderer : ToolStripProfessionalRenderer
        {
            public DarkMenuRenderer() : base(new DarkColorTable()) { }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = Color.FromArgb(240, 240, 240);
                base.OnRenderItemText(e);
            }

            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
            {
                e.ArrowColor = Color.FromArgb(220, 220, 220);
                base.OnRenderArrow(e);
            }
        }

        private class DarkColorTable : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Color.FromArgb(40, 40, 40); } }
            public override Color MenuBorder { get { return Color.FromArgb(72, 72, 72); } }
            public override Color MenuItemBorder { get { return Color.FromArgb(95, 95, 95); } }
            public override Color MenuItemSelected { get { return Color.FromArgb(66, 66, 66); } }
            public override Color ImageMarginGradientBegin { get { return Color.FromArgb(40, 40, 40); } }
            public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(40, 40, 40); } }
            public override Color ImageMarginGradientEnd { get { return Color.FromArgb(40, 40, 40); } }
            public override Color SeparatorDark { get { return Color.FromArgb(68, 68, 68); } }
            public override Color SeparatorLight { get { return Color.FromArgb(68, 68, 68); } }
            public override Color CheckBackground { get { return Color.FromArgb(0, 120, 212); } }
            public override Color CheckSelectedBackground { get { return Color.FromArgb(24, 138, 226); } }
        }
    }
}
