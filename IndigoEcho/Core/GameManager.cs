using System;
using System.Drawing;
using System.Windows.Forms;
using IndigoEcho.Level;
using IndigoEcho.Objects;

namespace IndigoEcho.Core
{
    public enum GameState { MainMenu, Playing, Paused, Victory, GameOver, Leaderboard }

    /// <summary>
    /// Центральный игровой менеджер (синглтон): хранит состояние игры, уровень, игрока,
    /// камеру, жизни и управляет игровым циклом, коллизиями и событиями.
    /// </summary>
    public sealed class GameManager
    {
        public const int DefaultLives = 3;
        public const int CrystalScore = 10;
        public const int StompScore   = 50;

        private static GameManager? _inst;
        public static GameManager Instance => _inst ??= new GameManager();

        public GameLevel? CurrentLevel { get; private set; }
        public Player? PlayerInstance { get; private set; }
        public GameState State { get; private set; } = GameState.MainMenu;
        public Vector2 CameraOffset { get; private set; } = Vector2.Zero;

        public float Zoom { get; set; } = 2.0f;
        public int ScreenWidth { get; set; } = 1280;
        public int ScreenHeight { get; set; } = 720;
        public int CurrentLevelNumber { get; private set; } = 1;

        /// <summary>Оставшиеся попытки на текущем уровне (включая текущую жизнь).</summary>
        public int Lives { get; private set; } = DefaultLives;
        public int Deaths { get; private set; }
        public int EnemiesDefeated { get; private set; }
        public int CheckpointsActivated { get; private set; }
        public Vector2? ActiveCheckpoint { get; private set; }
        public float LevelTime { get; private set; }

        public event Action<GameState>? OnStateChanged;
        public event Action? OnSecretRoomEntered;
        public event Action? OnPlayerRespawned;
        public event Action? OnCheckpointReached;

        private GameManager() { }

        public void StartGame(GameLevel level, Player player, int levelNumber = 1, int lives = DefaultLives, Vector2? respawnPoint = null)
        {
            if (PlayerInstance != null)
                PlayerInstance.OnDeath -= HandlePlayerDeath;

            CurrentLevel = level;
            PlayerInstance = player;
            CurrentLevelNumber = levelNumber;
            Lives = Math.Clamp(lives, 0, 99);
            Deaths = 0;
            EnemiesDefeated = 0;
            CheckpointsActivated = 0;
            ActiveCheckpoint = respawnPoint;
            LevelTime = 0f;
            CameraOffset = Vector2.Zero;
            Effects.Clear();

            player.OnDeath -= HandlePlayerDeath;
            player.OnDeath += HandlePlayerDeath;

            SnapCameraNow();
            ChangeState(GameState.Playing);
        }

        private void HandlePlayerDeath()
        {
            if (State != GameState.Playing || CurrentLevel == null || PlayerInstance == null) return;

            Deaths++;
            var player = PlayerInstance;

            if (Lives > 1)
            {
                // Ещё есть попытки — возрождаемся на последней контрольной точке (или на старте)
                Lives--;
                Vector2 pos = ActiveCheckpoint ?? CurrentLevel.PlayerSpawn;
                Vector2 center = new Vector2(player.Position.X + player.Width / 2f, player.Position.Y + player.Height / 2f);
                Effects.Burst(new Vector2(center.X, Math.Min(center.Y, CurrentLevel.LevelH + 40f)), Color.FromArgb(255, 90, 170), 22, 230f);

                player.Revive(pos);
                SnapCameraNow();

                var head = new Vector2(pos.X + player.Width / 2f, pos.Y + player.Height / 2f);
                Effects.Sparkles(head, Color.FromArgb(110, 235, 255), 16, 150f);
                Effects.ShowFloatingText(new Vector2(pos.X + player.Width / 2f, pos.Y - 12f), "ВОЗРОЖДЕНИЕ", Color.FromArgb(150, 240, 255), 14f);
                OnPlayerRespawned?.Invoke();
                return;
            }

            Lives = 0;
            AudioManager.Instance.PlaySfx(Sfx.GameOver);
            ChangeState(GameState.GameOver);
        }

