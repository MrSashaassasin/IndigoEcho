using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;
using IndigoEcho.Core;
using IndigoEcho.Level;
using IndigoEcho.Objects;
using IndigoEcho.UI;

namespace IndigoEcho
{
    /// <summary>
    /// Главная форма игры: игровой цикл, отрисовка через фиксированный внутренний буфер 1280×720
    /// с масштабированием под любой размер окна, обработка ввода (клавиатура, мышь, геймпад),
    /// сохранение прогресса, таблица рекордов и полноэкранный режим.
    /// </summary>
    public class GameForm : Form
    {
        public const int VirtualW = 1280;
        public const int VirtualH = 720;

        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private double _lastSeconds;

        private readonly Bitmap _backBuffer;
        private readonly Graphics _ctx;

        private HUD? _hud;
        private readonly MenuScreen _menu;
        private readonly PauseMenu _pauseMenu = new();
        private readonly LeaderboardScreen _leaderboard = new();

        private AppSettings _settings;
        private bool _isFullscreen;
        private Rectangle _windowedBounds = Rectangle.Empty;

        // Ресурсы
        private Image _bg = null!;
        private Image _block1 = null!;
        private Image _block2 = null!;
        private Image _platform = null!;
        private Image _crystal = null!;
        private Image _enemyGround = null!;
        private Image _enemyFlying = null!;
        private readonly Image[] _walk = new Image[5];

        private string _currentMusic = "";
        private float _stateTime;
        private RecordSubmitResult? _lastResult;
        private bool _runRecordSubmitted;

        // Режим снятия скриншотов (--screenshot) — не сохраняет прогресс и не проигрывает звук
        private readonly bool _demoMode;
        private readonly string? _screenshotPath;
        private readonly string _screenshotScene;
        private readonly int _screenshotFrames;
        private int _frameCount;

        public GameForm() : this(null, "menu") { }

        public GameForm(string? screenshotPath, string screenshotScene = "menu")
        {
            _screenshotPath = screenshotPath;
            _screenshotScene = string.IsNullOrWhiteSpace(screenshotScene) ? "menu" : screenshotScene.ToLowerInvariant();
            _demoMode = !string.IsNullOrEmpty(screenshotPath);
            _screenshotFrames = _screenshotScene switch
            {
                "play" => 84,
                "pause" => 104,
                "victory" => 84,
                "gameover" => 84,
                "leaderboard" => 60,
                _ => 84
            };

            Text = "Indigo Echo";
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(VirtualW, VirtualH);
            MinimumSize = new Size(960, 540);
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;
            DoubleBuffered = true;
            BackColor = Color.FromArgb(4, 3, 14);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);

            _settings = _demoMode ? new AppSettings { MusicVolume = 0, SfxVolume = 0 } : SettingsStore.Load();
            AudioManager.Instance.MusicVolume = _settings.MusicVolume;
            AudioManager.Instance.SfxVolume = _settings.SfxVolume;

            LoadAssets();

            _backBuffer = new Bitmap(VirtualW, VirtualH, PixelFormat.Format32bppPArgb);
            _ctx = Graphics.FromImage(_backBuffer);
            _ctx.TextRenderingHint = TextRenderingHint.AntiAlias;
            _ctx.InterpolationMode = InterpolationMode.NearestNeighbor;
            _ctx.PixelOffsetMode = PixelOffsetMode.Half;

            _menu = new MenuScreen(_bg, _crystal) { IsFullscreen = _settings.Fullscreen };

            var gm = GameManager.Instance;
            gm.OnStateChanged += HandleStateChanged;
            gm.OnSecretRoomEntered += HandleSecretRoomEntered;
            gm.OnCheckpointReached += HandleCheckpointReached;
            gm.OnPlayerRespawned += HandlePlayerRespawned;

            InputManager.OnVirtualKeyDown += HandleVirtualKey;

