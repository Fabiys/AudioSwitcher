using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace AudioSwitcher
{
    public static class IconRenderer
    {
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        public static GraphicsPath CreateRoundedRect(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2f;
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void DrawDeviceGlyph(Graphics g, DeviceIconKind kind, RectangleF box, Color strokeColor, Color accentColor)
        {
            float cx = box.X + box.Width / 2f;
            float cy = box.Y + box.Height / 2f;
            float s = Math.Min(box.Width, box.Height);

            if (kind == DeviceIconKind.Headphones)
            {
                using (Pen arcPen = new Pen(strokeColor, Math.Max(1.8f, s * 0.125f)))
                using (Brush cupBrush = new SolidBrush(accentColor))
                using (Pen cupBorder = new Pen(strokeColor, Math.Max(1.3f, s * 0.095f)))
                {
                    arcPen.StartCap = LineCap.Round;
                    arcPen.EndCap = LineCap.Round;

                    float arcW = s * 0.78f;
                    float arcH = s * 0.80f;
                    g.DrawArc(arcPen, cx - arcW / 2f, cy - s * 0.43f, arcW, arcH, 185, 170);

                    float cupW = s * 0.25f;
                    float cupH = s * 0.45f;
                    float cupY = cy - s * 0.03f;
                    RectangleF leftCup = new RectangleF(cx - s * 0.45f, cupY, cupW, cupH);
                    RectangleF rightCup = new RectangleF(cx + s * 0.20f, cupY, cupW, cupH);

                    using (GraphicsPath lp = CreateRoundedRect(leftCup, s * 0.09f))
                    using (GraphicsPath rp = CreateRoundedRect(rightCup, s * 0.09f))
                    {
                        g.FillPath(cupBrush, lp);
                        g.DrawPath(cupBorder, lp);
                        g.FillPath(cupBrush, rp);
                        g.DrawPath(cupBorder, rp);
                    }
                }
            }
            else
            {
                using (Brush bodyBrush = new SolidBrush(strokeColor))
                using (Pen wavePen = new Pen(accentColor, Math.Max(1.8f, s * 0.12f)))
                {
                    wavePen.StartCap = LineCap.Round;
                    wavePen.EndCap = LineCap.Round;

                    PointF[] speakerPoly = new PointF[]
                    {
                        new PointF(cx - s * 0.46f, cy - s * 0.17f),
                        new PointF(cx - s * 0.24f, cy - s * 0.17f),
                        new PointF(cx - s * 0.02f, cy - s * 0.42f),
                        new PointF(cx - s * 0.02f, cy + s * 0.42f),
                        new PointF(cx - s * 0.24f, cy + s * 0.17f),
                        new PointF(cx - s * 0.46f, cy + s * 0.17f)
                    };
                    g.FillPolygon(bodyBrush, speakerPoly);

                    float w1 = s * 0.34f;
                    g.DrawArc(wavePen, cx - s * 0.12f, cy - w1 / 2f, w1, w1, -50, 100);

                    float w2 = s * 0.66f;
                    g.DrawArc(wavePen, cx - s * 0.22f, cy - w2 / 2f, w2, w2, -50, 100);
                }
            }
        }

        public static Icon CreateTrayIcon(DeviceIconKind kind, bool darkTaskbar, bool isFallbackDevice)
        {
            Size sz = System.Windows.Forms.SystemInformation.SmallIconSize;
            int w = Math.Max(16, Math.Min(64, sz.Width));
            int h = Math.Max(16, Math.Min(64, sz.Height));

            using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                    Color strokeColor = darkTaskbar ? Color.White : Color.FromArgb(24, 24, 24);
                    Color accentColor = isFallbackDevice
                        ? Color.FromArgb(255, 245, 166, 35)
                        : (kind == DeviceIconKind.Headphones
                            ? (darkTaskbar ? Color.FromArgb(255, 86, 200, 255) : Color.FromArgb(255, 0, 114, 206))
                            : (darkTaskbar ? Color.FromArgb(255, 96, 214, 108) : Color.FromArgb(255, 16, 124, 16)));

                    DrawDeviceGlyph(g, kind, new RectangleF(0f, 0f, w, h), strokeColor, accentColor);
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon tmp = Icon.FromHandle(hIcon))
                    {
                        return (Icon)tmp.Clone();
                    }
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
        }
    }
}
