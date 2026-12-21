using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using IndigoEcho.Core;

namespace IndigoEcho.UI
{
    /// <summary>
    /// Таблица рекордов. Хранит реальные результаты игрока (топ-10) в records.json
    /// через RecordStore и подсвечивает только что добавленную запись.
    /// </summary>
    public class LeaderboardScreen : IDisposable
    {
        private List<ScoreEntry> _entries = new();
        private ScoreEntry? _highlight;
        private int _highlightRank;
        private bool _isNewBest;
        private float _time;

        private readonly Font _fTitle  = UiKit.Font(44, FontStyle.Bold);
        private readonly Font _fSub    = UiKit.Font(15, FontStyle.Regular);
        private readonly Font _fHeader = UiKit.Font(12, FontStyle.Bold);
        private readonly Font _fRow    = UiKit.Font(18, FontStyle.Bold);
        private readonly Font _fMono   = UiKit.Mono(19, FontStyle.Bold);
        private readonly Font _fRank   = UiKit.Mono(17, FontStyle.Bold);
        private readonly Font _fBadge  = UiKit.Font(12, FontStyle.Bold);
        private readonly Font _fHint   = UiKit.Font(15, FontStyle.Regular);
        private readonly Font _fBig    = UiKit.Font(28, FontStyle.Bold);
        private readonly Font _fTiny   = UiKit.Font(12, FontStyle.Bold);

        /// <summary>Текущий список рекордов (отсортирован по убыванию очков).</summary>
        public IReadOnlyList<ScoreEntry> Entries => _entries;
        /// <summary>Список рекордов в виде пар (имя, очки) — удобно для тестов и отчётов.</summary>
        public IReadOnlyList<(string Name, int Score)> Scores
            => _entries.Select(e => (e.Name, e.Score)).ToList();
        public int HighlightRank => _highlightRank;
        public bool IsNewBest => _isNewBest;

        /// <summary>Показать таблицу без добавления результата.</summary>
        public void Show()
        {
            _entries = RecordStore.Load();
            _highlight = null;
            _highlightRank = 0;
            _isNewBest = false;
        }

        /// <summary>Добавить результат игрока в хранилище и показать обновлённую таблицу.</summary>
        public RecordSubmitResult SubmitAndShow(int score, int crystals)
        {
            var result = RecordStore.Submit(score, crystals);
            Apply(result);
            return result;
        }

        /// <summary>Применить готовый результат добавления записи.</summary>
        public void Apply(RecordSubmitResult result)
        {
            _entries = result.Top?.ToList() ?? new List<ScoreEntry>();
            _highlight = result.Entry;
            _highlightRank = result.Rank;
            _isNewBest = result.IsNewBest;
        }

        /// <summary>Совместимость со старым API: playerScore &gt; 0 — добавить результат, иначе просто показать.</summary>
        public void Generate(int playerScore, int crystals = 0)
        {
            if (playerScore > 0) SubmitAndShow(playerScore, crystals);
            else Show();
        }

        public void Update(float dt) => _time += dt;

