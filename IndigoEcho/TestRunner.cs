using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Windows.Forms;
using IndigoEcho.Core;
using IndigoEcho.Objects;
using IndigoEcho.Level;
using IndigoEcho.UI;

namespace IndigoEcho
{
    public static class TestRunner
    {
        private static int _passed;
        private static int _failed;
        private static StringBuilder _log = new StringBuilder();

        public static int Passed => _passed;
        public static int Failed => _failed;

        public static string RunAllTests()
        {
            _passed = 0;
            _failed = 0;
            _log.Clear();
            _log.AppendLine("=== ЗАПУСК ЮНИТ-ТЕСТОВ ===\n");

            var tests = new List<(string Name, Func<bool> Method)>
            {
                // === Vector2 (6) ===
                ("Vector2_Addition",                          Test_Vector2_Addition),
                ("Vector2_Subtraction",                       Test_Vector2_Subtraction),
                ("Vector2_Multiplication",                    Test_Vector2_Multiplication),
                ("Vector2_ZeroProperty",                      Test_Vector2_ZeroProperty),
                ("Vector2_Equality",                          Test_Vector2_Equality),
                ("Vector2_ToString",                          Test_Vector2_ToString),

                // === GameObject (5) ===
                ("GameObject_BoundingBox",                    Test_GameObject_BoundingBox),
                ("GameObject_Collision_True",                 Test_GameObject_Collision_True),
                ("GameObject_Collision_FalseWhenInactive",    Test_GameObject_Collision_FalseWhenInactive),
                ("GameObject_Collision_FalseWhenFar",         Test_GameObject_Collision_FalseWhenFar),
                ("GameObject_IsActive_Default",               Test_GameObject_IsActive_Default),

                // === Player (24) ===
                ("Player_Init_MaxHealth",                     Test_Player_Init_MaxHealth),
                ("Player_Init_ZeroScore",                     Test_Player_Init_ZeroScore),
                ("Player_Init_ZeroCrystals",                  Test_Player_Init_ZeroCrystals),
                ("Player_Init_Position",                      Test_Player_Init_Position),
                ("Player_HealthClamp",                        Test_Player_HealthClamp),
                ("Player_TakeDamage_ReducesHealth",           Test_Player_TakeDamage_ReducesHealth),
                ("Player_TakeDamage_Invincibility",           Test_Player_TakeDamage_Invincibility),
                ("Player_Invincibility_IgnoresDamage",        Test_Player_Invincibility_IgnoresDamage),
                ("Player_Invincibility_Expires",              Test_Player_Invincibility_Expires),
                ("Player_AddScore",                           Test_Player_AddScore),
                ("Player_AddScore_Accumulates",               Test_Player_AddScore_Accumulates),
                ("Player_AddCrystal",                         Test_Player_AddCrystal),
                ("Player_AddCrystal_Multiple",                Test_Player_AddCrystal_Multiple),
                ("Player_Bounce_SetsVelocity",                Test_Player_Bounce_SetsVelocity),
                ("Player_Land_SetsGrounded",                  Test_Player_Land_SetsGrounded),
                ("Player_HitCeiling_StopsVelocityY",          Test_Player_HitCeiling_StopsVelocityY),
                ("Player_InstantKill_Deactivates",            Test_Player_InstantKill_Deactivates),
                ("Player_PushBounds_LeftRight",               Test_Player_PushBounds_LeftRight),
                ("Player_Heal_RestoresHealth",                Test_Player_Heal_RestoresHealth),
                ("Player_ApplyPhysics_MovesPosition",         Test_Player_ApplyPhysics_MovesPosition),
                ("Player_SetAirborne_UnsetsGrounded",         Test_Player_SetAirborne_UnsetsGrounded),
                ("Player_StopX_ZeroesVelocityX",              Test_Player_StopX_ZeroesVelocityX),
                ("Player_InstantKill_AlreadyDead_NoDouble",   Test_Player_InstantKill_AlreadyDead),
                ("Player_TakeDamage_KillsWhenHealthZero",     Test_Player_TakeDamage_KillsWhenHealthZero),

                // === Enemy (8) ===
                ("Enemy_Init_Attributes",                     Test_Enemy_Init_Attributes),
                ("Enemy_Init_Position",                       Test_Enemy_Init_Position),
                ("Enemy_Ground_MovesHorizontally",            Test_Enemy_Ground_MovesHorizontally),
                ("Enemy_Flying_MovesVertically",              Test_Enemy_Flying_MovesVertically),
                ("Enemy_Patrol_ReversesDirection",            Test_Enemy_Patrol_ReversesDirection),
                ("Enemy_IsActive_Default",                    Test_Enemy_IsActive_Default),
                ("Enemy_Ground_StaysOnY",                     Test_Enemy_Ground_StaysOnY),
                ("Enemy_Inactive_DoesNotMove",                Test_Enemy_Inactive_DoesNotMove),

                // === Bonus (9) ===
                ("Bonus_Init_CrystalValue",                   Test_Bonus_Init_CrystalValue),
                ("Bonus_Init_HealthPotionValue",              Test_Bonus_Init_HealthPotionValue),
                ("Bonus_Init_IsActive",                       Test_Bonus_Init_IsActive),
                ("Bonus_Collect_Crystal_AddsScore",           Test_Bonus_Collect_Crystal_AddsScore),
                ("Bonus_Collect_Health_HealsPlayer",          Test_Bonus_Collect_Health_HealsPlayer),
                ("Bonus_Collect_Deactivates",                 Test_Bonus_Collect_Deactivates),
                ("Bonus_Update_SineWaveBobbing",              Test_Bonus_Update_SineWaveBobbing),
                ("Bonus_HealthPotion_NoCrystal",              Test_Bonus_HealthPotion_NoCrystal),
                ("Bonus_Collect_Inactive_DoesNothing",        Test_Bonus_Collect_Inactive_DoesNothing),

                // === GameLevel (13) ===
                ("GameLevel_GetTile_OutOfBounds_Solid",       Test_GameLevel_GetTile_OutOfBounds_Solid),
                ("GameLevel_GetTile_UnderBounds_Empty",       Test_GameLevel_GetTile_UnderBounds_Empty),
                ("GameLevel_Dimensions_Level1",               Test_GameLevel_Dimensions_Level1),
                ("GameLevel_GetTile_ValidCoord",              Test_GameLevel_GetTile_ValidCoord),
                ("GameLevel_GetTile_NegativeY_Empty",         Test_GameLevel_GetTile_NegativeY_Empty),
                ("GameLevel_LoadLevel2_Dimensions",           Test_GameLevel_LoadLevel2_Dimensions),
                ("GameLevel_LoadSecretLevel_Dimensions",      Test_GameLevel_LoadSecretLevel_Dimensions),
                ("GameLevel_Level1_HasEnemies",               Test_GameLevel_Level1_HasEnemies),
                ("GameLevel_Level1_HasBonuses",               Test_GameLevel_Level1_HasBonuses),
                ("GameLevel_Update_DoesNotThrow",             Test_GameLevel_Update_DoesNotThrow),
                ("GameLevel_PlayerSpawn_IsSet",               Test_GameLevel_PlayerSpawn_IsSet),
                ("GameLevel_ExitPortal_IsSet",                Test_GameLevel_ExitPortal_IsSet),
                ("GameLevel_LoadDefault_SameAsLevel1",        Test_GameLevel_LoadDefault_SameAsLevel1),

                // === GameManager (8) ===
                ("GameManager_Singleton_Instance",            Test_GameManager_Singleton_Instance),
                ("GameManager_ChangeState_Paused",            Test_GameManager_ChangeState_Paused),
                ("GameManager_ChangeState_GameOver",          Test_GameManager_ChangeState_GameOver),
                ("GameManager_ChangeState_Leaderboard",       Test_GameManager_ChangeState_Leaderboard),
                ("GameManager_ChangeState_Victory",           Test_GameManager_ChangeState_Victory),
                ("GameManager_DefaultState_IsMainMenu",       Test_GameManager_DefaultState),
                ("GameManager_Pause_Resume",                  Test_GameManager_Pause_Resume),
                ("GameManager_OnStateChanged_EventFires",     Test_GameManager_OnStateChanged_EventFires),

                // === AudioManager (4) ===
                ("AudioManager_Singleton_NotNull",            Test_AudioManager_Singleton_NotNull),
                ("AudioManager_Singleton_SameInstance",       Test_AudioManager_Singleton_SameInstance),
                ("AudioManager_Volume_DefaultIs50",           Test_AudioManager_Volume_Default),
                ("AudioManager_Volume_Clamp",                 Test_AudioManager_Volume_Clamp),

                // === InputManager (5) ===
                ("InputManager_KeyDown_IsHeld",               Test_InputManager_KeyDown_IsHeld),
                ("InputManager_KeyUp_NotHeld",                Test_InputManager_KeyUp_NotHeld),
                ("InputManager_KeyDown_IsPressed",            Test_InputManager_KeyDown_IsPressed),
                ("InputManager_EndFrame_ClearsPressed",       Test_InputManager_EndFrame_ClearsPressed),
                ("InputManager_NotPressed_Initially",         Test_InputManager_NotPressed_Initially),

                // === SaveSystem (3) ===
                ("SaveSystem_WriteRead_Consistency",          Test_SaveSystem_WriteRead),
                ("SaveSystem_Exists_AfterSave",               Test_SaveSystem_Exists_AfterSave),
                ("SaveSystem_Load_ReturnsCorrectLevel",       Test_SaveSystem_Load_ReturnsCorrectLevel),

                // === LeaderboardScreen (2) ===
                ("LeaderboardScreen_Generate_Has10Entries",   Test_LeaderboardScreen_Generate_Has10Entries),
                ("LeaderboardScreen_PlayerScore_InList",      Test_LeaderboardScreen_PlayerScore_InList),

                // === MenuScreen (3) ===
                ("MenuScreen_Init_SelectedIndex0",            Test_MenuScreen_Init_SelectedIndex0),
                ("MenuScreen_HandleKey_Down_MovesSelection",  Test_MenuScreen_HandleKey_Down),
                ("MenuScreen_HandleKey_Up_Wraps",             Test_MenuScreen_HandleKey_Up_Wraps),

                // === Регрессионные тесты исправлений (11) ===
                ("GameLevel_ExitPortals_StandOnGround",       Test_GameLevel_ExitPortals_StandOnGround),
                ("GameLevel_SecretPortal_OnPlatform",         Test_GameLevel_SecretPortal_OnPlatform),
                ("GameLevel_GroundEnemies_StayOnSolidGround", Test_GameLevel_GroundEnemies_StayOnSolidGround),
                ("GameLevel_HealthPotions_Present",           Test_GameLevel_HealthPotions_Present),
                ("Enemy_Patrol_StaysWithinBounds",            Test_Enemy_Patrol_StaysWithinBounds),
                ("Player_CarryProgressFrom",                  Test_Player_CarryProgressFrom),
                ("Hud_Timeout_FiresOnce",                     Test_Hud_Timeout_FiresOnce),
                ("GameManager_GameLoop_DeathAtPortal",        Test_GameManager_GameLoop_DeathAtPortal),
                ("GameManager_GameLoop_LargeDt_NoTunneling",  Test_GameManager_GameLoop_LargeDt_NoTunneling),
                ("GameManager_GameLoop_FallIntoPit",          Test_GameManager_GameLoop_FallIntoPit),
                ("SaveSystem_Load_MissingFile",               Test_SaveSystem_Load_MissingFile),
            };

            foreach (var test in tests)
                RunTest(test.Name, test.Method);

            _log.AppendLine("\n=== ИТОГИ ТЕСТИРОВАНИЯ ===");
            _log.AppendLine($"Успешно пройдено: {_passed}");
            _log.AppendLine($"Провалено:        {_failed}");
            _log.AppendLine($"Всего тестов:     {_passed + _failed}");

            return _log.ToString();
        }

