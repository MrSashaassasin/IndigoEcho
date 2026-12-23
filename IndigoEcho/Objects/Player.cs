using System;
using System.Drawing;
using System.Windows.Forms;
using IndigoEcho.Core;

namespace IndigoEcho.Objects
{
    public class Player : GameObject
    {
        private int _health, _score, _crystals;
        private Vector2 _velocity;
        private bool _isGrounded;
        private int _jumpsUsed;
        private bool _facingRight = true;

        private readonly Image[]? _walkFrames;
        private int _frame;
        private float _frameTimer;
        private float _animTime;
        private const float FrameTime = 0.10f;

        // Физика
        public const float Gravity = 1600f;
        public const float JumpForce = -600f;
        public const float DoubleJumpForce = -560f;
        public const float MaxRunSpeed = 240f;
        private const float Accel = 2400f;
        private const float AirAccel = 1700f;
        private const float Friction = 2800f;
        private const float AirFriction = 500f;
        private const float MaxFallSpeed = 950f;

        // Отзывчивость управления
        private const float CoyoteTime = 0.10f;
        private const float JumpBufferTime = 0.12f;
        private const float DropThroughTime = 0.22f;

        public const int MaxHealth = 3;
        private const int MaxJumps = 2;

        private float _invTimer;
        private const float InvDur = 1.5f;
        private float _shieldTimer;
        private const float ShieldDur = 5f;

        private float _coyoteTimer;
        private float _jumpBuffer;
        private float _dropTimer;
        private float _squash;
        private bool _jumpWasHeld;
        private bool _dropRequested;

        public bool IsInvincible => _invTimer > 0f;
        public bool IsShielded => _shieldTimer > 0f;
        public float ShieldRatio => Math.Clamp(_shieldTimer / ShieldDur, 0f, 1f);
        public bool IsDroppingThrough => _dropTimer > 0f;
        public bool FacingRight => _facingRight;
        public float FacingX => _facingRight ? 1f : -1f;
        public float InvincibilityRatio => Math.Clamp(_invTimer / InvDur, 0f, 1f);

        public int Health { get => _health; private set => _health = Math.Clamp(value, 0, MaxHealth); }
        public int Score { get => _score; private set => _score = Math.Max(0, value); }
        public int Crystals { get => _crystals; private set => _crystals = Math.Max(0, value); }
        public Vector2 Velocity => _velocity;
        public bool IsGrounded => _isGrounded;

        public event Action? OnDeath;
        public event Action<Vector2, bool>? OnJumped;      // центр игрока, второй прыжок?
        public event Action<Vector2, float>? OnLanded;     // точка ног, скорость падения
        public event Action<Vector2, int>? OnDamaged;      // центр игрока, остаток здоровья

        public Player(Vector2 pos, Image[]? walkFrames) : base(pos, 32, 58)
        {
            _health = MaxHealth;
            _walkFrames = walkFrames;
        }

        public override void Update(float dt)
        {
            if (!IsActive) return;

            if (_invTimer > 0f) _invTimer -= dt;
            if (_shieldTimer > 0f) _shieldTimer -= dt;
            if (_coyoteTimer > 0f) _coyoteTimer -= dt;
            if (_jumpBuffer > 0f) _jumpBuffer -= dt;
            if (_dropTimer > 0f) _dropTimer -= dt;
            if (_squash > 0f) _squash = Math.Max(0f, _squash - dt * 4.5f);
            _animTime += dt;

            ReadInput(dt);
            Animate(dt);
        }

        private void ReadInput(float dt)
        {
            bool left  = InputManager.IsHeld(Keys.Left)  || InputManager.IsHeld(Keys.A);
            bool right = InputManager.IsHeld(Keys.Right) || InputManager.IsHeld(Keys.D);
            bool down  = InputManager.IsHeld(Keys.Down)  || InputManager.IsHeld(Keys.S);

            float dir = (right ? 1f : 0f) - (left ? 1f : 0f);
            if (dir > 0f) _facingRight = true;
            else if (dir < 0f) _facingRight = false;

            float targetVx = dir * MaxRunSpeed;
            float rate;
            if (dir != 0f) rate = _isGrounded ? Accel : AirAccel;
            else           rate = _isGrounded ? Friction : AirFriction;

            _velocity.X = MoveTowards(_velocity.X, targetVx, rate * dt);

            bool jumpPressed = InputManager.IsPressed(Keys.Space) || InputManager.IsPressed(Keys.Up) || InputManager.IsPressed(Keys.W);
            bool jumpHeld    = InputManager.IsHeld(Keys.Space)    || InputManager.IsHeld(Keys.Up)    || InputManager.IsHeld(Keys.W);

            if (jumpPressed)
            {
                if (down && _isGrounded)
                {
                    // Нажатие «вниз + прыжок» на односторонней платформе — спрыгнуть сквозь неё
                    _dropRequested = true;
                    _jumpBuffer = 0f;
                }
                else
                {
                    _jumpBuffer = JumpBufferTime;
                }
            }

            if (_jumpBuffer > 0f)
            {
                if (_isGrounded || _coyoteTimer > 0f)
                {
                    DoJump(firstJump: true);
                }
                else if (_jumpsUsed < MaxJumps)
                {
                    DoJump(firstJump: false);
                }
            }

            // Переменная высота прыжка: отпустили кнопку — прыжок укорачивается
            if (_jumpWasHeld && !jumpHeld && _velocity.Y < -180f)
                _velocity.Y *= 0.45f;
            _jumpWasHeld = jumpHeld;
        }

