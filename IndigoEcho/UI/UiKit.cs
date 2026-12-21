using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;

namespace IndigoEcho.UI
{
    /// <summary>
    /// Набор общих визуальных примитивов интерфейса: палитра, шрифты, скруглённые панели,
    /// свечение, тени и текст. Используется всеми экранами UI.
    /// </summary>
    internal static class UiKit
    {
        // Палитра
        public static readonly Color BgDark   = Color.FromArgb(10, 8, 32);
        public static readonly Color Panel    = Color.FromArgb(226, 13, 11, 42);
        public static readonly Color PanelHi  = Color.FromArgb(242, 24, 20, 68);
        public static readonly Color Cyan     = Color.FromArgb(86, 228, 255);
        public static readonly Color Pink     = Color.FromArgb(255, 92, 196);
        public static readonly Color Violet   = Color.FromArgb(160, 120, 255);
        public static readonly Color Text     = Color.FromArgb(238, 242, 255);
        public static readonly Color Muted    = Color.FromArgb(150, 158, 205);
        public static readonly Color Gold     = Color.FromArgb(255, 214, 102);
        public static readonly Color Danger   = Color.FromArgb(255, 86, 118);
        public static readonly Color Green    = Color.FromArgb(112, 245, 172);
        public static readonly Color Orange   = Color.FromArgb(255, 168, 92);

        private static readonly string FamilyName = ResolveFamily();
        private static readonly string MonoName   = ResolveMono();

        private static string ResolveFamily()
        {
            try
            {
                var installed = FontFamily.Families.Select(f => f.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var candidate in new[] { "Bahnschrift", "Segoe UI", "Tahoma", "Arial" })
                    if (installed.Contains(candidate)) return candidate;
            }
            catch { }
            return SystemFonts.DefaultFont.FontFamily.Name;
        }

        private static string ResolveMono()
        {
            try
            {
                var installed = FontFamily.Families.Select(f => f.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var candidate in new[] { "Cascadia Mono", "Consolas", "Courier New" })
                    if (installed.Contains(candidate)) return candidate;
            }
            catch { }
            return FontFamily.GenericMonospace.Name;
        }

        /// <summary>Шрифт интерфейса (размер в пикселях).</summary>
        public static Font Font(float pixelSize, FontStyle style = FontStyle.Regular)
            => new(FamilyName, Math.Max(1f, pixelSize) * 0.75f, style, GraphicsUnit.Point);

        /// <summary>Моноширинный шрифт для цифр и таблиц.</summary>
        public static Font Mono(float pixelSize, FontStyle style = FontStyle.Regular)
            => new(MonoName, Math.Max(1f, pixelSize) * 0.75f, style, GraphicsUnit.Point);

        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            var path = new GraphicsPath();
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { path.AddRectangle(r); return path; }

            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRound(Graphics g, RectangleF r, float radius, Color color)
        {
            using var path = RoundRect(r, radius);
            using var brush = new SolidBrush(color);
            g.FillPath(brush, path);
        }

        public static void FillRoundGradient(Graphics g, RectangleF r, float radius, Color c1, Color c2, float angle = 0f)
        {
            using var path = RoundRect(r, radius);
            using var brush = new LinearGradientBrush(new RectangleF(r.X - 2, r.Y - 2, r.Width + 4, r.Height + 4), c1, c2, angle);
            g.FillPath(brush, path);
        }

        public static void DrawRound(Graphics g, RectangleF r, float radius, Color color, float width = 1.5f)
        {
            using var path = RoundRect(r, radius);
            using var pen = new Pen(color, width);
            g.DrawPath(pen, path);
        }

        /// <summary>Мягкая тень/свечение под скруглённой панелью (несколько расширяющихся контуров).</summary>
        public static void Glow(Graphics g, RectangleF r, float radius, Color color, float spread = 14f, int layers = 4, int maxAlpha = 46)
        {
            for (int i = layers; i >= 1; i--)
            {
                float k = i / (float)layers;
                float pad = spread * k;
                var rr = RectangleF.Inflate(r, pad, pad);
                int alpha = (int)(maxAlpha * (1f - k * 0.7f));
                using var path = RoundRect(rr, radius + pad);
                using var b = new SolidBrush(Color.FromArgb(alpha, color));
                g.FillPath(b, path);
            }
        }

