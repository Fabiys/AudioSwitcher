using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("AudioSwitcher Setup")]
[assembly: AssemblyDescription("Установщик AudioSwitcher")]
[assembly: AssemblyCompany("Menshikov A.")]
[assembly: AssemblyProduct("AudioSwitcher")]
[assembly: AssemblyCopyright("Copyright © Menshikov A. 2026")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace AudioSwitcherSetup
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
            string customDir = null;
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
                    else if (a.StartsWith("/D=", StringComparison.OrdinalIgnoreCase))
                    {
                        customDir = a.Substring(3).Trim('"');
                    }
                }
            }

            if (silent)
            {
                string dir = string.IsNullOrWhiteSpace(customDir) ? InstallerCore.GetDefaultInstallDir() : customDir;
                try
                {
                    InstallerCore.Install(dir, true, false, true, false);
                    return 0;
                }
                catch
                {
                    return 1;
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm(customDir));
            return 0;
        }
    }

    public static class InstallerCore
    {
        public const string PublisherName = "Menshikov A.";
        public const string AppName = "AudioSwitcher";
        public const string AppVersion = "1.0.0";
        private const string UninstallRegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\AudioSwitcher";
        private const string RunRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string NotifySettingsPath = @"Control Panel\NotifyIconSettings";

        public static string GetDefaultInstallDir()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(UninstallRegKey, false))
                {
                    if (k != null)
                    {
                        object loc = k.GetValue("InstallLocation");
                        if (loc != null && !string.IsNullOrWhiteSpace(loc.ToString()))
                        {
                            return loc.ToString();
                        }
                    }
                }
            }
            catch { }

            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs",
                AppName);
        }

        public static void Install(
            string installDir,
            bool startMenuShortcuts,
            bool desktopShortcut,
            bool autoStart,
            bool launchAfter)
        {
            if (string.IsNullOrWhiteSpace(installDir))
            {
                throw new ArgumentException("Укажите папку установки.");
            }

            installDir = Path.GetFullPath(installDir.Trim());
            Directory.CreateDirectory(installDir);

            // Close any running AudioSwitcher processes so target EXE can be replaced cleanly
            StopRunningApp();

            string exeTarget = Path.Combine(installDir, "AudioSwitcher.exe");
            string uninstTarget = Path.Combine(installDir, "Uninstall.exe");

            ExtractResource("AudioSwitcher.exe", exeTarget);
            ExtractResource("Uninstall.exe", uninstTarget);

            if (startMenuShortcuts)
            {
                string smFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                    AppName);
                Directory.CreateDirectory(smFolder);
                CreateShortcut(
                    Path.Combine(smFolder, AppName + ".lnk"),
                    exeTarget,
                    installDir,
                    "Переключатель звука AudioSwitcher",
                    exeTarget);
                CreateShortcut(
                    Path.Combine(smFolder, "Удалить " + AppName + ".lnk"),
                    uninstTarget,
                    installDir,
                    "Удалить AudioSwitcher",
                    uninstTarget);
            }

            if (desktopShortcut)
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                CreateShortcut(
                    Path.Combine(desktop, AppName + ".lnk"),
                    exeTarget,
                    installDir,
                    "Переключатель звука AudioSwitcher",
                    exeTarget);
            }

            using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(RunRegKey, true))
            {
                if (runKey != null)
                {
                    if (autoStart)
                    {
                        runKey.SetValue(AppName, "\"" + exeTarget + "\"", RegistryValueKind.String);
                    }
                    else if (runKey.GetValue(AppName) != null)
                    {
                        runKey.DeleteValue(AppName, false);
                    }
                }
            }

            long totalBytes = new FileInfo(exeTarget).Length + new FileInfo(uninstTarget).Length;
            int sizeKb = Math.Max(64, (int)(totalBytes / 1024));

            using (RegistryKey uninstKey = Registry.CurrentUser.CreateSubKey(UninstallRegKey))
            {
                if (uninstKey != null)
                {
                    uninstKey.SetValue("DisplayName", AppName, RegistryValueKind.String);
                    uninstKey.SetValue("DisplayVersion", AppVersion, RegistryValueKind.String);
                    uninstKey.SetValue("Publisher", PublisherName, RegistryValueKind.String);
                    uninstKey.SetValue("DisplayIcon", exeTarget + ",0", RegistryValueKind.String);
                    uninstKey.SetValue("InstallLocation", installDir, RegistryValueKind.String);
                    uninstKey.SetValue("UninstallString", "\"" + uninstTarget + "\"", RegistryValueKind.String);
                    uninstKey.SetValue("QuietUninstallString", "\"" + uninstTarget + "\" /S", RegistryValueKind.String);
                    uninstKey.SetValue("EstimatedSize", sizeKb, RegistryValueKind.DWord);
                    uninstKey.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    uninstKey.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    uninstKey.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"), RegistryValueKind.String);
                }
            }

            PromoteInstalledTrayIcon(exeTarget);

            if (launchAfter)
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = exeTarget;
                psi.WorkingDirectory = installDir;
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
        }

        private static void StopRunningApp()
        {
            Process[] procs = Process.GetProcessesByName("AudioSwitcher");
            foreach (Process p in procs)
            {
                try
                {
                    p.Kill();
                    p.WaitForExit(3000);
                }
                catch { }
                finally { p.Dispose(); }
            }
        }

        private static void ExtractResource(string resourceName, string targetPath)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(resourceName))
            {
                if (s == null)
                {
                    throw new InvalidOperationException("Не найден встроенный ресурс: " + resourceName);
                }
                using (FileStream fs = File.Create(targetPath))
                {
                    s.CopyTo(fs);
                }
            }
        }

        private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string description, string iconPath)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            object shell = Activator.CreateInstance(shellType);
            try
            {
                object sc = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
                if (sc != null)
                {
                    Type scType = sc.GetType();
                    scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { targetPath });
                    scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { workingDir });
                    scType.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { description });
                    scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { iconPath + ",0" });
                    scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
                    Marshal.FinalReleaseComObject(sc);
                }
            }
            finally
            {
                Marshal.FinalReleaseComObject(shell);
            }
        }

        private static void PromoteInstalledTrayIcon(string exeTarget)
        {
            try
            {
                using (RegistryKey baseKey = Registry.CurrentUser.OpenSubKey(NotifySettingsPath, true))
                {
                    if (baseKey == null) return;
                    foreach (string subName in baseKey.GetSubKeyNames())
                    {
                        using (RegistryKey sub = baseKey.OpenSubKey(subName, true))
                        {
                            if (sub == null) continue;
                            object val = sub.GetValue("ExecutablePath");
                            if (val != null && val.ToString().IndexOf(exeTarget, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                sub.SetValue("IsPromoted", 1, RegistryValueKind.DWord);
                            }
                        }
                    }
                }
            }
            catch { }
        }
    }

    public class SetupForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly bool _dark;
        private TextBox _txtPath;
        private CheckBox _chkStartMenu;
        private CheckBox _chkDesktop;
        private CheckBox _chkAutoStart;
        private CheckBox _chkLaunch;
        private Button _btnInstall;
        private Button _btnCancel;
        private Label _lblStatus;

        private Color _bgColor;
        private Color _cardBg;
        private Color _cardBorder;
        private Color _inputBg;
        private Color _inputBorder;
        private Color _textColor;
        private Color _mutedColor;
        private Color _btnBg;
        private Color _btnHover;
        private bool _finished;

        public SetupForm(string initialDir)
        {
            _dark = IsDarkAppsTheme();

            AutoScaleMode = AutoScaleMode.None;
            Text = "Установка AudioSwitcher";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = true;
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
                _inputBg = Color.FromArgb(53, 53, 53);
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
                _inputBg = Color.White;
                _inputBorder = Color.FromArgb(180, 180, 180);
                _textColor = Color.FromArgb(28, 28, 28);
                _mutedColor = Color.FromArgb(96, 96, 96);
                _btnBg = Color.FromArgb(238, 238, 238);
                _btnHover = Color.FromArgb(225, 225, 225);
            }

            BackColor = _bgColor;
            ForeColor = _textColor;

            BuildUi(string.IsNullOrWhiteSpace(initialDir) ? InstallerCore.GetDefaultInstallDir() : initialDir);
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

        private void BuildUi(string defaultPath)
        {
            const int formW = 500;
            const int padX = 20;
            const int contentW = formW - padX * 2; // 460

            int y = 18;

            // Header banner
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
                Text = "AudioSwitcher " + InstallerCore.AppVersion,
                Location = new Point(66, 12),
                Size = new Size(contentW - 80, 24),
                Font = new Font("Segoe UI", 12f, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = _textColor
            };

            Label lblPub = new Label
            {
                Text = "Издатель: " + InstallerCore.PublisherName + "  •  Переключатель звука в трее",
                Location = new Point(66, 38),
                Size = new Size(contentW - 80, 20),
                ForeColor = _mutedColor
            };
            header.Controls.AddRange(new Control[] { lblTitle, lblPub });
            Controls.Add(header);
            y += header.Height + 18;

            // Install path section
            Label lblDir = new Label
            {
                Text = "Папка установки:",
                Location = new Point(padX, y),
                Size = new Size(contentW, 20),
                ForeColor = _textColor
            };
            Controls.Add(lblDir);
            y += 24;

            _txtPath = new TextBox
            {
                Text = defaultPath,
                Location = new Point(padX, y + 1),
                Size = new Size(contentW - 104, 25),
                BackColor = _inputBg,
                ForeColor = _textColor,
                BorderStyle = BorderStyle.FixedSingle
            };

            Button btnBrowse = CreateButton("Обзор...", new Point(padX + contentW - 96, y), new Size(96, 27), false);
            btnBrowse.Click += OnBrowseClick;
            Controls.AddRange(new Control[] { _txtPath, btnBrowse });
            y += 40;

            // Options
            _chkStartMenu = new CheckBox
            {
                Text = "Создать ярлыки в меню «Пуск»",
                Location = new Point(padX + 2, y),
                AutoSize = true,
                Checked = true,
                ForeColor = _textColor
            };
            Controls.Add(_chkStartMenu);
            y += 27;

            _chkDesktop = new CheckBox
            {
                Text = "Создать ярлык на Рабочем столе",
                Location = new Point(padX + 2, y),
                AutoSize = true,
                Checked = false,
                ForeColor = _textColor
            };
            Controls.Add(_chkDesktop);
            y += 27;

            _chkAutoStart = new CheckBox
            {
                Text = "Запускать автоматически при входе в Windows",
                Location = new Point(padX + 2, y),
                AutoSize = true,
                Checked = true,
                ForeColor = _textColor
            };
            Controls.Add(_chkAutoStart);
            y += 27;

            _chkLaunch = new CheckBox
            {
                Text = "Запустить AudioSwitcher после установки",
                Location = new Point(padX + 2, y),
                AutoSize = true,
                Checked = true,
                ForeColor = _textColor
            };
            Controls.Add(_chkLaunch);
            y += 32;

            _lblStatus = new Label
            {
                Text = "Программа будет добавлена в «Установленные приложения» Windows.",
                Location = new Point(padX, y),
                Size = new Size(contentW, 22),
                ForeColor = _mutedColor
            };
            Controls.Add(_lblStatus);
            y += 34;

            _btnCancel = CreateButton("Отмена", new Point(padX + contentW - 104, y), new Size(104, 34), false);
            _btnCancel.Click += (s, e) => Close();

            _btnInstall = CreateButton("Установить", new Point(padX + contentW - 104 - 10 - 130, y), new Size(130, 34), true);
            _btnInstall.Click += OnInstallClick;

            Controls.AddRange(new Control[] { _btnInstall, _btnCancel });
            ClientSize = new Size(formW, y + 34 + 18);
        }

        private Button CreateButton(string text, Point loc, Size size, bool accent)
        {
            Button btn = new Button
            {
                Text = text,
                Location = loc,
                Size = size,
                FlatStyle = FlatStyle.Flat,
                BackColor = accent ? Color.FromArgb(0, 120, 212) : _btnBg,
                ForeColor = accent ? Color.White : _textColor,
                UseVisualStyleBackColor = false
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = accent ? Color.FromArgb(24, 138, 226) : _inputBorder;
            btn.FlatAppearance.MouseOverBackColor = accent ? Color.FromArgb(20, 134, 224) : _btnHover;
            return btn;
        }

        private void OnBrowseClick(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Выберите папку для установки AudioSwitcher";
                fbd.SelectedPath = _txtPath.Text;
                if (fbd.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                {
                    string selected = fbd.SelectedPath;
                    if (!selected.EndsWith(InstallerCore.AppName, StringComparison.OrdinalIgnoreCase))
                    {
                        selected = Path.Combine(selected, InstallerCore.AppName);
                    }
                    _txtPath.Text = selected;
                }
            }
        }

        private void OnInstallClick(object sender, EventArgs e)
        {
            if (_finished)
            {
                Close();
                return;
            }

            _btnInstall.Enabled = false;
            _btnCancel.Enabled = false;
            _lblStatus.Text = "Выполняется установка...";
            Application.DoEvents();

            try
            {
                InstallerCore.Install(
                    _txtPath.Text,
                    _chkStartMenu.Checked,
                    _chkDesktop.Checked,
                    _chkAutoStart.Checked,
                    _chkLaunch.Checked);

                _finished = true;
                _lblStatus.ForeColor = _dark ? Color.FromArgb(108, 203, 95) : Color.FromArgb(16, 124, 16);
                _lblStatus.Text = "Установка успешно завершена!";
                _btnInstall.Text = "Готово";
                _btnInstall.Enabled = true;
                _btnCancel.Visible = false;
            }
            catch (Exception ex)
            {
                _btnInstall.Enabled = true;
                _btnCancel.Enabled = true;
                _lblStatus.ForeColor = Color.FromArgb(235, 95, 95);
                _lblStatus.Text = "Ошибка установки: " + ex.Message;
                MessageBox.Show(this, "Не удалось установить AudioSwitcher:\n" + ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