        public void ChangeState(GameState s)
        {
            State = s;
            OnStateChanged?.Invoke(s);
        }

        public void Pause()
        {
            if (State == GameState.Playing) ChangeState(GameState.Paused);
        }

        public void Resume()
        {
            if (State == GameState.Paused) ChangeState(GameState.Playing);
        }

        public void GameLoop(float dt)
        {
            if (State != GameState.Playing || CurrentLevel == null || PlayerInstance == null) return;
            if (dt <= 0f) return;
            dt = Math.Min(dt, 0.1f);

            LevelTime += dt;
            Effects.Update(dt);

            PlayerInstance.Update(dt);

            // Запоминаем положение ног до перемещения — нужно для непрерывной проверки падения
            float prevBottom = PlayerInstance.Position.Y + PlayerInstance.Height;
            PlayerInstance.ApplyPhysics(dt);
            CurrentLevel.Update(dt);

            SolveTiles(prevBottom);
            SolveObjects();

            // Если игрок погиб (или состояние уже не Playing) — кадр завершается
            if (State != GameState.Playing || !PlayerInstance.IsActive) return;

            if (PlayerInstance.Position.Y > CurrentLevel.LevelH + 64f)
            {
                PlayerInstance.InstantKill();
                return;
            }

            UpdateCam(dt);

            if (State != GameState.Playing || !PlayerInstance.IsActive) return;

            // Проверка основного портала
            if (PlayerInstance.BoundingBox.IntersectsWith(CurrentLevel.ExitPortal))
            {
                AudioManager.Instance.PlaySfx(Sfx.Portal);
                ChangeState(GameState.Victory);
                return;
            }

            // Проверка секретного портала (нужно нажать «вниз»)
            if (CurrentLevel.SecretPortal != Rectangle.Empty &&
                PlayerInstance.BoundingBox.IntersectsWith(CurrentLevel.SecretPortal))
            {
                if (InputManager.IsPressed(Keys.Down) || InputManager.IsPressed(Keys.S))
                    OnSecretRoomEntered?.Invoke();
            }
        }

        private void SolveTiles(float prevBottom)
        {
            if (CurrentLevel == null || PlayerInstance == null) return;
            var p = PlayerInstance;
            int ts = CurrentLevel.TileSize;
            float left = p.Position.X, right = p.Position.X + p.Width, top = p.Position.Y, bottom = p.Position.Y + p.Height;

            if (p.Velocity.Y >= 0)
            {
                int cMin = (int)((left + 2) / ts), cMax = (int)((right - 2) / ts);
                int row = (int)(bottom / ts);
                int prevRow = Math.Max(0, (int)(prevBottom / ts));
                bool landed = false;

                // Проверяем все строки тайлов, которые ноги игрока пересекли за кадр,
                // чтобы при большой dt (просадка FPS) игрок не «пролетал» сквозь платформы.
                for (int r = prevRow; r <= row && !landed; r++)
                {
                    if (r >= CurrentLevel.MapRows) break;
                    float gY = r * ts;
                    if (bottom < gY || prevBottom > gY) continue;

                    for (int c = cMin; c <= cMax; c++)
                    {
                        int tile = CurrentLevel.GetTile(c, r);
                        if (tile == GameLevel.TileSolid || tile == GameLevel.TileOneWay)
                        {
                            p.Land(gY);
                            landed = true;
                            break;
                        }
                    }
                }
                if (!landed) p.SetAirborne();
            }
            else
            {
                int row = (int)(top / ts), cMin = (int)((left + 2) / ts), cMax = (int)((right - 2) / ts);
                for (int c = cMin; c <= cMax; c++)
                    if (CurrentLevel.GetTile(c, row) == GameLevel.TileSolid) { p.HitCeiling((row + 1) * ts); break; }
                p.SetAirborne();
            }

            // Спрыгивание с односторонней платформы (вниз + прыжок)
            if (p.IsGrounded && p.TryConsumeDropRequest())
            {
                int cx = (int)((p.Position.X + p.Width / 2f) / ts);
                int footRow = (int)((p.Position.Y + p.Height + 1f) / ts);
                if (CurrentLevel.GetTile(cx, footRow) == GameLevel.TileOneWay)
                {
                    p.StartDropThrough();
                    Effects.Dust(new Vector2(p.Position.X + p.Width / 2f, p.Position.Y + p.Height), 4, 0.7f);
                }
                else
                {
                    // На твёрдой земле «вниз + прыжок» — это обычный прыжок
                    p.QueueJump();
                }
            }

            int rMin = (int)((p.Position.Y + 4) / ts), rMax = (int)((p.Position.Y + p.Height - 4) / ts);
            if (p.Velocity.X > 0)
            {
                int col = (int)((p.Position.X + p.Width) / ts);
                for (int r = rMin; r <= rMax; r++)
                    if (CurrentLevel.GetTile(col, r) == GameLevel.TileSolid) { p.PushRight(col * ts); p.StopX(); break; }
            }
            else if (p.Velocity.X < 0)
            {
                int col = (int)(p.Position.X / ts);
                for (int r = rMin; r <= rMax; r++)
                    if (CurrentLevel.GetTile(col, r) == GameLevel.TileSolid) { p.PushLeft((col + 1) * ts); p.StopX(); break; }
            }
        }

