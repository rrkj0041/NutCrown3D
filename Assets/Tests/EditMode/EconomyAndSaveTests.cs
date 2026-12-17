using System;
using NUnit.Framework;
using NutCrown.Data;
using NutCrown.Economy;
using NutCrown.Monetization;
using NutCrown.Progression;

namespace NutCrown.Tests
{
    public class EconomyAndSaveTests
    {
        private PlayerData _data;
        private EconomyConfig _config;
        private CurrencyManager _currency;
        private RewardManager _rewards;

        [SetUp]
        public void SetUp()
        {
            _data = new PlayerData();
            _config = new EconomyConfig();
            _currency = new CurrencyManager(_data, _config);
            _rewards = new RewardManager(_currency, _config);
        }

        [Test]
        public void NewPlayer_StartsWith100Coins()
        {
            Assert.AreEqual(100, SaveSystem.CreateNew().Coins);
        }

        [Test]
        public void Earn_And_Spend_Validate()
        {
            Assert.AreEqual(TransactionResult.InvalidAmount, _currency.Earn(0, CoinSource.LevelComplete));
            Assert.AreEqual(TransactionResult.InvalidAmount, _currency.Earn(-50, CoinSource.LevelComplete));
            Assert.AreEqual(TransactionResult.ExceedsLimit, _currency.Earn(1_000_000, CoinSource.RewardedAd));
            Assert.AreEqual(TransactionResult.Ok, _currency.Earn(30, CoinSource.LevelComplete));
            Assert.AreEqual(130, _currency.Balance);
            Assert.AreEqual(TransactionResult.InsufficientFunds, _currency.Spend(500, SpendReason.Hint));
            Assert.AreEqual(TransactionResult.Ok, _currency.Spend(25, SpendReason.Hint));
            Assert.AreEqual(105, _currency.Balance);
            Assert.AreEqual(TransactionResult.InvalidAmount, _currency.Spend(-10, SpendReason.Hint), "negative spend cannot mint coins");
        }

        [Test]
        public void LevelReward_IsPaidOnce_AndThreeStarBonusOnce()
        {
            LevelData level = TestUtil.Level(TestUtil.State(2, "ab", "ba", ""), 2, levelNumber: 7, coinReward: 30, bonus: 15);
            RewardBreakdown first = _rewards.GrantLevelReward(level, 2);
            Assert.AreEqual(30, first.BaseCoins);
            Assert.AreEqual(0, first.StarBonusCoins);
            Assert.AreEqual(130, _currency.Balance);

            RewardBreakdown replay3 = _rewards.GrantLevelReward(level, 3);
            Assert.AreEqual(0, replay3.BaseCoins, "no duplicate completion reward");
            Assert.AreEqual(15, replay3.StarBonusCoins, "3-star bonus on first 3-star clear");

            RewardBreakdown again = _rewards.GrantLevelReward(level, 3);
            Assert.AreEqual(0, again.Total, "nothing on further replays");
            Assert.AreEqual(145, _currency.Balance);
        }

        [Test]
        public void DoubleReward_OnlyOncePerLevel()
        {
            LevelData level = TestUtil.Level(TestUtil.State(2, "ab", "ba", ""), 2, levelNumber: 3);
            Assert.AreEqual(TransactionResult.Ok, _rewards.GrantDoubleReward(level));
            Assert.AreEqual(TransactionResult.AlreadyClaimed, _rewards.GrantDoubleReward(level));
        }

        [Test]
        public void DailyReward_OncePerDay_StreakAndReset()
        {
            var clock = new ManualClock(new DateTime(2026, 12, 16, 9, 0, 0));
            var daily = new DailyRewardManager(_data, _currency, _config, clock);
            Assert.IsTrue(daily.CanClaim);
            Assert.AreEqual(DailyClaimResult.Ok, daily.Claim(out int a1));
            Assert.AreEqual(20, a1);
            Assert.AreEqual(DailyClaimResult.AlreadyClaimedToday, daily.Claim(out _));
            clock.Advance(TimeSpan.FromHours(10)); // same day 19:00
            Assert.IsFalse(daily.CanClaim);

            clock.Now = new DateTime(2026, 12, 17, 8, 0, 0);
            Assert.AreEqual(2, daily.NextStreakDay);
            Assert.AreEqual(DailyClaimResult.Ok, daily.Claim(out int a2));
            Assert.AreEqual(30, a2);

            clock.Now = new DateTime(2026, 12, 20, 8, 0, 0); // missed days
            Assert.AreEqual(1, daily.NextStreakDay);

            clock.Now = new DateTime(2026, 12, 10, 8, 0, 0); // clock moved back
            Assert.AreEqual(DailyClaimResult.ClockMovedBackwards, daily.Claim(out _));
            Assert.AreEqual(150, _currency.Balance);
        }

