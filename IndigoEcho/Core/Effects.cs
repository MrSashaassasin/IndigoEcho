using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace IndigoEcho.Core
{
    /// <summary>
    /// Лёгкая визуальная подсистема: частицы, всплывающий текст и тряска камеры.
    /// Не зависит от игровых объектов и используется для обратной связи на действия игрока.
    /// </summary>
    public static class Effects
    {
        private sealed class Particle
        {
            public Vector2 Pos, Vel;
            public float Life, MaxLife, Size, Gravity, Drag;
            public Color Color;
            public bool Square;
        }

        private sealed class FloatingText
        {
            public Vector2 Pos;
            public string Text = "";
            public Color Color;
            public float Life, MaxLife, Size;
            public float Rise;
        }

        private static readonly List<Particle> _particles = new();
        private static readonly List<FloatingText> _texts = new();
        private static readonly Random _rng = new(2026);
        private const int MaxParticles = 900;

        private static float _shakeTime;
        private static float _shakeDuration;
        private static float _shakePower;
        private static float _animTime;

        private static readonly Font TextFont = new("Segoe UI", 11f, FontStyle.Bold, GraphicsUnit.Pixel);
        private static readonly StringFormat CenterFormat = new()
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };

        public static int ParticleCount => _particles.Count;
        public static int TextCount => _texts.Count;

        public static void Clear()
        {
            _particles.Clear();
            _texts.Clear();
            _shakeTime = 0f;
            _shakeDuration = 0f;
            _shakePower = 0f;
        }

        public static void Update(float dt)
        {
            _animTime += dt;
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.Life -= dt;
                if (p.Life <= 0f) { _particles.RemoveAt(i); continue; }
                p.Vel = new Vector2(p.Vel.X * MathF.Max(0f, 1f - p.Drag * dt), p.Vel.Y + p.Gravity * dt);
                p.Pos += p.Vel * dt;
            }

            for (int i = _texts.Count - 1; i >= 0; i--)
            {
                var t = _texts[i];
                t.Life -= dt;
                if (t.Life <= 0f) { _texts.RemoveAt(i); continue; }
                t.Pos = new Vector2(t.Pos.X, t.Pos.Y - t.Rise * dt);
            }

            if (_shakeTime > 0f) _shakeTime -= dt;
        }

        public static void Draw(Graphics g, Vector2 cam)
        {
            SmoothingMode oldSmoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            foreach (var p in _particles)
            {
                float t = Math.Clamp(p.Life / p.MaxLife, 0f, 1f);
                int alpha = (int)(255 * MathF.Min(1f, t * 1.6f));
                float x = p.Pos.X - cam.X;
                float y = p.Pos.Y - cam.Y;
                float size = p.Size * (0.45f + 0.55f * t);

                if (p.Square)
                {
                    int s = Math.Max(1, (int)MathF.Round(size));
                    using var b = new SolidBrush(Color.FromArgb(alpha, p.Color));
                    g.FillRectangle(b, MathF.Round(x - s / 2f), MathF.Round(y - s / 2f), s, s);
                }
                else
                {
                    using var glow = new SolidBrush(Color.FromArgb(alpha / 4, p.Color));
                    float gr = size * 1.7f;
                    g.FillEllipse(glow, x - gr, y - gr, gr * 2f, gr * 2f);
                    using var b = new SolidBrush(Color.FromArgb(alpha, p.Color));
                    g.FillEllipse(b, x - size / 2f, y - size / 2f, size, size);
                }
            }

            foreach (var t in _texts)
            {
                float lifeT = Math.Clamp(t.Life / t.MaxLife, 0f, 1f);
                int alpha = (int)(255 * MathF.Min(1f, lifeT * 2.2f));
                using var font = new Font(TextFont.FontFamily, t.Size, FontStyle.Bold, GraphicsUnit.Pixel);
                float x = t.Pos.X - cam.X;
                float y = t.Pos.Y - cam.Y;
                using var shadow = new SolidBrush(Color.FromArgb(alpha * 3 / 4, 0, 0, 0));
                g.DrawString(t.Text, font, shadow, x + 1.5f, y + 1.5f, CenterFormat);
                using var brush = new SolidBrush(Color.FromArgb(alpha, t.Color));
                g.DrawString(t.Text, font, brush, x, y, CenterFormat);
            }

            g.SmoothingMode = oldSmoothing;
        }

        public static void Shake(float power, float duration)
        {
            if (power >= _shakePower * (_shakeDuration > 0 ? _shakeTime / _shakeDuration : 0f))
            {
                _shakePower = power;
                _shakeDuration = duration;
                _shakeTime = duration;
            }
        }

        public static Vector2 GetShakeOffset()
        {
            if (_shakeTime <= 0f || _shakeDuration <= 0f) return Vector2.Zero;
            float k = _shakeTime / _shakeDuration;
            float power = _shakePower * k * k;
            return new Vector2(
                (float)(_rng.NextDouble() * 2 - 1) * power,
                (float)(_rng.NextDouble() * 2 - 1) * power);
        }

        // ------------------------------------------------------------------
        // Фабрики эффектов
        // ------------------------------------------------------------------

        public static void Dust(Vector2 pos, int count = 6, float spread = 1f)
        {
            for (int i = 0; i < count; i++)
            {
                AddParticle(new Particle
                {
                    Pos = new Vector2(pos.X + Rand(-10f, 10f) * spread, pos.Y + Rand(-2f, 2f)),
                    Vel = new Vector2(Rand(-55f, 55f) * spread, Rand(-45f, -10f)),
                    Life = Rand(0.25f, 0.5f),
                    Size = Rand(3f, 6f),
                    Gravity = 40f,
                    Drag = 2.5f,
                    Color = Color.FromArgb(170, 180, 220, 255),
                    Square = true
                });
            }
        }

        public static void Sparkles(Vector2 pos, Color color, int count = 12, float speed = 120f)
        {
            for (int i = 0; i < count; i++)
            {
                double ang = _rng.NextDouble() * Math.PI * 2;
                float sp = Rand(speed * 0.35f, speed);
                AddParticle(new Particle
                {
                    Pos = new Vector2(pos.X, pos.Y),
                    Vel = new Vector2((float)Math.Cos(ang) * sp, (float)Math.Sin(ang) * sp - 30f),
                    Life = Rand(0.35f, 0.7f),
                    Size = Rand(2.5f, 5.5f),
                    Gravity = 140f,
                    Drag = 1.8f,
                    Color = i % 4 == 0 ? Color.White : color,
                    Square = i % 3 == 0
                });
            }
        }

        public static void Burst(Vector2 pos, Color color, int count = 18, float speed = 220f)
        {
            for (int i = 0; i < count; i++)
            {
                double ang = _rng.NextDouble() * Math.PI * 2;
                float sp = Rand(speed * 0.25f, speed);
                AddParticle(new Particle
                {
                    Pos = new Vector2(pos.X, pos.Y),
                    Vel = new Vector2((float)Math.Cos(ang) * sp, (float)Math.Sin(ang) * sp),
                    Life = Rand(0.3f, 0.65f),
                    Size = Rand(3f, 7f),
                    Gravity = 260f,
                    Drag = 1.2f,
                    Color = color,
                    Square = i % 2 == 0
                });
            }
        }

        public static void Trail(Vector2 pos, Color color)
        {
            AddParticle(new Particle
            {
                Pos = pos,
                Vel = new Vector2(Rand(-12f, 12f), Rand(10f, 35f)),
                Life = 0.35f,
                MaxLife = 0.35f,
                Size = Rand(3f, 6f),
                Drag = 2f,
                Color = color
            });
        }

        public static void ShowFloatingText(Vector2 pos, string text, Color color, float size = 15f)
        {
            _texts.Add(new FloatingText
            {
                Pos = pos,
                Text = text,
                Color = color,
                Life = 0.85f,
                MaxLife = 0.85f,
                Size = size,
                Rise = 38f
            });
            if (_texts.Count > 40) _texts.RemoveAt(0);
        }

        private static void AddParticle(Particle p)
        {
            if (p.MaxLife <= 0f) p.MaxLife = p.Life;
            _particles.Add(p);
            if (_particles.Count > MaxParticles) _particles.RemoveRange(0, _particles.Count - MaxParticles);
        }

        private static float Rand(float min, float max)
            => min + (float)_rng.NextDouble() * (max - min);
    }
}
