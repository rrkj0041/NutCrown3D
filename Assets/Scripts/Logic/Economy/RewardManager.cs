using NutCrown.Progression;

namespace NutCrown.Economy
{
    /// <summary>What a level completion pays out.</summary>
    public struct RewardBreakdown
    {
        public int BaseCoins;
        public int StarBonusCoins;
        public int Stars;
        public bool FirstCompletion;
        /// <summary>Gems for earning 3 stars on this level for the first time.</summary>
        public int StarGems;
        /// <summary>True when this completion opened a milestone treasure chest.</summary>
        public bool ChestOpened;
        public int ChestCoins;
        public int ChestGems;

        /// <summary>All coins paid by this completion.</summary>
        public int Total => BaseCoins + StarBonusCoins + ChestCoins;
        public int TotalGems => StarGems + ChestGems;
    }

    /// <summary>
    /// Calculates and grants level rewards. Each reward has a claim key, so replaying a level
    /// (or a duplicated UI callback) can never pay twice:
    ///  - "level:N:complete"  base coins, first completion only
    ///  - "level:N:star3"     three-star bonus, the first time 3 stars are earned
    ///  - "level:N:double"    optional ad-doubling of the base reward, once
    ///  - "level:N:gem3"      gems for the first three-star result
    ///  - "chest:N"           milestone chest every ChestEveryLevels levels (coins + gems)
    /// </summary>
    public sealed class RewardManager
    {
        private readonly CurrencyManager _currency;
        private readonly EconomyConfig _config;
        private readonly GemManager _gems;

        public RewardManager(CurrencyManager currency, EconomyConfig config, GemManager gems = null)
        {
            _currency = currency;
            _config = config;
            _gems = gems;
        }

        public static string ThreeStarGemKey(int level) => "level:" + level + ":gem3";
        public static string ChestKey(int level) => "chest:" + level;
        public static string ChestGemKey(int level) => "chest:" + level + ":gems";
        public static string DailyChallengeGemKey(string dateKey) => "challenge:" + dateKey + ":gems";

        /// <summary>True if completing <paramref name="level"/> opens a milestone chest.</summary>
        public bool IsChestLevel(int level) => _config.ChestEveryLevels > 0 && level > 0 && level % _config.ChestEveryLevels == 0;

        public static string CompleteKey(int level) => "level:" + level + ":complete";
        public static string ThreeStarKey(int level) => "level:" + level + ":star3";
        public static string DoubleKey(int level) => "level:" + level + ":double";
        public static string DailyChallengeKey(string dateKey) => "challenge:" + dateKey;

        /// <summary>Pure calculation (does not grant). Useful for UI previews and tests.</summary>
        public RewardBreakdown Calculate(LevelData level, int stars)
        {
            var r = new RewardBreakdown { Stars = stars };
            int n = level.LevelNumber;
            if (!_currency.IsClaimed(CompleteKey(n)))
            {
                r.BaseCoins = level.CoinReward;
                r.FirstCompletion = true;
            }
            if (stars >= 3 && !_currency.IsClaimed(ThreeStarKey(n)))
                r.StarBonusCoins = level.ThreeStarBonus;
            if (_gems != null && stars >= 3 && !_gems.IsClaimed(ThreeStarGemKey(n)))
                r.StarGems = _config.GemsForThreeStars;
            if (IsChestLevel(n) && !_currency.IsClaimed(ChestKey(n)))
            {
                r.ChestOpened = true;
                r.ChestCoins = _config.ChestCoins;
                r.ChestGems = _gems != null ? _config.ChestGems : 0;
            }
            return r;
        }

        /// <summary>Calculates and grants. Returns what was actually granted.</summary>
        public RewardBreakdown GrantLevelReward(LevelData level, int stars)
        {
            RewardBreakdown r = Calculate(level, stars);
            int n = level.LevelNumber;
            if (r.BaseCoins > 0 && _currency.Earn(r.BaseCoins, CoinSource.LevelComplete, CompleteKey(n)) != TransactionResult.Ok)
                r.BaseCoins = 0;
            if (r.StarBonusCoins > 0 && _currency.Earn(r.StarBonusCoins, CoinSource.StarBonus, ThreeStarKey(n)) != TransactionResult.Ok)
                r.StarBonusCoins = 0;
            if (r.StarGems > 0 && _gems.Earn(r.StarGems, GemSource.ThreeStars, ThreeStarGemKey(n)) != TransactionResult.Ok)
                r.StarGems = 0;
            if (r.ChestOpened)
            {
                if (r.ChestCoins <= 0 || _currency.Earn(r.ChestCoins, CoinSource.Chest, ChestKey(n)) != TransactionResult.Ok)
                {
                    r.ChestOpened = false;
                    r.ChestCoins = 0;
                    r.ChestGems = 0;
                }
                else if (r.ChestGems > 0 && _gems.Earn(r.ChestGems, GemSource.Chest, ChestGemKey(n)) != TransactionResult.Ok)
                {
                    r.ChestGems = 0;
                }
            }
            return r;
        }

        /// <summary>Doubles a level's base reward after a completed rewarded ad. Once per level.</summary>
        public TransactionResult GrantDoubleReward(LevelData level)
        {
            if (level.CoinReward <= 0) return TransactionResult.InvalidAmount;
            return _currency.Earn(level.CoinReward, CoinSource.DoubleReward, DoubleKey(level.LevelNumber));
        }

        public TransactionResult GrantDailyChallenge(string dateKey)
        {
            return _currency.Earn(_config.DailyChallengeReward, CoinSource.DailyChallenge, DailyChallengeKey(dateKey));
        }

        /// <summary>Gems for the daily challenge, once per date. Returns the amount granted.</summary>
        public int GrantDailyChallengeGems(string dateKey)
        {
            if (_gems == null || _config.DailyChallengeGems <= 0) return 0;
            return _gems.Earn(_config.DailyChallengeGems, GemSource.DailyChallenge, DailyChallengeGemKey(dateKey)) == TransactionResult.Ok
                ? _config.DailyChallengeGems : 0;
        }
    }
}