        public void Draw(Graphics g, int sw, int sh)
        {
            var oldSmoothing = g.SmoothingMode;
            var oldText = g.TextRenderingHint;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            DrawBackdrop(g, sw, sh);

            const float cardW = 900f, cardH = 680f;
            var card = new RectangleF((sw - cardW) / 2f, (sh - cardH) / 2f, cardW, cardH);
            UiKit.PanelCard(g, card, 24f, glow: true, accent: UiKit.Cyan);
            UiKit.FillRoundGradient(g, new RectangleF(card.X + 28f, card.Y + 20f, card.Width - 56f, 4f), 2f, UiKit.Cyan, UiKit.Pink);

            UiKit.TextGradient(g, "ТАБЛИЦА РЕКОРДОВ", _fTitle,
                new RectangleF(card.X + 20f, card.Y + 34f, card.Width - 40f, 56f),
                UiKit.Pink, UiKit.Cyan, StringAlignment.Center, glow: true);
            UiKit.DrawText(g, "Лучшие результаты сохраняются на этом компьютере", _fSub, Color.FromArgb(200, 176, 186, 232),
                new RectangleF(card.X + 20f, card.Y + 92f, card.Width - 40f, 22f), StringAlignment.Center, StringAlignment.Center);

            if (_isNewBest && _highlight != null)
            {
                var badge = new RectangleF(card.Right - 196f, card.Y + 34f, 168f, 30f);
                float pulse = 0.75f + 0.25f * MathF.Sin(_time * 5f);
                UiKit.FillRound(g, RectangleF.Inflate(badge, 3f, 3f), 18f, Color.FromArgb((int)(50 * pulse), UiKit.Gold));
                UiKit.Pill(g, badge, "★ НОВЫЙ РЕКОРД!", _fBadge, UiKit.Gold, filled: true);
            }

            // Шапка таблицы
            float headerY = card.Y + 128f;
            DrawHeader(g, card, headerY);
            using (var linePen = new Pen(Color.FromArgb(90, 140, 180, 255), 1.3f))
                g.DrawLine(linePen, card.X + 34f, headerY + 26f, card.Right - 34f, headerY + 26f);

            if (_entries.Count == 0)
            {
                DrawEmptyState(g, card, headerY + 60f);
            }
            else
            {
                float rowY = headerY + 34f;
                const float rowH = 40f;
                for (int i = 0; i < _entries.Count && i < RecordStore.MaxEntries; i++)
                {
                    var e = _entries[i];
                    bool isHighlight = _highlight != null &&
                        (ReferenceEquals(e, _highlight) || (e.Name == _highlight.Name && e.Score == _highlight.Score && e.Date == _highlight.Date && i == Math.Clamp(_highlightRank - 1, 0, _entries.Count - 1)));
                    DrawRow(g, card, new RectangleF(card.X + 28f, rowY + i * rowH, card.Width - 56f, rowH - 4f), i + 1, e, isHighlight);
                }
            }

            // Примечание под таблицей
            float noteY = card.Y + 582f;
            if (_highlight != null)
            {
                if (_highlightRank > RecordStore.MaxEntries)
                {
                    UiKit.DrawText(g, $"Ваш результат: {_highlight.Score} очк. ({_highlight.Crystals} крист.) — место {_highlightRank}. До топ-10 не хватило чуть-чуть!",
                        _fBadge, UiKit.Orange, new RectangleF(card.X + 30f, noteY, card.Width - 60f, 24f), StringAlignment.Center, StringAlignment.Center);
                }
                else
                {
                    UiKit.DrawText(g, $"Ваш результат: {_highlight.Score} очк. ({_highlight.Crystals} крист.) — место #{_highlightRank} в таблице",
                        _fBadge, UiKit.Cyan, new RectangleF(card.X + 30f, noteY, card.Width - 60f, 24f), StringAlignment.Center, StringAlignment.Center);
                }
            }
            else if (_entries.Count > 0)
            {
                var best = _entries[0];
                UiKit.DrawText(g, $"Лучший результат: {best.Score} очк. ({best.Crystals} крист.) — {best.Date:dd.MM.yyyy}",
                    _fBadge, UiKit.Muted, new RectangleF(card.X + 30f, noteY, card.Width - 60f, 24f), StringAlignment.Center, StringAlignment.Center);
            }

            var hintRect = new RectangleF(card.X + 80f, card.Bottom - 62f, card.Width - 160f, 38f);
            UiKit.FillRound(g, hintRect, 19f, Color.FromArgb(120, UiKit.Cyan));
            UiKit.DrawRound(g, hintRect, 19f, Color.FromArgb(200, UiKit.Cyan), 1.3f);
            UiKit.DrawText(g, "[ENTER] / [ESC] / клик — вернуться в меню", _fBadge, Color.FromArgb(245, 240, 246, 255),
                hintRect, StringAlignment.Center, StringAlignment.Center);

            g.TextRenderingHint = oldText;
            g.SmoothingMode = oldSmoothing;
        }

