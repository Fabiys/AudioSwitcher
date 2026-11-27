using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("AudioSwitcher Uninstaller")]
[assembly: AssemblyDescription("Деинсталлятор AudioSwitcher")]
[assembly: AssemblyCompany("Menshikov A.")]
[assembly: AssemblyProduct("AudioSwitcher")]
[assembly: AssemblyCopyright("Copyright © Menshikov A. 2026")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace AudioSwitcherUninstall
{
    static class Program
    {
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetProcessDpiAwarenessContext(IntPtr dpiContext);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        static int Main(string[] args)
        {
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

            bool silent = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string a = args[i].Trim();
                    if (string.Equals(a, "/S", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(a, "--silent", StringComparison.OrdinalIgnoreCase))
                    {
                        silent = true;
                    }
                }
            }

            if (silent)
            {
                try
                {
                    UninstallerCore.Uninstall(true, true);
                    return 0;
                }
                catch
                {
                    return 1;
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new UninstallForm());
            return 0;
        }
    }

    public static class UninstallerCore
    {
        public const string PublisherName = "Menshikov A.";
        public const string AppName = "AudioSwitcher";
        private const string UninstallRegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\AudioSwitcher";
        private const string RunRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string NotifySettingsPath = @"Control Panel\NotifyIconSettings";

        public static string GetInstallDir()
        {
            string exePath = Assembly.GetExecutingAssembly().Location;
            return Path.GetDirectoryName(exePath);
        }

        public static void Uninstall(bool removeConfig, bool scheduleSelfDelete)
        {
            string installDir = GetInstallDir();
            string appExe = Path.Combine(installDir, "AudioSwitcher.exe");
            string selfExe = Assembly.GetExecutingAssembly().Location;

            // Stop running AudioSwitcher from this installation directory
            StopProcessesInDir(installDir);

            // Remove autostart entry if pointing to this folder (or matching app name)
            try
            {
                using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(RunRegKey, true))
                {
                    if (runKey != null)
                    {
                        object v = runKey.GetValue(AppName);
                        if (v != null)
                        {
                            string s = v.ToString();
                            if (s.IndexOf(installDir, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                s.IndexOf("AudioSwitcher.exe", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                runKey.DeleteValue(AppName, false);
                            }
                        }
                    }
                }
            }
            catch { }

            // Remove NotifyIconSettings entries pointing to this installed executable
            try
            {
                using (RegistryKey baseKey = Registry.CurrentUser.OpenSubKey(NotifySettingsPath, true))
                {
                    if (baseKey != null)
                    {
                        foreach (string subName in baseKey.GetSubKeyNames())
                        {
                            bool match = false;
                            using (RegistryKey sub = baseKey.OpenSubKey(subName, false))
                            {
                                if (sub != null)
                                {
                                    object pObj = sub.GetValue("ExecutablePath");
                                    if (pObj != null && pObj.ToString().IndexOf(appExe, StringComparison.OrdinalIgnoreCase) >= 0)
                                    {
                                        match = true;
                                    }
                                }
                            }
                            if (match)
                            {
                                try { baseKey.DeleteSubKeyTree(subName, false); } catch { }
                            }
                        }
                    }
                }
            }
            catch { }

            // Remove Uninstall registry entry
            try { Registry.CurrentUser.DeleteSubKeyTree(UninstallRegKey, false); } catch { }

            // Remove Start Menu shortcuts
            try
            {
                string smFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                    AppName);
                TryDeleteFile(Path.Combine(smFolder, AppName + ".lnk"));
                TryDeleteFile(Path.Combine(smFolder, "Удалить " + AppName + ".lnk"));
                if (Directory.Exists(smFolder) && Directory.GetFileSystemEntries(smFolder).Length == 0)
                {
                    Directory.Delete(smFolder, false);
                }
            }
            catch { }

            // Remove Desktop shortcut if it points inside installDir
            try
            {
                string desktopLnk = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    AppName + ".lnk");
                TryDeleteFile(desktopLnk);
            }
            catch { }

            // Delete installed files
            TryDeleteFile(appExe);
            if (removeConfig)
            {
                TryDeleteFile(Path.Combine(installDir, "config.json"));
                string appDataCfg = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    AppName);
                try
                {
                    if (Directory.Exists(appDataCfg))
                    {
                        TryDeleteFile(Path.Combine(appDataCfg, "config.json"));
                        if (Directory.GetFileSystemEntries(appDataCfg).Length == 0)
                        {
                            Directory.Delete(appDataCfg, false);
                        }
                    }
                }
                catch { }
            }

            if (scheduleSelfDelete)
            {
                ScheduleSelfCleanup(selfExe, installDir);
            }
        }

        private static void StopProcessesInDir(string installDir)
        {
            Process[] procs = Process.GetProcessesByName("AudioSwitcher");
            foreach (Process p in procs)
            {
                try
                {
                    string path = string.Empty;
                    try { path = p.MainModule != null ? p.MainModule.FileName : string.Empty; } catch { }
                    if (string.IsNullOrEmpty(path) || path.StartsWith(installDir, StringComparison.OrdinalIgnoreCase))
                    {
                        p.Kill();
                        p.WaitForExit(3000);
                    }
                }
                catch { }
                finally { p.Dispose(); }
            }
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch { }
        }

        private static void ScheduleSelfCleanup(string selfExe, string installDir)
        {
            try
            {
                string tempDir = Path.GetTempPath();
                string cmdArgs = string.Format(
                    "/c ping -n 3 127.0.0.1 >nul & del /f /q \"{0}\" & rmdir \"{1}\" 2>nul",
                    selfExe,
                    installDir);

                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "cmd.exe";
                psi.Arguments = cmdArgs;
                psi.WorkingDirectory = tempDir;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                Process.Start(psi);
            }
            catch { }
        }
    }

    public class UninstallForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly bool _dark;
        private CheckBox _chkRemoveConfig;
        private Button _btnUninstall;
        private Button _btnCancel;
        private Label _lblStatus;

        private Color _bgColor;
        private Color _cardBg;
        private Color _cardBorder;
        private Color _inputBorder;
        private Color _textColor;
        private Color _mutedColor;
        private Color _btnBg;
        private Color _btnHover;

        public UninstallForm()
        {
            _dark = IsDarkAppsTheme();

            AutoScaleMode = AutoScaleMode.None;
            Text = "Удаление AudioSwitcher";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);

            try
            {
                using (Stream icoStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
                {
                    if (icoStream != null) Icon = new Icon(icoStream);
                }
            }
            catch { }

            if (_dark)
            {
                _bgColor = Color.FromArgb(32, 32, 32);
                _cardBg = Color.FromArgb(41, 41, 41);
                _cardBorder = Color.FromArgb(68, 68, 68);
                _inputBorder = Color.FromArgb(84, 84, 84);
                _textColor = Color.FromArgb(242, 242, 242);
                _mutedColor = Color.FromArgb(182, 182, 182);
                _btnBg = Color.FromArgb(55, 55, 55);
                _btnHover = Color.FromArgb(72, 72, 72);
            }
            else
            {
                _bgColor = Color.FromArgb(243, 243, 243);
                _cardBg = Color.FromArgb(251, 251, 251);
                _cardBorder = Color.FromArgb(215, 215, 215);
                _inputBorder = Color.FromArgb(180, 180, 180);
                _textColor = Color.FromArgb(28, 28, 28);
                _mutedColor = Color.FromArgb(96, 96, 96);
                _btnBg = Color.FromArgb(238, 238, 238);
                _btnHover = Color.FromArgb(225, 225, 225);
            }

            BackColor = _bgColor;
            ForeColor = _textColor;

            BuildUi();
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

        private static bool IsDarkAppsTheme()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false))
                {
                    if (key != null)
                    {
                        object v = key.GetValue("AppsUseLightTheme");
                        if (v is int) return ((int)v) == 0;
                    }
                }
            }
            catch { }
            return true;
        }

        private void BuildUi()
        {
            const int formW = 460;
            const int padX = 20;
            const int contentW = formW - padX * 2; // 420

            int y = 18;
            Panel header = new Panel
            {
                Location = new Point(padX, y),
                Size = new Size(contentW, 68),
                BackColor = _cardBg
            };
            header.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen p = new Pen(_cardBorder, 1f))
                {
                    e.Graphics.DrawRectangle(p, 0, 0, header.Width - 1, header.Height - 1);
                }
                if (Icon != null)
                {
                    e.Graphics.DrawIcon(Icon, new Rectangle(14, 14, 40, 40));
                }
            };

            Label lblTitle = new Label
            {
                Text = "Удалить AudioSwitcher?",
                Location = new Point(66, 12),
                Size = new Size(contentW - 80, 24),
                Font = new Font("Segoe UI", 12f, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = _textColor
            };

            Label lblPub = new Label
            {
                Text = "Переключатель аудиовыходов на панели задач Windows",
                Location = new Point(66, 38),
                Size = new Size(contentW - 80, 20),
                ForeColor = _mutedColor
            };
            header.Controls.AddRange(new Control[] { lblTitle, lblPub });
            Controls.Add(header);
            y += header.Height + 16;

            Label lblDir = new Label
            {
                Text = "Папка: " + UninstallerCore.GetInstallDir(),
                Location = new Point(padX, y),
                Size = new Size(contentW, 22),
                ForeColor = _mutedColor
            };
            Controls.Add(lblDir);
            y += 28;

            _chkRemoveConfig = new CheckBox
            {
                Text = "Удалить файл настроек (config.json)",
                Location = new Point(padX + 2, y),
                AutoSize = true,
                Checked = true,
                ForeColor = _textColor
            };
            Controls.Add(_chkRemoveConfig);
            y += 32;

            _lblStatus = new Label
            {
                Text = "Ярлыки, автозапуск и запись в «Установленных приложениях» будут удалены.",
                Location = new Point(padX, y),
                Size = new Size(contentW, 36),
                ForeColor = _mutedColor
            };
            Controls.Add(_lblStatus);
            y += 44;

            _btnCancel = CreateButton("Отмена", new Point(padX + contentW - 104, y), new Size(104, 34), false);
            _btnCancel.Click += (s, e) => Close();

            _btnUninstall = CreateButton("Удалить", new Point(padX + contentW - 104 - 10 - 124, y), new Size(124, 34), true);
            _btnUninstall.Click += OnUninstallClick;

            Controls.AddRange(new Control[] { _btnUninstall, _btnCancel });
            ClientSize = new Size(formW, y + 34 + 18);
        }

        private Button CreateButton(string text, Point loc, Size size, bool danger)
        {
            Button btn = new Button
            {
                Text = text,
                Location = loc,
                Size = size,
                FlatStyle = FlatStyle.Flat,
                BackColor = danger ? Color.FromArgb(196, 43, 28) : _btnBg,
                ForeColor = danger ? Color.White : _textColor,
                UseVisualStyleBackColor = false
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = danger ? Color.FromArgb(220, 62, 46) : _inputBorder;
            btn.FlatAppearance.MouseOverBackColor = danger ? Color.FromArgb(216, 54, 38) : _btnHover;
            return btn;
        }

        private void OnUninstallClick(object sender, EventArgs e)
        {
            _btnUninstall.Enabled = false;
            _btnCancel.Enabled = false;
            _lblStatus.Text = "Удаление файлов и записей реестра...";
            Application.DoEvents();

            try
            {
                UninstallerCore.Uninstall(_chkRemoveConfig.Checked, true);
                MessageBox.Show(this, "AudioSwitcher успешно удалён.", "Удаление завершено", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            catch (Exception ex)
            {
                _btnUninstall.Enabled = true;
                _btnCancel.Enabled = true;
                MessageBox.Show(this, "Ошибка при удалении:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
