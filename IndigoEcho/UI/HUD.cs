using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using IndigoEcho.Core;
using IndigoEcho.Objects;

namespace IndigoEcho.UI
{
    /// <summary>
    /// Игровой HUD: здоровье, очки, кристаллы, название уровня, таймер, попытки,
    /// подсказки управления, а также экраны победы и поражения.
    /// Реализует IDisposable и переиспользует шрифты.
    /// </summary>
    public class HUD : IDisposable
    {
        private readonly Image? _crystal;
        private readonly Font _fLabel     = UiKit.Font(13, FontStyle.Bold);
        private readonly Font _fValue     = UiKit.Mono(30, FontStyle.Bold);
        private readonly Font _fTimer     = UiKit.Mono(30, FontStyle.Bold);
        private readonly Font _fTiny      = UiKit.Font(11, FontStyle.Bold);
        private readonly Font _fHint      = UiKit.Font(15, FontStyle.Regular);
        private readonly Font _fTitle     = UiKit.Font(60, FontStyle.Bold);
        private readonly Font _fSub       = UiKit.Font(17, FontStyle.Regular);
        private readonly Font _fStatValue = UiKit.Mono(26, FontStyle.Bold);
        private readonly Font _fStatLabel = UiKit.Font(12, FontStyle.Bold);
        private readonly Font _fKey       = UiKit.Font(14, FontStyle.Bold);

        private float _timer;
        private float _elapsed;
        private float _pulseTime;
        private bool _timedOut;

        public float TimeLimit { get; }
        public float TimeLeft => _timer;
        public float Elapsed => _elapsed;

        /// <summary>Событие истечения времени (срабатывает ровно один раз).</summary>
        public event Action? OnTimeout;

        public HUD(Image? crystal, int timeLimit = 300)
        {
            _crystal = crystal;
            TimeLimit = timeLimit;
            _timer = timeLimit;
        }

        public void ResetTimer()
        {
            _timer = TimeLimit;
            _elapsed = 0f;
            _timedOut = false;
        }

        /// <summary>Установить оставшееся время (например, при продолжении сохранённой игры).</summary>
        public void SetTimeLeft(float seconds)
        {
            _timer = Math.Clamp(seconds, 1f, TimeLimit);
            _timedOut = false;
        }

        public void Update(float dt)
        {
            _pulseTime += dt;
            if (_timer <= 0f) return;
            _elapsed += dt;
            _timer -= dt;
            if (_timer <= 0f)
            {
                _timer = 0f;
                if (!_timedOut)
                {
                    _timedOut = true;
                    OnTimeout?.Invoke();
                }
            }
        }

        // ------------------------------------------------------------------
        // Основной HUD
        // ------------------------------------------------------------------

