using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using NutCrown.Util;

namespace NutCrown.Data
{
    /// <summary>Where save files physically live. Unity uses files under persistentDataPath.</summary>
    public interface ISaveStorage
    {
        bool TryRead(string name, out string content);
        /// <summary>Must be atomic (write temp + replace) so a crash never leaves a half file.</summary>
        void Write(string name, string content);
        void Delete(string name);
    }

    /// <summary>In-memory storage for tests and editor tooling.</summary>
    public sealed class MemorySaveStorage : ISaveStorage
    {
        public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
        public bool TryRead(string name, out string content) => Files.TryGetValue(name, out content);
        public void Write(string name, string content) => Files[name] = content;
        public void Delete(string name) => Files.Remove(name);
    }

    public enum LoadSource
    {
        Primary,
        Backup,
        NewPlayer
    }

    /// <summary>
    /// Versioned, checksummed JSON save system.
    ///  - Every save keeps the previous good file as a backup.
    ///  - Loading verifies the checksum; a corrupt or edited primary falls back to the backup,
    ///    then to a fresh profile. It never throws to the caller.
    ///  - Older versions are migrated forward; values are sanitized on load.
    /// </summary>
    public sealed class SaveSystem
    {
        public const string PrimaryFile = "nutcrown_save.json";
        public const string BackupFile = "nutcrown_save.bak.json";
        public const long MaxCoins = 999_999_999;
        public const int MaxGems = 999_999;
        private const string Salt = "NutCrown3D::v2::salt";

        private readonly ISaveStorage _storage;

        public LoadSource LastLoadSource { get; private set; }
        public string LastError { get; private set; }

        public SaveSystem(ISaveStorage storage)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        }

        // ------------------------------------------------------------------ Save
        public bool Save(PlayerData data)
        {
            try
            {
                string payload = MiniJson.Serialize(ToDictionary(data));
                var envelope = new Dictionary<string, object>
                {
                    { "version", PlayerData.CurrentVersion },
                    { "checksum", Checksum(payload) },
                    { "payload", payload }
                };
                string json = MiniJson.Serialize(envelope);

                // Rotate: current primary (if valid) becomes the backup.
                if (_storage.TryRead(PrimaryFile, out string existing) && TryDecode(existing, out _))
                    _storage.Write(BackupFile, existing);
                _storage.Write(PrimaryFile, json);
                LastError = null;
                return true;
            }
            catch (Exception e)
            {
                LastError = e.Message;
                return false;
            }
        }

        // ------------------------------------------------------------------ Load
        public PlayerData Load()
        {
            if (_storage.TryRead(PrimaryFile, out string primary) && TryDecode(primary, out PlayerData p))
            {
                LastLoadSource = LoadSource.Primary;
                return p;
            }
            if (_storage.TryRead(BackupFile, out string backup) && TryDecode(backup, out PlayerData b))
            {
                LastLoadSource = LoadSource.Backup;
                LastError = "Primary save was missing or corrupt; restored backup";
                return b;
            }
            LastLoadSource = LoadSource.NewPlayer;
            return CreateNew();
        }

        public static PlayerData CreateNew()
        {
            return new PlayerData { FirstLaunchUnixSeconds = DateKeys.ToUnixSeconds(DateTime.Now) };
        }

        public void DeleteAll()
        {
            _storage.Delete(PrimaryFile);
            _storage.Delete(BackupFile);
        }

        private bool TryDecode(string json, out PlayerData data)
        {
            data = null;
            try
            {
                if (!(MiniJson.Deserialize(json) is IDictionary<string, object> envelope)) return false;
                string payload = MiniJson.GetString(envelope, "payload", null);
                string checksum = MiniJson.GetString(envelope, "checksum", null);
                int version = MiniJson.GetInt(envelope, "version", 0);
                if (payload == null || checksum == null || version <= 0) return false;
                if (!string.Equals(checksum, Checksum(payload), StringComparison.Ordinal))
                {
                    LastError = "Checksum mismatch";
                    return false;
                }
                if (version > PlayerData.CurrentVersion)
                {
                    LastError = "Save is from a newer game version";
                    return false;
                }
                if (!(MiniJson.Deserialize(payload) is IDictionary<string, object> dict)) return false;
                if (version < PlayerData.CurrentVersion) Migrate(dict, version);
                data = FromDictionary(dict);
                Sanitize(data);
                return true;
            }
            catch (Exception e)
            {
                LastError = e.Message;
                return false;
            }
        }

