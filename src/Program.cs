using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace AudioSwitcher
{
    static class Program
    {
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetProcessDPIAware();

        private const string MutexName = @"Local\AudioSwitcher_SingleInstance_Mutex";
        private const string SettingsEventName = @"Local\AudioSwitcher_OpenSettings_Event";
        private const string ToggleEventName = @"Local\AudioSwitcher_Toggle_Event";

        [STAThread]
        static int Main(string[] args)
        {
            if (args != null && args.Length > 0)
            {
                string arg = args[0].Trim().ToLowerInvariant();
                if (arg == "--list")
                {
                    List<AudioDeviceInfo> devices = CoreAudio.GetActiveRenderDevices();
                    foreach (AudioDeviceInfo d in devices)
                    {
                        Console.WriteLine(string.Format("{0} | {1} | Default={2}", d.Id, d.FriendlyName, d.IsDefault));
                    }
                    return 0;
                }
                if (arg == "--toggle")
                {
                    AppConfig cfg = ConfigManager.Load();
                    string cur = CoreAudio.GetDefaultRenderDeviceId();
                    List<AudioDeviceInfo> active = CoreAudio.GetActiveRenderDevices();
                    DeviceSlot targetSlot = ConfigManager.GetNextSlot(cfg, cur, active);
                    bool ok = targetSlot != null && CoreAudio.SetDefaultRenderDevice(targetSlot.DeviceId);
                    SignalExistingInstance(ToggleEventName);
                    return ok ? 0 : 1;
                }
                if (arg == "--verify")
                {
                    return RunVerify();
                }
            }

            try
            {
                if (!SetProcessDpiAwarenessContext(new IntPtr(-4)))
                {
                    SetProcessDPIAware();
                }
            }
            catch
            {
                try { SetProcessDPIAware(); } catch { }
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    SignalExistingInstance(SettingsEventName);
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                AppConfig config = ConfigManager.Load();
                using (TaskbarButtonForm form = new TaskbarButtonForm(config))
                using (EventWaitHandle settingsEvt = new EventWaitHandle(false, EventResetMode.AutoReset, SettingsEventName))
                using (EventWaitHandle toggleEvt = new EventWaitHandle(false, EventResetMode.AutoReset, ToggleEventName))
                {
                    form.InitializeAndStart();
                    form.FormClosed += (s, e) => Application.ExitThread();

                    Thread ipcThread = new Thread(() =>
                    {
                        WaitHandle[] handles = new WaitHandle[] { settingsEvt, toggleEvt };
                        while (!form.IsDisposed)
                        {
                            int idx = WaitHandle.WaitAny(handles, 1000);
                            if (form.IsDisposed || !form.IsHandleCreated) continue;
                            try
                            {
                                if (idx == 0) form.BeginInvoke((Action)(() => form.OpenSettings()));
                                else if (idx == 1) form.BeginInvoke((Action)(() => form.RefreshAudioState()));
                            }
                            catch { }
                        }
                    });
                    ipcThread.IsBackground = true;
                    ipcThread.Start();

                    Application.Run();
                }
            }

            return 0;
        }

        private static void SignalExistingInstance(string eventName)
        {
            try
            {
                using (EventWaitHandle evt = EventWaitHandle.OpenExisting(eventName))
                {
                    evt.Set();
                }
            }
            catch { }
        }

        private static int RunVerify()
        {
            Console.WriteLine("=== Config Verification ===");
            AppConfig cfg = ConfigManager.Load();
            Console.WriteLine("ConfigPath: " + ConfigManager.GetConfigPath());
            Console.WriteLine("ConfiguredCycleSlots: " + (cfg.Devices != null ? cfg.Devices.Count : 0));
            if (cfg.Devices != null)
            {
                for (int i = 0; i < cfg.Devices.Count; i++)
                {
                    DeviceSlot s = cfg.Devices[i];
                    Console.WriteLine(string.Format("  Slot[{0}]: {1} ({2}, icon={3})",
                        i + 1, s.DeviceId, s.Label, (DeviceIconKind)s.IconKind));
                }
            }
            Console.WriteLine("WidgetDefaults: ShowWidget=" + cfg.ShowWidget + ", IconSize=" + cfg.WidgetIconSizePx + ", Compact=" + cfg.CompactMode + ", AutoPos=" + cfg.AutoPosition + ", Offset=" + cfg.OffsetFromTrayPx + ", ShowTray=" + cfg.ShowTrayIcon);

            Console.WriteLine("=== CoreAudio Verification ===");
            List<AudioDeviceInfo> devices = CoreAudio.GetActiveRenderDevices();
            Console.WriteLine("Active render devices: " + devices.Count);
            string curDefault = CoreAudio.GetDefaultRenderDeviceId();
            Console.WriteLine("Current default: " + curDefault);

            bool anyActive = false;
            if (cfg.Devices != null)
            {
                foreach (DeviceSlot slot in cfg.Devices)
                {
                    foreach (AudioDeviceInfo d in devices)
                    {
                        if (string.Equals(d.Id, slot.DeviceId, StringComparison.OrdinalIgnoreCase))
                        {
                            anyActive = true;
                            break;
                        }
                    }
                }
            }

            DeviceSlot nextSlot = ConfigManager.GetNextSlot(cfg, curDefault, devices);
            Console.WriteLine("NextActiveSlot: " + (nextSlot != null ? nextSlot.Label : "<none>"));

            bool policyOk = CoreAudio.SetDefaultRenderDevice(curDefault);
            Console.WriteLine("IPolicyConfig SetDefaultEndpoint(current): " + policyOk);

            Console.WriteLine("=== Renderer Verification ===");
            Console.WriteLine("IconCatalogCount: " + IconRenderer.AllIconKinds.Length);
            int iconSz = ConfigManager.ClampWidgetIconSize(cfg.WidgetIconSizePx);
            Size fullSz = IconRenderer.MeasureWidgetSize(cfg.Devices[0].Label, false, 1.0f, 48, iconSz);
            Size compSz = IconRenderer.MeasureWidgetSize(cfg.Devices[0].Label, true, 1.0f, 48, iconSz);
            foreach (DeviceIconKind k in IconRenderer.AllIconKinds)
            {
                using (Bitmap b = IconRenderer.RenderWidgetPill(compSz.Width, compSz.Height, k, IconRenderer.GetIconDefaultLabel(k), true, false, false, true, false, 1.0f, iconSz, null))
                using (Icon ic = IconRenderer.CreateTrayIcon(k, true, false))
                {
                    if (b.Width != compSz.Width || ic.Width < 16) return 1;
                }
            }
            Console.WriteLine(string.Format("WidgetFull: {0}x{1}, WidgetCompact: {2}x{3}, AllIconsOK=True",
                fullSz.Width, fullSz.Height, compSz.Width, compSz.Height));

            TaskbarPlacement probe = TaskbarLocator.ComputePlacement(cfg, fullSz);
            Console.WriteLine("ShellTrayProbe valid=" + probe.IsValid);

            return (devices.Count > 0 && anyActive && policyOk) ? 0 : 1;
        }
    }
}
