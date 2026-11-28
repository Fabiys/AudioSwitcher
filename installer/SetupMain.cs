using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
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
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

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
                    InstallerCore.Install(dir, true, false, true, false, null);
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
        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        public const string PublisherName = "Menshikov A.";
        public const string AppName = "AudioSwitcher";
        public const string AppVersion = "1.2.0";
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
            bool launchAfter,
            Action<int, string> onProgress)
        {
            if (string.IsNullOrWhiteSpace(installDir))
            {
                throw new ArgumentException("Укажите папку установки.");
            }

            Report(onProgress, 12, "Подготовка папки и остановка активной копии...");
            installDir = Path.GetFullPath(installDir.Trim());
            Directory.CreateDirectory(installDir);
            StopRunningApp();

            Report(onProgress, 38, "Распаковка AudioSwitcher " + AppVersion + " и деинсталлятора...");
            string exeTarget = Path.Combine(installDir, "AudioSwitcher.exe");
            string uninstTarget = Path.Combine(installDir, "Uninstall.exe");
            ExtractResource("AudioSwitcher.exe", exeTarget);
            ExtractResource("Uninstall.exe", uninstTarget);

            Report(onProgress, 64, "Создание ярлыков и настройка автозапуска...");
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

            Report(onProgress, 86, "Регистрация приложения в Windows...");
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
            try { SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero); } catch { }

            Report(onProgress, 100, "Установка AudioSwitcher " + AppVersion + " завершена!");
            if (launchAfter)
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = exeTarget;
                psi.WorkingDirectory = installDir;
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
        }

        private static void Report(Action<int, string> cb, int pct, string msg)
        {
            if (cb != null) cb(pct, msg);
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
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly bool _dark;
        private FluentTextBox _txtPath;
        private FluentButton _btnBrowse;
        private FluentSwitch _tglStartMenu;
        private FluentSwitch _tglDesktop;
        private FluentSwitch _tglAutoStart;
        private FluentSwitch _tglLaunch;
        private FluentProgressBar _progress;
        private FluentButton _btnInstall;
        private FluentButton _btnCancel;
        private Label _lblStatus;
        private Image _logoImg;

        private Color _bgColor;
        private Color _cardBg;
        private Color _cardBorder;
        private Color _dividerColor;
        private Color _inputBg;
        private Color _inputBorder;
        private Color _textColor;
        private Color _mutedColor;
        private Color _accentColor;
        private Color _btnBg;
        private Color _btnHover;
        private bool _finished;

        public SetupForm(string initialDir)
        {
            _dark = IsDarkAppsTheme();

            AutoScaleMode = AutoScaleMode.None;
            Text = "Установка AudioSwitcher " + InstallerCore.AppVersion;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = true;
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

            try
            {
                Stream pngStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("app_icon.png");
                if (pngStream != null)
                {
                    using (pngStream)
                    {
                        _logoImg = Image.FromStream(pngStream);
                    }
                }
            }
            catch { }

            if (_dark)
            {
                _bgColor = Color.FromArgb(28, 28, 31);
                _cardBg = Color.FromArgb(40, 40, 44);
                _cardBorder = Color.FromArgb(58, 58, 64);
                _dividerColor = Color.FromArgb(52, 52, 58);
                _inputBg = Color.FromArgb(50, 50, 55);
                _inputBorder = Color.FromArgb(72, 72, 80);
                _textColor = Color.FromArgb(244, 244, 248);
                _mutedColor = Color.FromArgb(168, 170, 178);
                _accentColor = Color.FromArgb(96, 205, 255);
                _btnBg = Color.FromArgb(50, 50, 55);
                _btnHover = Color.FromArgb(62, 62, 68);
            }
            else
            {
                _bgColor = Color.FromArgb(243, 244, 247);
                _cardBg = Color.FromArgb(255, 255, 255);
                _cardBorder = Color.FromArgb(222, 224, 230);
                _dividerColor = Color.FromArgb(234, 236, 240);
                _inputBg = Color.FromArgb(250, 250, 252);
                _inputBorder = Color.FromArgb(204, 206, 214);
                _textColor = Color.FromArgb(24, 24, 28);
                _mutedColor = Color.FromArgb(96, 98, 108);
                _accentColor = Color.FromArgb(0, 120, 212);
                _btnBg = Color.FromArgb(250, 250, 252);
                _btnHover = Color.FromArgb(236, 238, 242);
            }

            BackColor = _bgColor;
            ForeColor = _textColor;

            BuildUi(string.IsNullOrWhiteSpace(initialDir) ? InstallerCore.GetDefaultInstallDir() : initialDir);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _logoImg != null)
            {
                _logoImg.Dispose();
                _logoImg = null;
            }
            base.Dispose(disposing);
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
            const int formW = 528;
            const int padX = 20;
            const int contentW = formW - padX * 2; // 488

            int y = 16;

            // Header card with adapted 48x48 app logo & v1.2.0 pill
            RoundedCard header = new RoundedCard(_cardBg, _cardBorder, 10f)
            {
                Location = new Point(padX, y),
                Size = new Size(contentW, 74)
            };
            header.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

                if (_logoImg != null)
                {
                    g.DrawImage(_logoImg, new RectangleF(14f, 13f, 48f, 48f));
                }
                else if (Icon != null)
                {
                    g.DrawIcon(Icon, new Rectangle(14, 13, 48, 48));
                }

                using (Font fTitle = new Font("Segoe UI", 16f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fVer = new Font("Segoe UI", 11f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fSub = new Font("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Brush bFg = new SolidBrush(_textColor))
                using (Brush bMuted = new SolidBrush(_mutedColor))
                {
                    string title = InstallerCore.AppName;
                    g.DrawString(title, fTitle, bFg, 74f, 15f);
                    float titleW = g.MeasureString(title, fTitle).Width;

                    string verText = "v" + InstallerCore.AppVersion;
                    float badgeX = 74f + titleW + 8f;
                    RectangleF pillRect = new RectangleF(badgeX, 17f, 52f, 19f);
                    Color pillBg = _dark ? Color.FromArgb(42, 74, 98) : Color.FromArgb(224, 240, 255);
                    Color pillBorder = _dark ? Color.FromArgb(72, 134, 178) : Color.FromArgb(148, 196, 238);
                    using (GraphicsPath gp = CreateRoundedRect(pillRect, 9.5f))
                    using (Brush pb = new SolidBrush(pillBg))
                    using (Pen pp = new Pen(pillBorder, 1f))
                    using (Brush tb = new SolidBrush(_accentColor))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.FillPath(pb, gp);
                        g.DrawPath(pp, gp);
                        g.DrawString(verText, fVer, tb, pillRect, sf);
                    }

                    g.DrawString("Удобный переключатель аудиовыходов на панели задач", fSub, bMuted, 74f, 40f);
                }
            };
            Controls.Add(header);
            y += header.Height + 12;

            // Card 1: Installation path
            RoundedCard dirCard = new RoundedCard(_cardBg, _cardBorder, 9f)
            {
                Location = new Point(padX, y),
                Size = new Size(contentW, 88)
            };

            Label lblDirHdr = new Label
            {
                Text = "ПАПКА УСТАНОВКИ",
                Location = new Point(14, 10),
                Size = new Size(260, 15),
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = _mutedColor,
                BackColor = Color.Transparent
            };

            _txtPath = new FluentTextBox(_inputBg, _inputBorder, _accentColor, _textColor)
            {
                Location = new Point(14, 30),
                Size = new Size(contentW - 28 - 102, 29),
                TextValue = defaultPath
            };

            _btnBrowse = new FluentButton("Обзор...", _btnBg, _btnHover, _inputBorder, _textColor, 6f)
            {
                Location = new Point(contentW - 14 - 94, 30),
                Size = new Size(94, 29)
            };
            _btnBrowse.Click += OnBrowseClick;

            Label lblHint = new Label
            {
                Text = "Без прав администратора • Существующий config.json сохранится",
                Location = new Point(14, 64),
                Size = new Size(contentW - 28, 16),
                Font = new Font("Segoe UI", 8.0f, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = _mutedColor,
                BackColor = Color.Transparent
            };
            dirCard.Controls.AddRange(new Control[] { lblDirHdr, _txtPath, _btnBrowse, lblHint });
            Controls.Add(dirCard);
            y += dirCard.Height + 10;

            // Card 2: Options card
            const int rowH = 39;
            RoundedCard optCard = new RoundedCard(_cardBg, _cardBorder, 9f)
            {
                Location = new Point(padX, y),
                Size = new Size(contentW, rowH * 4 + 3)
            };

            int sy = 0;
            _tglStartMenu = AddOptionRow(optCard, "Ярлыки в меню «Пуск»", "Для быстрого запуска и удаления программы", contentW, sy, rowH, true);
            sy += rowH;
            optCard.AddDivider(sy, 14, contentW - 28, _dividerColor);
            sy += 1;

            _tglDesktop = AddOptionRow(optCard, "Ярлык на Рабочем столе", "Дополнительный значок на экране", contentW, sy, rowH, false);
            sy += rowH;
            optCard.AddDivider(sy, 14, contentW - 28, _dividerColor);
            sy += 1;

            _tglAutoStart = AddOptionRow(optCard, "Запускать вместе с Windows", "Автоматический старт при входе в систему", contentW, sy, rowH, true);
            sy += rowH;
            optCard.AddDivider(sy, 14, contentW - 28, _dividerColor);
            sy += 1;

            _tglLaunch = AddOptionRow(optCard, "Запустить после установки", "Сразу открыть виджет на панели задач", contentW, sy, rowH, true);

            Controls.Add(optCard);
            y += optCard.Height + 12;

            // Progress & status block
            _progress = new FluentProgressBar(_dark, _accentColor)
            {
                Location = new Point(padX, y),
                Size = new Size(contentW, 6),
                Value = 0
            };
            Controls.Add(_progress);
            y += 12;

            _lblStatus = new Label
            {
                Text = "Готово к установке • Будет зарегистрировано в «Установленных приложениях».",
                Location = new Point(padX, y),
                Size = new Size(contentW, 20),
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = _mutedColor,
                BackColor = Color.Transparent
            };
            Controls.Add(_lblStatus);
            y += 28;

            // Bottom buttons
            _btnCancel = new FluentButton("Отмена", _btnBg, _btnHover, _inputBorder, _textColor, 7f)
            {
                Location = new Point(padX + contentW - 102, y),
                Size = new Size(102, 35)
            };
            _btnCancel.Click += (s, e) => Close();

            _btnInstall = new FluentButton(
                "Установить",
                Color.FromArgb(0, 120, 212),
                Color.FromArgb(24, 134, 224),
                Color.FromArgb(40, 148, 232),
                Color.White,
                7f)
            {
                Location = new Point(padX + contentW - 102 - 10 - 138, y),
                Size = new Size(138, 35)
            };
            _btnInstall.Click += OnInstallClick;

            Controls.AddRange(new Control[] { _btnInstall, _btnCancel });
            ClientSize = new Size(formW, y + 35 + 18);
            Shown += (s, e) =>
            {
                _txtPath.InnerTextBox.SelectionLength = 0;
                _btnInstall.Focus();
            };
        }

        private FluentSwitch AddOptionRow(RoundedCard host, string title, string sub, int cardW, int y, int h, bool initChecked)
        {
            Label l1 = new Label
            {
                Text = title,
                Location = new Point(14, y + 4),
                Size = new Size(cardW - 80, 17),
                Font = new Font("Segoe UI", 9.3f, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = _textColor,
                BackColor = Color.Transparent
            };
            Label l2 = new Label
            {
                Text = sub,
                Location = new Point(14, y + 20),
                Size = new Size(cardW - 80, 15),
                Font = new Font("Segoe UI", 8.0f, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = _mutedColor,
                BackColor = Color.Transparent
            };
            FluentSwitch sw = new FluentSwitch(_dark, _accentColor)
            {
                Location = new Point(cardW - 14 - 38, y + (h - 20) / 2),
                Size = new Size(38, 20),
                Checked = initChecked
            };
            host.Controls.AddRange(new Control[] { l1, l2, sw });
            return sw;
        }

        private void OnBrowseClick(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Выберите папку для установки AudioSwitcher";
                fbd.SelectedPath = _txtPath.TextValue;
                if (fbd.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                {
                    string selected = fbd.SelectedPath;
                    if (!selected.EndsWith(InstallerCore.AppName, StringComparison.OrdinalIgnoreCase))
                    {
                        selected = Path.Combine(selected, InstallerCore.AppName);
                    }
                    _txtPath.TextValue = selected;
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
            _btnBrowse.Enabled = false;
            _txtPath.Enabled = false;
            _tglStartMenu.Enabled = false;
            _tglDesktop.Enabled = false;
            _tglAutoStart.Enabled = false;
            _tglLaunch.Enabled = false;

            try
            {
                InstallerCore.Install(
                    _txtPath.TextValue,
                    _tglStartMenu.Checked,
                    _tglDesktop.Checked,
                    _tglAutoStart.Checked,
                    _tglLaunch.Checked,
                    (pct, msg) =>
                    {
                        _progress.Value = pct;
                        _lblStatus.Text = msg;
                        Application.DoEvents();
                    });

                _finished = true;
                _progress.IsSuccess = true;
                _progress.Value = 100;
                _lblStatus.ForeColor = _dark ? Color.FromArgb(108, 224, 134) : Color.FromArgb(16, 124, 16);
                _btnCancel.Visible = false;
                _btnInstall.Location = new Point(_btnCancel.Right - 138, _btnCancel.Top);
                _btnInstall.Text = "Готово";
                _btnInstall.Enabled = true;
            }
            catch (Exception ex)
            {
                _btnInstall.Enabled = true;
                _btnCancel.Enabled = true;
                _btnBrowse.Enabled = true;
                _txtPath.Enabled = true;
                _tglStartMenu.Enabled = true;
                _tglDesktop.Enabled = true;
                _tglAutoStart.Enabled = true;
                _tglLaunch.Enabled = true;
                _lblStatus.ForeColor = Color.FromArgb(240, 98, 98);
                _lblStatus.Text = "Ошибка: " + ex.Message;
            }
        }

        public static GraphicsPath CreateRoundedRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2f;
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            if (d < 0.5f) d = 0.5f;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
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
            using (GraphicsPath gp = SetupForm.CreateRoundedRect(rect, _radius))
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
                    foreach (int[] d in _dividers) g.DrawLine(dp, d[0], d[1], d[0] + d[2], d[1]);
                }
            }
            base.OnPaint(e);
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

        public FluentTextBox(Color fill, Color border, Color accent, Color fg)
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
                Font = new Font("Segoe UI", 9.3f, FontStyle.Regular, GraphicsUnit.Point),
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

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            InnerTextBox.Enabled = Enabled;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (Enabled) InnerTextBox.Focus(); }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color parentBg = Parent != null ? Parent.BackColor : _fill;
            e.Graphics.Clear(parentBg);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath gp = SetupForm.CreateRoundedRect(rect, 6f))
            using (Brush fb = new SolidBrush(_fill))
            using (Pen bp = new Pen(_focused && Enabled ? _accent : _border, _focused && Enabled ? 1.4f : 1f))
            {
                e.Graphics.FillPath(fb, gp);
                e.Graphics.DrawPath(bp, gp);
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

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); if (Enabled) { _hovered = true; Invalidate(); } }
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
            Color fg = Enabled ? _fg : Color.FromArgb(110, _fg.R, _fg.G, _fg.B);
            Color bd = Enabled ? _border : Color.FromArgb(90, _border.R, _border.G, _border.B);

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath gp = SetupForm.CreateRoundedRect(rect, _radius))
            using (Brush fb = new SolidBrush(bg))
            using (Pen bp = new Pen(bd, 1f))
            {
                g.FillPath(fb, gp);
                g.DrawPath(bp, gp);
            }

            using (Font font = new Font("Segoe UI", 12.6f, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Brush tb = new SolidBrush(fg))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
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

        public bool Checked
        {
            get { return _checked; }
            set { if (_checked != value) { _checked = value; Invalidate(); } }
        }

        public FluentSwitch(bool dark, Color accent)
        {
            _dark = dark;
            _accent = accent;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Cursor = Enabled ? Cursors.Hand : Cursors.Default; if (!Enabled) _hovered = false; Invalidate(); }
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
            using (GraphicsPath gp = SetupForm.CreateRoundedRect(track, h / 2f))
            {
                if (_checked)
                {
                    Color fill = Enabled ? (_hovered ? ControlPaint.Light(_accent, 0.1f) : _accent) : (_dark ? Color.FromArgb(62, 86, 98) : Color.FromArgb(165, 200, 224));
                    using (Brush fb = new SolidBrush(fill)) g.FillPath(fb, gp);
                }
                else
                {
                    Color offFill = Enabled
                        ? (_dark ? (_hovered ? Color.FromArgb(66, 66, 74) : Color.FromArgb(54, 54, 60)) : (_hovered ? Color.FromArgb(220, 222, 228) : Color.FromArgb(232, 234, 238)))
                        : (_dark ? Color.FromArgb(44, 44, 48) : Color.FromArgb(238, 240, 244));
                    Color offBorder = Enabled ? (_dark ? Color.FromArgb(132, 134, 144) : Color.FromArgb(136, 138, 148)) : (_dark ? Color.FromArgb(74, 76, 82) : Color.FromArgb(196, 198, 204));
                    using (Brush fb = new SolidBrush(offFill))
                    using (Pen bp = new Pen(offBorder, 1.2f)) { g.FillPath(fb, gp); g.DrawPath(bp, gp); }
                }
            }
            float knob = h - 6f;
            float pad = 3f;
            float kx = _checked ? (1f + w - pad - knob) : (1f + pad);
            float ky = 1f + (h - knob) / 2f;
            Color knobColor = Enabled
                ? (_checked ? (_dark ? Color.FromArgb(18, 22, 26) : Color.White) : (_dark ? Color.FromArgb(212, 214, 222) : Color.FromArgb(95, 98, 106)))
                : (_dark ? Color.FromArgb(130, 132, 138) : Color.FromArgb(175, 178, 184));
            using (Brush kb = new SolidBrush(knobColor)) g.FillEllipse(kb, kx, ky, knob, knob);
        }
    }

    internal class FluentProgressBar : Control
    {
        private readonly bool _dark;
        private readonly Color _accent;
        private int _value;
        public bool IsSuccess;

        public int Value
        {
            get { return _value; }
            set
            {
                int v = value < 0 ? 0 : (value > 100 ? 100 : value);
                if (_value != v) { _value = v; Invalidate(); }
            }
        }

        public FluentProgressBar(bool dark, Color accent)
        {
            _dark = dark;
            _accent = accent;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0f, 0f, Width - 1f, Height - 1f);
            Color trackCol = _dark ? Color.FromArgb(52, 54, 60) : Color.FromArgb(220, 222, 228);
            using (GraphicsPath gp = SetupForm.CreateRoundedRect(rect, (Height - 1f) / 2f))
            using (Brush tb = new SolidBrush(trackCol))
            {
                g.FillPath(tb, gp);
            }
            if (_value > 0)
            {
                float fillW = Math.Max(Height - 1f, (Width - 1f) * (_value / 100f));
                Color fillCol = IsSuccess
                    ? (_dark ? Color.FromArgb(88, 214, 122) : Color.FromArgb(16, 124, 16))
                    : _accent;
                using (GraphicsPath gp = SetupForm.CreateRoundedRect(new RectangleF(0f, 0f, fillW, Height - 1f), (Height - 1f) / 2f))
                using (Brush fb = new SolidBrush(fillCol))
                {
                    g.FillPath(fb, gp);
                }
            }
        }
    }
}