        private void DrawHeader(Graphics g, RectangleF card, float y)
        {
            var rect = new RectangleF(card.X + 28f, y, card.Width - 56f, 24f);
            UiKit.DrawText(g, "#", _fHeader, UiKit.Muted, new RectangleF(rect.X, rect.Y, 54f, rect.Height), StringAlignment.Center, StringAlignment.Center);
            UiKit.DrawText(g, "ИГРОК", _fHeader, UiKit.Muted, new RectangleF(rect.X + 86f, rect.Y, 220f, rect.Height), StringAlignment.Near, StringAlignment.Center);
            UiKit.DrawText(g, "КРИСТАЛЛЫ", _fHeader, UiKit.Muted, new RectangleF(rect.X + 390f, rect.Y, 110f, rect.Height), StringAlignment.Far, StringAlignment.Center);
            UiKit.DrawText(g, "ОЧКИ", _fHeader, UiKit.Muted, new RectangleF(rect.X + 540f, rect.Y, 140f, rect.Height), StringAlignment.Far, StringAlignment.Center);
            UiKit.DrawText(g, "ДАТА", _fHeader, UiKit.Muted, new RectangleF(rect.X + 704f, rect.Y, 140f, rect.Height), StringAlignment.Far, StringAlignment.Center);
        }

        private void DrawRow(Graphics g, RectangleF card, RectangleF row, int rank, ScoreEntry e, bool highlight)
        {
            if (highlight)
            {
                using (var glowPath = UiKit.RoundRect(RectangleF.Inflate(row, 5f, 5f), 16f))
                using (var glowBrush = new SolidBrush(Color.FromArgb(50, UiKit.Pink)))
                    g.FillPath(glowBrush, glowPath);
                UiKit.FillRoundGradient(g, row, 12f, Color.FromArgb(240, 255, 92, 196), Color.FromArgb(235, 130, 108, 255), 0f);
            }
            else if (rank % 2 == 0)
            {
                UiKit.FillRound(g, row, 12f, Color.FromArgb(70, 40, 36, 100));
            }

            Color rankColor = rank switch
            {
                1 => UiKit.Gold,
                2 => Color.FromArgb(206, 216, 236),
                3 => Color.FromArgb(222, 152, 96),
                _ => UiKit.Muted
            };
            if (highlight) rankColor = Color.FromArgb(18, 10, 40);

            // Бейдж места
            if (rank <= 3 && !highlight)
            {
                using var halo = new SolidBrush(Color.FromArgb(56, rankColor));
                g.FillEllipse(halo, row.X + 14f, row.Y + row.Height / 2f - 14f, 28f, 28f);
            }
            UiKit.DrawText(g, rank.ToString(), _fRank, rankColor,
                new RectangleF(row.X, row.Y, 62f, row.Height), StringAlignment.Center, StringAlignment.Center,
                shadow: !highlight);

            Color main = highlight ? Color.FromArgb(18, 10, 40) : UiKit.Text;
            Color accent = highlight ? Color.FromArgb(18, 10, 40) : UiKit.Cyan;

            string name = string.IsNullOrWhiteSpace(e.Name) ? "ВЫ" : e.Name;
            UiKit.DrawText(g, name, _fRow, main, new RectangleF(row.X + 86f, row.Y, 230f, row.Height), StringAlignment.Near, StringAlignment.Center, shadow: !highlight);
            UiKit.DrawText(g, e.Crystals.ToString(), _fMono, accent, new RectangleF(row.X + 390f, row.Y, 110f, row.Height), StringAlignment.Far, StringAlignment.Center, shadow: !highlight);
            UiKit.DrawText(g, e.Score.ToString(), _fMono, highlight ? Color.FromArgb(18, 10, 40) : UiKit.Pink, new RectangleF(row.X + 540f, row.Y, 140f, row.Height), StringAlignment.Far, StringAlignment.Center, shadow: !highlight);
            UiKit.DrawText(g, e.Date.ToString("dd.MM.yyyy HH:mm"), _fTiny, highlight ? Color.FromArgb(150, 18, 10, 40) : UiKit.Muted,
                new RectangleF(row.X + 684f, row.Y, 160f, row.Height), StringAlignment.Far, StringAlignment.Center, shadow: false);
        }

