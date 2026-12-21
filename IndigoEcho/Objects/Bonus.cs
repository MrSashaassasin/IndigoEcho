using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using IndigoEcho.Core;

namespace IndigoEcho.Objects
{
    public enum BonusType { Crystal, HealthPotion }

    /// <summary>
    /// Собираемый предмет: кристалл или аптечка. Покачивается по синусоиде.
    /// </summary>
    public class Bonus : GameObject
    {
        public BonusType Type  { get; }
        public int       Value { get; }

        private readonly Image? _sprite;
        private float _bobTimer;
        private float _baseY;

        public Bonus(Vector2 pos, BonusType type, Image? sprite)
            : base(pos, 32, 32)
        {
            Type    = type;
            Value   = type == BonusType.Crystal ? 10 : 0;
            _sprite = sprite;
            _baseY  = pos.Y;
        }

        public override void Update(float dt)
        {
            if (!IsActive) return;
            _bobTimer += dt * 3f;
            Position = new Vector2(Position.X,
                _baseY + (float)Math.Sin(_bobTimer) * 5f);
        }

        public override void Draw(Graphics g, Vector2 cam)
        {
            if (!IsActive) return;
            float dx = Position.X - cam.X;
            float dy = Position.Y - cam.Y;

            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (Type == BonusType.Crystal)
            {
                float pulse = 0.5f + 0.5f * MathF.Sin(_bobTimer * 1.7f);
                float cx = dx + Width / 2f, cy = dy + Height / 2f;

                using (var halo = new SolidBrush(Color.FromArgb((int)(45 + 40 * pulse), 255, 90, 200)))
                    g.FillEllipse(halo, cx - 22, cy - 22, 44, 44);
                using (var core = new SolidBrush(Color.FromArgb((int)(35 + 30 * pulse), 255, 220, 250)))
                    g.FillEllipse(core, cx - 11, cy - 11, 22, 22);

                if (_sprite != null)
                {
                    float scale = 1f + 0.07f * MathF.Sin(_bobTimer * 2.4f);
                    float w = Width * scale, h = Height * scale;
                    g.DrawImage(_sprite, new RectangleF(cx - w / 2f, cy - h / 2f, w, h));
                }
                else
                {
                    using var b = new SolidBrush(Color.FromArgb(247, 138, 195));
                    g.FillEllipse(b, dx, dy, Width, Height);
                }
            }
            else if (Type == BonusType.HealthPotion)
            {
                float cx = dx + Width / 2f, cy = dy + Height / 2f;
                float pulse = 0.5f + 0.5f * MathF.Sin(_bobTimer * 2f);

                using (var halo = new SolidBrush(Color.FromArgb((int)(40 + 35 * pulse), 255, 80, 110)))
                    g.FillEllipse(halo, cx - 21, cy - 21, 42, 42);

                // Бутылочка-аптечка
                using (var glass = new SolidBrush(Color.FromArgb(235, 22, 14, 48)))
                    g.FillEllipse(glass, cx - 11, cy - 5, 22, 21);
                using (var liquid = new SolidBrush(Color.FromArgb(240, 240, 70, 100)))
                    g.FillEllipse(liquid, cx - 9, cy - 2, 18, 16);
                using (var neck = new SolidBrush(Color.FromArgb(200, 180, 220, 255)))
                {
                    g.FillRectangle(neck, cx - 4, cy - 13, 8, 9);
                    g.FillRectangle(neck, cx - 6, cy - 16, 12, 4);
                }
                using (var shine = new SolidBrush(Color.FromArgb(170, 255, 255, 255)))
                    g.FillEllipse(shine, cx - 6, cy - 1, 4, 6);

                using var pen = new Pen(Color.White, 3.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawLine(pen, cx, cy + 1.5f, cx, cy + 11.5f);
                g.DrawLine(pen, cx - 5f, cy + 6.5f, cx + 5f, cy + 6.5f);
            }

            g.SmoothingMode = old;
        }

        public override void OnCollision(GameObject other) { }

        public void Collect(Objects.Player p)
        {
            if (!IsActive) return;
            if (Type == BonusType.Crystal)  { p.AddScore(Value); p.AddCrystal(); }
            else if (Type == BonusType.HealthPotion) p.Heal(1);
            IsActive = false;
        }
    }
}