        // ------------------------------------------------------------------ Migration
        /// <summary>
        /// v1 stored "unlocked" instead of "highestUnlocked" and had no tutorial list.
        /// Each step upgrades by one version so new migrations are easy to append.
        /// </summary>
        private static void Migrate(IDictionary<string, object> d, int fromVersion)
        {
            int v = fromVersion;
            if (v == 1)
            {
                if (d.TryGetValue("unlocked", out object unlocked) && !d.ContainsKey("highestUnlocked"))
                    d["highestUnlocked"] = unlocked;
                d.Remove("unlocked");
                v = 2;
            }
            if (v == 2)
            {
                // v3 added gems and lives: existing players start with full lives and no gems.
                if (!d.ContainsKey("gems")) d["gems"] = 0L;
                if (!d.ContainsKey("lives")) d["lives"] = (long)PlayerData.MaxLives;
                v = 3;
            }
        }

        private static void Sanitize(PlayerData d)
        {
            if (d.Coins < 0) d.Coins = 0;
            if (d.Coins > MaxCoins) d.Coins = MaxCoins;
            if (d.Gems < 0) d.Gems = 0;
            if (d.Gems > MaxGems) d.Gems = MaxGems;
            if (d.Lives < 0) d.Lives = 0;
            if (d.Lives > PlayerData.MaxLives) d.Lives = PlayerData.MaxLives;
            if (d.LivesTimerStartUnix < 0) d.LivesTimerStartUnix = 0;
            if (d.HighestUnlockedLevel < 1) d.HighestUnlockedLevel = 1;
            var fixedStars = new Dictionary<int, int>();
            foreach (KeyValuePair<int, int> kv in d.LevelStars)
            {
                if (kv.Key < 1) continue;
                fixedStars[kv.Key] = Math.Max(1, Math.Min(3, kv.Value));
            }
            d.LevelStars = fixedStars;
            if (d.DailyRewardStreak < 0) d.DailyRewardStreak = 0;
            if (d.Settings == null) d.Settings = new GameSettingsData();
            d.Settings.MusicVolume = Clamp01(d.Settings.MusicVolume);
            d.Settings.SfxVolume = Clamp01(d.Settings.SfxVolume);
            if (string.IsNullOrEmpty(d.Settings.Language)) d.Settings.Language = "en";
            d.Version = PlayerData.CurrentVersion;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);

        public static string Checksum(string payload)
        {
            unchecked
            {
                ulong hash = 14695981039346656037UL;
                foreach (char c in Salt + payload)
                {
                    hash ^= c;
                    hash *= 1099511628211UL;
                }
                return hash.ToString("x16", CultureInfo.InvariantCulture);
            }
        }

        // ------------------------------------------------------------------ Mapping
        private static Dictionary<string, object> ToDictionary(PlayerData d)
        {
            var stars = new Dictionary<string, object>();
            foreach (KeyValuePair<int, int> kv in d.LevelStars)
                stars[kv.Key.ToString(CultureInfo.InvariantCulture)] = kv.Value;

            var claimed = new List<object>();
            foreach (string c in d.ClaimedRewards) claimed.Add(c);
            claimed.Sort((a, b) => string.CompareOrdinal((string)a, (string)b));

            var tutorial = new List<object>();
            foreach (int t in d.TutorialLevelsSeen) tutorial.Add(t);

            return new Dictionary<string, object>
            {
                { "coins", d.Coins },
                { "gems", d.Gems },
                { "lives", d.Lives },
                { "livesTimer", d.LivesTimerStartUnix },
                { "highestUnlocked", d.HighestUnlockedLevel },
                { "stars", stars },
                { "claimed", claimed },
                { "settings", new Dictionary<string, object>
                    {
                        { "music", d.Settings.MusicOn },
                        { "sound", d.Settings.SoundOn },
                        { "vibration", d.Settings.VibrationOn },
                        { "language", d.Settings.Language },
                        { "musicVolume", (double)d.Settings.MusicVolume },
                        { "sfxVolume", (double)d.Settings.SfxVolume }
                    }
                },
                { "dailyLast", d.DailyRewardLastClaimDate ?? "" },
                { "dailyStreak", d.DailyRewardStreak },
                { "challengeLast", d.DailyChallengeLastCompletedDate ?? "" },
                { "tutorialDone", d.TutorialCompleted },
                { "tutorialSeen", tutorial },
                { "adsDate", d.RewardedAdsDate ?? "" },
                { "adsToday", d.RewardedAdsWatchedToday },
                { "levelsSinceInterstitial", d.LevelsSinceInterstitial },
                { "lastInterstitial", d.LastInterstitialUnixSeconds },
                { "totalMoves", d.TotalMoves },
                { "totalCompleted", d.TotalLevelsCompleted },
                { "firstLaunch", d.FirstLaunchUnixSeconds }
            };
        }