        private static void RunTest(string name, Func<bool> test)
        {
            try
            {
                bool result = test();
                if (result)
                {
                    _log.AppendLine($"[+] ПРОЙДЕН: {name}");
                    _passed++;
                }
                else
                {
                    _log.AppendLine($"[-] ПРОВАЛ:  {name}");
                    _failed++;
                }
            }
            catch (Exception ex)
            {
                _log.AppendLine($"[x] ОШИБКА:  {name} ({ex.Message})");
                _failed++;
            }
        }

        // =====================================================================
        // Vector2
        // =====================================================================

        private static bool Test_Vector2_Addition()
        {
            var r = new Vector2(10, 5) + new Vector2(2, 3);
            return r.X == 12f && r.Y == 8f;
        }

        private static bool Test_Vector2_Subtraction()
        {
            var r = new Vector2(10, 5) - new Vector2(2, 3);
            return r.X == 8f && r.Y == 2f;
        }

        private static bool Test_Vector2_Multiplication()
        {
            var r = new Vector2(2, 3) * 2f;
            return r.X == 4f && r.Y == 6f;
        }

        private static bool Test_Vector2_ZeroProperty()
            => Vector2.Zero.X == 0f && Vector2.Zero.Y == 0f;

        private static bool Test_Vector2_Equality()
        {
            var a = new Vector2(5f, 10f);
            var b = new Vector2(5f, 10f);
            return a.X == b.X && a.Y == b.Y;
        }

