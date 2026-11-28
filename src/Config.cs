using System;
using System.Collections.Generic;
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
        Speakers = 1,
        Tv = 2,
        Monitor = 3,
        Soundbar = 4,
        Headset = 5,
        Earbuds = 6,
        Bluetooth = 7,
        Gamepad = 8,
        StudioDac = 9,
        Laptop = 10,
        Optical = 11,
        HiFiAmp = 12,
        Subwoofer = 13,
        PortableSpeaker = 14,
        SmartSpeaker = 15,
        Projector = 16,
        DesktopPc = 17,
        Mixer = 18,
        Microphone = 19,
        Vinyl = 20,
        VrHeadset = 21,
        MusicNote = 22,
        Equalizer = 23,
        Cinema = 24,
        NightMoon = 25,
        PhoneCall = 26,
        HomeRoom = 27,
        Broadcast = 28,
        AudioToggle = 29
    }

    [DataContract]
    public class DeviceSlot
    {
        [DataMember] public string DeviceId { get; set; }
        [DataMember] public string DeviceName { get; set; }
        [DataMember] public string Label { get; set; }
        [DataMember] public int IconKind { get; set; }

        public DeviceSlot Clone()
        {
            return new DeviceSlot
            {
                DeviceId = this.DeviceId,
                DeviceName = this.DeviceName,
                Label = this.Label,
                IconKind = this.IconKind
            };
        }
    }

    [DataContract]
    public class AppConfig
    {
        [DataMember] public List<DeviceSlot> Devices { get; set; }
        [DataMember] public DeviceSlot DeviceA { get; set; }
        [DataMember] public DeviceSlot DeviceB { get; set; }
        [DataMember] public int HotkeyModifiers { get; set; }
        [DataMember] public int HotkeyKey { get; set; }
        [DataMember] public bool ShowWidget { get; set; }
        [DataMember] public int WidgetIconSizePx { get; set; }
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
            ShowWidget = true;
            WidgetIconSizePx = ConfigManager.DefaultWidgetIconSizePx;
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
                List<AudioDeviceInfo> active = CoreAudio.GetActiveRenderDevices();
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

            DeviceSlot s1 = new DeviceSlot
            {
                DeviceId = defaultAId,
                DeviceName = defaultAName,
                Label = "Колонки",
                IconKind = (int)DeviceIconKind.Speakers
            };
            DeviceSlot s2 = new DeviceSlot
            {
                DeviceId = defaultBId,
                DeviceName = defaultBName,
                Label = "Наушники",
                IconKind = (int)DeviceIconKind.Headphones
            };

            cfg.Devices = new List<DeviceSlot> { s1, s2 };
            cfg.DeviceA = s1.Clone();
            cfg.DeviceB = s2.Clone();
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

        public const int MinWidgetIconSizePx = 12;
        public const int MaxWidgetIconSizePx = 36;
        public const int DefaultWidgetIconSizePx = 16;

        public static int ClampWidgetIconSize(int raw)
        {
            if (raw <= 0) return DefaultWidgetIconSizePx;
            if (raw < MinWidgetIconSizePx) return MinWidgetIconSizePx;
            if (raw > MaxWidgetIconSizePx) return MaxWidgetIconSizePx;
            return raw;
        }

        public static DeviceIconKind ClampIconKind(int raw)
        {
            if (Enum.IsDefined(typeof(DeviceIconKind), raw)) return (DeviceIconKind)raw;
            return DeviceIconKind.Speakers;
        }

        public static void NormalizeDevices(AppConfig cfg)
        {
            if (cfg == null) return;
            cfg.WidgetIconSizePx = ClampWidgetIconSize(cfg.WidgetIconSizePx);
            if (cfg.Devices == null) cfg.Devices = new List<DeviceSlot>();

            if (cfg.Devices.Count == 0)
            {
                if (cfg.DeviceA != null) cfg.Devices.Add(cfg.DeviceA.Clone());
                if (cfg.DeviceB != null) cfg.Devices.Add(cfg.DeviceB.Clone());
            }

            if (cfg.Devices.Count == 0)
            {
                AppConfig def = AppConfig.CreateDefault();
                cfg.Devices = def.Devices;
            }
            else if (cfg.Devices.Count == 1)
            {
                cfg.Devices.Add(cfg.Devices[0].Clone());
            }

            for (int i = 0; i < cfg.Devices.Count; i++)
            {
                DeviceSlot s = cfg.Devices[i];
                if (s == null)
                {
                    s = new DeviceSlot { DeviceId = string.Empty, DeviceName = string.Empty, Label = "Устр. " + (i + 1), IconKind = (int)DeviceIconKind.Speakers };
                    cfg.Devices[i] = s;
                }
                s.IconKind = (int)ClampIconKind(s.IconKind);
                if (string.IsNullOrEmpty(s.Label))
                {
                    s.Label = IconRenderer.GetIconDefaultLabel((DeviceIconKind)s.IconKind);
                }
            }

            cfg.DeviceA = cfg.Devices[0].Clone();
            cfg.DeviceB = cfg.Devices[1].Clone();
            if (cfg.OffsetFromTrayPx < 0) cfg.OffsetFromTrayPx = 6;
            if (cfg.OffsetFromTrayPx > 600) cfg.OffsetFromTrayPx = 600;
        }

        public static int FindSlotIndexById(AppConfig cfg, string deviceId)
        {
            if (cfg == null || cfg.Devices == null || string.IsNullOrEmpty(deviceId)) return -1;
            for (int i = 0; i < cfg.Devices.Count; i++)
            {
                if (string.Equals(cfg.Devices[i].DeviceId, deviceId, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        public static DeviceSlot FindSlotById(AppConfig cfg, string deviceId)
        {
            int idx = FindSlotIndexById(cfg, deviceId);
            return idx >= 0 ? cfg.Devices[idx] : null;
        }

        /// <summary>
        /// Resolves the next device in the configured cycle (1 -> 2 -> 3 -> ... -> 1),
        /// automatically skipping temporarily disconnected/unplugged endpoints (such as an off TV).
        /// </summary>
        public static DeviceSlot GetNextSlot(AppConfig cfg, string currentDefaultId, List<AudioDeviceInfo> activeDevices)
        {
            NormalizeDevices(cfg);
            if (cfg.Devices == null || cfg.Devices.Count == 0) return null;

            HashSet<string> activeIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (activeDevices != null)
            {
                foreach (AudioDeviceInfo d in activeDevices)
                {
                    if (!string.IsNullOrEmpty(d.Id)) activeIds.Add(d.Id);
                }
            }

            int curIdx = FindSlotIndexById(cfg, currentDefaultId);
            int count = cfg.Devices.Count;
            int startStep = curIdx >= 0 ? 1 : 0;

            for (int step = startStep; step < count + startStep; step++)
            {
                int candIdx = (curIdx < 0 ? step : (curIdx + step)) % count;
                if (candIdx == curIdx && count > 1) continue;
                DeviceSlot cand = cfg.Devices[candIdx];
                if (activeIds.Count == 0 || activeIds.Contains(cand.DeviceId))
                {
                    return cand;
                }
            }

            int fallbackIdx = curIdx >= 0 ? (curIdx + 1) % count : 0;
            return cfg.Devices[fallbackIdx];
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
                    if (loaded == null)
                    {
                        return AppConfig.CreateDefault();
                    }
                    NormalizeDevices(loaded);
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
            NormalizeDevices(config);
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
