using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using IndigoEcho.Core;
using IndigoEcho.Objects;

namespace IndigoEcho.Level
{
    public enum LevelTheme { Night, Sunset, Void }

    public class GameLevel
    {
        public const int TileEmpty  = 0;
        public const int TileSolid  = 1;
        public const int TileOneWay = 2;
        public const int TileDecor  = 3;

        private int[,] _tiles = null!;

        public int MapCols   { get; private set; }
        public int MapRows   { get; private set; }
        public int TileSize  { get; }

        public List<Enemy> Enemies { get; } = new();
        public List<Bonus> Bonuses { get; } = new();
        public List<Checkpoint> Checkpoints { get; } = new();

        public Vector2 PlayerSpawn { get; private set; }

        public Rectangle ExitPortal { get; private set; }
        public Rectangle SecretPortal { get; private set; }

        public string Name { get; private set; } = "УРОВЕНЬ";
        public LevelTheme Theme { get; private set; } = LevelTheme.Night;

        /// <summary>Тематический фон, подобранный GameForm под текущий уровень.</summary>
        public Image? BackgroundOverride { get; set; }

        private readonly Image? _block1, _block2, _platform;
        private readonly Image? _bg, _crystal;
        private readonly Image? _enemyGround, _enemyFlying;

        private float _portalAnim;
        private float _portalFxTimer;
        private float _ambientTime;

        private struct Star
        {
            public float X, Y, Size, Phase, Speed;
            public bool Pink;
        }
        private readonly Star[] _stars;
        private readonly Random _rng = new(1977);

        private static readonly Font PortalFont = new("Segoe UI", 7.5f, FontStyle.Bold, GraphicsUnit.Pixel);

        public GameLevel(
            Image? block1, Image? block2, Image? platform,
            Image? bg,     Image? crystal,
            Image? enemyGround, Image? enemyFlying)
        {
            _block1      = block1;
            _block2      = block2;
            _platform    = platform;
            _bg          = bg;
            _crystal     = crystal;
            _enemyGround = enemyGround;
            _enemyFlying = enemyFlying;

            TileSize = _block1?.Width ?? 32;

            _stars = new Star[80];
            for (int i = 0; i < _stars.Length; i++)
            {
                _stars[i] = new Star
                {
                    X = (float)_rng.NextDouble(),
                    Y = (float)_rng.NextDouble() * 0.75f,
                    Size = 1f + (float)_rng.NextDouble() * 1.8f,
                    Phase = (float)_rng.NextDouble() * MathF.PI * 2f,
                    Speed = 0.7f + (float)_rng.NextDouble() * 1.8f,
                    Pink = _rng.NextDouble() < 0.38
                };
            }
        }

        public int LevelW => MapCols * TileSize;
        public int LevelH => MapRows * TileSize;

