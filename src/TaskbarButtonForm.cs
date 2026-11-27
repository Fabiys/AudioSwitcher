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
        private const int WM_DISPLAYCHANGE = 0x007E;
        private const int HOTKEY_ID = 0x4153;

        private const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        private const uint EVENT_OBJECT_REORDER = 0x8004;
        private const uint WINEVENT_OUTOFCONTEXT = 0x0000;
        private const uint WINEVENT_SKIPOWNPROCESS = 0x0002;

        private delegate void WinEventDelegate(
            IntPtr hWinEventHook,
            uint eventType,
            IntPtr hwnd,
            int idObject,
            int idChild,
            uint dwEventThread,
            uint dwmsEventTime);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint RegisterWindowMessage(string lpString);

        [DllImport("user32.dll")]
        private static extern IntPtr SetWinEventHook(
            uint eventMin,
            uint eventMax,
            IntPtr hmodWinEventProc,
            WinEventDelegate lpfnWinEventProc,
            uint idProcess,
            uint idThread,
            uint dwFlags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWinEvent(IntPtr hWinEventHook);

        private AppConfig _config;
        private CoreAudio.AudioWatcher _audioWatcher;
        private ConfigManager.TrayPromoteWatcher _trayWatcher;
        private readonly NotifyIcon _trayIcon;
        private readonly ContextMenuStrip _menu;
        private readonly TaskbarWidgetWindow _widget;
        private readonly HoverTooltipWindow _tooltip;
        private readonly Timer _syncTimer;

        private uint _taskbarCreatedMsg;
        private WinEventDelegate _winEventProc;
        private IntPtr _fgHook;
        private IntPtr _reorderHook;
        private bool _zSyncQueued;

        private string _activeDeviceId = string.Empty;
        private string _activeDeviceName = string.Empty;
        private DeviceIconKind _activeKind = DeviceIconKind.Headphones;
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

            _widget = new TaskbarWidgetWindow();
            _widget.ToggleRequested += ToggleAudioDevice;
            _widget.ContextMenuRequested += ShowContextMenuAt;
            _widget.ManualMoved += OnWidgetManualMoved;
            _widget.HoverTooltipRequested += OnWidgetHoverTooltipRequested;
            _widget.HostDestroyed += OnWidgetHostDestroyed;

            _tooltip = new HoverTooltipWindow();

            _syncTimer = new Timer();
            _syncTimer.Interval = 300;
            _syncTimer.Tick += (s, e) => SyncAll(false);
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
            _taskbarCreatedMsg = RegisterWindowMessage("TaskbarCreated");

            ConfigManager.EnsureTrayIconPromoted();
            _trayWatcher = new ConfigManager.TrayPromoteWatcher();
            try
            {
                _audioWatcher = new CoreAudio.AudioWatcher(OnAudioChangedFromWorker);
            }
            catch { }

            InstallWinEventHooks();
            RefreshAudioState();
            ApplyHotkey();
            _syncTimer.Start();
        }

        private void InstallWinEventHooks()
        {
            _winEventProc = new WinEventDelegate(OnWinEvent);
            try
            {
                _fgHook = SetWinEventHook(
                    EVENT_SYSTEM_FOREGROUND,
                    EVENT_SYSTEM_FOREGROUND,
                    IntPtr.Zero,
                    _winEventProc,
                    0,
                    0,
                    WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);
            }
            catch { }
            try
            {
                _reorderHook = SetWinEventHook(
                    EVENT_OBJECT_REORDER,
                    EVENT_OBJECT_REORDER,
                    IntPtr.Zero,
                    _winEventProc,
                    0,
                    0,
                    WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);
            }
            catch { }
        }

        private void OnWinEvent(
            IntPtr hWinEventHook,
            uint eventType,
            IntPtr hwnd,
            int idObject,
            int idChild,
            uint dwEventThread,
            uint dwmsEventTime)
        {
            if (_disposingOrDisposed() || !IsHandleCreated) return;
            if (_zSyncQueued) return;
            _zSyncQueued = true;
            try
            {
                BeginInvoke((Action)(() =>
                {
                    _zSyncQueued = false;
                    if (!_disposingOrDisposed() && !_widget.IsDragging)
                    {
                        _widget.EnsureZOrder();
                    }
                }));
            }
            catch
            {
                _zSyncQueued = false;
            }
        }

        private bool _disposingOrDisposed()
        {
            return IsDisposed || Disposing;
        }

        protected override void WndProc(ref Message m)
        {
            if (_taskbarCreatedMsg != 0 && (uint)m.Msg == _taskbarCreatedMsg)
            {
                BeginInvoke((Action)(() => SyncAll(true)));
            }
            else if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID)
            {
                ToggleAudioDevice();
                return;
            }
            else if (m.Msg == WM_SETTINGCHANGE || m.Msg == WM_DISPLAYCHANGE)
            {
                BeginInvoke((Action)(() => SyncAll(true)));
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

        private void OnWidgetHostDestroyed()
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((Action)(() => SyncAll(true)));
            }
            catch { }
        }

        private void OnWidgetManualMoved(Point screenPos)
        {
            TaskbarPlacement probe = TaskbarLocator.ComputePlacement(_config, new Size(40, 36));
            if (probe.IsValid)
            {
                _config.AutoPosition = false;
                _config.ManualOffsetX = Math.Max(0, screenPos.X - probe.TrayScreenRect.Left);
                _config.ManualY = Math.Max(0, screenPos.Y - probe.TrayScreenRect.Top);
                ConfigManager.Save(_config);
            }
            SyncAll(false);
        }

        private void OnWidgetHoverTooltipRequested(bool show, Rectangle anchorScreen)
        {
            if (!show)
            {
                _tooltip.HideTooltip();
                return;
            }
            bool dark = ThemeHelper.IsDarkTaskbar();
            float scale = TaskbarLocator.GetScaleForHwnd(_widget.ParentTaskbarHwnd);
            string title = _activeLabel;
            string devName = string.IsNullOrEmpty(_activeDeviceName) ? "Активное устройство" : _activeDeviceName;
            string sub = devName + "\nЛКМ: переключить   •   ПКМ: меню";
            _tooltip.ShowTooltip(title, sub, anchorScreen, dark, scale);
        }

        private void ShowContextMenuAt(Point screenPt)
        {
            if (!IsHandleCreated) CreateHandle();
            SetForegroundWindow(Handle);
            _menu.Show(screenPt);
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

            SyncAll(true);
            UpdateTooltipText();
        }

        private void SyncAll(bool forceRedraw)
        {
            if (IsDisposed) return;

            bool dark = ThemeHelper.IsDarkTaskbar();

            if (!_widget.IsDragging)
            {
                TaskbarPlacement initial = TaskbarLocator.ComputePlacement(_config, new Size(40, 36));
                float scale = initial.IsValid ? initial.DpiScale : TaskbarLocator.GetScaleForHwnd(IntPtr.Zero);
                int trayH = initial.IsValid ? initial.TrayScreenRect.Height : (int)Math.Round(48 * scale);
                Size pillSz = IconRenderer.MeasureWidgetSize(_activeLabel, _config.CompactMode, scale, trayH);
                TaskbarPlacement placement = TaskbarLocator.ComputePlacement(_config, pillSz);

                _widget.UpdateVisual(
                    placement,
                    _activeKind,
                    _activeLabel,
                    _config.CompactMode,
                    dark,
                    _isFallbackDevice,
                    !_config.AutoPosition);
            }

            bool showTray = _config.ShowTrayIcon || !_widget.IsAttachedAsChild;
            if (showTray)
            {
                _trayIcon.Visible = true;
                if (forceRedraw || _trayIcon.Icon == null)
                {
                    Icon newIcon = IconRenderer.CreateTrayIcon(_activeKind, dark, _isFallbackDevice);
                    Icon oldIcon = _trayIcon.Icon;
                    _trayIcon.Icon = newIcon;
                    if (oldIcon != null) oldIcon.Dispose();
                }
            }
            else if (_trayIcon.Visible)
            {
                _trayIcon.Visible = false;
            }
        }

        private void UpdateTooltipText()
        {
            string current = string.IsNullOrEmpty(_activeDeviceName) ? _activeLabel : _activeDeviceName;
            string trayText = "Звук: " + _activeLabel + " (" + current + ")";
            if (trayText.Length > 60) trayText = trayText.Substring(0, 57) + "...";
            _trayIcon.Text = trayText;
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

            ToolStripMenuItem compactItem = new ToolStripMenuItem("Компактный виджет (только иконка)");
            compactItem.Checked = _config.CompactMode;
            compactItem.Click += (s, args) =>
            {
                _config.CompactMode = !_config.CompactMode;
                ConfigManager.Save(_config);
                SyncAll(true);
            };
            _menu.Items.Add(compactItem);

            ToolStripMenuItem swapItem = new ToolStripMenuItem("Поменять иконки/названия (Наушники <-> Колонки)");
            swapItem.Click += (s, args) => SwapLabelsAndIcons();
            _menu.Items.Add(swapItem);

            ToolStripMenuItem trayToggleItem = new ToolStripMenuItem("Показывать значок в системном трее");
            trayToggleItem.Checked = _config.ShowTrayIcon;
            trayToggleItem.Click += (s, args) =>
            {
                _config.ShowTrayIcon = !_config.ShowTrayIcon;
                ConfigManager.Save(_config);
                SyncAll(true);
            };
            _menu.Items.Add(trayToggleItem);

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
                if (_fgHook != IntPtr.Zero)
                {
                    UnhookWinEvent(_fgHook);
                    _fgHook = IntPtr.Zero;
                }
                if (_reorderHook != IntPtr.Zero)
                {
                    UnhookWinEvent(_reorderHook);
                    _reorderHook = IntPtr.Zero;
                }
                if (_syncTimer != null)
                {
                    _syncTimer.Stop();
                    _syncTimer.Dispose();
                }
                if (_hotkeyRegistered && IsHandleCreated)
                {
                    UnregisterHotKey(Handle, HOTKEY_ID);
                }
                if (_audioWatcher != null) _audioWatcher.Dispose();
                if (_trayWatcher != null) _trayWatcher.Dispose();
                if (_tooltip != null) _tooltip.Dispose();
                if (_widget != null) _widget.Dispose();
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
    }

    internal class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColorTable()) { }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = Color.FromArgb(242, 242, 242);
            base.OnRenderItemText(e);
        }
    }

    internal class DarkColorTable : ProfessionalColorTable
    {
        public override Color MenuStripGradientBegin { get { return Color.FromArgb(36, 36, 36); } }
        public override Color MenuStripGradientEnd { get { return Color.FromArgb(36, 36, 36); } }
        public override Color ToolStripDropDownBackground { get { return Color.FromArgb(36, 36, 36); } }
        public override Color ImageMarginGradientBegin { get { return Color.FromArgb(36, 36, 36); } }
        public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(36, 36, 36); } }
        public override Color ImageMarginGradientEnd { get { return Color.FromArgb(36, 36, 36); } }
        public override Color MenuBorder { get { return Color.FromArgb(68, 68, 68); } }
        public override Color MenuItemBorder { get { return Color.FromArgb(72, 148, 232); } }
        public override Color MenuItemSelected { get { return Color.FromArgb(56, 56, 58); } }
        public override Color SeparatorDark { get { return Color.FromArgb(65, 65, 65); } }
        public override Color SeparatorLight { get { return Color.FromArgb(65, 65, 65); } }
        public override Color CheckBackground { get { return Color.FromArgb(0, 120, 212); } }
        public override Color CheckSelectedBackground { get { return Color.FromArgb(0, 120, 212); } }
        public override Color CheckPressedBackground { get { return Color.FromArgb(0, 100, 185); } }
    }
}