        private void SolveObjects()
        {
            if (CurrentLevel == null || PlayerInstance == null) return;
            var p = PlayerInstance;

            // Контрольные точки
            foreach (var cp in CurrentLevel.Checkpoints)
            {
                if (cp.Activated || !p.IsActive) continue;
                if (!p.BoundingBox.IntersectsWith(cp.Bounds)) continue;

                cp.Activated = true;
                ActiveCheckpoint = cp.RespawnPosition;
                CheckpointsActivated++;

                AudioManager.Instance.PlaySfx(Sfx.Checkpoint);
                var c = new Vector2(cp.RespawnPosition.X + 16f, cp.RespawnPosition.Y - 30f);
                Effects.Sparkles(c, Color.FromArgb(110, 235, 255), 18, 150f);
                Effects.ShowFloatingText(c, "КОНТРОЛЬНАЯ ТОЧКА", Color.FromArgb(150, 240, 255), 14f);
                OnCheckpointReached?.Invoke();
            }

            // Враги
            foreach (var e in CurrentLevel.Enemies)
            {
                if (!e.IsActive || !p.IsActive || State != GameState.Playing) continue;
                if (!p.CheckCollision(e)) continue;

                if (p.Velocity.Y > 0f && (p.Position.Y + p.Height) <= (e.Position.Y + e.Height * 0.8f))
                {
                    // Прыжок сверху — уничтожаем врага
                    e.IsActive = false;
                    EnemiesDefeated++;
                    p.Bounce();
                    p.AddScore(StompScore);

                    AudioManager.Instance.PlaySfx(Sfx.Stomp);
                    Effects.Burst(e.Center, Color.FromArgb(255, 110, 200), 16, 200f);
                    Effects.ShowFloatingText(e.Center - new Vector2(0, 18), $"+{StompScore}", Color.FromArgb(255, 150, 225), 16f);
                }
                else
                {
                    bool lethal = p.Health <= e.Damage;
                    bool took = p.TryTakeDamage(e.Damage, e.Center.X);
                    if (!took) continue;

                    if (!lethal && p.IsActive)
                    {
                        float dir = (p.Position.X + p.Width / 2f) < e.Center.X ? -1f : 1f;
                        p.Knockback(dir);
                    }
                    if (p.IsActive)
                    {
                        AudioManager.Instance.PlaySfx(Sfx.Hurt);
                        Effects.Shake(6f, 0.25f);
                        Effects.Burst(new Vector2(p.Position.X + p.Width / 2f, p.Position.Y + p.Height / 2f),
                            Color.FromArgb(255, 80, 120), 14, 190f);
                    }
                }
            }

            if (State != GameState.Playing || !p.IsActive) return;

            // Столкновения со снарядами
            foreach (var enemy in CurrentLevel.Enemies)
            {
                if (!enemy.IsActive) continue;
                for (int i = enemy.Projectiles.Count - 1; i >= 0; i--)
                {
                    var proj = enemy.Projectiles[i];
                    float projCx = proj.Position.X, projCy = proj.Position.Y;
                    float projSize = proj.Size / 2f;
                    Rectangle projRect = new Rectangle((int)(projCx - projSize), (int)(projCy - projSize), proj.Size, proj.Size);
                    if (!p.BoundingBox.IntersectsWith(projRect)) continue;

                    // Проверяем, не выпустил ли игрок снаряд — если да, то он не должен получать урон от своего
                    if (p.IsActive)
                    {
                        bool took = p.TryTakeDamage(proj.Damage, projCx);
                        if (took)
                        {
                            AudioManager.Instance.PlaySfx(Sfx.Hurt);
                            Effects.Shake(4f, 0.2f);
                            Effects.Burst(proj.Position, Color.FromArgb(255, 255, 120, 60), 8, 140f);
                        }
                    }

                    proj.IsActive = false;
                    enemy.Projectiles.RemoveAt(i);
                }
            }

            if (State != GameState.Playing || !p.IsActive) return;

            // Бонусы
            foreach (var b in CurrentLevel.Bonuses)
            {
                if (!b.IsActive) continue;
                // Аптечка не тратится впустую при полном здоровье
                if (b.Type == BonusType.HealthPotion && p.Health >= Player.MaxHealth) continue;
                if (!p.CheckCollision(b)) continue;

                var bpos = new Vector2(b.Position.X + b.Width / 2f, b.Position.Y);
                b.Collect(p);

                if (b.Type == BonusType.Crystal)
                {
                    AudioManager.Instance.PlaySfx(Sfx.Crystal);
                    Effects.Sparkles(bpos, Color.FromArgb(255, 120, 215), 10, 130f);
                    Effects.ShowFloatingText(bpos - new Vector2(0, 14), $"+{b.Value}", Color.FromArgb(255, 160, 230), 15f);
                }
                else
                {
                    AudioManager.Instance.PlaySfx(Sfx.Heal);
                    Effects.Sparkles(bpos, Color.FromArgb(255, 110, 140), 12, 130f);
                    Effects.ShowFloatingText(bpos - new Vector2(0, 14), "+1 HP", Color.FromArgb(255, 130, 160), 15f);
                }
            }
        }

