using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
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
            if (d < 0.5f) d = 0.5f;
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

        public static Size MeasureWidgetSize(string label, bool compact, float dpiScale, int taskbarHeight)
        {
            int maxH = taskbarHeight > 0 ? Math.Max(26, taskbarHeight - (int)Math.Round(10 * dpiScale)) : (int)Math.Round(38 * dpiScale);
            int targetH = (int)Math.Round(36 * dpiScale);
            int h = Math.Min(maxH, Math.Max(28, targetH));

            if (compact || string.IsNullOrEmpty(label))
            {
                int w = Math.Max(h + (int)Math.Round(4 * dpiScale), (int)Math.Round(40 * dpiScale));
                return new Size(w, h);
            }

            int glyphSz = (int)Math.Round(22 * dpiScale);
            int padLeft = (int)Math.Round(10 * dpiScale);
            int gap = (int)Math.Round(7 * dpiScale);
            int padRight = (int)Math.Round(11 * dpiScale);

            float textW;
            using (Bitmap probe = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(probe))
            using (Font f = new Font("Segoe UI", 13.0f * dpiScale, FontStyle.Regular, GraphicsUnit.Pixel))
            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                SizeF sz = g.MeasureString(label, f, 400, sf);
                textW = sz.Width + 4f * dpiScale;
            }

            int totalW = padLeft + glyphSz + gap + (int)Math.Ceiling(textW) + padRight;
            int minW = (int)Math.Round(74 * dpiScale);
            int maxW = (int)Math.Round(190 * dpiScale);
            if (totalW < minW) totalW = minW;
            if (totalW > maxW) totalW = maxW;

            return new Size(totalW, h);
        }

        public static Bitmap RenderWidgetPill(
            int width,
            int height,
            DeviceIconKind kind,
            string label,
            bool compact,
            bool hovered,
            bool pressed,
            bool darkTaskbar,
            bool isFallbackDevice,
            float dpiScale,
            Color? opaqueColorKeyBg)
        {
            Bitmap bmp = new Bitmap(Math.Max(8, width), Math.Max(8, height), PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                if (opaqueColorKeyBg.HasValue)
                {
                    g.Clear(opaqueColorKeyBg.Value);
                }
                else
                {
                    g.Clear(Color.Transparent);
                }

                RectangleF pillRect = new RectangleF(0.75f, 0.75f, width - 1.5f, height - 1.5f);
                float radius = Math.Max(5f, 6.5f * dpiScale);

                Color accentColor = isFallbackDevice
                    ? Color.FromArgb(255, 245, 166, 35)
                    : (kind == DeviceIconKind.Headphones
                        ? (darkTaskbar ? Color.FromArgb(255, 86, 200, 255) : Color.FromArgb(255, 0, 114, 206))
                        : (darkTaskbar ? Color.FromArgb(255, 96, 214, 108) : Color.FromArgb(255, 16, 124, 16)));

                Color bgFill;
                Color borderColor;
                if (darkTaskbar)
                {
                    bgFill = pressed
                        ? Color.FromArgb(68, 255, 255, 255)
                        : (hovered ? Color.FromArgb(50, 255, 255, 255) : Color.FromArgb(32, 255, 255, 255));
                    borderColor = hovered
                        ? Color.FromArgb(120, accentColor.R, accentColor.G, accentColor.B)
                        : Color.FromArgb(52, 255, 255, 255);
                }
                else
                {
                    bgFill = pressed
                        ? Color.FromArgb(46, 0, 0, 0)
                        : (hovered ? Color.FromArgb(32, 0, 0, 0) : Color.FromArgb(22, 0, 0, 0));
                    borderColor = hovered
                        ? Color.FromArgb(140, accentColor.R, accentColor.G, accentColor.B)
                        : Color.FromArgb(58, 0, 0, 0);
                }

                if (opaqueColorKeyBg.HasValue)
                {
                    Color baseCol = darkTaskbar ? Color.FromArgb(32, 32, 32) : Color.FromArgb(240, 240, 240);
                    bgFill = BlendOver(baseCol, bgFill);
                    borderColor = BlendOver(bgFill, borderColor);
                }

                using (GraphicsPath path = CreateRoundedRect(pillRect, radius))
                using (Brush fillBrush = new SolidBrush(bgFill))
                using (Pen borderPen = new Pen(borderColor, Math.Max(1.0f, dpiScale)))
                {
                    g.FillPath(fillBrush, path);
                    g.DrawPath(borderPen, path);
                }

                Color strokeColor = darkTaskbar ? Color.White : Color.FromArgb(24, 24, 24);
                float glyphSz = Math.Min(height - 8f * dpiScale, 23f * dpiScale);
                if (glyphSz < 16f) glyphSz = 16f;

                if (compact || string.IsNullOrEmpty(label))
                {
                    RectangleF gRect = new RectangleF(
                        (width - glyphSz) / 2f,
                        (height - glyphSz) / 2f,
                        glyphSz,
                        glyphSz);
                    DrawDeviceGlyph(g, kind, gRect, strokeColor, accentColor);
                }
                else
                {
                    float padLeft = 10f * dpiScale;
                    float gap = 7f * dpiScale;
                    float padRight = 9f * dpiScale;

                    RectangleF gRect = new RectangleF(padLeft, (height - glyphSz) / 2f, glyphSz, glyphSz);
                    DrawDeviceGlyph(g, kind, gRect, strokeColor, accentColor);

                    float textX = padLeft + glyphSz + gap;
                    float textW = Math.Max(10f, width - textX - padRight);
                    RectangleF textRect = new RectangleF(textX, 0f, textW, height);

                    using (Font font = new Font("Segoe UI", 13.0f * dpiScale, FontStyle.Regular, GraphicsUnit.Pixel))
                    using (Brush textBrush = new SolidBrush(strokeColor))
                    using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
                    {
                        sf.Alignment = StringAlignment.Near;
                        sf.LineAlignment = StringAlignment.Center;
                        sf.Trimming = StringTrimming.EllipsisCharacter;
                        g.DrawString(label, font, textBrush, textRect, sf);
                    }
                }
            }
            return bmp;
        }

        private static Color BlendOver(Color back, Color front)
        {
            float a = front.A / 255f;
            int r = (int)Math.Round(back.R * (1f - a) + front.R * a);
            int gr = (int)Math.Round(back.G * (1f - a) + front.G * a);
            int b = (int)Math.Round(back.B * (1f - a) + front.B * a);
            return Color.FromArgb(255, Math.Min(255, r), Math.Min(255, gr), Math.Min(255, b));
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