        public void LoadLevel1()
        {
            MapCols = 120;
            MapRows = 18;
            Name = "НЕОНОВЫЕ УЛИЦЫ";
            Theme = LevelTheme.Night;
            _tiles  = new int[MapRows, MapCols];

            int gSolid = MapRows - 2;
            int gDecor = MapRows - 1;

            for (int c = 0; c < MapCols; c++)
            {
                _tiles[gSolid, c] = TileSolid;
                _tiles[gDecor, c] = TileDecor;
            }

            SetRow(TileOneWay, 10,  8, 9);
            SetRow(TileOneWay,  8, 20, 8);
            SetRow(TileOneWay,  6, 30, 6);
            SetRow(TileSolid,  11,  6, 3);

            SetRow(TileOneWay, 12, 42, 10);
            SetRow(TileOneWay,  9, 55,  8);
            SetRow(TileOneWay,  7, 65,  6);
            SetRow(TileSolid,  13, 44,  4);
            SetRow(TileSolid,  10, 58,  3);

            for (int step = 0; step < 5; step++)
                _tiles[gSolid - 1 - step, 70 + step] = TileSolid;

            SetRow(TileOneWay, 11, 82, 10);
            SetRow(TileOneWay,  8, 95,  8);
            SetRow(TileOneWay,  5,105,  8);
            SetRow(TileSolid,  12, 84,  4);
            SetRow(TileSolid,   9, 97,  3);

            for (int c = 74; c <= 78; c++)
            {
                _tiles[gSolid, c] = TileEmpty;
                _tiles[gDecor, c] = TileEmpty;
            }

            PlayerSpawn = new Vector2(2 * TileSize, gSolid * TileSize - 58);

            ExitPortal = new Rectangle(
                (MapCols - 3) * TileSize,
                (gSolid - 2)  * TileSize,
                TileSize, TileSize * 2);

            SecretPortal = new Rectangle(
                16 * TileSize,
                (10 - 2) * TileSize,
                TileSize, TileSize * 2);

            Enemies.Clear();
            Bonuses.Clear();
            Checkpoints.Clear();

            AddGroundEnemy(12, gSolid, 10, 16);
            AddGroundEnemy(26, gSolid, 24, 32);
            AddFlyingEnemy(22,  7, 20, 28);
            AddFlyingEnemy(34,  5, 30, 38);

            AddGroundEnemy(48, gSolid, 44, 56);
            AddGroundEnemy(62, gSolid, 58, 68);
            AddFlyingEnemy(52,  8, 48, 60);
            AddFlyingEnemy(66,  6, 62, 72);

            AddGroundEnemy(85, gSolid, 82, 92);
            AddGroundEnemy(98, gSolid, 95,105);
            AddGroundEnemy(110,gSolid,107,116);
            AddFlyingEnemy(88,  7, 84, 96);
            AddFlyingEnemy(100, 5, 96,108);
            AddFlyingEnemy(112, 4,108,118);

            AddCrystals(9,  9, 3);
            AddCrystals(22, 7, 2);
            AddCrystals(32, 5, 2);

            AddCrystals(43,11, 4);
            AddCrystals(56, 8, 3);
            AddCrystals(66, 6, 3);

            AddCrystals(83,10, 5);
            AddCrystals(96, 7, 4);
            AddCrystals(106,4, 4);

            // Кристаллы-подсказки над пропастью
            AddCrystals(75, 13, 3);

            AddPotion(38, gSolid - 1);
            AddPotion(81, gSolid - 1);
            AddShield(44, 11);
            AddShield(65, 7);

            AddCheckpoint(40, gSolid);
            AddCheckpoint(80, gSolid);
        }

        public void LoadLevel2()
        {
            MapCols = 100;
            MapRows = 18;
            Name = "АЛЫЙ ГОРИЗОНТ";
            Theme = LevelTheme.Sunset;
            _tiles  = new int[MapRows, MapCols];

            int gSolid = MapRows - 2;
            int gDecor = MapRows - 1;

            for (int c = 0; c < MapCols; c++)
            {
                _tiles[gSolid, c] = TileSolid;
                _tiles[gDecor, c] = TileDecor;
            }

            ClearGround(gSolid, gDecor, 18, 22);
            ClearGround(gSolid, gDecor, 45, 50);
            ClearGround(gSolid, gDecor, 70, 75);

            SetRow(TileOneWay, 13,  5,  5);
            SetRow(TileOneWay, 11, 12,  4);
            SetRow(TileOneWay,  9, 18,  4);
            SetRow(TileOneWay,  7, 24,  4);
            SetRow(TileOneWay,  5, 30,  4);

            SetRow(TileSolid,  14,  8,  3);
            SetRow(TileSolid,  12, 22,  3);

            SetRow(TileOneWay, 10, 38,  6);
            SetRow(TileOneWay,  8, 46,  5);
            SetRow(TileOneWay,  6, 53,  5);
            SetRow(TileOneWay,  4, 60,  5);

            SetRow(TileOneWay, 12, 68,  6);
            SetRow(TileOneWay,  9, 76,  5);
            SetRow(TileOneWay,  6, 83,  5);
            SetRow(TileOneWay,  3, 90,  5);

            for (int i = 0; i < 4; i++)
                _tiles[gSolid - 1 - i, 35 + i] = TileSolid;

            for (int i = 0; i < 4; i++)
                _tiles[gSolid - 1 - i, 65 - i] = TileSolid;

            PlayerSpawn = new Vector2(2 * TileSize, gSolid * TileSize - 58);

            ExitPortal = new Rectangle(
                (MapCols - 3) * TileSize,
                (gSolid - 2)  * TileSize,
                TileSize, TileSize * 2);

            SecretPortal = Rectangle.Empty;

            Enemies.Clear();
            Bonuses.Clear();
            Checkpoints.Clear();

            AddGroundEnemy( 8, gSolid,  5, 14);
            AddGroundEnemy(26, gSolid, 23, 32);
            AddGroundEnemy(40, gSolid, 37, 44);
            AddGroundEnemy(55, gSolid, 52, 58);
            AddGroundEnemy(82, gSolid, 77, 88);
            AddGroundEnemy(94, gSolid, 89, 99);

            AddFlyingEnemy(15,  8, 12, 22);
            AddFlyingEnemy(28,  6, 24, 36);
            AddFlyingEnemy(48,  5, 44, 56);
            AddFlyingEnemy(58,  4, 53, 64);
            AddFlyingEnemy(72,  6, 68, 78);
            AddFlyingEnemy(85,  4, 80, 92);
            AddFlyingEnemy(95,  3, 90, 98);

            AddArcherEnemy(35, gSolid, 32, 42);
            AddArcherEnemy(75, gSolid, 72, 82);

            AddCrystals( 5, 12, 3);
            AddCrystals(12, 10, 3);
            AddCrystals(19,  8, 3);
            AddCrystals(25,  6, 3);
            AddCrystals(31,  4, 3);
            AddCrystals(39,  9, 4);
            AddCrystals(47,  7, 4);
            AddCrystals(54,  5, 4);
            AddCrystals(61,  3, 4);
            AddCrystals(69, 11, 5);
            AddCrystals(77,  8, 5);
            AddCrystals(84,  5, 5);
            AddCrystals(91,  2, 5);

            // Кристаллы-подсказки над пропастями
            AddCrystals(19, 13, 3);
            AddCrystals(46, 13, 4);
            AddCrystals(71, 13, 4);

            AddPotion(14, gSolid - 1);
            AddPotion(68, gSolid - 1);
            AddShield(30, 5);
            AddShield(53, 6);

            AddCheckpoint(33, gSolid);
            AddCheckpoint(66, gSolid);
        }

