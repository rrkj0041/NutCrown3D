using System;
using NutCrown.Data;

namespace NutCrown.Economy
{
    public enum DailyClaimResult
    {
        Ok,
        AlreadyClaimedToday,
        ClockMovedBackwards
    }

    /// <summary>
    /// Once-per-calendar-day login reward with a 7-day streak. Missing a day resets the
    /// streak. If the device clock is set before the last claim date, nothing can be claimed
    /// (blocks the classic "change the date" exploit).
    /// </summary>
    public sealed class DailyRewardManager
    {
        private readonly PlayerData _data;
        private readonly CurrencyManager _currency;
        private readonly EconomyConfig _config;
        private readonly IClock _clock;
        private readonly GemManager _gems;

        /// <summary>Gems granted by the last successful <see cref="Claim"/> (final streak day bonus).</summary>
        public int LastClaimGems { get; private set; }

        public DailyRewardManager(PlayerData data, CurrencyManager currency, EconomyConfig config, IClock clock, GemManager gems = null)
        {
            _data = data;
            _currency = currency;
            _config = config;
            _clock = clock;
            _gems = gems;
        }

        /// <summary>Gems the next claim adds (only on the last day of the streak).</summary>
        public int NextRewardGems => _gems != null && NextStreakDay == _config.DailyRewards.Length ? _config.DailyStreakFinalDayGems : 0;

        private bool TryGetLastClaim(out DateTime last) => DateKeys.TryParse(_data.DailyRewardLastClaimDate, out last);

        public bool CanClaim
        {
            get
            {
                if (!TryGetLastClaim(out DateTime last)) return true;
                return _clock.Now.Date > last.Date;
            }
        }

        /// <summary>The streak day (1-based) that the next claim would be.</summary>
        public int NextStreakDay
        {
            get
            {
                if (!TryGetLastClaim(out DateTime last)) return 1;
                double days = (_clock.Now.Date - last.Date).TotalDays;
                if (days <= 0) return Math.Max(1, _data.DailyRewardStreak); // already claimed today
                if (days == 1) return _data.DailyRewardStreak % _config.DailyRewards.Length + 1;
                return 1; // streak broken
            }
        }

        public int NextRewardAmount => _config.GetDailyReward(NextStreakDay);

        public DailyClaimResult Claim(out int amount)
        {
            amount = 0;
            DateTime today = _clock.Now.Date;
            if (TryGetLastClaim(out DateTime last))
            {
                if (today < last.Date) return DailyClaimResult.ClockMovedBackwards;
                if (today == last.Date) return DailyClaimResult.AlreadyClaimedToday;
            }

            int day = NextStreakDay;
            string key = "daily:" + DateKeys.ToKey(today);
            amount = _config.GetDailyReward(day);
            TransactionResult tr = _currency.Earn(amount, CoinSource.DailyReward, key);
            if (tr == TransactionResult.AlreadyClaimed)
            {
                amount = 0;
                return DailyClaimResult.AlreadyClaimedToday;
            }
            _data.DailyRewardStreak = day;
            _data.DailyRewardLastClaimDate = DateKeys.ToKey(today);
            LastClaimGems = 0;
            if (_gems != null && day == _config.DailyRewards.Length && _config.DailyStreakFinalDayGems > 0 &&
                _gems.Earn(_config.DailyStreakFinalDayGems, GemSource.DailyReward, key + ":gems") == TransactionResult.Ok)
                LastClaimGems = _config.DailyStreakFinalDayGems;
            return DailyClaimResult.Ok;
        }
    }
}
