using System;
using NutCrown.Data;

namespace NutCrown.Economy
{
    public enum GemSource
    {
        ThreeStars,
        Chest,
        DailyReward,
        DailyChallenge,
        Achievement,
        Debug
    }

    public enum GemSpendReason
    {
        RefillLives,
        Other
    }

    /// <summary>
    /// The only class allowed to change the gem (diamond) balance. Same rules as
    /// <see cref="CurrencyManager"/>: positive amounts, a per-grant cap and optional one-time
    /// claim keys (shared with coin claims in PlayerData.ClaimedRewards).
    /// </summary>
    public sealed class GemManager
    {
        private readonly PlayerData _data;
        private readonly EconomyConfig _config;

        public event Action<int, int> BalanceChanged; // (old, new)
        public event Action Changed;

        public GemManager(PlayerData data, EconomyConfig config)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public int Balance => _data.Gems;

        public bool CanAfford(int amount) => amount >= 0 && _data.Gems >= amount;

        public bool IsClaimed(string claimKey) => !string.IsNullOrEmpty(claimKey) && _data.ClaimedRewards.Contains(claimKey);

        public TransactionResult Earn(int amount, GemSource source, string claimKey = null)
        {
            if (amount <= 0) return TransactionResult.InvalidAmount;
            if (amount > _config.MaxSingleGemGrant && source != GemSource.Debug) return TransactionResult.ExceedsLimit;
            if (!string.IsNullOrEmpty(claimKey) && _data.ClaimedRewards.Contains(claimKey)) return TransactionResult.AlreadyClaimed;

            int old = _data.Gems;
            long next = (long)old + amount;
            _data.Gems = (int)Math.Min(next, SaveSystem.MaxGems);
            if (!string.IsNullOrEmpty(claimKey)) _data.ClaimedRewards.Add(claimKey);
            BalanceChanged?.Invoke(old, _data.Gems);
            Changed?.Invoke();
            return TransactionResult.Ok;
        }

        public TransactionResult Spend(int amount, GemSpendReason reason)
        {
            if (amount <= 0) return TransactionResult.InvalidAmount;
            if (_data.Gems < amount) return TransactionResult.InsufficientFunds;
            int old = _data.Gems;
            _data.Gems -= amount;
            BalanceChanged?.Invoke(old, _data.Gems);
            Changed?.Invoke();
            return TransactionResult.Ok;
        }
    }
}