        public void Draw(Graphics g, Player p, int sw, int sh, string levelName, int levelNumber, int lives, int maxLives)
        {
            if (p == null) return;

            var oldSmoothing = g.SmoothingMode;
            var oldText = g.TextRenderingHint;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            const float cardY = 18f;
            const float cardH = 84f;

            // ---------------- Левая карточка: здоровье / очки / кристаллы ----------------
            var leftRect = new RectangleF(24f, cardY, 588f, cardH);
            UiKit.PanelCard(g, leftRect, 18f, glow: true, accent: UiKit.Cyan);

            // Здоровье
            float heartX = 62f, heartY = cardY + 37f;
            float pulse = p.Health == 1 ? 1f + 0.09f * MathF.Sin(_pulseTime * 10f) : 1f;
            for (int i = 0; i < Player.MaxHealth; i++)
                UiKit.DrawHeart(g, heartX + i * 36f, heartY, 24f, i < p.Health, pulse);
            UiKit.DrawText(g, "ЗДОРОВЬЕ", _fTiny, UiKit.Muted, new RectangleF(36f, cardY + 60f, 148f, 16f), StringAlignment.Center, StringAlignment.Center);

            Divider(g, 198f, cardY + 16f, cardH - 32f);

            // Очки
            UiKit.DrawText(g, "ОЧКИ", _fLabel, UiKit.Cyan, new RectangleF(216f, cardY + 12f, 160f, 18f));
            UiKit.DrawText(g, p.Score.ToString("D7"), _fValue, UiKit.Text, new RectangleF(216f, cardY + 31f, 180f, 40f));

            Divider(g, 404f, cardY + 16f, cardH - 32f);

            // Кристаллы
            UiKit.DrawText(g, "КРИСТАЛЛЫ", _fLabel, UiKit.Cyan, new RectangleF(424f, cardY + 12f, 160f, 18f));
            float crTextX = 424f;
            if (_crystal != null)
            {
                g.DrawImage(_crystal, new RectangleF(422f, cardY + 37f, 34f, 34f));
                crTextX = 464f;
            }
            UiKit.DrawText(g, $"×{p.Crystals:D2}", _fValue, UiKit.Pink, new RectangleF(crTextX, cardY + 34f, 140f, 40f));

            // ---------------- Правая карточка: уровень / таймер / попытки ----------------
            const float rightW = 452f;
            var rightRect = new RectangleF(sw - 24f - rightW, cardY, rightW, cardH);
            UiKit.PanelCard(g, rightRect, 18f, glow: true, accent: UiKit.Pink);

            string lvlText = $"УРОВЕНЬ {levelNumber}  •  {levelName}";
            UiKit.DrawText(g, lvlText, _fLabel, UiKit.Cyan, new RectangleF(rightRect.X + 20f, cardY + 11f, rightW - 40f, 20f));

            int totalSec = (int)MathF.Ceiling(MathF.Max(0f, _timer));
            string timeStr = $"{totalSec / 60:D2}:{totalSec % 60:D2}";
            bool low = _timer <= 30f;
            Color timeColor = low ? Color.FromArgb(255, 96, 124) : UiKit.Text;
            float timerW = 112f;
            if (low)
            {
                float k = 0.5f + 0.5f * MathF.Sin(_pulseTime * 9f);
                timeColor = Color.FromArgb(255, (int)(255 - 40 * k), (int)(90 + 50 * k), (int)(120 + 40 * k));
            }
            UiKit.DrawText(g, timeStr, _fTimer, timeColor, new RectangleF(rightRect.X + 20f, cardY + 33f, timerW, 38f));

            var barRect = new RectangleF(rightRect.X + 136f, cardY + 50f, 146f, 9f);
            float ratio = TimeLimit > 0f ? _timer / TimeLimit : 0f;
            if (low) UiKit.Bar(g, barRect, ratio, Color.FromArgb(255, 120, 130), Color.FromArgb(255, 70, 100));
            else     UiKit.Bar(g, barRect, ratio, UiKit.Cyan, UiKit.Pink);

            Divider(g, rightRect.X + 296f, cardY + 16f, cardH - 32f);

            // Попытки
            UiKit.DrawText(g, "ПОПЫТКИ", _fTiny, UiKit.Muted, new RectangleF(rightRect.X + 312f, cardY + 16f, 120f, 16f));
            for (int i = 0; i < maxLives; i++)
            {
                float cx = rightRect.X + 330f + i * 34f;
                float cy = cardY + 53f;
                bool has = i < lives;
                if (has)
                {
                    UiKit.DrawDiamond(g, cx, cy, 12f, i == 0 ? UiKit.Pink : UiKit.Cyan, Color.FromArgb(255, 235, 245, 255));
                }
                else
                {
                    UiKit.DrawDiamond(g, cx, cy, 11f, Color.FromArgb(60, 60, 66, 120), Color.FromArgb(120, 120, 130, 180));
                }
            }

            // ---------------- Подсказка управления в начале уровня ----------------
            float hintAlpha = _elapsed < 6.5f ? 1f : Math.Clamp(1f - (_elapsed - 6.5f) / 2f, 0f, 1f);
            if (hintAlpha > 0.01f)
            {
                const float hintW = 860f;
                var hintRect = new RectangleF((sw - hintW) / 2f, sh - 64f, hintW, 38f);
                int a = (int)(200 * hintAlpha);
                UiKit.FillRound(g, hintRect, 19f, Color.FromArgb((int)(165 * hintAlpha), 10, 8, 34));
                UiKit.DrawRound(g, hintRect, 19f, Color.FromArgb((int)(90 * hintAlpha), UiKit.Cyan), 1.2f);
                UiKit.DrawText(g, "A / D — бег      SPACE — прыжок (дважды — двойной)      S + SPACE — спрыгнуть с платформы      ESC — пауза",
                    _fHint, Color.FromArgb((int)(235 * hintAlpha), 224, 232, 255), hintRect, StringAlignment.Center, StringAlignment.Center, shadow: false);
                _ = a;
            }

            g.TextRenderingHint = oldText;
            g.SmoothingMode = oldSmoothing;
        }

