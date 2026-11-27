using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using Microsoft.Win32;

namespace AudioSwitcher
{
    public enum DeviceIconKind
    {
        Headphones = 0,
        Speakers = 1
    }

    [DataContract]
    public class DeviceSlot
    {
        [DataMember] public string DeviceId { get; set; }
        [DataMember] public string DeviceName { get; set; }
        [DataMember] public string Label { get; set; }
        [DataMember] public int IconKind { get; set; } // 0 = Headphones, 1 = Speakers
    }

    [DataContract]
    public class AppConfig
    {
        [DataMember] public DeviceSlot DeviceA { get; set; }
        [DataMember] public DeviceSlot DeviceB { get; set; }
        [DataMember] public int HotkeyModifiers { get; set; }
        [DataMember] public int HotkeyKey { get; set; }
        [DataMember] public bool CompactMode { get; set; }
        [DataMember] public bool AutoPosition { get; set; }
        [DataMember] public int OffsetFromTrayPx { get; set; }
        [DataMember] public int ManualOffsetX { get; set; }
        [DataMember] public int ManualY { get; set; }
        [DataMember] public bool ShowTrayIcon { get; set; }

        public AppConfig()
        {
            SetWidgetDefaults();
        }

        [OnDeserializing]
        private void OnDeserializing(StreamingContext context)
        {
            SetWidgetDefaults();
        }

        private void SetWidgetDefaults()
        {
            CompactMode = false;
            AutoPosition = true;
            OffsetFromTrayPx = 6;
            ManualOffsetX = -1;
            ManualY = -1;
            ShowTrayIcon = false;
        }

        public static AppConfig CreateDefault()
        {
            AppConfig cfg = new AppConfig();
            string defaultAId = "{0.0.0.00000000}.{8015451b-a597-4aa5-b8fb-07c38cb62fdf}";
            string defaultBId = "{0.0.0.00000000}.{c366867b-6117-4abe-9dd9-ec402c2d52c6}";
            string defaultAName = "Динамики (Realtek(R) Audio)";
            string defaultBName = "Динамики (Sound Blaster Z SE)";

            try
            {
                System.Collections.Generic.List<AudioDeviceInfo> active = CoreAudio.GetActiveRenderDevices();
                bool foundPreset = false;
                foreach (AudioDeviceInfo d in active)
                {
                    if (string.Equals(d.Id, defaultAId, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(d.Id, defaultBId, StringComparison.OrdinalIgnoreCase))
                    {
                        foundPreset = true;
                        break;
                    }
                }
                if (!foundPreset && active.Count >= 2)
                {
                    defaultAId = active[0].Id;
                    defaultAName = active[0].FriendlyName;
                    defaultBId = active[1].Id;
                    defaultBName = active[1].FriendlyName;
                }
                else if (!foundPreset && active.Count == 1)
                {
                    defaultAId = active[0].Id;
                    defaultAName = active[0].FriendlyName;
                    defaultBId = active[0].Id;
                    defaultBName = active[0].FriendlyName;
                }
            }
            catch { }

            cfg.DeviceA = new DeviceSlot
            {
                DeviceId = defaultAId,
                DeviceName = defaultAName,
                Label = "Колонки",
                IconKind = (int)DeviceIconKind.Speakers
            };
            cfg.DeviceB = new DeviceSlot
            {
                DeviceId = defaultBId,
                DeviceName = defaultBName,
                Label = "Наушники",
                IconKind = (int)DeviceIconKind.Headphones
            };
            cfg.HotkeyModifiers = 0;
            cfg.HotkeyKey = 0;
            return cfg;
        }
    }

    public static class ThemeHelper
    {
        public static bool IsDarkTaskbar()
        {
            return ReadThemeFlag("SystemUsesLightTheme");
        }

        public static bool IsDarkAppsTheme()
        {
            return ReadThemeFlag("AppsUseLightTheme");
        }

