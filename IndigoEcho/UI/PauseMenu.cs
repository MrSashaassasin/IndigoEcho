using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using IndigoEcho.Core;

namespace IndigoEcho.UI
{
    public enum PauseAction { Resume, Restart, MusicVolume, SfxVolume, ToMenu }

    /// <summary>Интерактивное меню паузы.</summary>
    public sealed class PauseMenu : IDisposable
    {
        private sealed class Item
        {
            public PauseAction Action;
            public string Label = "";
        }

        private readonly List<Item> _items = new()
        {
            new Item { Action = PauseAction.Resume },
            new Item { Action = PauseAction.Restart, Label = "НАЧАТЬ УРОВЕНЬ ЗАНОВО" },
            new Item { Action = PauseAction.MusicVolume },
            new Item { Action = PauseAction.SfxVolume },
            new Item { Action = PauseAction.ToMenu, Label = "ВЫХОД В МЕНЮ" }
        };
        private RectangleF[] _rects = Array.Empty<RectangleF>();

        private readonly Font _fTitle = UiKit.Font(56, FontStyle.Bold);
        private readonly Font _fSub   = UiKit.Font(15, FontStyle.Regular);
        private readonly Font _fItem  = UiKit.Font(22, FontStyle.Bold);
        private readonly Font _fHint  = UiKit.Font(14, FontStyle.Regular);
        private readonly Font _fTiny  = UiKit.Font(11, FontStyle.Bold);

        private float _time;
        public int SelectedIndex { get; private set; }

        public PauseMenu()
        {
            UpdateLabels();
        }

        public void Reset()
        {
            SelectedIndex = 0;
            UpdateLabels();
        }

        public void Update(float dt) => _time += dt;

        public void UpdateLabels()
        {
            foreach (var it in _items)
            {
                switch (it.Action)
                {
                    case PauseAction.Resume:      it.Label = "ПРОДОЛЖИТЬ"; break;
                    case PauseAction.Restart:     it.Label = "НАЧАТЬ УРОВЕНЬ ЗАНОВО"; break;
                    case PauseAction.MusicVolume: it.Label = $"МУЗЫКА: {AudioManager.Instance.MusicVolume}%"; break;
                    case PauseAction.SfxVolume:   it.Label = $"ЗВУКИ: {AudioManager.Instance.SfxVolume}%"; break;
                    case PauseAction.ToMenu:      it.Label = "ВЫХОД В МЕНЮ"; break;
                }
            }
        }

        private static bool IsAdjustable(PauseAction a) => a == PauseAction.MusicVolume || a == PauseAction.SfxVolume;

        private static void Adjust(PauseAction a, int direction)
        {
            var audio = AudioManager.Instance;
            if (a == PauseAction.MusicVolume) audio.MusicVolume = Math.Clamp(audio.MusicVolume + direction * 10, 0, 100);
            else if (a == PauseAction.SfxVolume) audio.SfxVolume = Math.Clamp(audio.SfxVolume + direction * 10, 0, 100);
        }

        private Item Current => _items[Math.Clamp(SelectedIndex, 0, _items.Count - 1)];

        public void HandleKey(Keys k)
        {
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

            var cur = Current;
            if (IsAdjustable(cur.Action))
            {
                if (k == Keys.Left || k == Keys.A) Adjust(cur.Action, -1);
                if (k == Keys.Right || k == Keys.D) Adjust(cur.Action, +1);
                UpdateLabels();
            }
        }

        public PauseAction Activate()
        {
            var cur = Current;
            if (IsAdjustable(cur.Action))
            {
                var audio = AudioManager.Instance;
                if (cur.Action == PauseAction.MusicVolume) audio.MusicVolume = audio.MusicVolume >= 100 ? 0 : audio.MusicVolume + 10;
                else audio.SfxVolume = audio.SfxVolume >= 100 ? 0 : audio.SfxVolume + 10;
                UpdateLabels();
            }
            return cur.Action;
        }

        public bool HandleMouseMove(float x, float y)
        {
            for (int i = 0; i < _rects.Length && i < _items.Count; i++)
                if (_rects[i].Contains(x, y) && SelectedIndex != i) { SelectedIndex = i; return true; }
            return false;
        }