        private Vector2 GetCameraTarget()
        {
            if (CurrentLevel == null || PlayerInstance == null) return CameraOffset;
            float vw = ScreenWidth / Zoom, vh = ScreenHeight / Zoom;
            var p = PlayerInstance;
            float lookAhead = p.FacingX * 42f;
            float targetX = p.Position.X + p.Width / 2f + lookAhead - vw / 2f;
            float targetY = p.Position.Y + p.Height / 2f - vh / 2f - 12f;
            float clampedX = Math.Clamp(targetX, 0, Math.Max(0, CurrentLevel.LevelW - vw));
            float maxCamY = CurrentLevel.LevelH - vh;
            float clampedY = maxCamY <= 0 ? maxCamY : Math.Clamp(targetY, 0, maxCamY);
            return new Vector2(clampedX, clampedY);
        }

        private void UpdateCam(float dt)
        {
            Vector2 target = GetCameraTarget();
            float k = 1f - MathF.Exp(-9f * dt);
            CameraOffset = new Vector2(
                CameraOffset.X + (target.X - CameraOffset.X) * k,
                CameraOffset.Y + (target.Y - CameraOffset.Y) * k);
        }

        /// <summary>Мгновенно наводит камеру на игрока (старт уровня, возрождение).</summary>
        public void SnapCameraNow()
        {
            if (CurrentLevel == null || PlayerInstance == null) return;
            CameraOffset = GetCameraTarget();
        }
    }
}