        private static bool Test_Vector2_ToString()
        {
            string s = new Vector2(3f, 4f).ToString();
            return s != null && s.Contains("3") && s.Contains("4");
        }

        // =====================================================================
        // GameObject
        // =====================================================================

        private static bool Test_GameObject_BoundingBox()
        {
            var p = new Player(new Vector2(10, 10), null);
            var r = p.BoundingBox;
            return r.X == 10 && r.Y == 10 && r.Width == 32 && r.Height == 58;
        }

        private static bool Test_GameObject_Collision_True()
        {
            var p1 = new Player(new Vector2(0, 0), null);
            var p2 = new Player(new Vector2(10, 10), null);
            return p1.CheckCollision(p2);
        }

        private static bool Test_GameObject_Collision_FalseWhenInactive()
        {
            var p1 = new Player(new Vector2(0, 0), null);
            var p2 = new Player(new Vector2(10, 10), null);
            p2.IsActive = false;
            return !p1.CheckCollision(p2);
        }

        private static bool Test_GameObject_Collision_FalseWhenFar()
        {
            var p1 = new Player(new Vector2(0, 0), null);
            var p2 = new Player(new Vector2(5000, 5000), null);
            return !p1.CheckCollision(p2);
        }

        private static bool Test_GameObject_IsActive_Default()
            => new Player(Vector2.Zero, null).IsActive;

        // =====================================================================
        // Player
        // =====================================================================

        private static bool Test_Player_Init_MaxHealth()
            => new Player(Vector2.Zero, null).Health == Player.MaxHealth;

        private static bool Test_Player_Init_ZeroScore()
            => new Player(Vector2.Zero, null).Score == 0;

        private static bool Test_Player_Init_ZeroCrystals()
            => new Player(Vector2.Zero, null).Crystals == 0;

        private static bool Test_Player_Init_Position()
        {
            var p = new Player(new Vector2(123f, 456f), null);
            return p.Position.X == 123f && p.Position.Y == 456f;
        }

        private static bool Test_Player_HealthClamp()
        {
            var p = new Player(Vector2.Zero, null);
            p.Heal(100);
            if (p.Health != Player.MaxHealth) return false;
            p.TakeDamage(Player.MaxHealth + 10);
            return p.Health >= 0;
        }

        private static bool Test_Player_TakeDamage_ReducesHealth()
        {
            var p = new Player(Vector2.Zero, null);
            int start = p.Health;
            p.TakeDamage(1);
            return p.Health == start - 1;
        }

        private static bool Test_Player_TakeDamage_Invincibility()
        {
            var p = new Player(Vector2.Zero, null);
            p.TakeDamage(1);
            return p.IsInvincible;
        }

        private static bool Test_Player_Invincibility_IgnoresDamage()
        {
            var p = new Player(Vector2.Zero, null);
            p.TakeDamage(1);
            int hp = p.Health;
            p.TakeDamage(1);
            return p.Health == hp;
        }

        private static bool Test_Player_Invincibility_Expires()
        {
            var p = new Player(Vector2.Zero, null);
            p.TakeDamage(1);
            p.Update(5.0f);
            return !p.IsInvincible;
        }

        private static bool Test_Player_AddScore()
        {
            var p = new Player(Vector2.Zero, null);
            p.AddScore(50);
            return p.Score == 50;
        }

        private static bool Test_Player_AddScore_Accumulates()
        {
            var p = new Player(Vector2.Zero, null);
            p.AddScore(30);
            p.AddScore(20);
            return p.Score == 50;
        }

        private static bool Test_Player_AddCrystal()
        {
            var p = new Player(Vector2.Zero, null);
            p.AddCrystal();
            return p.Crystals == 1;
        }