        private void DrawEmptyState(Graphics g, RectangleF card, float y)
        {
            float cx = card.X + card.Width / 2f;
            float bob = MathF.Sin(_time * 2f) * 5f;
            UiKit.DrawDiamond(g, cx, y + 96f + bob, 34f, UiKit.Pink, Color.FromArgb(255, 240, 220, 255));
            using (var halo = new SolidBrush(Color.FromArgb(34, UiKit.Pink)))
                g.FillEllipse(halo, cx - 70f, y + 26f + bob, 140f, 140f);

            UiKit.DrawText(g, "Рекордов пока нет", _fBig, UiKit.Text,
                new RectangleF(card.X + 30f, y + 190f, card.Width - 60f, 40f), StringAlignment.Center, StringAlignment.Center);
            UiKit.DrawText(g, "Сыграйте первую игру — и ваш результат появится в таблице!", _fSub, UiKit.Muted,
                new RectangleF(card.X + 30f, y + 236f, card.Width - 60f, 26f), StringAlignment.Center, StringAlignment.Center);
        }

        private void DrawBackdrop(Graphics g, int sw, int sh)
        {
            using (var bg = new LinearGradientBrush(new Rectangle(0, 0, sw, sh),
                Color.FromArgb(12, 9, 40), Color.FromArgb(34, 14, 76), 90f))
                g.FillRectangle(bg, 0, 0, sw, sh);

            // Туманность
            using (var neb1 = new SolidBrush(Color.FromArgb(30, UiKit.Pink)))
                g.FillEllipse(neb1, -120f + MathF.Sin(_time * 0.3f) * 30f, sh * 0.45f, 520f, 420f);
            using (var neb2 = new SolidBrush(Color.FromArgb(30, UiKit.Cyan)))
                g.FillEllipse(neb2, sw - 420f + MathF.Cos(_time * 0.25f) * 30f, -120f, 560f, 460f);

            // Перспективная сетка снизу
            using (var gridPen = new Pen(Color.FromArgb(26, UiKit.Cyan), 1.2f))
            {
                int horizon = (int)(sh * 0.66f);
                for (int i = 0; i < 12; i++)
                {
                    float t = i / 11f;
                    float y = horizon + (sh - horizon) * t * t;
                    g.DrawLine(gridPen, 0, y, sw, y);
                }
                for (int j = -14; j <= 14; j++)
                {
                    float xTop = sw / 2f + j * 34f;
                    float xBottom = sw / 2f + j * 150f;
                    g.DrawLine(gridPen, xTop, horizon, xBottom, sh);
                }
            }

            // Звёзды
            for (int i = 0; i < 60; i++)
            {
                float rx = Hash(i * 3.71f);
                float ry = Hash(i * 9.13f + 4.1f) * 0.62f;
                float tw = 0.5f + 0.5f * MathF.Sin(_time * (1f + Hash(i * 1.3f) * 2f) + i);
                using var star = new SolidBrush(i % 4 == 0
                    ? Color.FromArgb((int)(50 + 130 * tw), 255, 140, 225)
                    : Color.FromArgb((int)(50 + 130 * tw), 150, 235, 255));
                g.FillRectangle(star, rx * sw, ry * sh, i % 5 == 0 ? 3f : 2f, i % 5 == 0 ? 3f : 2f);
            }

            UiKit.Vignette(g, sw, sh, 140);
        }

        private static float Hash(float n)
        {
            float s = MathF.Sin(n * 12.9898f) * 43758.5453f;
            return s - MathF.Floor(s);
        }

        public void Dispose()
        {
            _fTitle.Dispose();
            _fSub.Dispose();
            _fHeader.Dispose();
            _fRow.Dispose();
            _fMono.Dispose();
            _fRank.Dispose();
            _fBadge.Dispose();
            _fHint.Dispose();
            _fBig.Dispose();
            _fTiny.Dispose();
        }
    }
}
