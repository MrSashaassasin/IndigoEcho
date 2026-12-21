using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;
using IndigoEcho.Core;

namespace IndigoEcho.UI
{
    public enum MenuAction { Play, Continue, Leaderboard, MusicVolume, SfxVolume, Fullscreen, Exit }

    /// <summary>
    /// Главное меню игры с анимированным фоном, выбором пунктов клавиатурой/мышью/геймпадом.
    /// </summary>
    public sealed class MenuScreen : IDisposable
    {
        private sealed class MenuItem
        {
            public MenuAction Action;
            public string Label = "";
        }

        private readonly Image? _bg;
        private readonly Image? _crystal;
        private readonly List<MenuItem> _items = new();
        private RectangleF[] _itemRects = Array.Empty<RectangleF>();

        private readonly Font _fTitle    = UiKit.Font(106, FontStyle.Bold);
        private readonly Font _fSubtitle = UiKit.Font(15, FontStyle.Regular);
        private readonly Font _fItem     = UiKit.Font(23, FontStyle.Bold);
        private readonly Font _fHint     = UiKit.Font(14, FontStyle.Regular);
        private readonly Font _fTiny     = UiKit.Font(12, FontStyle.Regular);
        private readonly Font _fBadge    = UiKit.Font(12, FontStyle.Bold);

        private float _time;
        private bool _fullscreen;

        public int SelectedIndex { get; private set; }
        public int ItemCount => _items.Count;
        public bool IsFullscreen { get => _fullscreen; set { _fullscreen = value; UpdateVolumeText(); } }

        public MenuScreen(Image? bg, Image? crystal)
        {
            _bg = bg;
            _crystal = crystal;
            SelectedIndex = 0;
            Rebuild();
        }

        private void Rebuild()
        {
            MenuAction? keep = SelectedIndex >= 0 && SelectedIndex < _items.Count ? _items[SelectedIndex].Action : null;
            _items.Clear();
            _items.Add(new MenuItem { Action = MenuAction.Play, Label = "ИГРАТЬ" });
            if (SaveSystem.Exists())
                _items.Add(new MenuItem { Action = MenuAction.Continue, Label = "ПРОДОЛЖИТЬ" });
            _items.Add(new MenuItem { Action = MenuAction.Leaderboard, Label = "РЕКОРДЫ" });
            _items.Add(new MenuItem { Action = MenuAction.MusicVolume, Label = "" });
            _items.Add(new MenuItem { Action = MenuAction.SfxVolume, Label = "" });
            _items.Add(new MenuItem { Action = MenuAction.Fullscreen, Label = "" });
            _items.Add(new MenuItem { Action = MenuAction.Exit, Label = "ВЫХОД" });

            UpdateVolumeText();

            if (keep.HasValue)
            {
                int idx = _items.FindIndex(i => i.Action == keep.Value);
                if (idx >= 0) SelectedIndex = idx;
            }
            SelectedIndex = Math.Clamp(SelectedIndex, 0, _items.Count - 1);
        }

        /// <summary>Перечитывает настройки и наличие сохранения (вызывается при входе в меню).</summary>
        public void Refresh()
        {
            MenuAction? keep = SelectedIndex >= 0 && SelectedIndex < _items.Count ? _items[SelectedIndex].Action : null;
            bool hasContinue = _items.Any(i => i.Action == MenuAction.Continue);
            if (hasContinue != SaveSystem.Exists())
                Rebuild();
            else
                UpdateVolumeText();

            if (keep.HasValue)
            {
                int idx = _items.FindIndex(i => i.Action == keep.Value);
                if (idx >= 0) SelectedIndex = idx;
            }
            SelectedIndex = Math.Clamp(SelectedIndex, 0, _items.Count - 1);
        }

        public void UpdateVolumeText()
        {
            foreach (var it in _items)
            {
                switch (it.Action)
                {
                    case MenuAction.MusicVolume:
                        it.Label = $"МУЗЫКА: {AudioManager.Instance.MusicVolume}%";
                        break;
                    case MenuAction.SfxVolume:
                        it.Label = $"ЗВУКИ: {AudioManager.Instance.SfxVolume}%";
                        break;
                    case MenuAction.Fullscreen:
                        it.Label = $"ПОЛНЫЙ ЭКРАН: {(_fullscreen ? "ВКЛ" : "ВЫКЛ")}";
                        break;
                }
            }
        }

        public void Update(float dt) => _time += dt;

        private MenuItem? Selected => SelectedIndex >= 0 && SelectedIndex < _items.Count ? _items[SelectedIndex] : null;

