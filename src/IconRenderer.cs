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

        public static readonly DeviceIconKind[] AllIconKinds = new DeviceIconKind[]
        {
            DeviceIconKind.Headphones,
            DeviceIconKind.Speakers,
            DeviceIconKind.Tv,
            DeviceIconKind.Monitor,
            DeviceIconKind.Soundbar,
            DeviceIconKind.Headset,
            DeviceIconKind.Earbuds,
            DeviceIconKind.Bluetooth,
            DeviceIconKind.Gamepad,
            DeviceIconKind.StudioDac,
            DeviceIconKind.Laptop,
            DeviceIconKind.Optical,
            DeviceIconKind.HiFiAmp,
            DeviceIconKind.Subwoofer,
            DeviceIconKind.PortableSpeaker,
            DeviceIconKind.SmartSpeaker,
            DeviceIconKind.Projector,
            DeviceIconKind.DesktopPc,
            DeviceIconKind.Mixer,
            DeviceIconKind.Microphone,
            DeviceIconKind.Vinyl,
            DeviceIconKind.VrHeadset,
            DeviceIconKind.MusicNote,
            DeviceIconKind.Equalizer,
            DeviceIconKind.Cinema,
            DeviceIconKind.NightMoon,
            DeviceIconKind.PhoneCall,
            DeviceIconKind.HomeRoom,
            DeviceIconKind.Broadcast,
            DeviceIconKind.AudioToggle
        };

        public static string GetIconDisplayName(DeviceIconKind kind)
        {
            switch (kind)
            {
                case DeviceIconKind.Headphones: return "Наушники";
                case DeviceIconKind.Speakers: return "Колонки";
                case DeviceIconKind.Tv: return "Телевизор";
                case DeviceIconKind.Monitor: return "Монитор";
                case DeviceIconKind.Soundbar: return "Саундбар";
                case DeviceIconKind.Headset: return "Гарнитура";
                case DeviceIconKind.Earbuds: return "Вкладыши";
                case DeviceIconKind.Bluetooth: return "Bluetooth";
                case DeviceIconKind.Gamepad: return "Консоль / Пад";
                case DeviceIconKind.StudioDac: return "ЦАП / Студия";
                case DeviceIconKind.Laptop: return "Ноутбук";
                case DeviceIconKind.Optical: return "Кабель / SPDIF";
                case DeviceIconKind.HiFiAmp: return "Усилитель";
                case DeviceIconKind.Subwoofer: return "Сабвуфер";
                case DeviceIconKind.PortableSpeaker: return "Портативная";
                case DeviceIconKind.SmartSpeaker: return "Станция";
                case DeviceIconKind.Projector: return "Проектор";
                case DeviceIconKind.DesktopPc: return "ПК / Башня";
                case DeviceIconKind.Mixer: return "Микшер";
                case DeviceIconKind.Microphone: return "Микрофон";
                case DeviceIconKind.Vinyl: return "Винил";
                case DeviceIconKind.VrHeadset: return "VR-шлем";
                case DeviceIconKind.MusicNote: return "Музыка";
                case DeviceIconKind.Equalizer: return "Эквалайзер";
                case DeviceIconKind.Cinema: return "Кино / Видео";
                case DeviceIconKind.NightMoon: return "Ночь";
                case DeviceIconKind.PhoneCall: return "Телефон";
                case DeviceIconKind.HomeRoom: return "Гостиная";
                case DeviceIconKind.Broadcast: return "Стрим / Эфир";
                case DeviceIconKind.AudioToggle: return "Аудио";
                default: return "Аудио";
            }
        }

        public static string GetIconDefaultLabel(DeviceIconKind kind)
        {
            switch (kind)
            {
                case DeviceIconKind.Tv: return "ТВ";
                case DeviceIconKind.Gamepad: return "Консоль";
                case DeviceIconKind.StudioDac: return "ЦАП";
                case DeviceIconKind.Optical: return "SPDIF";
                case DeviceIconKind.PortableSpeaker: return "Портатив";
                case DeviceIconKind.DesktopPc: return "ПК";
                case DeviceIconKind.VrHeadset: return "VR";
                case DeviceIconKind.Cinema: return "Кино";
                case DeviceIconKind.Broadcast: return "Эфир";
                default: return GetIconDisplayName(kind);
            }
        }

        public static Color GetAccentColor(DeviceIconKind kind, bool darkTaskbar, bool isFallbackDevice)
        {
            if (isFallbackDevice) return Color.FromArgb(255, 245, 166, 35);

            switch (kind)
            {
                case DeviceIconKind.Headphones:
                    return darkTaskbar ? Color.FromArgb(255, 86, 200, 255) : Color.FromArgb(255, 0, 114, 206);
                case DeviceIconKind.Speakers:
                    return darkTaskbar ? Color.FromArgb(255, 96, 214, 108) : Color.FromArgb(255, 16, 124, 16);
                case DeviceIconKind.Tv:
                    return darkTaskbar ? Color.FromArgb(255, 174, 140, 255) : Color.FromArgb(255, 110, 68, 214);
                case DeviceIconKind.Monitor:
                    return darkTaskbar ? Color.FromArgb(255, 76, 194, 255) : Color.FromArgb(255, 0, 103, 192);
                case DeviceIconKind.Soundbar:
                    return darkTaskbar ? Color.FromArgb(255, 255, 172, 76) : Color.FromArgb(255, 212, 102, 0);
                case DeviceIconKind.Headset:
                    return darkTaskbar ? Color.FromArgb(255, 64, 224, 184) : Color.FromArgb(255, 0, 148, 116);
                case DeviceIconKind.Earbuds:
                    return darkTaskbar ? Color.FromArgb(255, 204, 148, 255) : Color.FromArgb(255, 134, 62, 206);
                case DeviceIconKind.Bluetooth:
                    return darkTaskbar ? Color.FromArgb(255, 80, 168, 255) : Color.FromArgb(255, 0, 96, 212);
                case DeviceIconKind.Gamepad:
                    return darkTaskbar ? Color.FromArgb(255, 255, 120, 184) : Color.FromArgb(255, 196, 42, 120);
                case DeviceIconKind.StudioDac:
                    return darkTaskbar ? Color.FromArgb(255, 246, 204, 76) : Color.FromArgb(255, 184, 128, 0);
                case DeviceIconKind.Laptop:
                    return darkTaskbar ? Color.FromArgb(255, 96, 216, 232) : Color.FromArgb(255, 0, 136, 156);
                case DeviceIconKind.Optical:
                    return darkTaskbar ? Color.FromArgb(255, 255, 136, 108) : Color.FromArgb(255, 204, 74, 46);
                case DeviceIconKind.HiFiAmp:
                    return darkTaskbar ? Color.FromArgb(255, 255, 196, 84) : Color.FromArgb(255, 204, 128, 0);
                case DeviceIconKind.Subwoofer:
                    return darkTaskbar ? Color.FromArgb(255, 255, 108, 108) : Color.FromArgb(255, 206, 48, 48);
                case DeviceIconKind.PortableSpeaker:
                    return darkTaskbar ? Color.FromArgb(255, 72, 222, 210) : Color.FromArgb(255, 0, 146, 138);
                case DeviceIconKind.SmartSpeaker:
                    return darkTaskbar ? Color.FromArgb(255, 152, 168, 255) : Color.FromArgb(255, 88, 96, 220);
                case DeviceIconKind.Projector:
                    return darkTaskbar ? Color.FromArgb(255, 108, 192, 255) : Color.FromArgb(255, 0, 112, 204);
                case DeviceIconKind.DesktopPc:
                    return darkTaskbar ? Color.FromArgb(255, 114, 210, 255) : Color.FromArgb(255, 20, 126, 206);
                case DeviceIconKind.Mixer:
                    return darkTaskbar ? Color.FromArgb(255, 94, 226, 166) : Color.FromArgb(255, 12, 148, 92);
                case DeviceIconKind.Microphone:
                    return darkTaskbar ? Color.FromArgb(255, 255, 132, 174) : Color.FromArgb(255, 202, 48, 104);
                case DeviceIconKind.Vinyl:
                    return darkTaskbar ? Color.FromArgb(255, 255, 162, 92) : Color.FromArgb(255, 208, 98, 12);
                case DeviceIconKind.VrHeadset:
                    return darkTaskbar ? Color.FromArgb(255, 194, 146, 255) : Color.FromArgb(255, 124, 64, 214);
                case DeviceIconKind.MusicNote:
                    return darkTaskbar ? Color.FromArgb(255, 116, 232, 136) : Color.FromArgb(255, 18, 146, 46);
                case DeviceIconKind.Equalizer:
                    return darkTaskbar ? Color.FromArgb(255, 84, 212, 255) : Color.FromArgb(255, 0, 124, 212);
                case DeviceIconKind.Cinema:
                    return darkTaskbar ? Color.FromArgb(255, 255, 142, 102) : Color.FromArgb(255, 214, 72, 32);
                case DeviceIconKind.NightMoon:
                    return darkTaskbar ? Color.FromArgb(255, 255, 214, 114) : Color.FromArgb(255, 178, 126, 0);
                case DeviceIconKind.PhoneCall:
                    return darkTaskbar ? Color.FromArgb(255, 92, 224, 168) : Color.FromArgb(255, 16, 142, 92);
                case DeviceIconKind.HomeRoom:
                    return darkTaskbar ? Color.FromArgb(255, 255, 178, 104) : Color.FromArgb(255, 206, 106, 20);
                case DeviceIconKind.Broadcast:
                    return darkTaskbar ? Color.FromArgb(255, 255, 114, 132) : Color.FromArgb(255, 212, 42, 68);
                case DeviceIconKind.AudioToggle:
                    return darkTaskbar ? Color.FromArgb(255, 96, 205, 255) : Color.FromArgb(255, 0, 120, 212);
                default:
                    return darkTaskbar ? Color.FromArgb(255, 96, 214, 108) : Color.FromArgb(255, 16, 124, 16);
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

        public static void DrawDeviceGlyph(Graphics g, DeviceIconKind kind, RectangleF box, Color strokeColor, Color accentColor, bool fineStrokes)
        {
            float cx = box.X + box.Width / 2f;
            float cy = box.Y + box.Height / 2f;
            float s = Math.Min(box.Width, box.Height);
            float thin = fineStrokes ? Math.Max(1.25f, s * 0.088f) : Math.Max(1.6f, s * 0.115f);
            float thick = fineStrokes ? Math.Max(1.45f, s * 0.105f) : Math.Max(1.8f, s * 0.125f);

            switch (kind)
            {
                case DeviceIconKind.Headphones:
                    {
                        float cupWStroke = fineStrokes ? Math.Max(1.1f, s * 0.075f) : Math.Max(1.3f, s * 0.095f);
                        using (Pen arcPen = new Pen(strokeColor, thick))
                        using (Brush cupBrush = new SolidBrush(accentColor))
                        using (Pen cupBorder = new Pen(strokeColor, cupWStroke))
                        {
                            arcPen.StartCap = LineCap.Round;
                            arcPen.EndCap = LineCap.Round;
                            float hArcW = s * 0.78f;
                            float hArcH = s * 0.80f;
                            g.DrawArc(arcPen, cx - hArcW / 2f, cy - s * 0.43f, hArcW, hArcH, 185, 170);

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
                        break;
                    }

                case DeviceIconKind.Headset:
                    {
                        float cupWStroke = fineStrokes ? Math.Max(1.05f, s * 0.07f) : Math.Max(1.3f, s * 0.09f);
                        using (Pen arcPen = new Pen(strokeColor, thin))
                        using (Brush cupBrush = new SolidBrush(accentColor))
                        using (Pen cupBorder = new Pen(strokeColor, cupWStroke))
                        using (Pen micPen = new Pen(accentColor, Math.Max(1.2f, s * 0.08f)))
                        {
                            arcPen.StartCap = LineCap.Round;
                            arcPen.EndCap = LineCap.Round;
                            micPen.StartCap = LineCap.Round;
                            micPen.EndCap = LineCap.Round;

                            g.DrawArc(arcPen, cx - s * 0.37f, cy - s * 0.44f, s * 0.74f, s * 0.74f, 185, 170);
                            float cupW = s * 0.22f;
                            float cupH = s * 0.39f;
                            float cupY = cy - s * 0.07f;
                            using (GraphicsPath lp = CreateRoundedRect(new RectangleF(cx - s * 0.42f, cupY, cupW, cupH), s * 0.08f))
                            using (GraphicsPath rp = CreateRoundedRect(new RectangleF(cx + s * 0.20f, cupY, cupW, cupH), s * 0.08f))
                            {
                                g.FillPath(cupBrush, lp);
                                g.DrawPath(cupBorder, lp);
                                g.FillPath(cupBrush, rp);
                                g.DrawPath(cupBorder, rp);
                            }
                            g.DrawArc(micPen, cx - s * 0.36f, cy - s * 0.02f, s * 0.46f, s * 0.44f, 92, 88);
                            g.FillEllipse(cupBrush, cx - s * 0.06f, cy + s * 0.35f, s * 0.14f, s * 0.11f);
                        }
                        break;
                    }

                case DeviceIconKind.Tv:
                    {
                        RectangleF screenOuter = new RectangleF(cx - s * 0.45f, cy - s * 0.36f, s * 0.90f, s * 0.56f);
                        RectangleF screenInner = new RectangleF(cx - s * 0.36f, cy - s * 0.28f, s * 0.72f, s * 0.40f);
                        Color screenFill = Color.FromArgb(180, accentColor.R, accentColor.G, accentColor.B);
                        using (GraphicsPath gp = CreateRoundedRect(screenOuter, s * 0.09f))
                        using (GraphicsPath gpi = CreateRoundedRect(screenInner, s * 0.04f))
                        using (Brush fb = new SolidBrush(screenFill))
                        using (Pen bp = new Pen(strokeColor, thin))
                        {
                            g.FillPath(fb, gpi);
                            g.DrawPath(bp, gp);
                            bp.StartCap = LineCap.Round;
                            bp.EndCap = LineCap.Round;
                            g.DrawLine(bp, cx, cy + s * 0.20f, cx, cy + s * 0.35f);
                            g.DrawLine(bp, cx - s * 0.22f, cy + s * 0.35f, cx + s * 0.22f, cy + s * 0.35f);
                        }
                        break;
                    }

                case DeviceIconKind.Monitor:
                    {
                        RectangleF frame = new RectangleF(cx - s * 0.44f, cy - s * 0.34f, s * 0.88f, s * 0.54f);
                        RectangleF scr = new RectangleF(cx - s * 0.35f, cy - s * 0.26f, s * 0.70f, s * 0.38f);
                        using (GraphicsPath gp = CreateRoundedRect(frame, s * 0.07f))
                        using (Brush fb = new SolidBrush(Color.FromArgb(155, accentColor.R, accentColor.G, accentColor.B)))
                        using (Pen bp = new Pen(strokeColor, thin))
                        using (Pen ap = new Pen(accentColor, Math.Max(1.2f, s * 0.085f)))
                        {
                            g.FillRectangle(fb, scr);
                            g.DrawPath(bp, gp);
                            bp.StartCap = LineCap.Round;
                            bp.EndCap = LineCap.Round;
                            g.DrawLine(bp, cx - s * 0.14f, cy + s * 0.22f, cx - s * 0.16f, cy + s * 0.34f);
                            g.DrawLine(bp, cx + s * 0.14f, cy + s * 0.22f, cx + s * 0.16f, cy + s * 0.34f);
                            ap.StartCap = LineCap.Round;
                            ap.EndCap = LineCap.Round;
                            g.DrawLine(ap, cx - s * 0.26f, cy + s * 0.35f, cx + s * 0.26f, cy + s * 0.35f);
                        }
                        break;
                    }

                case DeviceIconKind.Soundbar:
                    {
                        RectangleF bar = new RectangleF(cx - s * 0.46f, cy - s * 0.16f, s * 0.92f, s * 0.34f);
                        using (GraphicsPath gp = CreateRoundedRect(bar, s * 0.12f))
                        using (Brush sb = new SolidBrush(Color.FromArgb(55, strokeColor.R, strokeColor.G, strokeColor.B)))
                        using (Pen bp = new Pen(strokeColor, thin))
                        using (Brush ab = new SolidBrush(accentColor))
                        {
                            g.FillPath(sb, gp);
                            g.DrawPath(bp, gp);
                            float dr = s * 0.075f;
                            g.FillEllipse(ab, cx - s * 0.28f - dr, cy + s * 0.01f - dr, dr * 2f, dr * 2f);
                            g.FillEllipse(ab, cx - dr, cy + s * 0.01f - dr, dr * 2f, dr * 2f);
                            g.FillEllipse(ab, cx + s * 0.28f - dr, cy + s * 0.01f - dr, dr * 2f, dr * 2f);
                        }
                        break;
                    }

                case DeviceIconKind.Earbuds:
                    {
                        using (Pen p = new Pen(strokeColor, thin))
                        using (Brush ab = new SolidBrush(accentColor))
                        using (Brush sb = new SolidBrush(strokeColor))
                        {
                            p.StartCap = LineCap.Round;
                            p.EndCap = LineCap.Round;
                            // Left earbud
                            g.FillEllipse(ab, cx - s * 0.40f, cy - s * 0.34f, s * 0.30f, s * 0.32f);
                            g.DrawEllipse(p, cx - s * 0.40f, cy - s * 0.34f, s * 0.30f, s * 0.32f);
                            g.DrawLine(p, cx - s * 0.28f, cy - s * 0.02f, cx - s * 0.34f, cy + s * 0.36f);
                            // Right earbud
                            g.FillEllipse(ab, cx + s * 0.10f, cy - s * 0.34f, s * 0.30f, s * 0.32f);
                            g.DrawEllipse(p, cx + s * 0.10f, cy - s * 0.34f, s * 0.30f, s * 0.32f);
                            g.DrawLine(p, cx + s * 0.28f, cy - s * 0.02f, cx + s * 0.34f, cy + s * 0.36f);
                        }
                        break;
                    }

                case DeviceIconKind.Bluetooth:
                    {
                        using (Pen p = new Pen(accentColor, thick))
                        using (Pen outer = new Pen(strokeColor, Math.Max(1.0f, thin * 0.85f)))
                        {
                            p.StartCap = LineCap.Round;
                            p.EndCap = LineCap.Round;
                            p.LineJoin = LineJoin.Round;
                            g.DrawEllipse(outer, cx - s * 0.44f, cy - s * 0.44f, s * 0.88f, s * 0.88f);
                            PointF[] pts = new PointF[]
                            {
                                new PointF(cx - s * 0.18f, cy - s * 0.15f),
                                new PointF(cx + s * 0.18f, cy + s * 0.15f),
                                new PointF(cx - s * 0.01f, cy + s * 0.33f),
                                new PointF(cx - s * 0.01f, cy - s * 0.33f),
                                new PointF(cx + s * 0.18f, cy - s * 0.15f),
                                new PointF(cx - s * 0.18f, cy + s * 0.15f)
                            };
                            g.DrawLines(p, pts);
                        }
                        break;
                    }

                case DeviceIconKind.Gamepad:
                    {
                        RectangleF body = new RectangleF(cx - s * 0.44f, cy - s * 0.26f, s * 0.88f, s * 0.52f);
                        using (GraphicsPath gp = CreateRoundedRect(body, s * 0.20f))
                        using (Brush sb = new SolidBrush(Color.FromArgb(45, strokeColor.R, strokeColor.G, strokeColor.B)))
                        using (Pen p = new Pen(strokeColor, thin))
                        using (Brush ab = new SolidBrush(accentColor))
                        {
                            p.StartCap = LineCap.Round;
                            p.EndCap = LineCap.Round;
                            g.FillPath(sb, gp);
                            g.DrawPath(p, gp);
                            // D-pad on left
                            g.DrawLine(p, cx - s * 0.28f, cy, cx - s * 0.12f, cy);
                            g.DrawLine(p, cx - s * 0.20f, cy - s * 0.08f, cx - s * 0.20f, cy + s * 0.08f);
                            // Colored buttons on right
                            float r = s * 0.065f;
                            g.FillEllipse(ab, cx + s * 0.18f - r, cy - s * 0.09f - r, r * 2f, r * 2f);
                            g.FillEllipse(ab, cx + s * 0.27f - r, cy + s * 0.05f - r, r * 2f, r * 2f);
                        }
                        break;
                    }

                case DeviceIconKind.StudioDac:
                    {
                        RectangleF cab = new RectangleF(cx - s * 0.34f, cy - s * 0.42f, s * 0.68f, s * 0.84f);
                        using (GraphicsPath gp = CreateRoundedRect(cab, s * 0.10f))
                        using (Pen bp = new Pen(strokeColor, thin))
                        using (Brush ab = new SolidBrush(accentColor))
                        using (Brush sb = new SolidBrush(strokeColor))
                        {
                            g.DrawPath(bp, gp);
                            // Tweeter dot top
                            float tr = s * 0.07f;
                            g.FillEllipse(sb, cx - tr, cy - s * 0.23f - tr, tr * 2f, tr * 2f);
                            // Woofer ring bottom
                            float wr = s * 0.19f;
                            g.FillEllipse(ab, cx - wr, cy + s * 0.14f - wr, wr * 2f, wr * 2f);
                            g.DrawEllipse(bp, cx - wr, cy + s * 0.14f - wr, wr * 2f, wr * 2f);
                        }
                        break;
                    }

                case DeviceIconKind.Laptop:
                    {
                        RectangleF scr = new RectangleF(cx - s * 0.36f, cy - s * 0.32f, s * 0.72f, s * 0.48f);
                        using (GraphicsPath gp = CreateRoundedRect(scr, s * 0.06f))
                        using (Brush fb = new SolidBrush(Color.FromArgb(165, accentColor.R, accentColor.G, accentColor.B)))
                        using (Pen bp = new Pen(strokeColor, thin))
                        {
                            g.FillPath(fb, gp);
                            g.DrawPath(bp, gp);
                            bp.StartCap = LineCap.Round;
                            bp.EndCap = LineCap.Round;
                            g.DrawLine(bp, cx - s * 0.45f, cy + s * 0.26f, cx + s * 0.45f, cy + s * 0.26f);
                        }
                        break;
                    }

                case DeviceIconKind.Optical:
                    {
                        using (Pen p = new Pen(strokeColor, thin))
                        using (Brush ab = new SolidBrush(accentColor))
                        {
                            p.StartCap = LineCap.Round;
                            p.EndCap = LineCap.Round;
                            // Jack plug diagonal
                            g.DrawLine(p, cx - s * 0.38f, cy + s * 0.38f, cx - s * 0.14f, cy + s * 0.14f);
                            using (GraphicsPath gp = new GraphicsPath())
                            {
                                gp.AddPolygon(new PointF[]
                                {
                                    new PointF(cx - s * 0.20f, cy + s * 0.08f),
                                    new PointF(cx + s * 0.08f, cy - s * 0.20f),
                                    new PointF(cx + s * 0.20f, cy - s * 0.08f),
                                    new PointF(cx - s * 0.08f, cy + s * 0.20f)
                                });
                                g.FillPath(ab, gp);
                                g.DrawPath(p, gp);
                            }
                            g.DrawLine(p, cx + s * 0.14f, cy - s * 0.14f, cx + s * 0.38f, cy - s * 0.38f);
                        }
                        break;
                    }

                case DeviceIconKind.HiFiAmp:
                    {
                        RectangleF ampBox = new RectangleF(cx - s * 0.45f, cy - s * 0.25f, s * 0.90f, s * 0.50f);
                        using (GraphicsPath gp = CreateRoundedRect(ampBox, s * 0.08f))
                        using (Brush sb = new SolidBrush(Color.FromArgb(40, strokeColor.R, strokeColor.G, strokeColor.B)))
                        using (Pen bp = new Pen(strokeColor, thin))
                        using (Brush ab = new SolidBrush(accentColor))
                        {
                            g.FillPath(sb, gp);
                            g.DrawPath(bp, gp);
                            float kr = s * 0.13f;
                            g.FillEllipse(ab, cx + s * 0.20f - kr, cy - kr, kr * 2f, kr * 2f);
                            g.DrawEllipse(bp, cx + s * 0.20f - kr, cy - kr, kr * 2f, kr * 2f);
                            bp.StartCap = LineCap.Round;
                            bp.EndCap = LineCap.Round;
                            g.DrawLine(bp, cx - s * 0.32f, cy - s * 0.06f, cx - s * 0.06f, cy - s * 0.06f);
                            g.DrawLine(bp, cx - s * 0.32f, cy + s * 0.07f, cx - s * 0.12f, cy + s * 0.07f);
                        }
                        break;
                    }

                case DeviceIconKind.Subwoofer:
                    {
                        RectangleF cab = new RectangleF(cx - s * 0.36f, cy - s * 0.40f, s * 0.72f, s * 0.80f);
                        using (GraphicsPath gp = CreateRoundedRect(cab, s * 0.10f))
                        using (Pen bp = new Pen(strokeColor, thin))
                        using (Brush ab = new SolidBrush(accentColor))
                        using (Brush ib = new SolidBrush(strokeColor))
                        using (Brush sb = new SolidBrush(Color.FromArgb(40, strokeColor.R, strokeColor.G, strokeColor.B)))
                        {
                            g.FillPath(sb, gp);
                            g.DrawPath(bp, gp);
                            float wr = s * 0.24f;
                            g.FillEllipse(ab, cx - wr, cy - s * 0.05f - wr, wr * 2f, wr * 2f);
                            g.DrawEllipse(bp, cx - wr, cy - s * 0.05f - wr, wr * 2f, wr * 2f);
                            float ir = s * 0.08f;
                            g.FillEllipse(ib, cx - ir, cy - s * 0.05f - ir, ir * 2f, ir * 2f);
                            bp.StartCap = LineCap.Round;
                            bp.EndCap = LineCap.Round;
                            g.DrawLine(bp, cx - s * 0.16f, cy + s * 0.29f, cx + s * 0.16f, cy + s * 0.29f);
                        }
                        break;
                    }

                case DeviceIconKind.PortableSpeaker:
                    {
                        RectangleF pill = new RectangleF(cx - s * 0.44f, cy - s * 0.19f, s * 0.88f, s * 0.46f);
                        using (GraphicsPath gp = CreateRoundedRect(pill, s * 0.21f))
                        using (Brush fb = new SolidBrush(Color.FromArgb(145, accentColor.R, accentColor.G, accentColor.B)))
                        using (Pen bp = new Pen(strokeColor, thin))
                        {
                            g.DrawArc(bp, cx - s * 0.22f, cy - s * 0.38f, s * 0.44f, s * 0.34f, 185, 170);
                            g.FillPath(fb, gp);
                            g.DrawPath(bp, gp);
                            g.DrawLine(bp, cx - s * 0.14f, cy - s * 0.18f, cx - s * 0.14f, cy + s * 0.26f);
                            g.DrawLine(bp, cx + s * 0.14f, cy - s * 0.18f, cx + s * 0.14f, cy + s * 0.26f);
                        }
                        break;
                    }

                case DeviceIconKind.SmartSpeaker:
                    {
                        RectangleF body = new RectangleF(cx - s * 0.29f, cy - s * 0.38f, s * 0.58f, s * 0.78f);
                        using (GraphicsPath gp = CreateRoundedRect(body, s * 0.22f))
                        using (Brush sb = new SolidBrush(Color.FromArgb(45, strokeColor.R, strokeColor.G, strokeColor.B)))
                        using (Pen bp = new Pen(strokeColor, thin))
                        using (Pen ap = new Pen(accentColor, thick))
                        {
                            g.FillPath(sb, gp);
                            g.DrawPath(bp, gp);
                            g.DrawEllipse(ap, cx - s * 0.20f, cy - s * 0.30f, s * 0.40f, s * 0.14f);
                        }
                        break;
                    }

                case DeviceIconKind.Projector:
                    {
                        RectangleF body = new RectangleF(cx - s * 0.44f, cy - s * 0.20f, s * 0.88f, s * 0.44f);
                        using (GraphicsPath gp = CreateRoundedRect(body, s * 0.09f))
                        using (Pen bp = new Pen(strokeColor, thin))
                        using (Brush ab = new SolidBrush(accentColor))
                        {
                            g.DrawPath(bp, gp);
                            float lr = s * 0.14f;
                            g.FillEllipse(ab, cx + s * 0.16f - lr, cy + s * 0.02f - lr, lr * 2f, lr * 2f);
                            g.DrawEllipse(bp, cx + s * 0.16f - lr, cy + s * 0.02f - lr, lr * 2f, lr * 2f);
                            bp.StartCap = LineCap.Round;
                            bp.EndCap = LineCap.Round;
                            g.DrawLine(bp, cx - s * 0.32f, cy - s * 0.04f, cx - s * 0.10f, cy - s * 0.04f);
                            g.DrawLine(bp, cx - s * 0.32f, cy + s * 0.08f, cx - s * 0.10f, cy + s * 0.08f);
                            g.DrawLine(bp, cx - s * 0.28f, cy + s * 0.24f, cx - s * 0.28f, cy + s * 0.34f);
                            g.DrawLine(bp, cx + s * 0.28f, cy + s * 0.24f, cx + s * 0.28f, cy + s * 0.34f);
                        }
                        break;
                    }

                case DeviceIconKind.DesktopPc:
                    {
                        RectangleF tower = new RectangleF(cx - s * 0.27f, cy - s * 0.42f, s * 0.54f, s * 0.84f);
                        using (GraphicsPath gp = CreateRoundedRect(tower, s * 0.08f))
                        using (Brush sb = new SolidBrush(Color.FromArgb(40, strokeColor.R, strokeColor.G, strokeColor.B)))
                        using (Pen bp = new Pen(strokeColor, thin))
                        using (Pen ap = new Pen(accentColor, thick))
                        using (Brush ab = new SolidBrush(accentColor))
                        {
                            g.FillPath(sb, gp);
                            g.DrawPath(bp, gp);
                            ap.StartCap = LineCap.Round;
                            ap.EndCap = LineCap.Round;
                            g.DrawLine(ap, cx - s * 0.14f, cy - s * 0.24f, cx + s * 0.14f, cy - s * 0.24f);
                            g.DrawLine(bp, cx - s * 0.14f, cy - s * 0.08f, cx + s * 0.14f, cy - s * 0.08f);
                            float pr = s * 0.075f;
                            g.FillEllipse(ab, cx - pr, cy + s * 0.21f - pr, pr * 2f, pr * 2f);
                        }
                        break;
                    }

                case DeviceIconKind.Mixer:
                    {
                        using (Pen bp = new Pen(strokeColor, thin))
                        using (Brush ab = new SolidBrush(accentColor))
                        {
                            bp.StartCap = LineCap.Round;
                            bp.EndCap = LineCap.Round;
                            float[] xs = new float[] { cx - s * 0.28f, cx, cx + s * 0.28f };
                            float[] ys = new float[] { cy - s * 0.14f, cy + s * 0.16f, cy - s * 0.04f };
                            float kw = s * 0.18f, kh = s * 0.11f;
                            for (int i = 0; i < 3; i++)
                            {
                                g.DrawLine(bp, xs[i], cy - s * 0.36f, xs[i], cy + s * 0.36f);
                                using (GraphicsPath gp = CreateRoundedRect(new RectangleF(xs[i] - kw / 2f, ys[i] - kh / 2f, kw, kh), kh / 2f))
                                {
                                    g.FillPath(ab, gp);
                                    g.DrawPath(bp, gp);
                                }
                            }
                        }
                        break;
                    }

                case DeviceIconKind.Microphone:
                    {
                        RectangleF head = new RectangleF(cx - s * 0.16f, cy - s * 0.42f, s * 0.32f, s * 0.50f);
                        using (GraphicsPath gp = CreateRoundedRect(head, s * 0.16f))
                        using (Brush fb = new SolidBrush(Color.FromArgb(180, accentColor.R, accentColor.G, accentColor.B)))
                        using (Pen bp = new Pen(strokeColor, thin))
                        {
                            g.FillPath(fb, gp);
                            g.DrawPath(bp, gp);
                            bp.StartCap = LineCap.Round;
                            bp.EndCap = LineCap.Round;
                            g.DrawArc(bp, cx - s * 0.28f, cy - s * 0.18f, s * 0.56f, s * 0.42f, 0, 180);
                            g.DrawLine(bp, cx, cy + s * 0.24f, cx, cy + s * 0.40f);
                            g.DrawLine(bp, cx - s * 0.18f, cy + s * 0.40f, cx + s * 0.18f, cy + s * 0.40f);
                        }
                        break;
                    }

                case DeviceIconKind.Vinyl:
                    {
                        using (Pen bp = new Pen(strokeColor, thin))
                        using (Brush ab = new SolidBrush(accentColor))
                        using (Brush sb = new SolidBrush(strokeColor))
                        {
                            float d1 = s * 0.86f;
                            g.DrawEllipse(bp, cx - d1 / 2f, cy - d1 / 2f, d1, d1);
                            float d2 = s * 0.52f;
                            using (Pen gp = new Pen(Color.FromArgb(120, strokeColor.R, strokeColor.G, strokeColor.B), Math.Max(1.0f, thin * 0.7f)))
                            {
                                g.DrawEllipse(gp, cx - d2 / 2f, cy - d2 / 2f, d2, d2);
                            }
                            float lr = s * 0.15f;
                            g.FillEllipse(ab, cx - lr, cy - lr, lr * 2f, lr * 2f);
                            float cr = s * 0.045f;
                            g.FillEllipse(sb, cx - cr, cy - cr, cr * 2f, cr * 2f);
                            bp.StartCap = LineCap.Round;
                            bp.EndCap = LineCap.Round;
                            g.DrawLine(bp, cx + s * 0.36f, cy - s * 0.30f, cx + s * 0.14f, cy + s * 0.08f);
                        }
                        break;
                    }

                case DeviceIconKind.VrHeadset:
                    {
                        RectangleF visor = new RectangleF(cx - s * 0.45f, cy - s * 0.22f, s * 0.90f, s * 0.46f);
                        using (GraphicsPath gp = CreateRoundedRect(visor, s * 0.16f))
                        using (Brush fb = new SolidBrush(Color.FromArgb(165, accentColor.R, accentColor.G, accentColor.B)))
                        using (Pen bp = new Pen(strokeColor, thin))
                        {
                            g.FillPath(fb, gp);
                            g.DrawPath(bp, gp);
                            bp.StartCap = LineCap.Round;
                            bp.EndCap = LineCap.Round;
                            g.DrawArc(bp, cx - s * 0.14f, cy + s * 0.10f, s * 0.28f, s * 0.20f, 180, 180);
                            float er = s * 0.08f;
                            using (Brush sb = new SolidBrush(strokeColor))
                            {
                                g.FillEllipse(sb, cx - s * 0.22f - er, cy - s * 0.02f - er, er * 2f, er * 2f);
                                g.FillEllipse(sb, cx + s * 0.22f - er, cy - s * 0.02f - er, er * 2f, er * 2f);
                            }
                        }
                        break;
                    }

                case DeviceIconKind.MusicNote:
                    {
                        using (Pen bp = new Pen(strokeColor, thick))
                        using (Brush ab = new SolidBrush(accentColor))
                        using (Pen sp = new Pen(strokeColor, thin))
                        {
                            bp.StartCap = LineCap.Round;
                            bp.EndCap = LineCap.Round;
                            bp.LineJoin = LineJoin.Round;
                            g.DrawLine(bp, cx - s * 0.12f, cy + s * 0.22f, cx - s * 0.12f, cy - s * 0.26f);
                            g.DrawLine(bp, cx + s * 0.28f, cy + s * 0.14f, cx + s * 0.28f, cy - s * 0.34f);
                            g.DrawLine(bp, cx - s * 0.12f, cy - s * 0.26f, cx + s * 0.28f, cy - s * 0.34f);
                            float nr = s * 0.13f;
                            g.FillEllipse(ab, cx - s * 0.24f - nr, cy + s * 0.24f - nr, nr * 2f, nr * 1.7f);
                            g.DrawEllipse(sp, cx - s * 0.24f - nr, cy + s * 0.24f - nr, nr * 2f, nr * 1.7f);
                            g.FillEllipse(ab, cx + s * 0.16f - nr, cy + s * 0.16f - nr, nr * 2f, nr * 1.7f);
                            g.DrawEllipse(sp, cx + s * 0.16f - nr, cy + s * 0.16f - nr, nr * 2f, nr * 1.7f);
                        }
                        break;
                    }

                case DeviceIconKind.Equalizer:
                    {
                        using (Pen sp = new Pen(strokeColor, Math.Max(1.8f, s * 0.14f)))
                        using (Pen ap = new Pen(accentColor, Math.Max(1.8f, s * 0.14f)))
                        {
                            sp.StartCap = LineCap.Round; sp.EndCap = LineCap.Round;
                            ap.StartCap = LineCap.Round; ap.EndCap = LineCap.Round;
                            g.DrawLine(sp, cx - s * 0.30f, cy + s * 0.34f, cx - s * 0.30f, cy + s * 0.02f);
                            g.DrawLine(ap, cx - s * 0.10f, cy + s * 0.34f, cx - s * 0.10f, cy - s * 0.34f);
                            g.DrawLine(sp, cx + s * 0.10f, cy + s * 0.34f, cx + s * 0.10f, cy - s * 0.12f);
                            g.DrawLine(ap, cx + s * 0.30f, cy + s * 0.34f, cx + s * 0.30f, cy - s * 0.24f);
                        }
                        break;
                    }

                case DeviceIconKind.Cinema:
                    {
                        RectangleF frame = new RectangleF(cx - s * 0.44f, cy - s * 0.32f, s * 0.88f, s * 0.64f);
                        using (GraphicsPath gp = CreateRoundedRect(frame, s * 0.11f))
                        using (Pen bp = new Pen(strokeColor, thin))
                        using (Brush ab = new SolidBrush(accentColor))
                        {
                            g.DrawPath(bp, gp);
                            PointF[] play = new PointF[]
                            {
                                new PointF(cx - s * 0.12f, cy - s * 0.17f),
                                new PointF(cx + s * 0.20f, cy),
                                new PointF(cx - s * 0.12f, cy + s * 0.17f)
                            };
                            g.FillPolygon(ab, play);
                        }
                        break;
                    }

                case DeviceIconKind.NightMoon:
                    {
                        using (GraphicsPath moon = new GraphicsPath())
                        using (Brush ab = new SolidBrush(accentColor))
                        using (Pen bp = new Pen(strokeColor, thin))
                        using (Brush sb = new SolidBrush(strokeColor))
                        {
                            // Smooth symmetric crescent facing upper-right
                            float r = s * 0.36f;
                            PointF pTop = new PointF(cx + s * 0.04f, cy - r);
                            PointF pBot = new PointF(cx + r, cy + s * 0.08f);
                            moon.AddBezier(
                                pTop,
                                new PointF(cx - r * 1.15f, cy - r * 0.85f),
                                new PointF(cx - r * 0.90f, cy + r * 1.15f),
                                pBot);
                            moon.AddBezier(
                                pBot,
                                new PointF(cx - s * 0.14f, cy + s * 0.18f),
                                new PointF(cx - s * 0.14f, cy - s * 0.22f),
                                pTop);
                            moon.CloseFigure();
                            bp.LineJoin = LineJoin.Round;
                            g.FillPath(ab, moon);
                            g.DrawPath(bp, moon);
                            float sr = s * 0.075f;
                            g.FillEllipse(sb, cx + s * 0.25f - sr, cy - s * 0.23f - sr, sr * 2f, sr * 2f);
                        }
                        break;
                    }

                case DeviceIconKind.PhoneCall:
                    {
                        RectangleF phone = new RectangleF(cx - s * 0.24f, cy - s * 0.42f, s * 0.48f, s * 0.84f);
                        RectangleF scr = new RectangleF(cx - s * 0.17f, cy - s * 0.28f, s * 0.34f, s * 0.50f);
                        using (GraphicsPath gp = CreateRoundedRect(phone, s * 0.09f))
                        using (GraphicsPath gpi = CreateRoundedRect(scr, s * 0.03f))
                        using (Brush fb = new SolidBrush(Color.FromArgb(170, accentColor.R, accentColor.G, accentColor.B)))
                        using (Pen bp = new Pen(strokeColor, thin))
                        using (Brush sb = new SolidBrush(strokeColor))
                        {
                            g.FillPath(fb, gpi);
                            g.DrawPath(bp, gp);
                            float dr = s * 0.05f;
                            g.FillEllipse(sb, cx - dr, cy + s * 0.31f - dr, dr * 2f, dr * 2f);
                        }
                        break;
                    }

                case DeviceIconKind.HomeRoom:
                    {
                        using (Pen bp = new Pen(strokeColor, thick))
                        using (Brush ab = new SolidBrush(accentColor))
                        {
                            bp.StartCap = LineCap.Round;
                            bp.EndCap = LineCap.Round;
                            bp.LineJoin = LineJoin.Round;
                            PointF[] roof = new PointF[]
                            {
                                new PointF(cx - s * 0.42f, cy - s * 0.04f),
                                new PointF(cx, cy - s * 0.40f),
                                new PointF(cx + s * 0.42f, cy - s * 0.04f)
                            };
                            g.DrawLines(bp, roof);
                            PointF[] walls = new PointF[]
                            {
                                new PointF(cx - s * 0.30f, cy - s * 0.04f),
                                new PointF(cx - s * 0.30f, cy + s * 0.36f),
                                new PointF(cx + s * 0.30f, cy + s * 0.36f),
                                new PointF(cx + s * 0.30f, cy - s * 0.04f)
                            };
                            g.DrawLines(bp, walls);
                            RectangleF door = new RectangleF(cx - s * 0.11f, cy + s * 0.08f, s * 0.22f, s * 0.28f);
                            using (GraphicsPath gp = CreateRoundedRect(door, s * 0.05f))
                            {
                                g.FillPath(ab, gp);
                            }
                        }
                        break;
                    }

                case DeviceIconKind.Broadcast:
                    {
                        using (Pen ap = new Pen(accentColor, thin))
                        using (Pen sp = new Pen(strokeColor, thin))
                        using (Brush ab = new SolidBrush(accentColor))
                        {
                            ap.StartCap = LineCap.Round; ap.EndCap = LineCap.Round;
                            sp.StartCap = LineCap.Round; sp.EndCap = LineCap.Round;
                            float dr = s * 0.10f;
                            g.FillEllipse(ab, cx - dr, cy - dr, dr * 2f, dr * 2f);
                            g.DrawArc(ap, cx - s * 0.24f, cy - s * 0.24f, s * 0.48f, s * 0.48f, -45, 90);
                            g.DrawArc(ap, cx - s * 0.24f, cy - s * 0.24f, s * 0.48f, s * 0.48f, 135, 90);
                            g.DrawArc(sp, cx - s * 0.40f, cy - s * 0.40f, s * 0.80f, s * 0.80f, -45, 90);
                            g.DrawArc(sp, cx - s * 0.40f, cy - s * 0.40f, s * 0.80f, s * 0.80f, 135, 90);
                        }
                        break;
                    }

                case DeviceIconKind.AudioToggle:
                    {
                        RectangleF pill = new RectangleF(cx - s * 0.44f, cy - s * 0.22f, s * 0.88f, s * 0.44f);
                        using (GraphicsPath gp = CreateRoundedRect(pill, s * 0.22f))
                        using (Brush fb = new SolidBrush(Color.FromArgb(65, accentColor.R, accentColor.G, accentColor.B)))
                        using (Pen ap = new Pen(accentColor, thin))
                        using (Brush sb = new SolidBrush(strokeColor))
                        {
                            g.FillPath(fb, gp);
                            g.DrawPath(ap, gp);
                            float kr = s * 0.14f;
                            g.FillEllipse(sb, cx + s * 0.20f - kr, cy - kr, kr * 2f, kr * 2f);
                        }
                        break;
                    }

                case DeviceIconKind.Speakers:
                default:
                    {
                        float waveW = fineStrokes ? Math.Max(1.35f, s * 0.095f) : Math.Max(1.8f, s * 0.12f);
                        using (Brush bodyBrush = new SolidBrush(strokeColor))
                        using (Pen wavePen = new Pen(accentColor, waveW))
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
                        break;
                    }
            }
        }

        public static Size MeasureWidgetSize(string label, bool compact, float dpiScale, int taskbarHeight, int iconSizePx)
        {
            int iconPx = ConfigManager.ClampWidgetIconSize(iconSizePx);
            int maxH = taskbarHeight > 0 ? Math.Max(24, taskbarHeight - (int)Math.Round(2 * dpiScale)) : (int)Math.Round(46 * dpiScale);
            float padVertical = iconPx <= 16 ? 7f : Math.Max(4f, 7f - (iconPx - 16) * 0.15f);
            int targetH = (int)Math.Round((iconPx + padVertical * 2f) * dpiScale);
            int h = Math.Min(maxH, Math.Max((int)Math.Round(24 * dpiScale), targetH));

            if (compact || string.IsNullOrEmpty(label))
            {
                int w = Math.Max(h, Math.Min(maxH, targetH));
                return new Size(w, h);
            }

            float fontPx = Math.Max(11.5f, Math.Min(15.5f, 12.5f + (iconPx - 16) * 0.14f)) * dpiScale;
            int glyphSz = (int)Math.Round(Math.Min(h - 2f * dpiScale, iconPx * dpiScale));
            int padLeft = (int)Math.Round(Math.Max(7f, 9f + (iconPx - 16) * 0.08f) * dpiScale);
            int gap = (int)Math.Round(6f * dpiScale);
            int padRight = (int)Math.Round(10f * dpiScale);

            float textW;
            using (Bitmap probe = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(probe))
            using (Font f = new Font("Segoe UI", fontPx, FontStyle.Regular, GraphicsUnit.Pixel))
            using (StringFormat sf = new StringFormat(StringFormatFlags.NoWrap))
            {
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                SizeF sz = g.MeasureString(label, f, 400, sf);
                textW = sz.Width + 4f * dpiScale;
            }

            int totalW = padLeft + glyphSz + gap + (int)Math.Ceiling(textW) + padRight;
            int minW = (int)Math.Round(64 * dpiScale);
            int maxW = (int)Math.Round((180 + Math.Max(0, iconPx - 16) * 1.5f) * dpiScale);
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
            int iconSizePx,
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
                Color accentColor = GetAccentColor(kind, darkTaskbar, isFallbackDevice);

                Color bgFill;
                if (hovered || pressed)
                {
                    if (darkTaskbar)
                    {
                        bgFill = pressed
                            ? Color.FromArgb(42, 255, 255, 255)
                            : Color.FromArgb(24, 255, 255, 255);
                    }
                    else
                    {
                        bgFill = pressed
                            ? Color.FromArgb(30, 0, 0, 0)
                            : Color.FromArgb(16, 0, 0, 0);
                    }
                }
                else
                {
                    // Alpha=1 keeps full hit-test area clickable without drawing any visible box or frame
                    bgFill = opaqueColorKeyBg.HasValue
                        ? opaqueColorKeyBg.Value
                        : (darkTaskbar ? Color.FromArgb(1, 0, 0, 0) : Color.FromArgb(1, 255, 255, 255));
                }

                if (opaqueColorKeyBg.HasValue && (hovered || pressed))
                {
                    Color baseCol = darkTaskbar ? Color.FromArgb(32, 32, 32) : Color.FromArgb(240, 240, 240);
                    bgFill = BlendOver(baseCol, bgFill);
                }

                if (!opaqueColorKeyBg.HasValue || hovered || pressed)
                {
                    using (GraphicsPath path = CreateRoundedRect(pillRect, radius))
                    using (Brush fillBrush = new SolidBrush(bgFill))
                    {
                        g.FillPath(fillBrush, path);
                    }
                }

                int iconPx = ConfigManager.ClampWidgetIconSize(iconSizePx);
                Color strokeColor = darkTaskbar ? Color.White : Color.FromArgb(24, 24, 24);
                float glyphSz = (float)Math.Round(Math.Min(height - 2f * dpiScale, iconPx * dpiScale));
                if (glyphSz < 10f) glyphSz = 10f;

                if (compact || string.IsNullOrEmpty(label))
                {
                    RectangleF gRect = new RectangleF(
                        (width - glyphSz) / 2f,
                        (height - glyphSz) / 2f,
                        glyphSz,
                        glyphSz);
                    DrawDeviceGlyph(g, kind, gRect, strokeColor, accentColor, true);
                }
                else
                {
                    float padLeft = (float)Math.Round(Math.Max(7f, 9f + (iconPx - 16) * 0.08f) * dpiScale);
                    float gap = 6f * dpiScale;
                    float padRight = 9f * dpiScale;

                    RectangleF gRect = new RectangleF(padLeft, (height - glyphSz) / 2f, glyphSz, glyphSz);
                    DrawDeviceGlyph(g, kind, gRect, strokeColor, accentColor, true);

                    float textX = padLeft + glyphSz + gap;
                    float textW = Math.Max(10f, width - textX - padRight);
                    RectangleF textRect = new RectangleF(textX, 0f, textW, height);
                    float fontPx = Math.Max(11.5f, Math.Min(15.5f, 12.5f + (iconPx - 16) * 0.14f)) * dpiScale;

                    using (Font font = new Font("Segoe UI", fontPx, FontStyle.Regular, GraphicsUnit.Pixel))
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
                    Color accentColor = GetAccentColor(kind, darkTaskbar, isFallbackDevice);

                    DrawDeviceGlyph(g, kind, new RectangleF(0f, 0f, w, h), strokeColor, accentColor, false);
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