        /// <summary>Панель в едином стиле: тень, полупрозрачная заливка, тонкая рамка и блик сверху.</summary>
        public static void PanelCard(Graphics g, RectangleF r, float radius = 16f, bool glow = true, Color? accent = null)
        {
            Color acc = accent ?? Cyan;
            if (glow) Glow(g, r, radius, acc, 16f, 4, 34);
            using (var shadowPath = RoundRect(new RectangleF(r.X + 3, r.Y + 5, r.Width, r.Height), radius))
            using (var shadow = new SolidBrush(Color.FromArgb(90, 0, 0, 10)))
                g.FillPath(shadow, shadowPath);

            using (var path = RoundRect(r, radius))
            using (var fill = new LinearGradientBrush(
                new RectangleF(r.X, r.Y, r.Width, Math.Max(1f, r.Height + 1)),
                Color.FromArgb(232, 22, 18, 62), Color.FromArgb(224, 10, 8, 34), 90f))
                g.FillPath(fill, path);

            DrawRound(g, r, radius, Color.FromArgb(90, acc), 1.4f);

            // Тонкий блик по верхней кромке
            if (r.Width > 40f)
            {
                var line = new RectangleF(r.X + radius, r.Y + 1.5f, r.Width - radius * 2f, 1.2f);
                using var hi = new LinearGradientBrush(
                    new RectangleF(line.X, line.Y, Math.Max(1f, line.Width), 2f),
                    Color.FromArgb(0, 255, 255, 255), Color.FromArgb(70, 255, 255, 255), 0f);
                var blend = new ColorBlend(3)
                {
                    Colors = new[] { Color.FromArgb(0, 255, 255, 255), Color.FromArgb(85, 255, 255, 255), Color.FromArgb(0, 255, 255, 255) },
                    Positions = new[] { 0f, 0.5f, 1f }
                };
                hi.InterpolationColors = blend;
                g.FillRectangle(hi, line);
            }
        }

        /// <summary>Текст с мягкой тенью. Выравнивание задаётся прямоугольником.</summary>
        public static void DrawText(Graphics g, string text, Font font, Color color, RectangleF rect,
            StringAlignment hAlign = StringAlignment.Near, StringAlignment vAlign = StringAlignment.Near, bool shadow = true)
        {
            using var fmt = new StringFormat
            {
                Alignment = hAlign,
                LineAlignment = vAlign,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            };
            if (shadow)
            {
                using var sb = new SolidBrush(Color.FromArgb(color.A * 3 / 4, 0, 0, 8));
                var sr = new RectangleF(rect.X + 1.5f, rect.Y + 2f, rect.Width, rect.Height);
                g.DrawString(text, font, sb, sr, fmt);
            }
            using var brush = new SolidBrush(color);
            g.DrawString(text, font, brush, rect, fmt);
        }

        public static void TextGradient(Graphics g, string text, Font font, RectangleF rect, Color left, Color right,
            StringAlignment hAlign = StringAlignment.Center, bool glow = true)
        {
            using var fmt = new StringFormat { Alignment = hAlign, LineAlignment = StringAlignment.Center };
            if (glow)
            {
                using var glowBrush = new LinearGradientBrush(rect, Color.FromArgb(70, left), Color.FromArgb(70, right), 0f);
                for (int i = 0; i < 4; i++)
                {
                    float off = 3f + i * 2f;
                    foreach (var (dx, dy) in new[] { (off, 0f), (-off, 0f), (0f, off), (0f, -off) })
                        g.DrawString(text, font, glowBrush, new RectangleF(rect.X + dx, rect.Y + dy, rect.Width, rect.Height), fmt);
                }
            }
            using var shadow = new SolidBrush(Color.FromArgb(150, 0, 0, 10));
            g.DrawString(text, font, shadow, new RectangleF(rect.X + 3f, rect.Y + 4f, rect.Width, rect.Height), fmt);
            using var brush = new LinearGradientBrush(
                new RectangleF(rect.X - 4, rect.Y, rect.Width + 8, rect.Height), left, right, 0f);
            g.DrawString(text, font, brush, rect, fmt);
        }

        /// <summary>Небольшая «пилюля» с текстом (бейдж).</summary>
        public static void Pill(Graphics g, RectangleF rect, string text, Font font, Color accent, bool filled = false)
        {
            if (filled)
                FillRoundGradient(g, rect, rect.Height / 2f, accent, Color.FromArgb(255, accent.R / 2 + 40, accent.G / 2 + 10, accent.B));
            else
                FillRound(g, rect, rect.Height / 2f, Color.FromArgb(70, accent));
            DrawRound(g, rect, rect.Height / 2f, Color.FromArgb(190, accent), 1.2f);
            DrawText(g, text, font, filled ? Color.FromArgb(14, 10, 36) : accent, rect, StringAlignment.Center, StringAlignment.Center, shadow: false);
        }

