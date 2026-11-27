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
                    string target = string.Equals(cur, cfg.DeviceA.DeviceId, StringComparison.OrdinalIgnoreCase)
                        ? cfg.DeviceB.DeviceId
                        : cfg.DeviceA.DeviceId;
                    bool ok = CoreAudio.SetDefaultRenderDevice(target);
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
                    // Already running: open settings on the existing instance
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
            Console.WriteLine("DeviceA: " + cfg.DeviceA.DeviceId + " (" + cfg.DeviceA.Label + ")");
            Console.WriteLine("DeviceB: " + cfg.DeviceB.DeviceId + " (" + cfg.DeviceB.Label + ")");
            Console.WriteLine("WidgetDefaults: Compact=" + cfg.CompactMode + ", AutoPos=" + cfg.AutoPosition + ", Offset=" + cfg.OffsetFromTrayPx + ", ShowTray=" + cfg.ShowTrayIcon);

            Console.WriteLine("=== CoreAudio Verification ===");
            List<AudioDeviceInfo> devices = CoreAudio.GetActiveRenderDevices();
            Console.WriteLine("Active render devices: " + devices.Count);
            string curDefault = CoreAudio.GetDefaultRenderDeviceId();
            Console.WriteLine("Current default: " + curDefault);

            bool hasA = false, hasB = false;
            foreach (AudioDeviceInfo d in devices)
            {
                if (string.Equals(d.Id, cfg.DeviceA.DeviceId, StringComparison.OrdinalIgnoreCase)) hasA = true;
                if (string.Equals(d.Id, cfg.DeviceB.DeviceId, StringComparison.OrdinalIgnoreCase)) hasB = true;
            }
            Console.WriteLine("DeviceA active=" + hasA + ", DeviceB active=" + hasB);

            bool policyOk = CoreAudio.SetDefaultRenderDevice(curDefault);
            Console.WriteLine("IPolicyConfig SetDefaultEndpoint(current): " + policyOk);

            Console.WriteLine("=== Renderer Verification ===");
            Size fullSz = IconRenderer.MeasureWidgetSize(cfg.DeviceB.Label, false, 1.0f, 48);
            Size compSz = IconRenderer.MeasureWidgetSize(cfg.DeviceB.Label, true, 1.0f, 48);
            using (Bitmap bFull = IconRenderer.RenderWidgetPill(fullSz.Width, fullSz.Height, DeviceIconKind.Headphones, cfg.DeviceB.Label, false, false, false, true, false, 1.0f, null))
            using (Bitmap bComp = IconRenderer.RenderWidgetPill(compSz.Width, compSz.Height, DeviceIconKind.Speakers, cfg.DeviceA.Label, true, true, false, false, false, 1.0f, null))
            using (Icon icHp = IconRenderer.CreateTrayIcon(DeviceIconKind.Headphones, true, false))
            using (Icon icSp = IconRenderer.CreateTrayIcon(DeviceIconKind.Speakers, true, false))
            {
                Console.WriteLine(string.Format("WidgetFull: {0}x{1}, WidgetCompact: {2}x{3}",
                    bFull.Width, bFull.Height, bComp.Width, bComp.Height));
                Console.WriteLine(string.Format("TrayIcons: {0}x{1}, {2}x{3}",
                    icHp.Width, icHp.Height, icSp.Width, icSp.Height));
            }

            TaskbarPlacement probe = TaskbarLocator.ComputePlacement(cfg, fullSz);
            Console.WriteLine("ShellTrayProbe valid=" + probe.IsValid);

            return (devices.Count > 0 && hasA && hasB && policyOk) ? 0 : 1;
        }
    }
}