        [Test]
        public void Progression_UnlocksNext_KeepsBestStars()
        {
            var p = new LevelProgressManager(_data, 50);
            Assert.IsTrue(p.IsUnlocked(1));
            Assert.IsFalse(p.IsUnlocked(2));
            LevelCompletionRecord r = p.RecordCompletion(1, 2, 10);
            Assert.IsTrue(r.UnlockedNext);
            Assert.IsTrue(r.FirstCompletion);
            Assert.IsTrue(p.IsUnlocked(2));
            Assert.AreEqual(2, p.CurrentLevel);
            p.RecordCompletion(1, 1, 30);
            Assert.AreEqual(2, p.GetStars(1), "best rating kept");
            p.RecordCompletion(1, 3, 5);
            Assert.AreEqual(3, p.GetStars(1));
            Assert.Throws<InvalidOperationException>(() => p.RecordCompletion(10, 3, 5));
        }

        [Test]
        public void Progression_LastLevel_DoesNotUnlockBeyondMax()
        {
            _data.HighestUnlockedLevel = 50;
            var p = new LevelProgressManager(_data, 50);
            LevelCompletionRecord r = p.RecordCompletion(50, 3, 10);
            Assert.IsFalse(r.UnlockedNext);
            Assert.IsTrue(p.AllLevelsCompleted);
        }

        [Test]
        public void SaveLoad_RoundTrip_PreservesEverything()
        {
            var storage = new MemorySaveStorage();
            var save = new SaveSystem(storage);
            _data.Coins = 4321;
            _data.HighestUnlockedLevel = 12;
            _data.LevelStars[1] = 3;
            _data.LevelStars[11] = 2;
            _data.ClaimedRewards.Add("level:1:complete");
            _data.Settings.MusicOn = false;
            _data.Settings.Language = "es";
            _data.Settings.SfxVolume = 0.25f;
            _data.DailyRewardLastClaimDate = "2026-12-16";
            _data.DailyRewardStreak = 4;
            _data.TutorialCompleted = true;
            _data.TutorialLevelsSeen.Add(3);
            Assert.IsTrue(save.Save(_data));

            PlayerData loaded = new SaveSystem(storage).Load();
            Assert.AreEqual(4321, loaded.Coins);
            Assert.AreEqual(12, loaded.HighestUnlockedLevel);
            Assert.AreEqual(3, loaded.GetStars(1));
            Assert.AreEqual(2, loaded.GetStars(11));
            Assert.IsTrue(loaded.ClaimedRewards.Contains("level:1:complete"));
            Assert.IsFalse(loaded.Settings.MusicOn);
            Assert.AreEqual("es", loaded.Settings.Language);
            Assert.AreEqual(0.25f, loaded.Settings.SfxVolume, 1e-5);
            Assert.AreEqual("2026-12-16", loaded.DailyRewardLastClaimDate);
            Assert.AreEqual(4, loaded.DailyRewardStreak);
            Assert.IsTrue(loaded.TutorialCompleted);
            Assert.IsTrue(loaded.TutorialLevelsSeen.Contains(3));
        }

        [Test]
        public void Load_TamperedPrimary_FallsBackToBackup()
        {
            var storage = new MemorySaveStorage();
            var save = new SaveSystem(storage);
            _data.Coins = 200;
            save.Save(_data);
            _data.Coins = 300;
            save.Save(_data); // backup now holds 200, primary 300

            storage.Files[SaveSystem.PrimaryFile] = storage.Files[SaveSystem.PrimaryFile].Replace("300", "999999");
            var loader = new SaveSystem(storage);
            PlayerData loaded = loader.Load();
            Assert.AreEqual(LoadSource.Backup, loader.LastLoadSource);
            Assert.AreEqual(200, loaded.Coins);
        }

        [Test]
        public void Load_Garbage_GivesNewPlayer_WithoutThrowing()
        {
            var storage = new MemorySaveStorage();
            storage.Files[SaveSystem.PrimaryFile] = "{not json";
            var loader = new SaveSystem(storage);
            PlayerData loaded = loader.Load();
            Assert.AreEqual(LoadSource.NewPlayer, loader.LastLoadSource);
            Assert.AreEqual(100, loaded.Coins);
        }