        public void LoadSecretLevel()
        {
            MapCols = 60;
            MapRows = 18;
            Name = "ТИХОЕ ЭХО";
            Theme = LevelTheme.Void;
            _tiles  = new int[MapRows, MapCols];

            int gSolid = MapRows - 2;
            int gDecor = MapRows - 1;

            for (int c = 0; c < MapCols; c++)
            {
                _tiles[gSolid, c] = TileSolid;
                _tiles[gDecor, c] = TileDecor;
            }

            // Две зеркальные лестницы из односторонних платформ, ведущие к парящей площадке в центре
            for (int i = 0; i < 10; i++)
            {
                int row = 14 - i;
                SetRow(TileOneWay, row, 3 + i * 2, 4);
                SetRow(TileOneWay, row, 53 - i * 2, 4);
            }

            SetRow(TileSolid, 4, 25, 10);

            PlayerSpawn = new Vector2(2 * TileSize, gSolid * TileSize - 58);

            ExitPortal = new Rectangle(
                (MapCols - 3) * TileSize,
                (gSolid - 2)  * TileSize,
                TileSize, TileSize * 2);

            SecretPortal = Rectangle.Empty;

            Enemies.Clear();
            Bonuses.Clear();
            Checkpoints.Clear();

            for (int c = 2; c < MapCols - 2; c += 2)
                AddCrystal(c, gSolid - 1);

            AddPotion(10, gSolid - 1);
            AddPotion(49, gSolid - 1);
            AddShield(29, 3);

            for (int i = 0; i < 10; i++)
            {
                int row = 14 - i;
                AddCrystals(3 + i * 2, row - 1, 2);
                AddCrystals(55 - i * 2, row - 1, 2);
            }

            for (int c = 25; c < 35; c++)
            {
                AddCrystal(c, 3);
                AddCrystal(c, 2);
            }

            // Контрольная точка на вершине центральной площадки
            AddCheckpoint(29, 4);

            // Два лучника на боковых лестницах
            AddArcherEnemy(7, gSolid, 5, 15);
            AddArcherEnemy(50, gSolid, 40, 55);
        }

        public void LoadDefault() => LoadLevel1();

        private void ClearGround(int gSolid, int gDecor, int fromCol, int toCol)
        {
            for (int c = fromCol; c <= toCol; c++)
            {
                _tiles[gSolid, c] = TileEmpty;
                _tiles[gDecor, c] = TileEmpty;
            }
        }