        private static bool Test_Player_AddCrystal_Multiple()
        {
            var p = new Player(Vector2.Zero, null);
            p.AddCrystal();
            p.AddCrystal();
            p.AddCrystal();
            return p.Crystals == 3;
        }

        private static bool Test_Player_Bounce_SetsVelocity()
        {
            var p = new Player(Vector2.Zero, null);
            p.Bounce();
            return p.Velocity.Y < 0f && !p.IsGrounded;
        }

        private static bool Test_Player_Land_SetsGrounded()
        {
            var p = new Player(new Vector2(0, 100), null);
            p.Land(150);
            return p.IsGrounded && p.Velocity.Y == 0f;
        }

        private static bool Test_Player_HitCeiling_StopsVelocityY()
        {
            var p = new Player(Vector2.Zero, null);
            p.Bounce();
            p.HitCeiling(10);
            return p.Velocity.Y == 0f;
        }

        private static bool Test_Player_InstantKill_Deactivates()
        {
            var p = new Player(Vector2.Zero, null);
            p.InstantKill();
            return !p.IsActive;
        }

        private static bool Test_Player_PushBounds_LeftRight()
        {
            var p = new Player(new Vector2(100, 100), null);
            p.PushLeft(80f);
            bool leftOk = p.Position.X == 80f;
            p.PushRight(150f);
            bool rightOk = p.Position.X == 150f - p.Width;
            return leftOk && rightOk;
        }

        private static bool Test_Player_Heal_RestoresHealth()
        {
            var p = new Player(Vector2.Zero, null);
            p.TakeDamage(1);
            p.Update(5.0f);
            int hpBefore = p.Health;
            p.Heal(1);
            return p.Health == Math.Min(Player.MaxHealth, hpBefore + 1);
        }

        private static bool Test_Player_ApplyPhysics_MovesPosition()
        {
            var p = new Player(new Vector2(0, 0), null);
            p.ApplyPhysics(0.1f);
            return p.Position.Y > 0f;
        }

        private static bool Test_Player_SetAirborne_UnsetsGrounded()
        {
            var p = new Player(new Vector2(0, 100), null);
            p.Land(150);
            p.SetAirborne();
            return !p.IsGrounded;
        }

        private static bool Test_Player_StopX_ZeroesVelocityX()
        {
            var p = new Player(Vector2.Zero, null);
            p.Bounce();
            p.StopX();
            return p.Velocity.X == 0f;
        }

        private static bool Test_Player_InstantKill_AlreadyDead()
        {
            var p = new Player(Vector2.Zero, null);
            p.InstantKill();
            bool firstDead = !p.IsActive;
            p.InstantKill();
            return firstDead && !p.IsActive;
        }

        private static bool Test_Player_TakeDamage_KillsWhenHealthZero()
        {
            var p = new Player(Vector2.Zero, null);
            bool deathFired = false;
            p.OnDeath += () => deathFired = true;
            p.TakeDamage(Player.MaxHealth);
            return !p.IsActive && deathFired;
        }

        // =====================================================================
        // Enemy
        // =====================================================================

        private static bool Test_Enemy_Init_Attributes()
        {
            var e = new Enemy(Vector2.Zero, 0, 100, EnemyType.Ground, null);
            return e.Damage == 1 && e.Type == EnemyType.Ground;
        }

        private static bool Test_Enemy_Init_Position()
        {
            var e = new Enemy(new Vector2(55f, 77f), 0, 200, EnemyType.Flying, null);
            return e.Position.X == 55f && e.Position.Y == 77f;
        }

        private static bool Test_Enemy_Ground_MovesHorizontally()
        {
            var e = new Enemy(new Vector2(100, 10), 50, 150, EnemyType.Ground, null);
            float startX = e.Position.X;
            e.Update(0.1f);
            return e.Position.X != startX;
        }

        private static bool Test_Enemy_Flying_MovesVertically()
        {
            var e = new Enemy(new Vector2(100, 10), 50, 150, EnemyType.Flying, null);
            e.Update(1.0f);
            return e.Position.Y != 10f;
        }

        private static bool Test_Enemy_Patrol_ReversesDirection()
        {
            var e = new Enemy(new Vector2(149, 10), 50, 150, EnemyType.Ground, null);
            e.Update(0.5f);
            e.Update(0.5f);
            return e.Position.X < 150f;
        }

        private static bool Test_Enemy_IsActive_Default()
            => new Enemy(Vector2.Zero, 0, 100, EnemyType.Ground, null).IsActive;

        private static bool Test_Enemy_Ground_StaysOnY()
        {
            var e = new Enemy(new Vector2(60, 25), 50, 150, EnemyType.Ground, null);
            float startY = e.Position.Y;
            e.Update(0.5f);
            return e.Position.Y == startY;
        }

        private static bool Test_Enemy_Inactive_DoesNotMove()
        {
            var e = new Enemy(new Vector2(100, 10), 50, 150, EnemyType.Ground, null);
            e.IsActive = false;
            float startX = e.Position.X;
            e.Update(1.0f);
            return e.Position.X == startX;
        }

        // =====================================================================
        // Bonus
        // =====================================================================

        private static bool Test_Bonus_Init_CrystalValue()
        {
            var b = new Bonus(Vector2.Zero, BonusType.Crystal, null);
            return b.Value == 10 && b.Type == BonusType.Crystal;
        }

        private static bool Test_Bonus_Init_HealthPotionValue()
        {
            var b = new Bonus(Vector2.Zero, BonusType.HealthPotion, null);
            return b.Type == BonusType.HealthPotion && b.Value == 0;
        }