        private void DoJump(bool firstJump)
        {
            _velocity.Y = firstJump ? JumpForce : DoubleJumpForce;
            _isGrounded = false;
            _jumpsUsed = firstJump ? 1 : 2;
            _coyoteTimer = 0f;
            _jumpBuffer = 0f;
            _squash = firstJump ? 0.14f : 0.1f;

            if (firstJump)
            {
                Effects.Dust(new Vector2(Position.X + Width / 2f, Position.Y + Height), 4, 0.8f);
            }
            else
            {
                Effects.Sparkles(new Vector2(Position.X + Width / 2f, Position.Y + Height / 2f), Color.FromArgb(120, 235, 255), 10, 110f);
            }
            OnJumped?.Invoke(new Vector2(Position.X + Width / 2f, Position.Y + Height / 2f), !firstJump);
        }

        public void ApplyPhysics(float dt)
        {
            if (!_isGrounded)
            {
                float g = Gravity * (_velocity.Y > 0f ? 1.25f : 1f);
                _velocity.Y = Math.Min(MaxFallSpeed, _velocity.Y + g * dt);
            }
            Position = new Vector2(Position.X + _velocity.X * dt, Position.Y + _velocity.Y * dt);
        }

        private static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
        }

        private void Animate(float dt)
        {
            if (!_isGrounded)
            {
                _frame = _velocity.Y < 0f ? 2 : 4;
                return;
            }
            if (Math.Abs(_velocity.X) > 25f)
            {
                _frameTimer += dt;
                if (_frameTimer >= FrameTime)
                {
                    _frameTimer = 0f;
                    _frame = (_frame + 1) % Math.Max(1, _walkFrames?.Length ?? 5);
                }
            }
            else
            {
                _frame = 0;
                _frameTimer = 0f;
            }
        }

        public override void Draw(Graphics g, Vector2 cam)
        {
            if (!IsActive) return;
            // Мерцание при неуязвимости
            if (IsInvincible && (int)(_invTimer * 16) % 2 == 0) return;

            float dx = Position.X - cam.X;
            float dy = Position.Y - cam.Y;

            // Визуальный щит — полупрозрачное голубое свечение
            if (IsShielded)
            {
                float pulse = 0.4f + 0.15f * MathF.Sin(_animTime * 4f);
                using var shieldGlow = new SolidBrush(Color.FromArgb((int)(80 * ShieldRatio), 60, 220, 255));
                float sdx = dx - 8f, sdy = dy - 8f, ssw = 64f + 16f, ssh = 64f + 16f;
                g.FillEllipse(shieldGlow, sdx, sdy, ssw, ssh);
            }

            Image? frame = (_walkFrames != null && _walkFrames.Length > 0)
                ? _walkFrames[_frame % _walkFrames.Length]
                : null;

            // Небольшой squash & stretch относительно центра тяжести
            float sy = 1f + _squash;
            float sx = 1f - _squash * 0.55f;
            float drawW = 64f * sx;
            float drawH = 64f * sy;
            float drawX = dx - (64f - Width) / 2f - (drawW - 64f) / 2f;
            float drawY = dy - (64f - Height);

            if (frame == null)
            {
                using var b = new SolidBrush(Color.FromArgb(60, 80, 180));
                g.FillRectangle(b, drawX, drawY, drawW, drawH);
                return;
            }

            if (_facingRight)
            {
                g.DrawImage(frame, new RectangleF(drawX, drawY, drawW, drawH));
            }
            else
            {
                var state = g.Save();
                g.TranslateTransform(drawX + drawW, drawY);
                g.ScaleTransform(-1, 1);
                g.DrawImage(frame, new RectangleF(0, 0, drawW, drawH));
                g.Restore(state);
            }
        }

        public override void OnCollision(GameObject other) { }