        [Test]
        public void Load_MigratesVersion1()
        {
            var storage = new MemorySaveStorage();
            string payload = "{\"coins\":555,\"unlocked\":9}";
            storage.Files[SaveSystem.PrimaryFile] =
                "{\"version\":1,\"checksum\":\"" + SaveSystem.Checksum(payload) + "\",\"payload\":" +
                Util.MiniJson.Serialize(payload) + "}";
            PlayerData loaded = new SaveSystem(storage).Load();
            Assert.AreEqual(555, loaded.Coins);
            Assert.AreEqual(9, loaded.HighestUnlockedLevel);
            Assert.AreEqual(PlayerData.CurrentVersion, loaded.Version);
        }

        [Test]
        public void AdPolicy_NeverDuringGameplay_AndRespectsCaps()
        {
            var clock = new ManualClock(new DateTime(2026, 12, 16, 12, 0, 0));
            var cfg = new AdFrequencyConfig { FirstInterstitialAfterLevel = 3, LevelsBetweenInterstitials = 2, SecondsBetweenInterstitials = 120, MaxRewardedPerDay = 2 };
            var policy = new AdFrequencyPolicy(_data, cfg, clock);

            Assert.IsFalse(policy.CanShowRewarded(AdPlacementContext.ActiveGameplay));
            Assert.IsFalse(policy.CanShowInterstitial(AdPlacementContext.ActiveGameplay));

            _data.TotalLevelsCompleted = 2; policy.OnLevelCompleted(); policy.OnLevelCompleted();
            Assert.IsFalse(policy.CanShowInterstitial(AdPlacementContext.LevelComplete), "too early in the game");
            _data.TotalLevelsCompleted = 5;
            Assert.IsTrue(policy.CanShowInterstitial(AdPlacementContext.LevelComplete));
            policy.OnInterstitialShown();
            policy.OnLevelCompleted(); policy.OnLevelCompleted();
            Assert.IsFalse(policy.CanShowInterstitial(AdPlacementContext.LevelComplete), "time cooldown");
            clock.Advance(TimeSpan.FromMinutes(3));
            Assert.IsTrue(policy.CanShowInterstitial(AdPlacementContext.LevelComplete));

            Assert.IsTrue(policy.CanShowRewarded(AdPlacementContext.LevelComplete));
            policy.OnRewardedCompleted(); policy.OnRewardedCompleted();
            Assert.IsFalse(policy.CanShowRewarded(AdPlacementContext.LevelComplete), "daily cap");
            clock.Advance(TimeSpan.FromDays(1));
            Assert.IsTrue(policy.CanShowRewarded(AdPlacementContext.LevelComplete), "cap resets next day");
        }

        [Test]
        public void MiniJson_RoundTrip()
        {
            string json = Util.MiniJson.Serialize(new System.Collections.Generic.Dictionary<string, object>
            {
                { "s", "q\"uo\\te\n" }, { "n", 42 }, { "d", 1.5 }, { "b", true }, { "z", null },
                { "a", new System.Collections.Generic.List<object> { 1, "x" } }
            });
            var d = (System.Collections.Generic.IDictionary<string, object>)Util.MiniJson.Deserialize(json);
            Assert.AreEqual("q\"uo\\te\n", d["s"]);
            Assert.AreEqual(42L, d["n"]);
            Assert.AreEqual(1.5, d["d"]);
            Assert.AreEqual(true, d["b"]);
            Assert.IsNull(d["z"]);
            Assert.Throws<FormatException>(() => Util.MiniJson.Deserialize("{\"a\":}"));
        }

        [Test]
        public void DailyChallengeCountdown_RunsToLocalMidnight()
        {
            var now = new DateTime(2026, 12, 17, 21, 30, 15);
            TimeSpan left = DateKeys.UntilNextDay(now);
            Assert.AreEqual(new TimeSpan(2, 29, 45), left);
            Assert.AreEqual("02:29:45", DateKeys.FormatCountdown(left));
            Assert.AreEqual("24:00:00", DateKeys.FormatCountdown(DateKeys.UntilNextDay(new DateTime(2026, 12, 17))));
            Assert.AreEqual("00:00:00", DateKeys.FormatCountdown(TimeSpan.FromSeconds(-5)));
        }
    }
}