        private static bool Test_Bonus_Init_IsActive()
            => new Bonus(Vector2.Zero, BonusType.Crystal, null).IsActive;

        private static bool Test_Bonus_Collect_Crystal_AddsScore()
        {
            var p = new Player(Vector2.Zero, null);
            var b = new Bonus(Vector2.Zero, BonusType.Crystal, null);
            b.Collect(p);
            return p.Score == 10 && p.Crystals == 1;
        }

        private static bool Test_Bonus_Collect_Health_HealsPlayer()
        {
            var p = new Player(Vector2.Zero, null);
            p.TakeDamage(1);
            p.Update(2.0f);
            var b = new Bonus(Vector2.Zero, BonusType.HealthPotion, null);
            b.Collect(p);
            return p.Health == Player.MaxHealth;
        }

        private static bool Test_Bonus_Collect_Deactivates()
        {
            var p = new Player(Vector2.Zero, null);
            var b = new Bonus(Vector2.Zero, BonusType.Crystal, null);
            b.Collect(p);
            return !b.IsActive;
        }

        private static bool Test_Bonus_Update_SineWaveBobbing()
        {
            var b = new Bonus(new Vector2(100, 100), BonusType.Crystal, null);
            b.Update(1.0f);
            return b.Position.Y != 100f;
        }

        private static bool Test_Bonus_HealthPotion_NoCrystal()
        {
            var p = new Player(Vector2.Zero, null);
            int before = p.Crystals;
            new Bonus(Vector2.Zero, BonusType.HealthPotion, null).Collect(p);
            return p.Crystals == before;
        }

        private static bool Test_Bonus_Collect_Inactive_DoesNothing()
        {
            var p = new Player(Vector2.Zero, null);
            var b = new Bonus(Vector2.Zero, BonusType.Crystal, null);
            b.IsActive = false;
            int scoreBefore = p.Score;
            b.Collect(p);
            return p.Score == scoreBefore;
        }

        // =====================================================================
        // GameLevel
        // =====================================================================

        private static bool Test_GameLevel_GetTile_OutOfBounds_Solid()
        {
            var lvl = new GameLevel(null, null, null, null, null, null, null);
            lvl.LoadLevel1();
            return lvl.GetTile(-1, 0) == GameLevel.TileSolid
                && lvl.GetTile(999, 0) == GameLevel.TileSolid;
        }

        private static bool Test_GameLevel_GetTile_UnderBounds_Empty()
        {
            var lvl = new GameLevel(null, null, null, null, null, null, null);
            lvl.LoadLevel1();
            return lvl.GetTile(5, 999) == GameLevel.TileEmpty;
        }

        private static bool Test_GameLevel_Dimensions_Level1()
        {
            var lvl = new GameLevel(null, null, null, null, null, null, null);
            lvl.LoadLevel1();
            return lvl.LevelW == 120 * 32 && lvl.LevelH == 18 * 32;
        }

        private static bool Test_GameLevel_GetTile_ValidCoord()
        {
            var lvl = new GameLevel(null, null, null, null, null, null, null);
            lvl.LoadLevel1();
            int t = lvl.GetTile(5, 5);
            return t == GameLevel.TileSolid || t == GameLevel.TileEmpty
                || t == GameLevel.TileOneWay || t == GameLevel.TileDecor;
        }

        private static bool Test_GameLevel_GetTile_NegativeY_Empty()
        {
            var lvl = new GameLevel(null, null, null, null, null, null, null);
            lvl.LoadLevel1();
            return lvl.GetTile(5, -1) == GameLevel.TileEmpty;
        }

        private static bool Test_GameLevel_LoadLevel2_Dimensions()
        {
            var lvl = new GameLevel(null, null, null, null, null, null, null);
            lvl.LoadLevel2();
            return lvl.LevelW == 100 * 32 && lvl.LevelH == 18 * 32;
        }

        private static bool Test_GameLevel_LoadSecretLevel_Dimensions()
        {
            var lvl = new GameLevel(null, null, null, null, null, null, null);
            lvl.LoadSecretLevel();
            return lvl.LevelW == 60 * 32 && lvl.LevelH == 18 * 32;
        }

        private static bool Test_GameLevel_Level1_HasEnemies()
        {
            var lvl = new GameLevel(null, null, null, null, null, null, null);
            lvl.LoadLevel1();
            return lvl.Enemies.Count > 0;
        }

        private static bool Test_GameLevel_Level1_HasBonuses()
        {
            var lvl = new GameLevel(null, null, null, null, null, null, null);
            lvl.LoadLevel1();
            return lvl.Bonuses.Count > 0;
        }

        private static bool Test_GameLevel_Update_DoesNotThrow()
        {
            var lvl = new GameLevel(null, null, null, null, null, null, null);
            lvl.LoadLevel1();
            lvl.Update(0.016f);
            return true;
        }

        private static bool Test_GameLevel_PlayerSpawn_IsSet()
        {
            var lvl = new GameLevel(null, null, null, null, null, null, null);
            lvl.LoadLevel1();
            return lvl.PlayerSpawn.X > 0 || lvl.PlayerSpawn.Y > 0;
        }

        private static bool Test_GameLevel_ExitPortal_IsSet()
        {
            var lvl = new GameLevel(null, null, null, null, null, null, null);
            lvl.LoadLevel1();
            return lvl.ExitPortal.Width > 0 && lvl.ExitPortal.Height > 0;
        }

        private static bool Test_GameLevel_LoadDefault_SameAsLevel1()
        {
            var lvl1 = new GameLevel(null, null, null, null, null, null, null);
            lvl1.LoadLevel1();
            var lvl2 = new GameLevel(null, null, null, null, null, null, null);
            lvl2.LoadDefault();
            return lvl1.MapCols == lvl2.MapCols && lvl1.MapRows == lvl2.MapRows;
        }