        private void SetRow(int tileType, int row, int startCol, int len)
        {
            for (int i = 0; i < len; i++)
            {
                int c = startCol + i;
                if (c >= 0 && c < MapCols && row >= 0 && row < MapRows)
                    _tiles[row, c] = tileType;
            }
        }

        private void AddCrystal(int col, int row)
        {
            Bonuses.Add(new Bonus(
                new Vector2(col * TileSize, row * TileSize),
                BonusType.Crystal, _crystal));
        }

        private void AddCrystals(int startCol, int row, int count)
        {
            for (int i = 0; i < count; i++)
                AddCrystal(startCol + i, row);
        }

        private void AddPotion(int col, int row)
        {
            Bonuses.Add(new Bonus(
                new Vector2(col * TileSize, row * TileSize),
                BonusType.HealthPotion, null));
        }

        private void AddShield(int col, int row)
        {
            Bonuses.Add(new Bonus(
                new Vector2(col * TileSize, row * TileSize),
                BonusType.Shield, null));
        }

        private void AddCheckpoint(int col, int groundSolidRow)
        {
            float x = col * TileSize;
            float y = groundSolidRow * TileSize - 58;
            Checkpoints.Add(new Checkpoint(new Vector2(x, y), TileSize));
        }

        private void AddGroundEnemy(int col, int groundSolidRow,
                                    int patrolLeftCol, int patrolRightCol)
        {
            float startY = groundSolidRow * TileSize - 64;
            var e = new Enemy(
                new Vector2(col * TileSize, startY),
                patrolLeftCol  * TileSize,
                patrolRightCol * TileSize,
                EnemyType.Ground, _enemyGround);

            Enemies.Add(e);
        }

        private void AddFlyingEnemy(int col, int row,
                                    int patrolLeftCol, int patrolRightCol)
        {
            var e = new Enemy(
                new Vector2(col * TileSize, row * TileSize),
                patrolLeftCol  * TileSize,
                patrolRightCol * TileSize,
                EnemyType.Flying, _enemyFlying);
            Enemies.Add(e);
        }

        /// <summary>Добавляет лучника, который стреляет снарядами в сторону игрока.</summary>
        private void AddArcherEnemy(int col, int groundSolidRow,
                                    int patrolLeftCol, int patrolRightCol)
        {
            float startY = groundSolidRow * TileSize - 64;
            var e = new Enemy(
                new Vector2(col * TileSize, startY),
                patrolLeftCol * TileSize,
                patrolRightCol * TileSize,
                EnemyType.Archer, _enemyGround);
            Enemies.Add(e);
        }

        public void Update(float dt)
        {
            foreach (var e in Enemies) e.Update(dt);
            foreach (var b in Bonuses) b.Update(dt);
            _portalAnim += dt * 2.5f;
            _ambientTime += dt;

            // Частицы, струящиеся вокруг порталов
            _portalFxTimer -= dt;
            if (_portalFxTimer <= 0f)
            {
                _portalFxTimer = 0.06f;
                SpawnPortalMote(ExitPortal, Color.FromArgb(120, 235, 255));
                if (SecretPortal != Rectangle.Empty)
                    SpawnPortalMote(SecretPortal, Color.FromArgb(255, 120, 220));
            }
        }

        private void SpawnPortalMote(Rectangle portal, Color color)
        {
            float x = portal.X + (float)_rng.NextDouble() * portal.Width;
            float y = portal.Y + portal.Height - (float)_rng.NextDouble() * portal.Height * 0.3f;
            Effects.Trail(new Vector2(x, y), color);
        }

        public void Draw(Graphics g, Vector2 cam, int screenW, int screenH)
        {
            DrawBackground(g, cam, screenW, screenH);
            DrawTiles(g, cam, screenW, screenH);
            DrawCheckpoints(g, cam);
            DrawPortals(g, cam);
            foreach (var e in Enemies) e.Draw(g, cam);
            foreach (var b in Bonuses) b.Draw(g, cam);
        }