        private static bool IsAdjustable(MenuAction a)
            => a == MenuAction.MusicVolume || a == MenuAction.SfxVolume || a == MenuAction.Fullscreen;

        private static void Adjust(MenuAction a, int direction)
        {
            var audio = AudioManager.Instance;
            switch (a)
            {
                case MenuAction.MusicVolume:
                    audio.MusicVolume = Math.Clamp(audio.MusicVolume + direction * 10, 0, 100);
                    break;
                case MenuAction.SfxVolume:
                    audio.SfxVolume = Math.Clamp(audio.SfxVolume + direction * 10, 0, 100);
                    break;
            }
        }

        public void HandleKey(Keys k)
        {
            if (_items.Count == 0) return;

            if (k == Keys.Up || k == Keys.W)
            {
                SelectedIndex--;
                if (SelectedIndex < 0) SelectedIndex = _items.Count - 1;
            }
            else if (k == Keys.Down || k == Keys.S)
            {
                SelectedIndex++;
                if (SelectedIndex >= _items.Count) SelectedIndex = 0;
            }

            var sel = Selected;
            if (sel == null) return;

            if (IsAdjustable(sel.Action))
            {
                if (k == Keys.Left || k == Keys.A) Adjust(sel.Action, -1);
                if (k == Keys.Right || k == Keys.D) Adjust(sel.Action, +1);
                UpdateVolumeText();
            }
        }

        /// <summary>Действие выбранного пункта (Enter/Space/клик/геймпад A).</summary>
        public MenuAction Activate()
        {
            var sel = Selected;
            if (sel == null) return MenuAction.Play;
            if (sel.Action == MenuAction.MusicVolume || sel.Action == MenuAction.SfxVolume)
            {
                // Повторное нажатие Enter по строке громкости увеличивает её на 10% (по кругу)
                var audio = AudioManager.Instance;
                if (sel.Action == MenuAction.MusicVolume)
                    audio.MusicVolume = audio.MusicVolume >= 100 ? 0 : audio.MusicVolume + 10;
                else
                    audio.SfxVolume = audio.SfxVolume >= 100 ? 0 : audio.SfxVolume + 10;
                UpdateVolumeText();
            }
            return sel.Action;
        }

        // ------------------------------------------------------------------
        // Мышь
        // ------------------------------------------------------------------

        public bool HandleMouseMove(float x, float y)
        {
            for (int i = 0; i < _itemRects.Length && i < _items.Count; i++)
            {
                if (_itemRects[i].Contains(x, y))
                {
                    if (SelectedIndex != i) { SelectedIndex = i; return true; }
                    return false;
                }
            }
            return false;
        }

        public MenuAction? HandleClick(float x, float y)
        {
            for (int i = 0; i < _itemRects.Length && i < _items.Count; i++)
            {
                if (_itemRects[i].Contains(x, y))
                {
                    SelectedIndex = i;
                    return Activate();
                }
            }
            return null;
        }

        // ------------------------------------------------------------------
        // Отрисовка
        // ------------------------------------------------------------------