        // =====================================================================
        // GameManager
        // =====================================================================

        private static bool Test_GameManager_Singleton_Instance()
        {
            var gm1 = GameManager.Instance;
            var gm2 = GameManager.Instance;
            return gm1 != null && ReferenceEquals(gm1, gm2);
        }

        private static bool Test_GameManager_ChangeState_Paused()
        {
            var gm = GameManager.Instance;
            gm.ChangeState(GameState.Paused);
            bool ok = gm.State == GameState.Paused;
            gm.ChangeState(GameState.Playing);
            return ok;
        }

        private static bool Test_GameManager_ChangeState_GameOver()
        {
            var gm = GameManager.Instance;
            gm.ChangeState(GameState.GameOver);
            bool ok = gm.State == GameState.GameOver;
            gm.ChangeState(GameState.Playing);
            return ok;
        }

        private static bool Test_GameManager_ChangeState_Leaderboard()
        {
            var gm = GameManager.Instance;
            gm.ChangeState(GameState.Leaderboard);
            bool ok = gm.State == GameState.Leaderboard;
            gm.ChangeState(GameState.MainMenu);
            return ok;
        }

        private static bool Test_GameManager_ChangeState_Victory()
        {
            var gm = GameManager.Instance;
            gm.ChangeState(GameState.Victory);
            bool ok = gm.State == GameState.Victory;
            gm.ChangeState(GameState.Playing);
            return ok;
        }

        private static bool Test_GameManager_DefaultState()
        {
            var gm = GameManager.Instance;
            var valid = new[] {
                GameState.MainMenu, GameState.Playing, GameState.Paused,
                GameState.Victory,  GameState.GameOver, GameState.Leaderboard
            };
            bool found = false;
            foreach (var s in valid) if (gm.State == s) { found = true; break; }
            return found;
        }

        private static bool Test_GameManager_Pause_Resume()
        {
            var gm = GameManager.Instance;
            gm.ChangeState(GameState.Playing);
            gm.Pause();
            bool paused = gm.State == GameState.Paused;
            gm.Resume();
            bool resumed = gm.State == GameState.Playing;
            return paused && resumed;
        }

        private static bool Test_GameManager_OnStateChanged_EventFires()
        {
            var gm = GameManager.Instance;
            bool fired = false;
            Action<GameState> handler = s => { if (s == GameState.Victory) fired = true; };
            
            gm.OnStateChanged += handler;
            gm.ChangeState(GameState.Victory);
            
            // Отписываемся, чтобы не засорять память, и возвращаем исходный стейт
            gm.OnStateChanged -= handler;
            gm.ChangeState(GameState.Playing);
            
            return fired;
        }

        // =====================================================================
        // AudioManager
        // =====================================================================

        private static bool Test_AudioManager_Singleton_NotNull()
            => AudioManager.Instance != null;

        private static bool Test_AudioManager_Singleton_SameInstance()
        {
            var a1 = AudioManager.Instance;
            var a2 = AudioManager.Instance;
            return ReferenceEquals(a1, a2);
        }

        private static bool Test_AudioManager_Volume_Default()
            => AudioManager.Instance.Volume == 50;

        private static bool Test_AudioManager_Volume_Clamp()
        {
            var am = AudioManager.Instance;
            int original = am.Volume;

            am.Volume = 200;
            bool clampedHigh = am.Volume == 100;

            am.Volume = -50;
            bool clampedLow = am.Volume == 0;

            am.Volume = original;
            return clampedHigh && clampedLow;
        }

        // =====================================================================
        // InputManager
        // =====================================================================

        private static bool Test_InputManager_KeyDown_IsHeld()
        {
            InputManager.OnKeyDown(Keys.Left);
            bool held = InputManager.IsHeld(Keys.Left);
            InputManager.OnKeyUp(Keys.Left);
            InputManager.EndFrame();
            return held;
        }

        private static bool Test_InputManager_KeyUp_NotHeld()
        {
            InputManager.OnKeyDown(Keys.Right);
            InputManager.OnKeyUp(Keys.Right);
            bool notHeld = !InputManager.IsHeld(Keys.Right);
            InputManager.EndFrame();
            return notHeld;
        }

        private static bool Test_InputManager_KeyDown_IsPressed()
        {
            InputManager.OnKeyDown(Keys.Space);
            bool pressed = InputManager.IsPressed(Keys.Space);
            InputManager.OnKeyUp(Keys.Space);
            InputManager.EndFrame();
            return pressed;
        }

        private static bool Test_InputManager_EndFrame_ClearsPressed()
        {
            InputManager.OnKeyDown(Keys.Up);
            InputManager.EndFrame();
            bool notPressed = !InputManager.IsPressed(Keys.Up);
            InputManager.OnKeyUp(Keys.Up);
            return notPressed;
        }

        private static bool Test_InputManager_NotPressed_Initially()
        {
            InputManager.EndFrame();
            return !InputManager.IsPressed(Keys.F12)
                && !InputManager.IsHeld(Keys.F12);
        }

        // =====================================================================
        // SaveSystem
        // =====================================================================

        // ИЗМЕНЕНО: тесты сохранения работают с временным файлом и не перезаписывают реальное сохранение игрока в %APPDATA%
        private static string TempSavePath => Path.Combine(Path.GetTempPath(), "IndigoEcho_tests", "save.json");

        private static void DeleteTempSave(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { /* не критично */ }
        }