        /// <summary>Сердечко (здоровье) — векторная форма.</summary>
        public static GraphicsPath HeartPath(float cx, float cy, float s)
        {
            var p = new GraphicsPath();
            p.AddBezier(cx, cy - 0.18f * s,
                cx - 0.10f * s, cy - 0.44f * s, cx - 0.54f * s, cy - 0.42f * s, cx - 0.5f * s, cy - 0.06f * s);
            p.AddBezier(cx - 0.5f * s, cy - 0.06f * s,
                cx - 0.47f * s, cy + 0.17f * s, cx - 0.2f * s, cy + 0.32f * s, cx, cy + 0.5f * s);
            p.AddBezier(cx, cy + 0.5f * s,
                cx + 0.2f * s, cy + 0.32f * s, cx + 0.47f * s, cy + 0.17f * s, cx + 0.5f * s, cy - 0.06f * s);
            p.AddBezier(cx + 0.5f * s, cy - 0.06f * s,
                cx + 0.54f * s, cy - 0.42f * s, cx + 0.10f * s, cy - 0.44f * s, cx, cy - 0.18f * s);
            p.CloseFigure();
            return p;
        }

        public static void DrawHeart(Graphics g, float cx, float cy, float s, bool filled, float pulse = 1f)
        {
            float scale = filled ? pulse : 1f;
            using var path = HeartPath(cx, cy, s * scale);
            if (filled)
            {
                using var glow = new SolidBrush(Color.FromArgb(48, 255, 80, 130));
                var gp = HeartPath(cx, cy, s * scale * 1.45f);
                g.FillPath(glow, gp);
                gp.Dispose();

                using var fill = new LinearGradientBrush(
                    new RectangleF(cx - s, cy - s, s * 2f, s * 2f),
                    Color.FromArgb(255, 120, 160), Color.FromArgb(240, 62, 130), 90f);
                g.FillPath(fill, path);
                using var pen = new Pen(Color.FromArgb(255, 220, 235), 1.4f);
                g.DrawPath(pen, path);
                using var hi = new SolidBrush(Color.FromArgb(150, 255, 255, 255));
                g.FillEllipse(hi, cx - s * 0.3f, cy - s * 0.28f, s * 0.2f, s * 0.16f);
            }
            else
            {
                using var fill = new SolidBrush(Color.FromArgb(90, 30, 26, 66));
                g.FillPath(fill, path);
                using var pen = new Pen(Color.FromArgb(130, 110, 116, 180), 1.4f);
                g.DrawPath(pen, path);
            }
        }

        /// <summary>Ромб (кристалл/жизнь).</summary>
        public static void DrawDiamond(Graphics g, float cx, float cy, float s, Color fill, Color border)
        {
            var pts = new[]
            {
                new PointF(cx, cy - s), new PointF(cx + s * 0.72f, cy),
                new PointF(cx, cy + s), new PointF(cx - s * 0.72f, cy)
            };
            using var b = new LinearGradientBrush(
                new RectangleF(cx - s, cy - s, s * 2f, s * 2f), Color.FromArgb(255, fill), Color.FromArgb(220, fill.R / 2, fill.G / 2, fill.B), 90f);
            using var pen = new Pen(border, 1.3f);
            g.FillPolygon(b, pts);
            g.DrawPolygon(pen, pts);
        }

        /// <summary>Полоса прогресса со скруглением.</summary>
        public static void Bar(Graphics g, RectangleF r, float value01, Color c1, Color c2)
        {
            FillRound(g, r, r.Height / 2f, Color.FromArgb(120, 16, 14, 48));
            float v = Math.Clamp(value01, 0f, 1f);
            if (v > 0.001f)
            {
                var fr = new RectangleF(r.X, r.Y, Math.Max(r.Height, r.Width * v), r.Height);
                FillRoundGradient(g, fr, r.Height / 2f, c1, c2);
            }
            DrawRound(g, r, r.Height / 2f, Color.FromArgb(90, 200, 210, 255), 1f);
        }

        /// <summary>Небольшой треугольный шеврон (стрелка влево/вправо).</summary>
        public static void DrawChevron(Graphics g, float cx, float cy, float size, bool pointingLeft, Color color)
        {
            float dir = pointingLeft ? -1f : 1f;
            var pts = new[]
            {
                new PointF(cx + dir * size * 0.55f, cy),
                new PointF(cx - dir * size * 0.45f, cy - size),
                new PointF(cx - dir * size * 0.45f, cy + size)
            };
            using var b = new SolidBrush(color);
            g.FillPolygon(b, pts);
        }

        /// <summary>Тёмная виньетка по краям кадра.</summary>
        public static void Vignette(Graphics g, int sw, int sh, int strength = 110)
        {
            using var path = new GraphicsPath();
            path.AddEllipse(-sw * 0.12f, -sh * 0.14f, sw * 1.24f, sh * 1.28f);
            using var brush = new PathGradientBrush(path)
            {
                CenterColor = Color.FromArgb(0, 2, 0, 14),
                SurroundColors = new[] { Color.FromArgb(strength, 2, 0, 14) },
                CenterPoint = new PointF(sw / 2f, sh / 2f),
                FocusScales = new PointF(0.42f, 0.42f)
            };
            g.FillRectangle(brush, 0, 0, sw, sh);
        }
    }
}