        public PauseAction? HandleClick(float x, float y)
        {
            for (int i = 0; i < _rects.Length && i < _items.Count; i++)
                if (_rects[i].Contains(x, y)) { SelectedIndex = i; return Activate(); }
            return null;
        }

        public void Draw(Graphics g, int sw, int sh)
        {
            var oldSmoothing = g.SmoothingMode;
            var oldText = g.TextRenderingHint;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            // Затемнение фона
            using (var ov = new SolidBrush(Color.FromArgb(150, 5, 4, 20)))
                g.FillRectangle(ov, 0, 0, sw, sh);

            int n = _items.Count;
            const float rowH = 48f;
            const float cardW = 560f;
            float cardH = 132f + n * rowH + 54f;
            var card = new RectangleF((sw - cardW) / 2f, (sh - cardH) / 2f, cardW, cardH);
            UiKit.PanelCard(g, card, 22f, glow: true, accent: UiKit.Cyan);

            UiKit.FillRoundGradient(g, new RectangleF(card.X + 26f, card.Y + 20f, card.Width - 52f, 4f), 2f, UiKit.Cyan, UiKit.Pink);

            UiKit.TextGradient(g, "ПАУЗА", _fTitle,
                new RectangleF(card.X + 20f, card.Y + 34f, card.Width - 40f, 68f),
                UiKit.Cyan, UiKit.Violet, StringAlignment.Center, glow: true);
            UiKit.DrawText(g, "Уровень приостановлен — таймер остановлен", _fSub, Color.FromArgb(210, 190, 200, 240),
                new RectangleF(card.X + 20f, card.Y + 100f, card.Width - 40f, 22f), StringAlignment.Center, StringAlignment.Center);

            _rects = new RectangleF[n];
            float startY = card.Y + 132f;
            for (int i = 0; i < n; i++)
            {
                var item = _items[i];
                bool sel = i == SelectedIndex;
                var rect = new RectangleF(card.X + 28f, startY + i * rowH, card.Width - 56f, rowH - 6f);
                _rects[i] = rect;

                if (sel)
                {
                    using (var glowPath = UiKit.RoundRect(RectangleF.Inflate(rect, 4f, 4f), 16f))
                    using (var glowBrush = new SolidBrush(Color.FromArgb(54, UiKit.Pink)))
                        g.FillPath(glowBrush, glowPath);
                    UiKit.FillRoundGradient(g, rect, 12f, Color.FromArgb(245, 86, 228, 255), Color.FromArgb(240, 255, 92, 196), 0f);
                    UiKit.DrawText(g, item.Label, _fItem, Color.FromArgb(18, 10, 40), rect, StringAlignment.Center, StringAlignment.Center, shadow: false);
                    if (IsAdjustable(item.Action))
                    {
                        UiKit.DrawChevron(g, rect.X + 26f, rect.Y + rect.Height / 2f, 7f, true, Color.FromArgb(18, 10, 40));
                        UiKit.DrawChevron(g, rect.Right - 26f, rect.Y + rect.Height / 2f, 7f, false, Color.FromArgb(18, 10, 40));
                    }
                }
                else
                {
                    UiKit.DrawText(g, item.Label, _fItem, Color.FromArgb(228, 226, 234, 255), rect, StringAlignment.Center, StringAlignment.Center);
                    if (IsAdjustable(item.Action))
                    {
                        UiKit.DrawChevron(g, rect.X + 26f, rect.Y + rect.Height / 2f, 6f, true, Color.FromArgb(120, 150, 200, 255));
                        UiKit.DrawChevron(g, rect.Right - 26f, rect.Y + rect.Height / 2f, 6f, false, Color.FromArgb(120, 150, 200, 255));
                    }
                }
            }

            UiKit.DrawText(g, "W / S — выбор      A / D — изменить      ENTER — подтвердить      ESC — продолжить",
                _fHint, Color.FromArgb(200, 165, 176, 226),
                new RectangleF(card.X + 16f, card.Bottom - 40f, card.Width - 32f, 22f), StringAlignment.Center, StringAlignment.Center);

            g.TextRenderingHint = oldText;
            g.SmoothingMode = oldSmoothing;
        }

        public void Dispose()
        {
            _fTitle.Dispose();
            _fSub.Dispose();
            _fItem.Dispose();
            _fHint.Dispose();
            _fTiny.Dispose();
        }
    }
}