        // ------------------------------------------------------------------
        // Урон, лечение, прогресс
        // ------------------------------------------------------------------

        public void TakeDamage(int amount) => TryTakeDamage(amount, null);

        public bool TryTakeDamage(int amount, float? sourceX = null)
        {
            if (IsInvincible || IsShielded || !IsActive) return false;

            Health -= amount;
            _invTimer = InvDur;
            _squash = 0.2f;

            if (Health <= 0)
            {
                IsActive = false;
                OnDeath?.Invoke();
            }

            OnDamaged?.Invoke(new Vector2(Position.X + Width / 2f, Position.Y + Height / 2f), Health);
            return true;
        }

        /// <summary>Отбрасывание от источника урона по направлению dir (-1 влево, +1 вправо).</summary>
        public void Knockback(float dir)
        {
            if (!IsActive) return;
            _velocity = new Vector2(dir * 250f, -230f);
            _isGrounded = false;
            _jumpsUsed = 1;
            _coyoteTimer = 0f;
            _dropTimer = 0f;
        }

        public void InstantKill()
        {
            if (!IsActive) return;
            IsActive = false;
            OnDeath?.Invoke();
        }

        public void Bounce()
        {
            _velocity.Y = -560f;
            _isGrounded = false;
            _jumpsUsed = 1;
            _coyoteTimer = 0f;
            _squash = 0.1f;
        }

        public void Heal(int v) => Health += v;
        public void AddScore(int v) => Score += v;
        public void AddCrystal() => Crystals += 1;

        /// <summary>Активирует щит (временно снимает весь урон).</summary>
        public void ActivateShield() => _shieldTimer = ShieldDur;

        public void CarryProgressFrom(Player? previous)
        {
            if (previous == null) return;
            Score = previous.Score;
            Crystals = previous.Crystals;
        }

        /// <summary>Восстановление прогресса для продолжения игры или перезапуска уровня.</summary>
        public void RestoreProgress(int score, int crystals)
        {
            Score = score;
            Crystals = crystals;
        }

        /// <summary>Возрождение на контрольной точке.</summary>
        public void Revive(Vector2 position)
        {
            Position = position;
            _velocity = Vector2.Zero;
            IsActive = true;
            Health = MaxHealth;
            _isGrounded = false;
            _jumpsUsed = 0;
            _coyoteTimer = 0f;
            _jumpBuffer = 0f;
            _dropTimer = 0f;
            _dropRequested = false;
            _jumpWasHeld = false;
            _squash = 0f;
            _invTimer = InvDur;
            _shieldTimer = 0f;
            _frame = 0;
        }

        // ------------------------------------------------------------------
        // Разрешение коллизий (вызывается GameManager)
        // ------------------------------------------------------------------

        public void Land(float groundY)
        {
            bool wasGrounded = _isGrounded;
            float impact = _velocity.Y;

            Position = new Vector2(Position.X, groundY - Height);
            _velocity.Y = 0f;
            _isGrounded = true;
            _jumpsUsed = 0;
            _coyoteTimer = CoyoteTime;
            _dropTimer = 0f;

            if (!wasGrounded)
            {
                _squash = Math.Clamp(impact / 2200f, 0.06f, 0.28f);
                if (impact > 150f)
                    OnLanded?.Invoke(new Vector2(Position.X + Width / 2f, groundY), impact);
            }
        }

        public void HitCeiling(float ceilBottom)
        {
            Position = new Vector2(Position.X, ceilBottom);
            _velocity.Y = 0f;
        }

        public void PushLeft(float wallRight) => Position = new Vector2(wallRight, Position.Y);
        public void PushRight(float wallLeft) => Position = new Vector2(wallLeft - Width, Position.Y);

        public void SetAirborne()
        {
            if (_isGrounded)
            {
                _isGrounded = false;
                _coyoteTimer = CoyoteTime;
                if (_jumpsUsed == 0) _jumpsUsed = 1;
            }
        }

        public void StopX() => _velocity.X = 0f;

        // ------------------------------------------------------------------
        // Спрыгивание с односторонних платформ
        // ------------------------------------------------------------------

        public bool TryConsumeDropRequest()
        {
            bool v = _dropRequested;
            _dropRequested = false;
            return v;
        }

        public void StartDropThrough()
        {
            _dropTimer = DropThroughTime;
            _isGrounded = false;
            _jumpsUsed = 1;
            _coyoteTimer = 0f;
            _jumpBuffer = 0f;
            Position = new Vector2(Position.X, Position.Y + 5f);
            _velocity.Y = 30f;
        }

        public void QueueJump()
        {
            _jumpBuffer = JumpBufferTime;
        }
    }
}
