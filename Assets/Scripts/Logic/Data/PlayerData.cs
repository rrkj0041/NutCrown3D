using System;
using System.Collections.Generic;

namespace NutCrown.Data
{
    /// <summary>
    /// Everything that is persisted for the player. Plain data; mutated only through the
    /// managers (CurrencyManager, LevelProgressManager, ...) which enforce the rules.
    /// </summary>
    [Serializable]
    public sealed class PlayerData
    {
        public const int CurrentVersion = 3;
        public const int MaxLives = 9;
        public const int StartingCoins = 100;

        public int Version = CurrentVersion;
        public long Coins = StartingCoins;
        /// <summary>Premium currency (gems / diamonds). Changed only through GemManager.</summary>
        public int Gems;
        /// <summary>Lives (0..MaxLives). One regenerates every hour; see LivesManager.</summary>
        public int Lives = MaxLives;
        /// <summary>Unix seconds from which the next life is counted (0 = full).</summary>
        public long LivesTimerStartUnix;
        /// <summary>Highest level the player may start (1-based).</summary>
        public int HighestUnlockedLevel = 1;
        /// <summary>Best star rating per completed level (level number -> 1..3).</summary>
        public Dictionary<int, int> LevelStars = new Dictionary<int, int>();
        /// <summary>One-time reward claim keys, e.g. "level:12:complete". Prevents duplicate claims.</summary>
        public HashSet<string> ClaimedRewards = new HashSet<string>();

        public GameSettingsData Settings = new GameSettingsData();

        // Daily reward
        public string DailyRewardLastClaimDate = "";   // yyyy-MM-dd (local date)
        public int DailyRewardStreak;

        // Daily challenge
        public string DailyChallengeLastCompletedDate = "";

        // Tutorial
        public bool TutorialCompleted;
        public HashSet<int> TutorialLevelsSeen = new HashSet<int>();

        // Ads bookkeeping (frequency caps survive restarts)
        public string RewardedAdsDate = "";
        public int RewardedAdsWatchedToday;
        public int LevelsSinceInterstitial;
        public long LastInterstitialUnixSeconds;

        // Stats
        public int TotalMoves;
        public int TotalLevelsCompleted;
        public long FirstLaunchUnixSeconds;

        public int GetStars(int level) => LevelStars.TryGetValue(level, out int s) ? s : 0;
        public bool IsCompleted(int level) => LevelStars.ContainsKey(level);

        public int TotalStars
        {
            get
            {
                int sum = 0;
                foreach (int s in LevelStars.Values) sum += s;
                return sum;
            }
        }
    }
}