        private static bool ReadThemeFlag(string valueName)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false))
                {
                    if (key != null)
                    {
                        object v = key.GetValue(valueName);
                        if (v is int) return ((int)v) == 0;
                    }
                }
            }
            catch { }
            return true;
        }
    }

    public static class ConfigManager
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "AudioSwitcher";
        private const string NotifySettingsPath = @"Control Panel\NotifyIconSettings";

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
        private static extern bool SendNotifyMessage(IntPtr hWnd, int Msg, IntPtr wParam, string lParam);

        [System.Runtime.InteropServices.DllImport("advapi32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern int RegOpenKeyEx(IntPtr hKey, string lpSubKey, uint ulOptions, int samDesired, out IntPtr phkResult);

        [System.Runtime.InteropServices.DllImport("advapi32.dll")]
        private static extern int RegNotifyChangeKeyValue(IntPtr hKey, bool bWatchSubtree, int dwNotifyFilter, IntPtr hEvent, bool fAsynchronous);

        [System.Runtime.InteropServices.DllImport("advapi32.dll")]
        private static extern int RegCloseKey(IntPtr hKey);

        public class TrayPromoteWatcher : IDisposable
        {
            private readonly System.Threading.ManualResetEvent _stopEvent = new System.Threading.ManualResetEvent(false);
            private readonly System.Threading.Thread _thread;

            public TrayPromoteWatcher()
            {
                _thread = new System.Threading.Thread(WatchLoop);
                _thread.IsBackground = true;
                _thread.Start();
            }

            private void WatchLoop()
            {
                IntPtr hKey = IntPtr.Zero;
                try
                {
                    IntPtr hkcu = new IntPtr(unchecked((int)0x80000001));
                    if (RegOpenKeyEx(hkcu, NotifySettingsPath, 0, 0x20019, out hKey) != 0 || hKey == IntPtr.Zero)
                    {
                        return;
                    }

                    using (var regEvent = new System.Threading.AutoResetEvent(false))
                    {
                        var handles = new System.Threading.WaitHandle[] { _stopEvent, regEvent };
                        while (!_stopEvent.WaitOne(0))
                        {
                            int rc = RegNotifyChangeKeyValue(
                                hKey,
                                true,
                                0x00000001 | 0x00000004,
                                regEvent.SafeWaitHandle.DangerousGetHandle(),
                                true);
                            if (rc != 0) break;

                            int idx = System.Threading.WaitHandle.WaitAny(handles);
                            if (idx == 0) break;

                            if (_stopEvent.WaitOne(250)) break;
                            EnsureTrayIconPromoted();
                        }
                    }
                }
                catch { }
                finally
                {
                    if (hKey != IntPtr.Zero)
                    {
                        try { RegCloseKey(hKey); } catch { }
                    }
                }
            }

            public void Dispose()
            {
                try { _stopEvent.Set(); } catch { }
                try
                {
                    if (_thread != null && _thread.IsAlive) _thread.Join(500);
                }
                catch { }
                try { _stopEvent.Dispose(); } catch { }
            }
        }

        public static bool EnsureTrayIconPromoted()
        {
            bool changed = false;
            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                string exeName = Path.GetFileName(exePath);
                using (RegistryKey baseKey = Registry.CurrentUser.OpenSubKey(NotifySettingsPath, true))
                {
                    if (baseKey == null) return false;
                    foreach (string subName in baseKey.GetSubKeyNames())
                    {
                        using (RegistryKey sub = baseKey.OpenSubKey(subName, true))
                        {
                            if (sub == null) continue;
                            object pObj = sub.GetValue("ExecutablePath");
                            string p = pObj != null ? pObj.ToString() : string.Empty;
                            if (p.IndexOf(exeName, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                object cur = sub.GetValue("IsPromoted");
                                if (!(cur is int) || ((int)cur) != 1)
                                {
                                    sub.SetValue("IsPromoted", 1, RegistryValueKind.DWord);
                                    changed = true;
                                }
                            }
                        }
                    }
                }
                if (changed)
                {
                    SendNotifyMessage(new IntPtr(0xFFFF), 0x001A, IntPtr.Zero, "TraySettings");
                }
            }
            catch { }
            return changed;
        }

        public static string GetConfigPath()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string localPath = Path.Combine(exeDir, "config.json");
            try
            {
                if (File.Exists(localPath))
                {
                    using (FileStream fs = File.Open(localPath, FileMode.Open, FileAccess.ReadWrite, FileShare.Read)) { }
                    return localPath;
                }
                string probe = Path.Combine(exeDir, ".write_test.tmp");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                return localPath;
            }
            catch
            {
                string appData = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "AudioSwitcher");
                Directory.CreateDirectory(appData);
                return Path.Combine(appData, "config.json");
            }
        }

        public static AppConfig Load()
        {
            string path = GetConfigPath();
            if (!File.Exists(path))
            {
                AppConfig def = AppConfig.CreateDefault();
                Save(def);
                return def;
            }

            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(AppConfig));
                    AppConfig loaded = ser.ReadObject(ms) as AppConfig;
                    if (loaded == null || loaded.DeviceA == null || loaded.DeviceB == null)
                    {
                        return AppConfig.CreateDefault();
                    }
                    if (string.IsNullOrEmpty(loaded.DeviceA.Label)) loaded.DeviceA.Label = "Устр. 1";
                    if (string.IsNullOrEmpty(loaded.DeviceB.Label)) loaded.DeviceB.Label = "Устр. 2";
                    if (loaded.OffsetFromTrayPx < 0) loaded.OffsetFromTrayPx = 6;
                    if (loaded.OffsetFromTrayPx > 600) loaded.OffsetFromTrayPx = 600;
                    return loaded;
                }
            }
            catch
            {
                return AppConfig.CreateDefault();
            }
        }

        public static void Save(AppConfig config)
        {
            string path = GetConfigPath();
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            using (MemoryStream ms = new MemoryStream())
            {
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(ms, Encoding.UTF8, true, true, "  "))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(AppConfig));
                    ser.WriteObject(writer, config);
                    writer.Flush();
                }
                File.WriteAllBytes(path, ms.ToArray());
            }
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(RunValueName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetAutoStart(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
            {
                if (key == null) return;
                if (enabled)
                {
                    string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                    key.SetValue(RunValueName, "\"" + exePath + "\"", RegistryValueKind.String);
                }
                else
                {
                    if (key.GetValue(RunValueName) != null)
                    {
                        key.DeleteValue(RunValueName, false);
                    }
                }
            }
        }
    }
}
