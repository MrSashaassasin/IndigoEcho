using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using IndigoEcho.Objects;

namespace IndigoEcho.Core
{
    public class SaveData
    {
        public float PlayerX   { get; set; }
        public float PlayerY   { get; set; }
        public int   Health    { get; set; } = Player.MaxHealth;
        public int   Score     { get; set; }
        public int   Crystals  { get; set; }
        public int   Level     { get; set; } = 1;
        public int   Lives     { get; set; } = 3;
        public float TimeLeft  { get; set; } = 300f;
    }

    /// <summary>
    /// Сохранение и загрузка прогресса в JSON (System.Text.Json).
    /// </summary>
    public static class SaveSystem
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public static readonly string SavePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "IndigoEcho", "save.json");

        public static void Save(SaveData d) => Save(d, SavePath);

        public static SaveData? Load() => Load(SavePath);

        public static bool Exists() => Exists(SavePath);

        public static bool Delete() => Delete(SavePath);

        public static void Save(SaveData d, string path)
        {
            try
            {
                string? dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(path, JsonSerializer.Serialize(d, JsonOptions));
            }
            catch { /* сохранение не должно ронять игру */ }
        }

        public static SaveData? Load(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                return JsonSerializer.Deserialize<SaveData>(File.ReadAllText(path), JsonOptions);
            }
            catch { return null; }
        }

        public static bool Exists(string path) => File.Exists(path);

        public static bool Delete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
                return true;
            }
            catch { return false; }
        }
    }

    /// <summary>Запись локальной таблицы рекордов.</summary>
    public sealed class ScoreEntry
    {
        public string   Name     { get; set; } = "ВЫ";
        public int      Score    { get; set; }
        public int      Crystals { get; set; }
        public DateTime Date     { get; set; } = DateTime.Now;
    }

    public sealed class RecordSubmitResult
    {
        public List<ScoreEntry> Top { get; set; } = new();
        public ScoreEntry? Entry { get; set; }
        public int Rank { get; set; }
        public bool IsNewBest { get; set; }
    }

    /// <summary>
    /// Локальная таблица рекордов: хранит топ-10 результатов в records.json.
    /// </summary>
    public static class RecordStore
    {
        public const int MaxEntries = 10;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "IndigoEcho", "records.json");

        private static string Resolve(string? path) => path ?? FilePath;

        public static List<ScoreEntry> Load(string? path = null)
        {
            try
            {
                string p = Resolve(path);
                if (!File.Exists(p)) return new List<ScoreEntry>();
                var list = JsonSerializer.Deserialize<List<ScoreEntry>>(File.ReadAllText(p), JsonOptions) ?? new();
                return list.Where(e => e != null).OrderByDescending(e => e.Score).ThenBy(e => e.Date).Take(MaxEntries).ToList();
            }
            catch { return new List<ScoreEntry>(); }
        }

        public static void Save(List<ScoreEntry> entries, string? path = null)
        {
            try
            {
                string p = Resolve(path);
                string? dir = Path.GetDirectoryName(p);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(p, JsonSerializer.Serialize(entries.Take(MaxEntries).ToList(), JsonOptions));
            }
            catch { }
        }

        /// <summary>Добавляет результат игрока и возвращает топ-10, место и признак нового рекорда.</summary>
        public static RecordSubmitResult Submit(int score, int crystals, string? path = null)
        {
            var existing = Load(path);
            var result = new RecordSubmitResult();
            int previousBest = existing.Count > 0 ? existing.Max(e => e.Score) : 0;

            if (score <= 0)
            {
                result.Top = existing;
                result.Rank = 0;
                return result;
            }

            var newEntry = new ScoreEntry
            {
                Name = "ВЫ",
                Score = score,
                Crystals = Math.Max(0, crystals),
                Date = DateTime.Now
            };
            var all = existing.Append(newEntry)
                              .OrderByDescending(e => e.Score)
                              .ThenBy(e => e.Date)
                              .ToList();

            int rank = all.IndexOf(newEntry) + 1;

            result.Top = all.Take(MaxEntries).ToList();
            result.Entry = newEntry;
            result.Rank = rank;
            result.IsNewBest = score > previousBest;

            if (rank <= MaxEntries)
                Save(result.Top, path);

            return result;
        }

        public static void Clear(string? path = null)
        {
            try { SaveSystem.Delete(Resolve(path)); } catch { }
        }
    }

    /// <summary>Пользовательские настройки (громкость, полноэкранный режим).</summary>
    public sealed class AppSettings
    {
        public int  MusicVolume { get; set; } = 50;
        public int  SfxVolume   { get; set; } = 70;
        public bool Fullscreen  { get; set; }
    }

    public static class SettingsStore
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "IndigoEcho", "settings.json");

        public static AppSettings Load(string? path = null)
        {
            try
            {
                string p = path ?? FilePath;
                if (!File.Exists(p)) return new AppSettings();
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(p), JsonOptions) ?? new AppSettings();
            }
            catch { return new AppSettings(); }
        }

        public static void Save(AppSettings settings, string? path = null)
        {
            try
            {
                string p = path ?? FilePath;
                string? dir = Path.GetDirectoryName(p);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(p, JsonSerializer.Serialize(settings, JsonOptions));
            }
            catch { }
        }
    }
}
