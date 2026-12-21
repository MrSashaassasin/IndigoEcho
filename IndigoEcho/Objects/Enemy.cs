using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using IndigoEcho.Core;

namespace IndigoEcho.Objects
{
    public enum EnemyType { Ground, Flying }

    public class Enemy : GameObject
    {
        public EnemyType Type { get; }
        public int Damage { get; } = 1;

        private readonly Image? _sprite;
        private readonly float _patrolLeft;
        private readonly float _patrolRight;

        private bool _movingRight = true;
        private readonly float _speed;
        private readonly float _groundY;
        private float _flyTimer;
        private float _animTime;

        private const int EnemyW = 64;
        private const int EnemyH = 64;

        public bool MovingRight => _movingRight;
        public Vector2 Center => new Vector2(Position.X + Width / 2f, Position.Y + Height / 2f);

        public Enemy(Vector2 pos, float patrolLeft, float patrolRight, EnemyType type, Image? sprite)
            : base(pos, EnemyW, EnemyH)
        {
            Type = type;
            _sprite = sprite;
            _patrolLeft = patrolLeft;
            _patrolRight = patrolRight;
            _speed = type == EnemyType.Flying ? 120f : 85f;
            _groundY = pos.Y;
        }

        public override void Update(float dt)
        {
            if (!IsActive) return;
            _animTime += dt;

            float vx = _movingRight ? _speed : -_speed;
            float newX = Position.X + vx * dt;

            float minX = _patrolLeft;
            float maxX = Math.Max(minX, _patrolRight - Width);

            if (_movingRight && newX >= maxX) { newX = maxX; _movingRight = false; }
            else if (!_movingRight && newX <= minX) { newX = minX; _movingRight = true; }

            newX = Math.Clamp(newX, minX, maxX);

            if (Type == EnemyType.Ground)
            {
                Position = new Vector2(newX, _groundY);
            }
            else
            {
                _flyTimer += dt * 2.2f;
                Position = new Vector2(newX, _groundY + (float)Math.Sin(_flyTimer) * 20f);
            }
        }

        public override void Draw(Graphics g, Vector2 cam)
        {
            if (!IsActive) return;

            float dx = Position.X - cam.X;
            float dy = Position.Y - cam.Y;

            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Тень под врагом
            float bob = Type == EnemyType.Flying ? MathF.Sin(_flyTimer) * 3f : 0f;
            using (var shadow = new SolidBrush(Color.FromArgb(95, 0, 0, 12)))
                g.FillEllipse(shadow, dx + 10, dy + Height - 9 - bob, Width - 20, 9);

            // Лёгкое свечение
            bool turning = Type == EnemyType.Ground;
            Color aura = turning ? Color.FromArgb(40, 255, 70, 150) : Color.FromArgb(38, 255, 110, 220);
            using (var glow = new SolidBrush(aura))
                g.FillEllipse(glow, dx + 2, dy + 2 + bob, Width - 4, Height - 4);

            g.SmoothingMode = old;

            if (_sprite != null)
            {
                float scale = 1f + MathF.Sin(_animTime * 5f) * 0.025f;
                float dw = Width * scale, dh = Height * scale;
                float drawX = dx - (dw - Width) / 2f;
                float drawY = dy - (dh - Height) / 2f + bob;

                if (!_movingRight)
                {
                    g.DrawImage(_sprite, new RectangleF(drawX, drawY, dw, dh));
                }
                else
                {
                    var state = g.Save();
                    g.TranslateTransform(drawX + dw, drawY);
                    g.ScaleTransform(-1, 1);
                    g.DrawImage(_sprite, new RectangleF(0, 0, dw, dh));
                    g.Restore(state);
                }
            }
            else
            {
                g.FillRectangle(Brushes.Magenta, dx, dy, Width, Height);
                g.DrawString("ENEMY", SystemFonts.DefaultFont, Brushes.White, dx, dy);
            }
        }

        public override void OnCollision(GameObject other)
        {
        }
    }
}