        private void DrawBackground(Graphics g, Vector2 cam, int screenW, int screenH)
        {
            Image? bg = BackgroundOverride ?? _bg;
            if (bg == null)
            {
                using var fallback = new LinearGradientBrush(
                    new Rectangle(0, 0, Math.Max(1, screenW), Math.Max(1, screenH)),
                    Color.FromArgb(10, 8, 40), Color.FromArgb(40, 16, 80), 90f);
                g.FillRectangle(fallback, 0, 0, screenW, screenH);
            }
            else
            {
                float progress = LevelW > screenW ? Math.Clamp(cam.X / (LevelW - screenW), 0f, 1f) : 0f;
                float overscan = screenW * 0.06f;
                float drawW = screenW + overscan;
                float x = -overscan * progress;

                float progressY = LevelH > screenH ? Math.Clamp(cam.Y / (LevelH - screenH), 0f, 1f) : 0f;
                float drawH = screenH + overscan * 0.4f;
                float y = -overscan * 0.4f * progressY;

                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImage(bg, new RectangleF(x, y, drawW, drawH));
                g.PixelOffsetMode = PixelOffsetMode.Default;
            }

            // Мерцающие звёзды с параллаксом
            using (var starBrush = new SolidBrush(Color.White))
            {
                float scroll = cam.X * 0.035f;
                foreach (var s in _stars)
                {
                    float tw = 0.45f + 0.55f * (float)Math.Sin(_ambientTime * 1.6f + s.Phase);
                    float sx = (s.X * screenW - scroll) % screenW;
                    if (sx < 0) sx += screenW;
                    float sy = s.Y * screenH;
                    int alpha = (int)(150 * tw);
                    if (alpha <= 5) continue;
                    starBrush.Color = s.Pink
                        ? Color.FromArgb(alpha, 255, 110, 210)
                        : Color.FromArgb(alpha, 120, 235, 255);
                    g.FillRectangle(starBrush, sx, sy, s.Size, s.Size);
                }
            }

            // Тематическая цветокоррекция и свечение горизонта
            Color top, bottom;
            switch (Theme)
            {
                case LevelTheme.Sunset:
                    top = Color.FromArgb(24, 255, 80, 160);
                    bottom = Color.FromArgb(70, 255, 120, 90);
                    break;
                case LevelTheme.Void:
                    top = Color.FromArgb(30, 40, 0, 90);
                    bottom = Color.FromArgb(80, 20, 60, 120);
                    break;
                default:
                    top = Color.FromArgb(22, 10, 20, 90);
                    bottom = Color.FromArgb(64, 20, 90, 160);
                    break;
            }

            using (var grade = new LinearGradientBrush(
                new Rectangle(0, 0, Math.Max(1, screenW), Math.Max(1, screenH)), top, bottom, 90f))
            {
                g.FillRectangle(grade, 0, 0, screenW, screenH);
            }

            // Парящие светящиеся частицы (светлячки / искры)
            using (var mote = new SolidBrush(Color.White))
            {
                float t = _ambientTime;
                for (int i = 0; i < 22; i++)
                {
                    float seed = i * 12.9898f;
                    float px = (float)(Math.Sin(seed) * 43758.5453 % 1.0 + 1.0) % 1f;
                    float py = (float)(Math.Sin(seed * 1.7f) * 23421.631 % 1.0 + 1.0) % 1f;
                    float fx = px * screenW + MathF.Sin(t * (0.25f + i % 5 * 0.07f) + i) * 26f - cam.X * 0.42f;
                    float fy = py * screenH + MathF.Cos(t * (0.2f + i % 3 * 0.09f) + i * 2f) * 18f - cam.Y * 0.3f;
                    fx = (fx % screenW + screenW) % screenW;
                    fy = (fy % screenH + screenH) % screenH;

                    float pulse = 0.35f + 0.65f * (0.5f + 0.5f * MathF.Sin(t * 1.9f + i * 1.3f));
                    Color c = i % 3 == 0 ? Color.FromArgb(255, 150, 225) : Color.FromArgb(100, 235, 255);
                    if (Theme == LevelTheme.Sunset && i % 3 == 1) c = Color.FromArgb(255, 200, 120);
                    mote.Color = Color.FromArgb((int)(95 * pulse), c);
                    float sz = i % 4 == 0 ? 3.5f : 2.5f;
                    g.FillEllipse(mote, fx, fy, sz, sz);
                }
            }
        }