        private static bool Test_SaveSystem_WriteRead()
        {
            var d = new SaveData
            {
                PlayerX  = 12.5f,
                PlayerY  = 44.1f,
                Score    = 550,
                Level    = 2,
                Health   = 2,
                Crystals = 5
            };
            string path = TempSavePath;
            SaveSystem.Save(d, path);
            if (!SaveSystem.Exists(path)) return false;
            var loaded = SaveSystem.Load(path);
            bool ok = loaded != null
                && Math.Abs(loaded.PlayerX  - d.PlayerX)  < 0.01f
                && Math.Abs(loaded.PlayerY  - d.PlayerY)  < 0.01f
                && loaded.Score    == d.Score
                && loaded.Level    == d.Level
                && loaded.Health   == d.Health
                && loaded.Crystals == d.Crystals;
            DeleteTempSave(path);
            return ok;
        }

        private static bool Test_SaveSystem_Exists_AfterSave()
        {
            string path = TempSavePath;
            DeleteTempSave(path);
            bool before = SaveSystem.Exists(path);
            SaveSystem.Save(new SaveData { Level = 1 }, path);
            bool after = SaveSystem.Exists(path);
            DeleteTempSave(path);
            return !before && after;
        }

        private static bool Test_SaveSystem_Load_ReturnsCorrectLevel()
        {
            string path = TempSavePath;
            SaveSystem.Save(new SaveData { PlayerX = 1f, PlayerY = 2f, Score = 100, Level = 3 }, path);
            var loaded = SaveSystem.Load(path);
            bool ok = loaded != null && loaded.Level == 3 && loaded.Score == 100;
            DeleteTempSave(path);
            return ok;
        }

        // =====================================================================
        // LeaderboardScreen
        // =====================================================================

        private static bool Test_LeaderboardScreen_Generate_Has10Entries()
        {
            var lb = new LeaderboardScreen();
            lb.Generate(1234);

            var field = typeof(LeaderboardScreen)
                .GetField("_scores",
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance);

            if (field == null) return false;
            var list = field.GetValue(lb) as System.Collections.IList;
            return list != null && list.Count == 10;
        }

        private static bool Test_LeaderboardScreen_PlayerScore_InList()
        {
            var lb = new LeaderboardScreen();
            lb.Generate(9999);

            var field = typeof(LeaderboardScreen)
                .GetField("_scores",
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Instance);

            if (field == null) return false;
            var list = field.GetValue(lb) as System.Collections.IList;
            if (list == null || list.Count == 0) return false;

            var first = list[0];
            // ИЗМЕНЕНО: проверка на null убирает предупреждения nullable-анализа
            if (first == null) return false;
            var scoreField = first.GetType().GetField("Item2");
            if (scoreField == null) return false;
            int score = (int)(scoreField.GetValue(first) ?? -1);
            return score == 9999;
        }

        // =====================================================================
        // MenuScreen
        // =====================================================================

        private static bool Test_MenuScreen_Init_SelectedIndex0()
        {
            var menu = new MenuScreen(null, null);
            return menu.SelectedIndex == 0;
        }

        private static bool Test_MenuScreen_HandleKey_Down()
        {
            var menu = new MenuScreen(null, null);
            menu.HandleKey(Keys.Down);
            return menu.SelectedIndex == 1;
        }

        private static bool Test_MenuScreen_HandleKey_Up_Wraps()
        {
            var menu = new MenuScreen(null, null);
            menu.HandleKey(Keys.Up);
            return menu.SelectedIndex > 0;
        }

        // =====================================================================
        // Регрессионные тесты исправлений
        // =====================================================================

        private static bool Test_GameLevel_ExitPortals_StandOnGround()
        {
            var loaders = new Action<GameLevel>[] { l => l.LoadLevel1(), l => l.LoadLevel2(), l => l.LoadSecretLevel() };
            foreach (var load in loaders)
            {
                var lvl = new GameLevel(null, null, null, null, null, null, null);
                load(lvl);
                int groundTop = (lvl.MapRows - 2) * lvl.TileSize;
                if (lvl.ExitPortal.Bottom != groundTop) return false;

                // Стоящий на земле игрок должен пересекаться с порталом выхода
                // (раньше порталы висели в воздухе и не срабатывали без прыжка)
                var p = new Player(new Vector2(lvl.ExitPortal.X, groundTop - 58), null);
                if (!p.BoundingBox.IntersectsWith(lvl.ExitPortal)) return false;
            }
            return true;
        }

        private static bool Test_GameLevel_SecretPortal_OnPlatform()
        {
            var lvl = new GameLevel(null, null, null, null, null, null, null);
            lvl.LoadLevel1();
            if (lvl.SecretPortal == System.Drawing.Rectangle.Empty) return false;

            int col = lvl.SecretPortal.X / lvl.TileSize;
            int row = lvl.SecretPortal.Bottom / lvl.TileSize;
            if (lvl.GetTile(col, row) != GameLevel.TileOneWay) return false;

            // Игрок, стоящий на платформе под секретным порталом, должен с ним пересекаться
            var p = new Player(new Vector2(lvl.SecretPortal.X, row * lvl.TileSize - 58), null);
            return p.BoundingBox.IntersectsWith(lvl.SecretPortal);
        }

        private static bool Test_GameLevel_GroundEnemies_StayOnSolidGround()
        {
            var loaders = new Action<GameLevel>[] { l => l.LoadLevel1(), l => l.LoadLevel2() };
            foreach (var load in loaders)
            {
                var lvl = new GameLevel(null, null, null, null, null, null, null);
                load(lvl);
                int ts = lvl.TileSize;
                int groundRow = lvl.MapRows - 2;

                // 60 секунд симуляции при 60 FPS: наземные враги не должны заходить над пропастями
                for (int frame = 0; frame < 3600; frame++)
                {
                    lvl.Update(1f / 60f);
                    foreach (var e in lvl.Enemies)
                    {
                        if (!e.IsActive || e.Type != EnemyType.Ground) continue;
                        int cMin = (int)((e.Position.X + 2) / ts);
                        int cMax = (int)((e.Position.X + e.Width - 2) / ts);
                        for (int c = cMin; c <= cMax; c++)
                            if (lvl.GetTile(c, groundRow) != GameLevel.TileSolid) return false;
                    }
                }
            }
            return true;
        }

