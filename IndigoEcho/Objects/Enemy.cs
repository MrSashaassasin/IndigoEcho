using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using IndigoEcho.Core;

namespace IndigoEcho.Objects
{
    public enum EnemyType { Ground, Flying, Archer }

    public class Projectile
    {
        public Vector2 Position { get; set; }
        public Vector2 Velocity { get; set; }
        public int Damage { get; set; } = 1;
        public bool IsActive { get; set; } = true;
        public float Life { get; set; } = 4f;
        public int Size { get; set; } = 12;
        public Color Color { get; set; } = Color.FromArgb(255, 255, 100, 50);
    }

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
        private float _shootTimer;
        private readonly float _shootInterval = 2.5f;

        private const int EnemyW = 64;
        private const int EnemyH = 64;

        /// <summary>Снаряды, выпущенные этим врагом.</summary>
        public List<Projectile> Projectiles { get; } = new();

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

            // Стрельба для лучников
            if (Type == EnemyType.Archer)
            {
                _shootTimer -= dt;
                if (_shootTimer <= 0f)
                {
                    Shoot();
                    _shootTimer = _shootInterval;
                }
                // Обновляем снаряды
                for (int i = Projectiles.Count - 1; i >= 0; i--)
                {
                    var proj = Projectiles[i];
                    proj.Life -= dt;
                    proj.Position += proj.Velocity * dt;
                    if (proj.Life <= 0f || !proj.IsActive)
                    {
                        Projectiles.RemoveAt(i);
                    }
                }
            }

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

        private void Shoot()
        {
            var proj = new Projectile
            {
                Position = Center,
                Damage = 1,
                Life = 4f,
                Size = 12,
                Color = Color.FromArgb(255, 255, 100, 50)
            };
            // Стреляем в сторону игрока
            var gm = IndigoEcho.Core.GameManager.Instance;
            if (gm.PlayerInstance != null)
            {
                Vector2 toPlayer = gm.PlayerInstance.Position - Center;
                float dist = toPlayer.Length;
                if (dist > 0.01f)
                {
                    proj.Velocity = new Vector2(toPlayer.X / dist * 220f, toPlayer.Y / dist * 220f);
                }
                else
                {
                    proj.Velocity = new Vector2(MovingRight ? 220f : -220f, 0f);
                }
            }
            else
            {
                proj.Velocity = new Vector2(MovingRight ? 220f : -220f, 0f);
            }
            Projectiles.Add(proj);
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

            // Отрисовка снарядов
            foreach (var proj in Projectiles)
            {
                float jx = proj.Position.X - cam.X;
                float jy = proj.Position.Y - cam.Y;
                using var glow = new SolidBrush(Color.FromArgb(60, proj.Color));
                g.FillEllipse(glow, jx - proj.Size, jy - proj.Size, proj.Size * 2f, proj.Size * 2f);
                using var core = new SolidBrush(Color.FromArgb(240, proj.Color));
                g.FillEllipse(core, jx - proj.Size / 2f, jy - proj.Size / 2f, proj.Size, proj.Size);
            }
        }

        public override void OnCollision(GameObject other)
        {
        }
    }
}