        private void DrawTiles(Graphics g, Vector2 cam, int screenW, int screenH)
        {
            int ts = TileSize;
            int c0 = Math.Max(0, (int)(cam.X / ts) - 2);
            int c1 = Math.Min(MapCols - 1, (int)((cam.X + screenW) / ts) + 2);
            int r0 = Math.Max(0, (int)(cam.Y / ts) - 2);
            int r1 = Math.Min(MapRows - 1, (int)((cam.Y + screenH) / ts) + 2);

            Color accent = Theme switch
            {
                LevelTheme.Sunset => Color.FromArgb(255, 150, 110),
                LevelTheme.Void => Color.FromArgb(190, 130, 255),
                _ => Color.FromArgb(90, 230, 255)
            };
            float pulse = 0.65f + 0.35f * MathF.Sin(_ambientTime * 2.2f);

            for (int r = r0; r <= r1; r++)
            for (int c = c0; c <= c1; c++)
            {
                int t = GetTile(c, r);
                if (t == TileEmpty) continue;

                float dx = c * ts - cam.X;
                float dy = r * ts - cam.Y;

                if (t == TileSolid)
                {
                    if (_block1 != null)
                        g.DrawImage(_block1, new RectangleF(dx, dy, ts, ts));
                    else
                    {
                        using var b = new SolidBrush(Color.FromArgb(34, 22, 58));
                        g.FillRectangle(b, dx, dy, ts, ts);
                    }

                    // Тёмная заливка для «глубинных» тайлов
                    if (GetTile(c, r - 1) == TileSolid || GetTile(c, r + 1) == TileSolid)
                    {
                        using var shade = new SolidBrush(Color.FromArgb(40, 4, 2, 16));
                        g.FillRectangle(shade, dx, dy, ts, ts);
                    }

                    // Неоновая кромка сверху у открытых тайлов
                    bool exposedTop = GetTile(c, r - 1) != TileSolid;
                    if (exposedTop)
                    {
                        using var glow = new SolidBrush(Color.FromArgb((int)(70 * pulse), accent));
                        g.FillRectangle(glow, dx, dy - 2, ts, 5);
                        using var line = new SolidBrush(Color.FromArgb(235, accent));
                        g.FillRectangle(line, dx, dy, ts, 2);
                    }

                    // Лёгкая подсветка левого/правого края
                    if (GetTile(c - 1, r) != TileSolid)
                    {
                        using var side = new SolidBrush(Color.FromArgb(50, accent));
                        g.FillRectangle(side, dx, dy, 1.5f, ts);
                    }
                    if (GetTile(c + 1, r) != TileSolid)
                    {
                        using var side = new SolidBrush(Color.FromArgb(50, accent));
                        g.FillRectangle(side, dx + ts - 1.5f, dy, 1.5f, ts);
                    }
                }
                else if (t == TileDecor)
                {
                    if (_block2 != null)
                        g.DrawImage(_block2, new RectangleF(dx, dy, ts, ts));
                }
                else if (t == TileOneWay)
                {
                    int ph = _platform?.Height ?? 12;
                    if (_platform != null)
                        g.DrawImage(_platform, new RectangleF(dx, dy, ts, ph));
                    else
                        g.FillRectangle(Brushes.Cyan, dx, dy, ts, 10);

                    using var glow = new SolidBrush(Color.FromArgb((int)(60 * pulse), Color.FromArgb(90, 230, 255)));
                    g.FillRectangle(glow, dx, dy + ph, ts, 3);
                }
            }
        }

        private void DrawCheckpoints(Graphics g, Vector2 cam)
        {
            foreach (var cp in Checkpoints)
            {
                float x = cp.RespawnPosition.X - cam.X + 16f;
                float footY = cp.RespawnPosition.Y - cam.Y + 58f;
                float t = _ambientTime * 3f;

                Color main = cp.Activated ? Color.FromArgb(90, 235, 255) : Color.FromArgb(120, 110, 180);
                Color glowCol = cp.Activated ? Color.FromArgb(255, 90, 200) : Color.FromArgb(110, 70, 90);

                // луч маяка
                if (cp.Activated)
                {
                    using var beam = new LinearGradientBrush(
                        new RectangleF(x - 9, footY - 150, 18, 150),
                        Color.FromArgb(70, main), Color.FromArgb(0, main), 90f);
                    g.FillRectangle(beam, x - 9, footY - 150, 18, 150);
                }

                // основание
                using (var b = new SolidBrush(Color.FromArgb(210, 18, 14, 48)))
                    g.FillEllipse(b, x - 12, footY - 6, 24, 8);
                using (var pen = new Pen(Color.FromArgb(180, main), 1.6f))
                    g.DrawEllipse(pen, x - 12, footY - 6, 24, 8);

                // стойка
                using (var pole = new Pen(Color.FromArgb(220, main), 2.2f))
                    g.DrawLine(pole, x, footY - 2, x, footY - 40);

                // флажок-кристалл
                float bob = cp.Activated ? MathF.Sin(t) * 2f : 0f;
                var pts = new[]
                {
                    new PointF(x, footY - 52 + bob),
                    new PointF(x + 11, footY - 43 + bob),
                    new PointF(x, footY - 34 + bob),
                    new PointF(x - 11, footY - 43 + bob)
                };
                using (var halo = new SolidBrush(Color.FromArgb(cp.Activated ? (int)(90 + 50 * MathF.Sin(t)) : 35, glowCol)))
                    g.FillEllipse(halo, x - 20, footY - 63 + bob, 40, 40);
                using (var fill = new SolidBrush(cp.Activated ? main : Color.FromArgb(110, 96, 150)))
                    g.FillPolygon(fill, pts);
                using (var pen = new Pen(cp.Activated ? Color.White : Color.FromArgb(170, 170, 200), 1.4f))
                    g.DrawPolygon(pen, pts);
            }
        }