            KeyDown += (_, e) =>
            {
                bool firstPress = !InputManager.IsHeld(e.KeyCode);
                InputManager.OnKeyDown(e.KeyCode);
                if (firstPress) HandleKey(e.KeyCode);
            };
            KeyUp += (_, e) => InputManager.OnKeyUp(e.KeyCode);
            Deactivate += (_, _) => InputManager.Clear();

            MouseMove += (_, e) => HandleMouseMove(e.Location);
            MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) HandleMouseClick(e.Location); };

            _lastSeconds = _clock.Elapsed.TotalSeconds;
            Application.Idle += Tick;

            gm.ChangeState(GameState.MainMenu);
        }

        // ------------------------------------------------------------------
        // Ресурсы
        // ------------------------------------------------------------------

        private void LoadAssets()
        {
            _bg = LoadOrPlaceholder("фон.png", 320, 180, Color.Black, "BG");
            _block1 = LoadOrPlaceholder("блок 1.png", 64, 64, Color.SaddleBrown, "B1");
            _block2 = LoadOrPlaceholder("блок 2.png", 64, 64, Color.Peru, "B2");
            _platform = LoadOrPlaceholder("Платформа.png", 96, 32, Color.Gray, "PL");
            _crystal = LoadOrPlaceholder("Кристал.psd.png", 32, 32, Color.Cyan, "CR");
            _enemyGround = LoadOrPlaceholder("Шахматный конь.png", 64, 64, Color.Magenta, "EG");
            _enemyFlying = LoadOrPlaceholder("a_32x32_pixel_art_asse.png", 64, 64, Color.DeepPink, "EF");
            for (int i = 1; i <= 5; i++) _walk[i - 1] = LoadOrPlaceholder($"Слой {i}.png", 64, 64, Color.Green, $"W{i}");
        }

        private static Image LoadOrPlaceholder(string name, int w, int h, Color fill, string label)
        {
            try
            {
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", name);
                if (File.Exists(path))
                {
                    using var tmp = Image.FromFile(path);
                    return new Bitmap(tmp);
                }
            }
            catch { }

            var bmp = new Bitmap(w, h);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(fill);
                g.DrawString(label, SystemFonts.DefaultFont, Brushes.White, 2, 2);
            }
            return bmp;
        }

        // ------------------------------------------------------------------
        // Жизненный цикл формы
        // ------------------------------------------------------------------

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_settings.Fullscreen) SetFullscreen(true);
            if (_demoMode) StartDemoScene();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            var gm = GameManager.Instance;
            gm.OnStateChanged -= HandleStateChanged;
            gm.OnSecretRoomEntered -= HandleSecretRoomEntered;
            gm.OnCheckpointReached -= HandleCheckpointReached;
            gm.OnPlayerRespawned -= HandlePlayerRespawned;
            InputManager.OnVirtualKeyDown -= HandleVirtualKey;

            AudioManager.Instance.Shutdown();
            InputManager.Clear();

            _hud?.Dispose();
            _hud = null;
            _menu.Dispose();
            _pauseMenu.Dispose();
            _leaderboard.Dispose();

            _ctx.Dispose();
            _backBuffer.Dispose();

            _bg.Dispose();
            _block1.Dispose();
            _block2.Dispose();
            _platform.Dispose();
            _crystal.Dispose();
            _enemyGround.Dispose();
            _enemyFlying.Dispose();
            foreach (var frame in _walk) frame.Dispose();

            base.OnFormClosed(e);
        }

        // ------------------------------------------------------------------
        // Музыка и состояние
        // ------------------------------------------------------------------

        private void HandleStateChanged(GameState state)
        {
            _stateTime = 0f;
            var gm = GameManager.Instance;

            switch (state)
            {
                case GameState.MainMenu:
                    Text = "Indigo Echo";
                    _menu.Refresh();
                    PlayMusic("Menu ost.mp3");
                    break;

                case GameState.Playing:
                    if (gm.CurrentLevel != null)
                        Text = $"Indigo Echo — уровень {gm.CurrentLevelNumber}: {gm.CurrentLevel.Name}";
                    PlayMusic("Level ost.mp3");
                    break;

                case GameState.Paused:
                    AudioManager.Instance.PauseMusic();
                    _pauseMenu.Reset();
                    break;

                case GameState.Victory:
                    AudioManager.Instance.Stop();
                    _currentMusic = "";
                    AudioManager.Instance.PlaySfx(Sfx.Victory);
                    if (IsFinalVictory())
                    {
                        SubmitRunRecord();
                        if (!_demoMode) SaveSystem.Delete();
                    }
                    break;

                case GameState.GameOver:
                    AudioManager.Instance.Stop();
                    _currentMusic = "";
                    SubmitRunRecord();
                    if (!_demoMode) SaveSystem.Delete();
                    break;

                case GameState.Leaderboard:
                    AudioManager.Instance.Stop();
                    _currentMusic = "";
                    break;
            }
        }

        private void PlayMusic(string trackName)
        {
            if (_demoMode) return;
            var audio = AudioManager.Instance;
            if (_currentMusic == trackName)
            {
                audio.ResumeMusic();
                return;
            }
            _currentMusic = trackName;
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", trackName);
            if (File.Exists(path)) audio.PlayLoop(path);
            else audio.Stop();
        }

        private void HandleSecretRoomEntered() => StartLevel(3, previous: GameManager.Instance.PlayerInstance);

        private void HandleCheckpointReached() => SaveProgress();

        private void HandlePlayerRespawned() => AudioManager.Instance.PlaySfx(Sfx.Heal);

        private bool IsFinalVictory()
        {
            int n = GameManager.Instance.CurrentLevelNumber;
            return n >= 2 && n != 3;
        }

        // ------------------------------------------------------------------
        // Обработка ввода
        // ------------------------------------------------------------------

        private void HandleVirtualKey(Keys k) => HandleKey(k);

        private void HandleKey(Keys k)
        {
            var gm = GameManager.Instance;

            switch (gm.State)
            {
                case GameState.MainMenu:
                    if (k == Keys.F11 || (k == Keys.Enter && (ModifierKeys & Keys.Alt) != 0)) { ToggleFullscreen(); return; }
                    if (k == Keys.Enter || k == Keys.Space)
                    {
                        ExecuteMenuAction(_menu.Activate());
                        return;
                    }
                    _menu.HandleKey(k);
                    SaveSettings();
                    return;

                case GameState.Playing:
                    if (k == Keys.Escape || k == Keys.P) gm.Pause();
                    else if (k == Keys.F11) ToggleFullscreen();
                    return;

                case GameState.Paused:
                    if (k == Keys.F11) { ToggleFullscreen(); return; }
                    if (k == Keys.Escape) { AudioManager.Instance.PlaySfx(Sfx.Click); gm.Resume(); return; }
                    if (k == Keys.Enter || k == Keys.Space)
                    {
                        ExecutePauseAction(_pauseMenu.Activate());
                        return;
                    }
                    _pauseMenu.HandleKey(k);
                    SaveSettings();
                    return;

                case GameState.Victory:
                    if (k == Keys.F11) { ToggleFullscreen(); return; }
                    if (k == Keys.Enter || k == Keys.Space) { OnVictoryConfirm(); return; }
                    if (k == Keys.R) { StartLevel(gm.CurrentLevelNumber, previous: gm.PlayerInstance); return; }
                    if (k == Keys.Escape) { LeaveVictoryToMenu(); return; }
                    return;

                case GameState.GameOver:
                    if (k == Keys.F11) { ToggleFullscreen(); return; }
                    if (k == Keys.Enter || k == Keys.Space) { ShowLeaderboardFromResult(); return; }
                    if (k == Keys.R) { NewGame(); return; }
                    if (k == Keys.Escape) { gm.ChangeState(GameState.MainMenu); return; }
                    return;

                case GameState.Leaderboard:
                    if (k == Keys.Enter || k == Keys.Escape || k == Keys.Space)
                    {
                        AudioManager.Instance.PlaySfx(Sfx.Click);
                        gm.ChangeState(GameState.MainMenu);
                    }
                    return;
            }
        }

        private void ExecuteMenuAction(MenuAction action)
        {
            var gm = GameManager.Instance;
            AudioManager.Instance.PlaySfx(Sfx.Click);
            switch (action)
            {
                case MenuAction.Play: NewGame(); break;
                case MenuAction.Continue: ContinueGame(); break;
                case MenuAction.Leaderboard:
                    _leaderboard.Show();
                    gm.ChangeState(GameState.Leaderboard);
                    break;
                case MenuAction.Fullscreen:
                    ToggleFullscreen();
                    _menu.UpdateVolumeText();
                    break;
                case MenuAction.Exit:
                    Close();
                    break;
                case MenuAction.MusicVolume:
                case MenuAction.SfxVolume:
                    SaveSettings();
                    break;
            }
        }

        private void ExecutePauseAction(PauseAction action)
        {
            var gm = GameManager.Instance;
            switch (action)
            {
                case PauseAction.Resume:
                    AudioManager.Instance.PlaySfx(Sfx.Click);
                    gm.Resume();
                    break;
                case PauseAction.Restart:
                    AudioManager.Instance.PlaySfx(Sfx.Click);
                    StartLevel(gm.CurrentLevelNumber, previous: gm.PlayerInstance);
                    break;
                case PauseAction.ToMenu:
                    SaveProgress();
                    AudioManager.Instance.PlaySfx(Sfx.Click);
                    gm.ChangeState(GameState.MainMenu);
                    break;
                case PauseAction.MusicVolume:
                case PauseAction.SfxVolume:
                    SaveSettings();
                    break;
            }
        }

        private void OnVictoryConfirm()
        {
            AudioManager.Instance.PlaySfx(Sfx.Click);
            var gm = GameManager.Instance;
            if (IsFinalVictory())
            {
                ShowLeaderboardFromResult();
                return;
            }
            int next = gm.CurrentLevelNumber == 3 ? 2 : gm.CurrentLevelNumber + 1;
            StartLevel(next, previous: gm.PlayerInstance);
        }

        private void LeaveVictoryToMenu()
        {
            var gm = GameManager.Instance;
            if (!IsFinalVictory())
            {
                int next = gm.CurrentLevelNumber == 3 ? 2 : gm.CurrentLevelNumber + 1;
                SaveLevelStart(next, gm.PlayerInstance);
            }
            gm.ChangeState(GameState.MainMenu);
        }

        private void ShowLeaderboardFromResult()
        {
            if (_lastResult != null) _leaderboard.Apply(_lastResult);
            else _leaderboard.Show();
            GameManager.Instance.ChangeState(GameState.Leaderboard);
        }

        // ------------------------------------------------------------------
        // Мышь
        // ------------------------------------------------------------------

        private PointF ToVirtual(Point client)
        {
            int cw = ClientSize.Width, ch = ClientSize.Height;
            if (cw <= 0 || ch <= 0) return PointF.Empty;
            float scale = Math.Min(cw / (float)VirtualW, ch / (float)VirtualH);
            float dw = VirtualW * scale, dh = VirtualH * scale;
            float dx = (cw - dw) / 2f, dy = (ch - dh) / 2f;
            return new PointF((client.X - dx) / scale, (client.Y - dy) / scale);
        }

        private void HandleMouseMove(Point pt)
        {
            var v = ToVirtual(pt);
            var gm = GameManager.Instance;
            if (gm.State == GameState.MainMenu)
            {
                if (_menu.HandleMouseMove(v.X, v.Y)) AudioManager.Instance.PlaySfx(Sfx.Click);
            }
            else if (gm.State == GameState.Paused)
            {
                if (_pauseMenu.HandleMouseMove(v.X, v.Y)) AudioManager.Instance.PlaySfx(Sfx.Click);
            }
        }

        private void HandleMouseClick(Point pt)
        {
            var v = ToVirtual(pt);
            var gm = GameManager.Instance;
            switch (gm.State)
            {
                case GameState.MainMenu:
                    var ma = _menu.HandleClick(v.X, v.Y);
                    if (ma.HasValue) ExecuteMenuAction(ma.Value);
                    break;
                case GameState.Paused:
                    var pa = _pauseMenu.HandleClick(v.X, v.Y);
                    if (pa.HasValue) ExecutePauseAction(pa.Value);
                    break;
                case GameState.Leaderboard:
                    AudioManager.Instance.PlaySfx(Sfx.Click);
                    gm.ChangeState(GameState.MainMenu);
                    break;
                case GameState.Victory:
                    OnVictoryConfirm();
                    break;
                case GameState.GameOver:
                    ShowLeaderboardFromResult();
                    break;
            }
        }

        // ------------------------------------------------------------------
        // Уровни, игрок, HUD, сохранения
        // ------------------------------------------------------------------

        private HUD CreateHud()
        {
            _hud?.Dispose();
            var hud = new HUD(_crystal);
            hud.OnTimeout += () =>
            {
                var gm = GameManager.Instance;
                if (gm.State == GameState.Playing) gm.ChangeState(GameState.GameOver);
            };
            _hud = hud;
            return hud;
        }

        private Player CreatePlayer(Vector2 pos)
        {
            var p = new Player(pos, _walk);
            p.OnJumped += (center, doubleJump) =>
                AudioManager.Instance.PlaySfx(doubleJump ? Sfx.DoubleJump : Sfx.Jump);
            p.OnLanded += (feet, impact) =>
            {
                if (impact > 360f)
                {
                    AudioManager.Instance.PlaySfx(Sfx.Land);
                    Effects.Dust(feet, 7, 1.2f);
                    if (impact > 720f) Effects.Shake(2.5f, 0.12f);
                }
            };
            return p;
        }

        private void NewGame()
        {
            _runRecordSubmitted = false;
            _lastResult = null;
            StartLevel(1);
        }

        private void ContinueGame()
        {
            var data = SaveSystem.Load();
            if (data == null) { StartLevel(1); return; }
            int levelNumber = data.Level is 1 or 2 or 3 ? data.Level : 1;
            StartLevel(levelNumber, restore: data);
        }

        private void StartLevel(int levelNumber, Player? previous = null, SaveData? restore = null)
        {
            var gm = GameManager.Instance;
            var lvl = new GameLevel(_block1, _block2, _platform, _bg, _crystal, _enemyGround, _enemyFlying);
            switch (levelNumber)
            {
                case 2: lvl.LoadLevel2(); break;
                case 3: lvl.LoadSecretLevel(); break;
                default: lvl.LoadLevel1(); levelNumber = 1; break;
            }

            Vector2 spawn = lvl.PlayerSpawn;
            Vector2? respawn = null;
            int lives = GameManager.DefaultLives;

            var hud = CreateHud();

            if (restore != null)
            {
                if (restore.PlayerX > 0f || restore.PlayerY > 0f)
                {
                    var rp = new Vector2(restore.PlayerX, restore.PlayerY);
                    if (rp.X >= 0f && rp.X < lvl.LevelW - lvl.TileSize && rp.Y > 0f && rp.Y < lvl.LevelH - 40f)
                    {
                        spawn = rp;
                        respawn = rp;
                        foreach (var cp in lvl.Checkpoints)
                            if (Math.Abs(cp.RespawnPosition.X - rp.X) < 4f) cp.Activated = true;
                    }
                }
                lives = Math.Clamp(restore.Lives, 1, GameManager.DefaultLives);
                if (restore.TimeLeft > 1f) hud.SetTimeLeft(restore.TimeLeft);
            }

            var player = CreatePlayer(spawn);
            if (previous != null) player.CarryProgressFrom(previous);
            if (restore != null) player.RestoreProgress(restore.Score, restore.Crystals);

            gm.StartGame(lvl, player, levelNumber, lives, respawn);
            SaveProgress();
        }

        private void SaveProgress()
        {
            if (_demoMode) return;
            var gm = GameManager.Instance;
            var p = gm.PlayerInstance;
            var lvl = gm.CurrentLevel;
            if (p == null || lvl == null) return;

            Vector2 rp = gm.ActiveCheckpoint ?? lvl.PlayerSpawn;
            var data = new SaveData
            {
                PlayerX = rp.X,
                PlayerY = rp.Y,
                Health = Player.MaxHealth,
                Score = p.Score,
                Crystals = p.Crystals,
                Level = gm.CurrentLevelNumber,
                Lives = gm.Lives,
                TimeLeft = _hud?.TimeLeft ?? 300f
            };
            SaveSystem.Save(data);
            _menu.Refresh();
        }

        private void SaveLevelStart(int levelNumber, Player? p)
        {
            if (_demoMode) return;
            var data = new SaveData
            {
                PlayerX = 0f,
                PlayerY = 0f,
                Health = Player.MaxHealth,
                Score = p?.Score ?? 0,
                Crystals = p?.Crystals ?? 0,
                Level = levelNumber,
                Lives = GameManager.DefaultLives,
                TimeLeft = 300f
            };
            SaveSystem.Save(data);
            _menu.Refresh();
        }

        private void SubmitRunRecord()
        {
            if (_demoMode) return;
            if (_runRecordSubmitted) { return; }
            var gm = GameManager.Instance;
            var p = gm.PlayerInstance;
            int score = p?.Score ?? 0;
            int crystals = p?.Crystals ?? 0;
            _runRecordSubmitted = true;
            if (score <= 0) { _lastResult = null; return; }
            _lastResult = RecordStore.Submit(score, crystals);
        }

        private void SaveSettings()
        {
            if (_demoMode) return;
            _settings.MusicVolume = AudioManager.Instance.MusicVolume;
            _settings.SfxVolume = AudioManager.Instance.SfxVolume;
            _settings.Fullscreen = _isFullscreen;
            SettingsStore.Save(_settings);
        }

        // ------------------------------------------------------------------
        // Полноэкранный режим
        // ------------------------------------------------------------------

        private void ToggleFullscreen()
        {
            SetFullscreen(!_isFullscreen);
            _settings.Fullscreen = _isFullscreen;
            SaveSettings();
            _menu.IsFullscreen = _isFullscreen;
        }

        private void SetFullscreen(bool on)
        {
            if (on == _isFullscreen) return;
            _isFullscreen = on;
            if (on)
            {
                _windowedBounds = WindowState == FormWindowState.Maximized ? RestoreBounds : Bounds;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Normal;
                Bounds = Screen.FromControl(this).Bounds;
            }
            else
            {
                FormBorderStyle = FormBorderStyle.Sizable;
                WindowState = FormWindowState.Normal;
                if (!_windowedBounds.IsEmpty) Bounds = _windowedBounds;
                else ClientSize = new Size(VirtualW, VirtualH);
            }
        }

        // ------------------------------------------------------------------
        // Игровой цикл
        // ------------------------------------------------------------------

        private void Tick(object? _, EventArgs e)
        {
            double now = _clock.Elapsed.TotalSeconds;
            float dt = (float)Math.Min(now - _lastSeconds, 0.05);
            _lastSeconds = now;
            if (dt <= 0f) dt = 1f / 60f;

            InputManager.PollGamepad();

            var gm = GameManager.Instance;
            gm.ScreenWidth = VirtualW;
            gm.ScreenHeight = VirtualH;
            _stateTime += dt;

            switch (gm.State)
            {
                case GameState.Playing:
                    gm.GameLoop(dt);
                    if (gm.State == GameState.Playing) _hud?.Update(dt);
                    break;
                case GameState.MainMenu:
                    _menu.Update(dt);
                    break;
                case GameState.Paused:
                    _pauseMenu.Update(dt);
                    break;
                case GameState.Leaderboard:
                    _leaderboard.Update(dt);
                    break;
                case GameState.Victory:
                case GameState.GameOver:
                    Effects.Update(dt);
                    break;
            }

            RunDemoScript(dt);

            InputManager.EndFrame();
            RenderFrame();
            Invalidate();
        }

        private void RenderFrame()
        {
            var g = _ctx;
            var gm = GameManager.Instance;
            g.ResetTransform();
            g.CompositingMode = CompositingMode.SourceOver;
            g.CompositingQuality = CompositingQuality.HighSpeed;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.SmoothingMode = SmoothingMode.None;

            if (gm.State == GameState.MainMenu)
            {
                _menu.Draw(g, VirtualW, VirtualH);
                return;
            }
            if (gm.State == GameState.Leaderboard)
            {
                _leaderboard.Draw(g, VirtualW, VirtualH);
                return;
            }

            if (gm.CurrentLevel != null)
            {
                Vector2 cam = gm.CameraOffset + Effects.GetShakeOffset();
                var state = g.Save();
                g.ScaleTransform(gm.Zoom, gm.Zoom);
                var camDraw = new Vector2(MathF.Round(cam.X), MathF.Round(cam.Y));
                gm.CurrentLevel.Draw(g, camDraw, (int)(VirtualW / gm.Zoom), (int)(VirtualH / gm.Zoom));
                gm.PlayerInstance?.Draw(g, camDraw);
                Effects.Draw(g, camDraw);
                g.Restore(state);

                // Пост-эффект: виньетка
                g.SmoothingMode = SmoothingMode.AntiAlias;
                UiKit.Vignette(g, VirtualW, VirtualH, 118);
                g.SmoothingMode = SmoothingMode.None;
            }
            else
            {
                g.Clear(UiKit.BgDark);
            }

            if (_hud != null && gm.PlayerInstance != null)
            {
                _hud.Draw(g, gm.PlayerInstance, VirtualW, VirtualH,
                    gm.CurrentLevel?.Name ?? "", gm.CurrentLevelNumber, gm.Lives, GameManager.DefaultLives);
            }

            switch (gm.State)
            {
                case GameState.Paused:
                    _pauseMenu.Draw(g, VirtualW, VirtualH);
                    break;
                case GameState.Victory:
                    if (_hud != null && gm.PlayerInstance != null)
                        _hud.DrawVictory(g, VirtualW, VirtualH, gm.PlayerInstance, gm, IsFinalVictory(), _stateTime);
                    break;
                case GameState.GameOver:
                    _hud?.DrawGameOver(g, VirtualW, VirtualH, gm.PlayerInstance, gm, _stateTime);
                    break;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            int cw = ClientSize.Width, ch = ClientSize.Height;
            if (cw <= 0 || ch <= 0) return;

            g.Clear(Color.FromArgb(4, 3, 14));
            if (_backBuffer == null) return;

            float scale = Math.Min(cw / (float)VirtualW, ch / (float)VirtualH);
            float dw = VirtualW * scale, dh = VirtualH * scale;
            float dx = (cw - dw) / 2f, dy = (ch - dh) / 2f;

            g.InterpolationMode = scale >= 0.75f ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBilinear;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.CompositingQuality = CompositingQuality.HighSpeed;
            g.DrawImage(_backBuffer, new RectangleF(MathF.Round(dx), MathF.Round(dy), MathF.Round(dw), MathF.Round(dh)));

            if (dx > 1f || dy > 1f)
            {
                using var pen = new Pen(Color.FromArgb(70, UiKit.Cyan), 1f);
                g.DrawRectangle(pen, MathF.Round(dx), MathF.Round(dy), MathF.Round(dw), MathF.Round(dh));
            }
        }

        // ------------------------------------------------------------------
        // Демо-режим для скриншотов (--screenshot <файл> --scene <сцена>)
        // ------------------------------------------------------------------

        private void StartDemoScene()
        {
            _frameCount = 0;
        }

        private void RunDemoScript(float dt)
        {
            if (!_demoMode) return;
            _frameCount++;
            var gm = GameManager.Instance;

            switch (_screenshotScene)
            {
                case "play":
                    if (_frameCount == 3) NewGame();
                    if (_frameCount == 8)
                    {
                        DemoPreparePlayer();
                        if (gm.PlayerInstance != null) gm.PlayerInstance.Position = new Vector2(gm.PlayerInstance.Position.X, gm.PlayerInstance.Position.Y);
                    }
                    break;

                case "pause":
                    if (_frameCount == 3) NewGame();
                    if (_frameCount == 8) DemoPreparePlayer();
                    if (_frameCount == 64) gm.Pause();
                    break;

                case "victory":
                    if (_frameCount == 3) NewGame();
                    if (_frameCount == 8)
                    {
                        DemoPreparePlayer();
                        var lvl = gm.CurrentLevel; var p = gm.PlayerInstance;
                        if (lvl != null && p != null)
                        {
                            p.Position = new Vector2(lvl.ExitPortal.X + 4f, lvl.ExitPortal.Bottom - p.Height);
                            gm.SnapCameraNow();
                        }
                    }
                    break;

                case "gameover":
                    if (_frameCount == 3) NewGame();
                    if (_frameCount == 8)
                    {
                        DemoPreparePlayer();
                        gm.ChangeState(GameState.GameOver);
                    }
                    break;

                case "leaderboard":
                    if (_frameCount == 3)
                    {
                        var res = new RecordSubmitResult
                        {
                            Entry = new ScoreEntry { Name = "ВЫ", Score = 2480, Crystals = 24, Date = DateTime.Now },
                            Rank = 2,
                            IsNewBest = false
                        };
                        res.Top = new List<ScoreEntry>
                        {
                            new ScoreEntry { Name = "ВЫ", Score = 4120, Crystals = 41, Date = new DateTime(2026, 5, 12, 19, 40, 0) },
                            new ScoreEntry { Name = "ВЫ", Score = 2480, Crystals = 24, Date = DateTime.Now },
                            new ScoreEntry { Name = "ВЫ", Score = 1930, Crystals = 19, Date = new DateTime(2026, 5, 10, 21, 5, 0) },
                            new ScoreEntry { Name = "ВЫ", Score = 1450, Crystals = 15, Date = new DateTime(2026, 5, 9, 18, 22, 0) },
                            new ScoreEntry { Name = "ВЫ", Score = 980, Crystals = 11, Date = new DateTime(2026, 5, 8, 20, 12, 0) },
                            new ScoreEntry { Name = "ВЫ", Score = 640, Crystals = 7, Date = new DateTime(2026, 5, 7, 17, 50, 0) }
                        };
                        _leaderboard.Apply(res);
                        gm.ChangeState(GameState.Leaderboard);
                    }
                    break;
            }

            if (_frameCount >= _screenshotFrames)
            {
                try
                {
                    _backBuffer.Save(_screenshotPath!, ImageFormat.Png);
                }
                catch { }
                Close();
            }
        }

        private void DemoPreparePlayer()
        {
            var gm = GameManager.Instance;
            var p = gm.PlayerInstance;
            var lvl = gm.CurrentLevel;
            if (p == null || lvl == null) return;

            int groundTop = (lvl.MapRows - 2) * lvl.TileSize;
            if (gm.CurrentLevelNumber == 1)
                p.Position = new Vector2(39 * lvl.TileSize, groundTop - p.Height);
            p.AddScore(340);
            for (int i = 0; i < 12; i++) p.AddCrystal();
            gm.SnapCameraNow();
        }
    }
}
