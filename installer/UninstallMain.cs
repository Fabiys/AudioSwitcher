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

[assembly: AssemblyTitle("AudioSwitcher Uninstaller")]
[assembly: AssemblyDescription("Деинсталлятор AudioSwitcher")]
[assembly: AssemblyCompany("Menshikov A.")]
[assembly: AssemblyProduct("AudioSwitcher")]
[assembly: AssemblyCopyright("Copyright © Menshikov A. 2026")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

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
                    UninstallerCore.Uninstall(true, true, null);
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
        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        public const string PublisherName = "Menshikov A.";
        public const string AppName = "AudioSwitcher";
        public const string DefaultVersion = "1.2.0";
        private const string UninstallRegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\AudioSwitcher";
        private const string RunRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string NotifySettingsPath = @"Control Panel\NotifyIconSettings";

        public static string GetInstallDir()
        {
            string exePath = Assembly.GetExecutingAssembly().Location;
            return Path.GetDirectoryName(exePath);
        }

        public static string GetInstalledVersion()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(UninstallRegKey, false))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("DisplayVersion");
                        if (v != null && !string.IsNullOrWhiteSpace(v.ToString()))
                        {
                            return v.ToString().Trim();
                        }
                    }
                }
            }
            catch { }
            return DefaultVersion;
        }

        public static void Uninstall(bool removeConfig, bool scheduleSelfDelete, Action<int, string> onProgress)
        {
            string installDir = GetInstallDir();
            string appExe = Path.Combine(installDir, "AudioSwitcher.exe");
            string selfExe = Assembly.GetExecutingAssembly().Location;

            Report(onProgress, 15, "Остановка AudioSwitcher...");
            StopProcessesInDir(installDir);

            Report(onProgress, 35, "Удаление автозапуска и параметров трея...");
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

            Report(onProgress, 60, "Удаление ярлыков и записи в Windows...");
            try { Registry.CurrentUser.DeleteSubKeyTree(UninstallRegKey, false); } catch { }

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

            try
            {
                string desktopLnk = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    AppName + ".lnk");
                TryDeleteFile(desktopLnk);
            }
            catch { }

            Report(onProgress, 85, "Удаление файлов программы...");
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

            try { SHChangeNotify(0x08000000, 0x0000, IntPtr.Zero, IntPtr.Zero); } catch { }
            Report(onProgress, 100, "AudioSwitcher успешно удалён!");

            if (scheduleSelfDelete)
            {
                ScheduleSelfCleanup(selfExe, installDir);
            }
        }

        private static void Report(Action<int, string> cb, int pct, string msg)
        {
            if (cb != null) cb(pct, msg);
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

        public static void ScheduleSelfCleanup(string selfExe, string installDir)
        {
            try
            {
                string tempDir = Path.GetTempPath();
                string cmdArgs = string.Format(
                    "/c ping -n 2 127.0.0.1 >nul & del /f /q \"{0}\" & ping -n 2 127.0.0.1 >nul & if exist \"{0}\" del /f /q \"{0}\" & rmdir \"{1}\" 2>nul",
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
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private readonly bool _dark;
        private readonly string _version;
        private FluentSwitch _tglRemoveConfig;
        private FluentProgressBar _progress;
        private FluentButton _btnUninstall;
        private FluentButton _btnCancel;
        private Label _lblStatus;
        private Image _logoImg;

        private Color _bgColor;
        private Color _cardBg;
        private Color _cardBorder;
        private Color _inputBorder;
        private Color _textColor;
        private Color _mutedColor;
        private Color _accentColor;
        private Color _btnBg;
        private Color _btnHover;
        private bool _finished;

        public UninstallForm()
        {
            _dark = IsDarkAppsTheme();
            _version = UninstallerCore.GetInstalledVersion();

            AutoScaleMode = AutoScaleMode.None;
            Text = "Удаление AudioSwitcher " + _version;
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
                _inputBorder = Color.FromArgb(204, 206, 214);
                _textColor = Color.FromArgb(24, 24, 28);
                _mutedColor = Color.FromArgb(96, 98, 108);
                _accentColor = Color.FromArgb(0, 120, 212);
                _btnBg = Color.FromArgb(250, 250, 252);
                _btnHover = Color.FromArgb(236, 238, 242);
            }

            BackColor = _bgColor;
            ForeColor = _textColor;

            BuildUi();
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

        private void BuildUi()
        {
            const int formW = 492;
            const int padX = 20;
            const int contentW = formW - padX * 2; // 452

            int y = 16;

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

                using (Font fTitle = new Font("Segoe UI", 15.5f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fVer = new Font("Segoe UI", 11f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (Font fSub = new Font("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (Brush bFg = new SolidBrush(_textColor))
                using (Brush bMuted = new SolidBrush(_mutedColor))
                {
                    string title = "Удалить AudioSwitcher?";
                    g.DrawString(title, fTitle, bFg, 74f, 15f);
                    float titleW = g.MeasureString(title, fTitle).Width;

                    string verText = "v" + _version;
                    RectangleF pillRect = new RectangleF(74f + titleW + 8f, 17f, 52f, 19f);
                    Color pillBg = _dark ? Color.FromArgb(72, 42, 44) : Color.FromArgb(254, 232, 232);
                    Color pillBorder = _dark ? Color.FromArgb(148, 66, 68) : Color.FromArgb(236, 168, 168);
                    Color pillFg = _dark ? Color.FromArgb(255, 142, 142) : Color.FromArgb(196, 43, 28);
                    using (GraphicsPath gp = CreateRoundedRect(pillRect, 9.5f))
                    using (Brush pb = new SolidBrush(pillBg))
                    using (Pen pp = new Pen(pillBorder, 1f))
                    using (Brush tb = new SolidBrush(pillFg))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.FillPath(pb, gp);
                        g.DrawPath(pp, gp);
                        g.DrawString(verText, fVer, tb, pillRect, sf);
                    }

                    g.DrawString("Переключатель аудиовыходов на панели задач Windows", fSub, bMuted, 74f, 40f);
                }
            };
            Controls.Add(header);
            y += header.Height + 12;

            // Info card
            RoundedCard infoCard = new RoundedCard(_cardBg, _cardBorder, 9f)
            {
                Location = new Point(padX, y),
                Size = new Size(contentW, 74)
            };

            Label lblDirHdr = new Label
            {
                Text = "РАСПОЛОЖЕНИЕ ПРОГРАММЫ",
                Location = new Point(14, 10),
                Size = new Size(contentW - 28, 15),
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = _mutedColor,
                BackColor = Color.Transparent
            };
            Label lblDir = new Label
            {
                Text = UninstallerCore.GetInstallDir(),
                Location = new Point(14, 28),
                Size = new Size(contentW - 28, 18),
                Font = new Font("Segoe UI", 9.0f, FontStyle.Regular, GraphicsUnit.Point),
                AutoEllipsis = true,
                ForeColor = _textColor,
                BackColor = Color.Transparent
            };
            Label lblScope = new Label
            {
                Text = "Будут удалены исполняемые файлы, ярлыки, автозапуск и запись в Windows.",
                Location = new Point(14, 49),
                Size = new Size(contentW - 28, 16),
                Font = new Font("Segoe UI", 8.0f, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = _mutedColor,
                BackColor = Color.Transparent
            };
            infoCard.Controls.AddRange(new Control[] { lblDirHdr, lblDir, lblScope });
            Controls.Add(infoCard);
            y += infoCard.Height + 10;

            // Option card
            RoundedCard optCard = new RoundedCard(_cardBg, _cardBorder, 9f)
            {
                Location = new Point(padX, y),
                Size = new Size(contentW, 46)
            };
            Label l1 = new Label
            {
                Text = "Удалить сохранённые настройки (config.json)",
                Location = new Point(14, 6),
                Size = new Size(contentW - 80, 17),
                Font = new Font("Segoe UI", 9.3f, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = _textColor,
                BackColor = Color.Transparent
            };
            Label l2 = new Label
            {
                Text = "Очистить выбранные аудиоустройства, иконки и параметры виджета",
                Location = new Point(14, 23),
                Size = new Size(contentW - 80, 15),
                Font = new Font("Segoe UI", 8.0f, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = _mutedColor,
                BackColor = Color.Transparent
            };
            _tglRemoveConfig = new FluentSwitch(_dark, Color.FromArgb(216, 74, 62))
            {
                Location = new Point(contentW - 14 - 38, 13),
                Size = new Size(38, 20),
                Checked = true
            };
            optCard.Controls.AddRange(new Control[] { l1, l2, _tglRemoveConfig });
            Controls.Add(optCard);
            y += optCard.Height + 12;

            // Progress + status
            _progress = new FluentProgressBar(_dark, Color.FromArgb(216, 74, 62))
            {
                Location = new Point(padX, y),
                Size = new Size(contentW, 6),
                Value = 0
            };
            Controls.Add(_progress);
            y += 12;

            _lblStatus = new Label
            {
                Text = "Нажмите «Удалить» для полного удаления AudioSwitcher.",
                Location = new Point(padX, y),
                Size = new Size(contentW, 20),
                Font = new Font("Segoe UI", 8.8f, FontStyle.Regular, GraphicsUnit.Point),
                ForeColor = _mutedColor,
                BackColor = Color.Transparent
            };
            Controls.Add(_lblStatus);
            y += 28;

            _btnCancel = new FluentButton("Отмена", _btnBg, _btnHover, _inputBorder, _textColor, 7f)
            {
                Location = new Point(padX + contentW - 102, y),
                Size = new Size(102, 35)
            };
            _btnCancel.Click += (s, e) => Close();

            _btnUninstall = new FluentButton(
                "Удалить",
                Color.FromArgb(196, 43, 28),
                Color.FromArgb(216, 54, 38),
                Color.FromArgb(224, 72, 56),
                Color.White,
                7f)
            {
                Location = new Point(padX + contentW - 102 - 10 - 132, y),
                Size = new Size(132, 35)
            };
            _btnUninstall.Click += OnUninstallClick;

            Controls.AddRange(new Control[] { _btnUninstall, _btnCancel });
            ClientSize = new Size(formW, y + 35 + 18);
        }

        private void OnUninstallClick(object sender, EventArgs e)
        {
            if (_finished)
            {
                Close();
                return;
            }

            _btnUninstall.Enabled = false;
            _btnCancel.Enabled = false;
            _tglRemoveConfig.Enabled = false;

            try
            {
                UninstallerCore.Uninstall(_tglRemoveConfig.Checked, false, (pct, msg) =>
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
                _btnUninstall.Location = new Point(_btnCancel.Right - 132, _btnCancel.Top);
                _btnUninstall.UseNeutralDoneStyle();
                _btnUninstall.Text = "Закрыть";
                _btnUninstall.Enabled = true;
            }
            catch (Exception ex)
            {
                _btnUninstall.Enabled = true;
                _btnCancel.Enabled = true;
                _tglRemoveConfig.Enabled = true;
                _lblStatus.ForeColor = Color.FromArgb(240, 98, 98);
                _lblStatus.Text = "Ошибка: " + ex.Message;
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_finished)
            {
                UninstallerCore.ScheduleSelfCleanup(
                    Assembly.GetExecutingAssembly().Location,
                    UninstallerCore.GetInstallDir());
            }
            base.OnFormClosed(e);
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

        public RoundedCard(Color fill, Color border, float radius)
        {
            _fill = fill;
            _border = border;
            _radius = radius;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = fill;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color parentBg = Parent != null ? Parent.BackColor : _fill;
            e.Graphics.Clear(parentBg);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath gp = UninstallForm.CreateRoundedRect(rect, _radius))
            using (Brush fb = new SolidBrush(_fill))
            using (Pen bp = new Pen(_border, 1f))
            {
                e.Graphics.FillPath(fb, gp);
                e.Graphics.DrawPath(bp, gp);
            }
            base.OnPaint(e);
        }
    }

    internal class FluentButton : Control
    {
        private Color _fill;
        private Color _hoverFill;
        private Color _border;
        private Color _fg;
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

        public void UseNeutralDoneStyle()
        {
            _fill = Color.FromArgb(0, 120, 212);
            _hoverFill = Color.FromArgb(24, 134, 224);
            _border = Color.FromArgb(40, 148, 232);
            _fg = Color.White;
            Invalidate();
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
            using (GraphicsPath gp = UninstallForm.CreateRoundedRect(rect, _radius))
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
            using (GraphicsPath gp = UninstallForm.CreateRoundedRect(track, h / 2f))
            {
                if (_checked)
                {
                    Color fill = Enabled ? (_hovered ? ControlPaint.Light(_accent, 0.1f) : _accent) : (_dark ? Color.FromArgb(92, 62, 62) : Color.FromArgb(224, 168, 165));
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
                ? (_checked ? Color.White : (_dark ? Color.FromArgb(212, 214, 222) : Color.FromArgb(95, 98, 106)))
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
            using (GraphicsPath gp = UninstallForm.CreateRoundedRect(rect, (Height - 1f) / 2f))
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
                using (GraphicsPath gp = UninstallForm.CreateRoundedRect(new RectangleF(0f, 0f, fillW, Height - 1f), (Height - 1f) / 2f))
                using (Brush fb = new SolidBrush(fillCol))
                {
                    g.FillPath(fb, gp);
                }
            }
        }
    }
}