        private void DrawPortals(Graphics g, Vector2 cam)
        {
            DrawPortal(g, cam, ExitPortal, Color.FromArgb(49, 198, 208), Color.FromArgb(180, 110, 255), false);
            if (SecretPortal != Rectangle.Empty)
                DrawPortal(g, cam, SecretPortal, Color.FromArgb(247, 63, 177), Color.FromArgb(255, 160, 230), true);
        }

        private void DrawPortal(Graphics g, Vector2 cam, Rectangle portal, Color c1, Color c2, bool secret)
        {
            float x = portal.X - cam.X;
            float y = portal.Y - cam.Y;
            float w = portal.Width, h = portal.Height;
            float cx = x + w / 2f, cy = y + h / 2f;

            float pulse = 0.5f + 0.5f * MathF.Sin(_portalAnim * 1.4f + (secret ? 1.7f : 0f));

            // внешнее свечение
            for (int i = 3; i >= 1; i--)
            {
                float pad = i * 5f + pulse * 3f;
                using var halo = new SolidBrush(Color.FromArgb(14 + 8 * i, c1));
                g.FillEllipse(halo, cx - w / 2f - pad, cy - h / 2f - pad * 0.6f, w + pad * 2f, h + pad * 1.2f);
            }

            // тёмная воронка
            using (var core = new SolidBrush(Color.FromArgb(225, 8, 6, 30)))
                g.FillEllipse(core, x + 2, y + 4, w - 4, h - 8);

            // вращающиеся дуги вихря
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int arcs = 5;
            for (int i = 0; i < arcs; i++)
            {
                float k = 1f - i * 0.16f;
                float rx = (w * 0.44f) * k;
                float ry = (h * 0.46f) * k;
                float start = _portalAnim * (58f + i * 23f) * (i % 2 == 0 ? 1f : -1f);
                using var pen = new Pen(Color.FromArgb(110 + i * 28, i % 2 == 0 ? c1 : c2), 2.4f - i * 0.25f);
                g.DrawArc(pen, cx - rx, cy - ry, rx * 2f, ry * 2f, start, 130f + i * 22f);
            }

            // светящийся центр
            using (var coreGlow = new SolidBrush(Color.FromArgb((int)(110 + 70 * pulse), c2)))
                g.FillEllipse(coreGlow, cx - w * 0.16f, cy - h * 0.14f, w * 0.32f, h * 0.28f);
            g.SmoothingMode = old;

            // рамка
            using var rim = new Pen(Color.FromArgb((int)(170 + 70 * pulse), c1), 2f);
            g.DrawRectangle(rim, x, y + 2, w, h - 4);

            string label = secret ? "ТАЙНЫЙ ХОД" : "ВЫХОД";
            var sz = g.MeasureString(label, PortalFont);
            using var lb = new SolidBrush(Color.FromArgb(210, c1));
            g.DrawString(label, PortalFont, lb, cx - sz.Width / 2f, y - 13f);
        }

        public int GetTile(int col, int row)
        {
            if (col < 0 || col >= MapCols)
                return TileSolid;
            if (row < 0)
                return TileEmpty;
            if (row >= MapRows)
                return TileEmpty;

            return _tiles[row, col];
        }
    }
}