        public void Draw(Graphics g, int sw, int sh)
        {
            var oldSmoothing = g.SmoothingMode;
            var oldText = g.TextRenderingHint;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            DrawBackground(g, sw, sh);

            // Заголовок
            float titleY = 44f;
            float titleH = 128f;
            var titleRect = new RectangleF(0, titleY, sw, titleH);
            UiKit.TextGradient(g, "INDIGO ECHO", _fTitle, titleRect, UiKit.Pink, UiKit.Cyan, StringAlignment.Center, glow: true);

            // Кристаллы-украшения по бокам заголовка
            if (_crystal != null)
            {
                float bob1 = MathF.Sin(_time * 1.8f) * 6f;
                float bob2 = MathF.Sin(_time * 1.8f + 1.4f) * 6f;
                DrawCrystalDecoration(g, sw * 0.5f - 392f, titleY + titleH * 0.52f + bob1, 44f, _time);
                DrawCrystalDecoration(g, sw * 0.5f + 392f, titleY + titleH * 0.52f + bob2, 44f, -_time);
            }

            UiKit.DrawText(g, "Н Е О Н   •   Э Х О   •   П Р И К Л Ю Ч Е Н И Е", _fSubtitle,
                Color.FromArgb(205, 170, 210, 255), new RectangleF(0, titleY + titleH - 6f, sw, 26f),
                StringAlignment.Center, StringAlignment.Center);

            // Панель меню
            int n = _items.Count;
            const float rowH = 46f;
            const float panelW = 560f;
            float panelH = n * rowH + 28f;
            float panelX = (sw - panelW) / 2f;
            float panelY = 232f;
            var panelRect = new RectangleF(panelX, panelY, panelW, panelH);
            UiKit.PanelCard(g, panelRect, 18f, glow: true, accent: UiKit.Cyan);

            _itemRects = new RectangleF[n];
            for (int i = 0; i < n; i++)
            {
                var item = _items[i];
                bool sel = i == SelectedIndex;
                var rect = new RectangleF(panelX + 16f, panelY + 14f + i * rowH, panelW - 32f, rowH - 4f);
                _itemRects[i] = rect;

                if (sel)
                {
                    // Подсветка выбранного пункта
                    using (var glowPath = UiKit.RoundRect(RectangleF.Inflate(rect, 4f, 4f), 16f))
                    using (var glowBrush = new SolidBrush(Color.FromArgb(56, UiKit.Pink)))
                        g.FillPath(glowBrush, glowPath);
                    UiKit.FillRoundGradient(g, rect, 12f, Color.FromArgb(245, 255, 92, 196), Color.FromArgb(240, 128, 108, 255), 0f);
                    using var path = UiKit.RoundRect(rect, 12f);
                    using var hl = new LinearGradientBrush(rect, Color.FromArgb(70, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f);
                    g.FillPath(hl, path);

                    UiKit.DrawText(g, item.Label, _fItem, Color.FromArgb(18, 10, 40), rect, StringAlignment.Center, StringAlignment.Center, shadow: false);

                    if (IsAdjustable(item.Action))
                    {
                        UiKit.DrawChevron(g, rect.X + 26f, rect.Y + rect.Height / 2f, 7f, pointingLeft: true, Color.FromArgb(18, 10, 40));
                        UiKit.DrawChevron(g, rect.Right - 26f, rect.Y + rect.Height / 2f, 7f, pointingLeft: false, Color.FromArgb(18, 10, 40));
                    }
                    else
                    {
                        UiKit.DrawDiamond(g, rect.X + 26f, rect.Y + rect.Height / 2f, 6.5f, UiKit.Gold, Color.FromArgb(255, 255, 240, 190));
                        UiKit.DrawDiamond(g, rect.Right - 26f, rect.Y + rect.Height / 2f, 6.5f, UiKit.Gold, Color.FromArgb(255, 255, 240, 190));
                    }
                }
                else
                {
                    float pulse = 0.82f + 0.18f * MathF.Sin(_time * 2.2f + i);
                    UiKit.DrawText(g, item.Label, _fItem, Color.FromArgb(232, 226, 232, 255), rect, StringAlignment.Center, StringAlignment.Center);
                    if (IsAdjustable(item.Action))
                    {
                        UiKit.DrawChevron(g, rect.X + 26f, rect.Y + rect.Height / 2f, 6f, pointingLeft: true, Color.FromArgb((int)(110 * pulse), 150, 200, 255));
                        UiKit.DrawChevron(g, rect.Right - 26f, rect.Y + rect.Height / 2f, 6f, pointingLeft: false, Color.FromArgb((int)(110 * pulse), 150, 200, 255));
                    }
                }
            }

            // Бейдж «есть сохранение»
            if (_items.Any(i => i.Action == MenuAction.Continue))
            {
                var badge = new RectangleF(panelX + panelW - 150f, panelY - 16f, 142f, 26f);
                UiKit.Pill(g, badge, "ЕСТЬ СОХРАНЕНИЕ", _fBadge, UiKit.Green, filled: false);
            }

            // Подсказки внизу
            float hintsY = sh - 70f;
            var hintsRect = new RectangleF(0, hintsY, sw, 24f);
            UiKit.DrawText(g, "W / S  или  ↑ ↓ — выбор      A / D  или  ← → — изменить      ENTER — подтвердить      F11 — полный экран",
                _fHint, Color.FromArgb(205, 165, 176, 226), hintsRect, StringAlignment.Center, StringAlignment.Center);
            UiKit.DrawText(g, "Indigo Echo 2.0   •   Малахов А.А., гр. 424-1, ТУСУР 2026   •   поддерживается геймпад",
                _fTiny, Color.FromArgb(120, 150, 160, 210), new RectangleF(0, sh - 38f, sw, 20f), StringAlignment.Center, StringAlignment.Center);

            g.TextRenderingHint = oldText;
            g.SmoothingMode = oldSmoothing;
        }

        private void DrawCrystalDecoration(Graphics g, float cx, float cy, float size, float phase)
        {
            if (_crystal == null) return;
            float pulse = 0.85f + 0.15f * MathF.Sin(phase * 2.1f);
            using (var halo = new SolidBrush(Color.FromArgb((int)(50 + 40 * pulse), 255, 90, 200)))
                g.FillEllipse(halo, cx - size * 0.95f, cy - size * 0.95f, size * 1.9f, size * 1.9f);
            using (var halo2 = new SolidBrush(Color.FromArgb((int)(36 + 30 * pulse), 110, 230, 255)))
                g.FillEllipse(halo2, cx - size * 0.65f, cy - size * 0.65f, size * 1.3f, size * 1.3f);
            float w = size * 2f * (0.94f + 0.06f * MathF.Sin(phase * 1.3f));
            float h = size * 2f;
            g.DrawImage(_crystal, new RectangleF(cx - w / 2f, cy - h / 2f, w, h));
        }

        private void DrawBackground(Graphics g, int sw, int sh)
        {
            if (_bg != null)
            {
                var oldInterp = g.InterpolationMode;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(_bg, new Rectangle(0, 0, sw, sh));
                g.PixelOffsetMode = PixelOffsetMode.Default;
                g.InterpolationMode = oldInterp;
            }
            else
            {
                using var bg = new LinearGradientBrush(new Rectangle(0, 0, sw, sh), Color.FromArgb(8, 6, 34), Color.FromArgb(44, 18, 92), 90f);
                g.FillRectangle(bg, 0, 0, sw, sh);
            }

            // Затемняющий градиент для читаемости
            using (var dim = new LinearGradientBrush(new Rectangle(0, 0, sw, sh),
                Color.FromArgb(70, 6, 4, 26), Color.FromArgb(190, 6, 4, 26), 90f))
                g.FillRectangle(dim, 0, 0, sw, sh);

            // Аврора — три медленно дрейфующие цветные полосы
            Color[] auroraColors = { UiKit.Cyan, UiKit.Pink, UiKit.Violet };
            for (int i = 0; i < 3; i++)
            {
                float bandW = sw * 0.62f;
                float x = ((_time * (16f + i * 7f) + i * 420f) % (sw + bandW)) - bandW * 0.8f;
                float y = sh * (0.12f + i * 0.13f) + MathF.Sin(_time * 0.35f + i * 1.7f) * 22f;
                var rect = new RectangleF(x, y, bandW, 120f + i * 26f);
                using var brush = new LinearGradientBrush(RectangleF.Inflate(rect, 2f, 2f),
                    Color.FromArgb(0, auroraColors[i]), Color.FromArgb(46, auroraColors[i]), 0f);
                var blend = new ColorBlend(5)
                {
                    Colors = new[]
                    {
                        Color.FromArgb(0, auroraColors[i]), Color.FromArgb(26, auroraColors[i]),
                        Color.FromArgb(48, auroraColors[i]), Color.FromArgb(26, auroraColors[i]),
                        Color.FromArgb(0, auroraColors[i])
                    },
                    Positions = new[] { 0f, 0.25f, 0.5f, 0.75f, 1f }
                };
                brush.InterpolationColors = blend;
                g.FillEllipse(brush, rect);
            }

            // Мерцающие звёзды
            for (int i = 0; i < 78; i++)
            {
                float rx = Hash(i * 3.17f);
                float ry = Hash(i * 7.91f + 5.3f) * 0.82f;
                float speed = 0.7f + Hash(i * 1.37f + 2f) * 1.9f;
                float tw = 0.5f + 0.5f * MathF.Sin(_time * speed * 1.6f + i * 1.9f);
                int alpha = (int)(40 + 150 * tw);
                if (i % 5 == 0) alpha /= 2;
                float size = (i % 6 == 0) ? 3f : 2f;
                using var star = new SolidBrush(i % 4 == 0
                    ? Color.FromArgb(alpha, 255, 140, 225)
                    : Color.FromArgb(alpha, 150, 235, 255));
                g.FillRectangle(star, rx * sw, ry * sh, size, size);
            }

            // Виньетка
            UiKit.Vignette(g, sw, sh, 130);
        }

        private static float Hash(float n)
        {
            float s = MathF.Sin(n * 12.9898f) * 43758.5453f;
            return s - MathF.Floor(s);
        }

        public void Dispose()
        {
            _fTitle.Dispose();
            _fSubtitle.Dispose();
            _fItem.Dispose();
            _fHint.Dispose();
            _fTiny.Dispose();
            _fBadge.Dispose();
        }
    }
}