        private static void Divider(Graphics g, float x, float y, float h)
        {
            using var pen = new Pen(Color.FromArgb(70, 150, 180, 255), 1.2f);
            g.DrawLine(pen, x, y, x, y + h);
        }

        // ------------------------------------------------------------------
        // Экраны победы и поражения
        // ------------------------------------------------------------------

        public void DrawVictory(Graphics g, int sw, int sh, Player p, GameManager gm, bool finalVictory, float animTime)
        {
            string title = finalVictory ? "ИГРА ПРОЙДЕНА!" : "УРОВЕНЬ ПРОЙДЕН!";
            string subtitle = finalVictory
                ? "Все уровни пройдены — эхо Индиго звучит по всему городу!"
                : $"Уровень {gm.CurrentLevelNumber}: {gm.CurrentLevel?.Name ?? ""}";
            string hint1 = finalVictory ? "[ENTER] — к таблице рекордов" : "[ENTER] — следующий уровень";
            string hint2 = finalVictory ? "[ESC] — в главное меню" : "[ESC] — в главное меню      [R] — повторить уровень";

            DrawResultCard(g, sw, sh, title, subtitle,
                UiKit.Cyan, UiKit.Violet, animTime,
                new (string, string, Color)[]
                {
                    ("ОЧКИ", p.Score.ToString("D6"), UiKit.Pink),
                    ("КРИСТАЛЛЫ", p.Crystals.ToString(), UiKit.Cyan),
                    ("ВРЕМЯ", FormatTime(gm.LevelTime), UiKit.Text),
                    ("ВРАГИ", gm.EnemiesDefeated.ToString(), UiKit.Gold)
                },
                hint1, hint2);
        }

        public void DrawGameOver(Graphics g, int sw, int sh, Player? p, GameManager gm, float animTime)
        {
            int score = p?.Score ?? 0;
            int crystals = p?.Crystals ?? 0;
            int level = gm.CurrentLevelNumber;

            DrawResultCard(g, sw, sh, "ИГРА ОКОНЧЕНА",
                "Попытки закончились... но эхо ещё можно вернуть!",
                UiKit.Pink, UiKit.Danger, animTime,
                new (string, string, Color)[]
                {
                    ("ОЧКИ", score.ToString("D6"), UiKit.Pink),
                    ("КРИСТАЛЛЫ", crystals.ToString(), UiKit.Cyan),
                    ("УРОВЕНЬ", level.ToString(), UiKit.Text),
                    ("ВРЕМЯ", FormatTime(gm.LevelTime), UiKit.Text)
                },
                "[ENTER] — таблица рекордов      [R] — сыграть заново",
                "[ESC] — в главное меню");
        }

