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
        public int Total => BaseCoins + StarBonusCoins;
    }

    /// <summary>
    /// Calculates and grants level rewards. Each reward has a claim key, so replaying a level
    /// (or a duplicated UI callback) can never pay twice:
    ///  - "level:N:complete"  base coins, first completion only
    ///  - "level:N:star3"     three-star bonus, the first time 3 stars are earned
    ///  - "level:N:double"    optional ad-doubling of the base reward, once
    /// </summary>
    public sealed class RewardManager
    {
        private readonly CurrencyManager _currency;
        private readonly EconomyConfig _config;

        public RewardManager(CurrencyManager currency, EconomyConfig config)
        {
            _currency = currency;
            _config = config;
        }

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
    }
}