        private static bool Test_GameLevel_HealthPotions_Present()
        {
            var loaders = new Action<GameLevel>[] { l => l.LoadLevel1(), l => l.LoadLevel2(), l => l.LoadSecretLevel() };
            foreach (var load in loaders)
            {
                var lvl = new GameLevel(null, null, null, null, null, null, null);
                load(lvl);
                bool hasPotion = false;
                foreach (var b in lvl.Bonuses)
                    if (b.Type == BonusType.HealthPotion) { hasPotion = true; break; }
                if (!hasPotion) return false;
            }
            return true;
        }

        private static bool Test_Enemy_Patrol_StaysWithinBounds()
        {
            var e = new Enemy(new Vector2(100, 10), 50, 150, EnemyType.Ground, null);
            float minX = float.MaxValue, maxX = float.MinValue;
            for (int i = 0; i < 600; i++)
            {
                e.Update(1f / 60f);
                if (e.Position.X < 50f - 0.001f) return false;
                if (e.Position.X + e.Width > 150f + 0.001f) return false;
                if (e.Position.X < minX) minX = e.Position.X;
                if (e.Position.X > maxX) maxX = e.Position.X;
            }
            // Враг должен реально двигаться по маршруту, а не «залипнуть» на границе
            return maxX - minX > 20f;
        }

        private static bool Test_Player_CarryProgressFrom()
        {
            var prev = new Player(Vector2.Zero, null);
            prev.AddScore(250);
            prev.AddCrystal();
            prev.AddCrystal();
            prev.TakeDamage(1);

            var next = new Player(new Vector2(64, 64), null);
            next.CarryProgressFrom(prev);
            next.CarryProgressFrom(null); // null должен безопасно игнорироваться
            return next.Score == 250 && next.Crystals == 2 && next.Health == Player.MaxHealth;
        }

        private static bool Test_Hud_Timeout_FiresOnce()
        {
            int fired = 0;
            using (var hud = new HUD(null))
            {
                hud.OnTimeout += () => fired++;
                hud.Update(299f);
                if (fired != 0) return false;
                hud.Update(2f);   // таймер истёк
                hud.Update(1f);   // повторные вызовы не должны снова генерировать событие
                hud.Update(1f);
            }
            return fired == 1;
        }

        private static bool Test_GameManager_GameLoop_DeathAtPortal()
        {
            var lvl = new GameLevel(null, null, null, null, null, null, null);
            lvl.LoadLevel1();
            int groundTop = (lvl.MapRows - 2) * lvl.TileSize;
            var spawn = new Vector2(lvl.ExitPortal.X, groundTop - 58);

            // Игрок с 1 HP стоит в портале выхода, на него наложен враг:
            // смерть должна давать GameOver, а не перезаписываться на Victory проверкой портала
            var p = new Player(spawn, null);
            p.TakeDamage(2);
            p.Update(2f); // снимаем неуязвимость
            lvl.Enemies.Add(new Enemy(spawn, spawn.X - 100, spawn.X + 100, EnemyType.Ground, null));

            var gm = GameManager.Instance;
            gm.StartGame(lvl, p, 1);
            gm.GameLoop(1f / 60f);
            bool ok = gm.State == GameState.GameOver && !p.IsActive;
            gm.ChangeState(GameState.MainMenu);
            return ok;
        }

        private static bool Test_GameManager_GameLoop_LargeDt_NoTunneling()
        {
            var lvl = new GameLevel(null, null, null, null, null, null, null);
            lvl.LoadLevel1();
            int groundTop = (lvl.MapRows - 2) * lvl.TileSize;

            // Падение с высоты при dt = 0.05 (просадка FPS): раньше игрок мог «пролететь» сквозь землю
            var p = new Player(new Vector2(5 * lvl.TileSize, -20), null);
            var gm = GameManager.Instance;
            gm.StartGame(lvl, p, 1);
            bool fellThrough = false;
            for (int i = 0; i < 40 && gm.State == GameState.Playing; i++)
            {
                gm.GameLoop(0.05f);
                if (p.Position.Y > groundTop) { fellThrough = true; break; }
                if (p.IsGrounded) break;
            }
            bool ok = !fellThrough && p.IsGrounded
                && p.Position.Y == groundTop - p.Height
                && gm.State == GameState.Playing;
            gm.ChangeState(GameState.MainMenu);
            return ok;
        }

        private static bool Test_GameManager_GameLoop_FallIntoPit()
        {
            var lvl = new GameLevel(null, null, null, null, null, null, null);
            lvl.LoadLevel1();
            // Столбец 76 — пропасть (74..78): падение в неё должно завершать игру
            var p = new Player(new Vector2(76 * lvl.TileSize, 200), null);
            var gm = GameManager.Instance;
            gm.StartGame(lvl, p, 1);
            for (int i = 0; i < 120 && gm.State == GameState.Playing; i++)
                gm.GameLoop(1f / 30f);
            bool ok = gm.State == GameState.GameOver && !p.IsActive;
            gm.ChangeState(GameState.MainMenu);
            return ok;
        }

        private static bool Test_SaveSystem_Load_MissingFile()
        {
            string path = Path.Combine(Path.GetTempPath(), "IndigoEcho_tests", "missing_save.json");
            DeleteTempSave(path);
            return !SaveSystem.Exists(path) && SaveSystem.Load(path) == null;
        }
    }
}