        private void DrawResultCard(Graphics g, int sw, int sh, string title, string subtitle,
            Color accent1, Color accent2, float animTime,
            (string Label, string Value, Color Color)[] stats, string hint1, string hint2)
        {
            var oldSmoothing = g.SmoothingMode;
            var oldText = g.TextRenderingHint;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            // Затемнение с лёгким градиентом
            using (var ov = new SolidBrush(Color.FromArgb(168, 4, 3, 18)))
                g.FillRectangle(ov, 0, 0, sw, sh);
            using (var vg = new LinearGradientBrush(new Rectangle(0, 0, sw, sh), Color.FromArgb(90, 20, 10, 60), Color.FromArgb(60, 4, 4, 18), 90f))
                g.FillRectangle(vg, 0, 0, sw, sh);

            float appear = Math.Clamp(animTime / 0.35f, 0f, 1f);
            float ease = 1f - MathF.Pow(1f - appear, 3f);
            float offsetY = (1f - ease) * 34f;

            const float cardW = 820f, cardH = 432f;
            var card = new RectangleF((sw - cardW) / 2f, (sh - cardH) / 2f + offsetY, cardW, cardH);

            // Декоративная полоса-акцент сверху
            UiKit.Glow(g, card, 24f, accent1, 22f, 5, 44);
            UiKit.PanelCard(g, card, 24f, glow: false, accent: accent1);
            UiKit.FillRoundGradient(g, new RectangleF(card.X + 28f, card.Y + 22f, card.Width - 56f, 4f), 2f, accent1, accent2);

            // Заголовок
            int a = (int)(255 * Math.Clamp(appear * 4f, 0f, 1f));
            UiKit.TextGradient(g, title, _fTitle,
                new RectangleF(card.X + 20f, card.Y + 40f, card.Width - 40f, 74f),
                Color.FromArgb(255, Color.FromArgb(a, accent1)),
                Color.FromArgb(255, Color.FromArgb(a, accent2)),
                StringAlignment.Center, glow: appear > 0.5f);

            UiKit.DrawText(g, subtitle, _fSub, Color.FromArgb(225, 208, 216, 255),
                new RectangleF(card.X + 30f, card.Y + 116f, card.Width - 60f, 28f),
                StringAlignment.Center, StringAlignment.Center);

            // Плитки статистики
            int n = stats.Length;
            float gap = 14f;
            float tilesW = card.Width - 72f;
            float tileW = (tilesW - gap * (n - 1)) / n;
            float tileY = card.Y + 164f;
            const float tileH = 106f;
            for (int i = 0; i < n; i++)
            {
                var r = new RectangleF(card.X + 36f + i * (tileW + gap), tileY, tileW, tileH);
                UiKit.FillRound(g, r, 14f, Color.FromArgb(170, 26, 22, 74));
                UiKit.DrawRound(g, r, 14f, Color.FromArgb(80, stats[i].Color), 1.2f);
                UiKit.DrawText(g, stats[i].Value, _fStatValue, stats[i].Color,
                    new RectangleF(r.X + 6f, r.Y + 18f, r.Width - 12f, 42f), StringAlignment.Center, StringAlignment.Center);
                UiKit.DrawText(g, stats[i].Label, _fStatLabel, UiKit.Muted,
                    new RectangleF(r.X + 6f, r.Y + 68f, r.Width - 12f, 20f), StringAlignment.Center, StringAlignment.Center);
            }

            // Подсказки-клавиши
            var hint1Rect = new RectangleF(card.X + 20f, card.Y + 300f, card.Width - 40f, 34f);
            UiKit.FillRound(g, new RectangleF(card.X + 74f, card.Y + 298f, card.Width - 148f, 38f), 19f,
                Color.FromArgb(120, accent1.R, accent1.G, accent1.B));
            UiKit.DrawRound(g, new RectangleF(card.X + 74f, card.Y + 298f, card.Width - 148f, 38f), 19f,
                Color.FromArgb(200, accent1), 1.3f);
            UiKit.DrawText(g, hint1, _fKey, Color.FromArgb(245, 244, 248, 255), hint1Rect, StringAlignment.Center, StringAlignment.Center);

            UiKit.DrawText(g, hint2, _fHint, Color.FromArgb(210, 170, 180, 226),
                new RectangleF(card.X + 20f, card.Y + 356f, card.Width - 40f, 28f), StringAlignment.Center, StringAlignment.Center);

            UiKit.DrawText(g, "Indigo Echo 2.0", _fTiny, Color.FromArgb(110, 150, 160, 210),
                new RectangleF(card.X + 20f, card.Bottom - 30f, card.Width - 40f, 16f), StringAlignment.Center, StringAlignment.Center);

            g.TextRenderingHint = oldText;
            g.SmoothingMode = oldSmoothing;
        }

        public static string FormatTime(float seconds)
        {
            int s = Math.Max(0, (int)seconds);
            if (s >= 3600) return $"{s / 3600}:{(s % 3600) / 60:D2}:{s % 60:D2}";
            return $"{s / 60:D2}:{s % 60:D2}";
        }

        public void Dispose()
        {
            _fLabel.Dispose();
            _fValue.Dispose();
            _fTimer.Dispose();
            _fTiny.Dispose();
            _fHint.Dispose();
            _fTitle.Dispose();
            _fSub.Dispose();
            _fStatValue.Dispose();
            _fStatLabel.Dispose();
            _fKey.Dispose();
        }
    }
}
