using System;
using NUnit.Framework;
using NutCrown.Data;
using NutCrown.Economy;
using NutCrown.Progression;

namespace NutCrown.Tests
{
    public class LivesGemsAchievementTests
    {
        private PlayerData _data;
        private EconomyConfig _config;
        private ManualClock _clock;

        [SetUp]
        public void SetUp()
        {
            _data = new PlayerData();
            _config = new EconomyConfig();
            _clock = new ManualClock(new DateTime(2026, 12, 17, 10, 0, 0));
        }

        [Test]
        public void Lives_StartFull_RegenerateOnePerHour_UpToNine()
        {
            var lives = new LivesManager(_data, _config, _clock);
            Assert.AreEqual(9, lives.Lives);
            Assert.AreEqual(TimeSpan.Zero, lives.TimeToNextLife);

            Assert.IsTrue(lives.TryConsume());
            Assert.IsTrue(lives.TryConsume());
            Assert.AreEqual(7, lives.Lives);
            Assert.AreEqual(TimeSpan.FromHours(1), lives.TimeToNextLife);

            _clock.Advance(TimeSpan.FromMinutes(59));
            Assert.AreEqual(7, lives.Lives);
            _clock.Advance(TimeSpan.FromMinutes(1));
            Assert.AreEqual(8, lives.Lives, "one life after an hour");
            Assert.AreEqual(TimeSpan.FromHours(1), lives.TimeToNextLife);

            _clock.Advance(TimeSpan.FromHours(10));
            Assert.AreEqual(9, lives.Lives, "never above the maximum");
            Assert.AreEqual(TimeSpan.Zero, lives.TimeToNextLife);
        }

        [Test]
        public void Lives_CannotGoBelowZero_AndClockBackwardsGrantsNothing()
        {
            var lives = new LivesManager(_data, _config, _clock);
            for (int i = 0; i < 9; i++) Assert.IsTrue(lives.TryConsume());
            Assert.IsFalse(lives.TryConsume());
            Assert.AreEqual(0, lives.Lives);

            _clock.Advance(TimeSpan.FromHours(-5));
            Assert.AreEqual(0, lives.Lives, "moving the clock back must not add lives");
            _clock.Advance(TimeSpan.FromHours(1));
            Assert.AreEqual(1, lives.Lives);

            lives.RefillFull();
            Assert.AreEqual(9, lives.Lives);
        }

        [Test]
        public void Gems_ValidateAndClaimOnce()
        {
            var gems = new GemManager(_data, _config);
            Assert.AreEqual(0, gems.Balance);
            Assert.AreEqual(TransactionResult.InvalidAmount, gems.Earn(0, GemSource.Chest));
            Assert.AreEqual(TransactionResult.ExceedsLimit, gems.Earn(500, GemSource.Chest));
            Assert.AreEqual(TransactionResult.Ok, gems.Earn(5, GemSource.Chest, "k"));
            Assert.AreEqual(TransactionResult.AlreadyClaimed, gems.Earn(5, GemSource.Chest, "k"));
            Assert.AreEqual(TransactionResult.InsufficientFunds, gems.Spend(6, GemSpendReason.RefillLives));
            Assert.AreEqual(TransactionResult.Ok, gems.Spend(5, GemSpendReason.RefillLives));
            Assert.AreEqual(0, gems.Balance);
        }

        [Test]
        public void LevelReward_PaysThreeStarGem_AndMilestoneChestOnce()
        {
            var currency = new CurrencyManager(_data, _config);
            var gems = new GemManager(_data, _config);
            var rewards = new RewardManager(currency, _config, gems);

            LevelData level5 = TestUtil.Level(TestUtil.State(2, "ab", "ba", ""), 2, levelNumber: 5, coinReward: 30, bonus: 10);
            RewardBreakdown r = rewards.GrantLevelReward(level5, 3);
            Assert.IsTrue(r.ChestOpened);
            Assert.AreEqual(_config.ChestCoins, r.ChestCoins);
            Assert.AreEqual(_config.ChestGems + _config.GemsForThreeStars, r.TotalGems);
            Assert.AreEqual(100 + 30 + 10 + _config.ChestCoins, currency.Balance);
            Assert.AreEqual(r.TotalGems, gems.Balance);

            RewardBreakdown again = rewards.GrantLevelReward(level5, 3);
            Assert.IsFalse(again.ChestOpened);
            Assert.AreEqual(0, again.TotalGems);
            Assert.AreEqual(0, again.Total);

            LevelData level6 = TestUtil.Level(TestUtil.State(2, "ab", "ba", ""), 2, levelNumber: 6);
            Assert.IsFalse(rewards.GrantLevelReward(level6, 2).ChestOpened);
        }

        [Test]
        public void DailyReward_FinalStreakDay_AddsGems()
        {
            var currency = new CurrencyManager(_data, _config);
            var gems = new GemManager(_data, _config);
            var daily = new DailyRewardManager(_data, currency, _config, _clock, gems);
            int days = _config.DailyRewards.Length;
            for (int d = 1; d <= days; d++)
            {
                Assert.AreEqual(d == days ? _config.DailyStreakFinalDayGems : 0, daily.NextRewardGems, "day " + d);
                Assert.AreEqual(DailyClaimResult.Ok, daily.Claim(out _));
                _clock.Advance(TimeSpan.FromDays(1));
            }
            Assert.AreEqual(_config.DailyStreakFinalDayGems, gems.Balance);
        }

        [Test]
        public void Achievements_GrantOnce_WhenGoalReached()
        {
            var gems = new GemManager(_data, _config);
            var ach = new AchievementManager(_data, gems);
            Assert.AreEqual(0, ach.CheckAndGrant().Count);

            for (int i = 1; i <= 10; i++) _data.LevelStars[i] = 3; // 10 levels, 30 stars, 10 perfect
            var got = ach.CheckAndGrant();
            CollectionAssert.AreEquivalent(new[] { "levels_1", "levels_10", "stars_30", "perfect_10" }, got.ConvertAll(a => a.Id));
            Assert.AreEqual(1 + 3 + 3 + 5, gems.Balance);
            Assert.AreEqual(0, ach.CheckAndGrant().Count, "no double payout");
            Assert.AreEqual(4, ach.UnlockedCount);
        }

        [Test]
        public void Save_RoundTripsGemsAndLives_AndMigratesV2()
        {
            var storage = new MemorySaveStorage();
            _data.Gems = 42;
            _data.Lives = 3;
            _data.LivesTimerStartUnix = 1_800_000_000;
            Assert.IsTrue(new SaveSystem(storage).Save(_data));
            PlayerData loaded = new SaveSystem(storage).Load();
            Assert.AreEqual(42, loaded.Gems);
            Assert.AreEqual(3, loaded.Lives);
            Assert.AreEqual(1_800_000_000, loaded.LivesTimerStartUnix);

            var old = new MemorySaveStorage();
            string payload = "{\"coins\":250,\"highestUnlocked\":4}";
            old.Files[SaveSystem.PrimaryFile] =
                "{\"version\":2,\"checksum\":\"" + SaveSystem.Checksum(payload) + "\",\"payload\":" +
                Util.MiniJson.Serialize(payload) + "}";
            PlayerData migrated = new SaveSystem(old).Load();
            Assert.AreEqual(250, migrated.Coins);
            Assert.AreEqual(0, migrated.Gems);
            Assert.AreEqual(PlayerData.MaxLives, migrated.Lives);
            Assert.AreEqual(3, migrated.Version);
        }
    }
}