        private static PlayerData FromDictionary(IDictionary<string, object> d)
        {
            var p = new PlayerData
            {
                Coins = MiniJson.GetLong(d, "coins", PlayerData.StartingCoins),
                Gems = MiniJson.GetInt(d, "gems", 0),
                Lives = MiniJson.GetInt(d, "lives", PlayerData.MaxLives),
                LivesTimerStartUnix = MiniJson.GetLong(d, "livesTimer", 0),
                HighestUnlockedLevel = MiniJson.GetInt(d, "highestUnlocked", 1),
                DailyRewardLastClaimDate = MiniJson.GetString(d, "dailyLast", ""),
                DailyRewardStreak = MiniJson.GetInt(d, "dailyStreak", 0),
                DailyChallengeLastCompletedDate = MiniJson.GetString(d, "challengeLast", ""),
                TutorialCompleted = MiniJson.GetBool(d, "tutorialDone", false),
                RewardedAdsDate = MiniJson.GetString(d, "adsDate", ""),
                RewardedAdsWatchedToday = MiniJson.GetInt(d, "adsToday", 0),
                LevelsSinceInterstitial = MiniJson.GetInt(d, "levelsSinceInterstitial", 0),
                LastInterstitialUnixSeconds = MiniJson.GetLong(d, "lastInterstitial", 0),
                TotalMoves = MiniJson.GetInt(d, "totalMoves", 0),
                TotalLevelsCompleted = MiniJson.GetInt(d, "totalCompleted", 0),
                FirstLaunchUnixSeconds = MiniJson.GetLong(d, "firstLaunch", 0)
            };

            IDictionary<string, object> stars = MiniJson.GetObject(d, "stars");
            if (stars != null)
            {
                foreach (KeyValuePair<string, object> kv in stars)
                {
                    if (int.TryParse(kv.Key, NumberStyles.Integer, CultureInfo.InvariantCulture, out int level))
                        p.LevelStars[level] = MiniJson.GetInt(stars, kv.Key, 1);
                }
            }

            IList<object> claimed = MiniJson.GetArray(d, "claimed");
            if (claimed != null)
                foreach (object c in claimed)
                    if (c is string s) p.ClaimedRewards.Add(s);

            IList<object> seen = MiniJson.GetArray(d, "tutorialSeen");
            if (seen != null)
                foreach (object t in seen)
                    if (t is long l) p.TutorialLevelsSeen.Add((int)l);

            IDictionary<string, object> s2 = MiniJson.GetObject(d, "settings");
            if (s2 != null)
            {
                p.Settings.MusicOn = MiniJson.GetBool(s2, "music", true);
                p.Settings.SoundOn = MiniJson.GetBool(s2, "sound", true);
                p.Settings.VibrationOn = MiniJson.GetBool(s2, "vibration", true);
                p.Settings.Language = MiniJson.GetString(s2, "language", "en");
                p.Settings.MusicVolume = (float)GetDouble(s2, "musicVolume", 0.6);
                p.Settings.SfxVolume = (float)GetDouble(s2, "sfxVolume", 0.9);
            }
            return p;
        }

        private static double GetDouble(IDictionary<string, object> d, string key, double fallback)
        {
            if (!d.TryGetValue(key, out object v) || v == null) return fallback;
            if (v is double db) return db;
            if (v is long l) return l;
            return fallback;
        }

        /// <summary>Debug helper: human readable dump of a save.</summary>
        public static string Describe(PlayerData d)
        {
            var sb = new StringBuilder();
            sb.Append("coins=").Append(d.Coins)
              .Append(" unlocked=").Append(d.HighestUnlockedLevel)
              .Append(" completed=").Append(d.LevelStars.Count)
              .Append(" stars=").Append(d.TotalStars);
            return sb.ToString();
        }
    }
}
