using System;
using System.Collections.Generic;
using NutCrown.Data;

namespace NutCrown.Economy
{
    /// <summary>One achievement: a goal measured from the save data and a gem reward.</summary>
    public sealed class Achievement
    {
        public string Id;
        /// <summary>Localization key of the title; the UI formats it with <see cref="Target"/>.</summary>
        public string TitleKey;
        public int Target;
        public int Gems;
        public Func<PlayerData, int> Progress;

        public string ClaimKey => "ach:" + Id;
    }

    /// <summary>
    /// Fixed list of achievements. <see cref="CheckAndGrant"/> pays the gem reward of every
    /// achievement whose goal is reached, once each (claim key "ach:id").
    /// </summary>
    public sealed class AchievementManager
    {
        private readonly PlayerData _data;
        private readonly GemManager _gems;

        public IReadOnlyList<Achievement> All { get; }

        public AchievementManager(PlayerData data, GemManager gems)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _gems = gems ?? throw new ArgumentNullException(nameof(gems));
            All = CreateDefaults();
        }

        public static List<Achievement> CreateDefaults()
        {
            Func<PlayerData, int> completed = d => d.LevelStars.Count;
            Func<PlayerData, int> stars = d => d.TotalStars;
            Func<PlayerData, int> perfect = d =>
            {
                int n = 0;
                foreach (int s in d.LevelStars.Values) if (s >= 3) n++;
                return n;
            };
            return new List<Achievement>
            {
                new Achievement { Id = "levels_1",   TitleKey = "ach_levels",    Target = 1,  Gems = 1,  Progress = completed },
                new Achievement { Id = "levels_10",  TitleKey = "ach_levels",    Target = 10, Gems = 3,  Progress = completed },
                new Achievement { Id = "levels_25",  TitleKey = "ach_levels",    Target = 25, Gems = 5,  Progress = completed },
                new Achievement { Id = "levels_50",  TitleKey = "ach_levels",    Target = 50, Gems = 10, Progress = completed },
                new Achievement { Id = "stars_30",   TitleKey = "ach_stars",     Target = 30, Gems = 3,  Progress = stars },
                new Achievement { Id = "stars_90",   TitleKey = "ach_stars",     Target = 90, Gems = 6,  Progress = stars },
                new Achievement { Id = "perfect_10", TitleKey = "ach_perfect",   Target = 10, Gems = 5,  Progress = perfect },
                new Achievement { Id = "streak_3",   TitleKey = "ach_streak",    Target = 3,  Gems = 3,  Progress = d => d.DailyRewardStreak },
                new Achievement { Id = "streak_7",   TitleKey = "ach_streak",    Target = 7,  Gems = 8,  Progress = d => d.DailyRewardStreak },
                new Achievement { Id = "challenge_1",TitleKey = "ach_challenge", Target = 1,  Gems = 2,
                    Progress = d => string.IsNullOrEmpty(d.DailyChallengeLastCompletedDate) ? 0 : 1 },
            };
        }

        public int ProgressOf(Achievement a) => Math.Min(a.Target, Math.Max(0, a.Progress(_data)));

        public bool IsUnlocked(Achievement a) => _data.ClaimedRewards.Contains(a.ClaimKey);

        public int UnlockedCount
        {
            get
            {
                int n = 0;
                foreach (Achievement a in All) if (IsUnlocked(a)) n++;
                return n;
            }
        }

        /// <summary>Grants every newly reached achievement and returns them (empty if none).</summary>
        public List<Achievement> CheckAndGrant()
        {
            var unlocked = new List<Achievement>();
            foreach (Achievement a in All)
            {
                if (IsUnlocked(a) || a.Progress(_data) < a.Target) continue;
                if (_gems.Earn(a.Gems, GemSource.Achievement, a.ClaimKey) == TransactionResult.Ok) unlocked.Add(a);
            }
            return unlocked;
        }
    }
}
