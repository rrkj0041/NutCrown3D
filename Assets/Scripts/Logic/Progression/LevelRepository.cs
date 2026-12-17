using System.Collections.Generic;
using NutCrown.Data;
using NutCrown.Gameplay;
using NutCrown.Util;

namespace NutCrown.Progression
{
    /// <summary>
    /// Builds and caches levels: spec from the catalog, then generation + validation.
    /// Also creates the date-seeded daily challenge.
    /// </summary>
    public sealed class LevelRepository
    {
        private readonly LevelCatalogDefinition _catalog;
        private readonly PuzzleGenerator _generator = new PuzzleGenerator();
        private readonly Dictionary<int, LevelData> _cache = new Dictionary<int, LevelData>();

        public LevelRepository(LevelCatalogDefinition catalog)
        {
            _catalog = catalog;
        }

        public LevelCatalogDefinition Catalog => _catalog;
        public int LevelCount => _catalog.LevelCount;

        public LevelData GetLevel(int levelNumber)
        {
            if (_cache.TryGetValue(levelNumber, out LevelData cached)) return cached;
            LevelData level = _generator.Generate(_catalog.BuildSpec(levelNumber));
            _cache[levelNumber] = level;
            return level;
        }

        /// <summary>Daily challenge: medium-hard level seeded by the date, same for everyone that day.</summary>
        public LevelData GetDailyChallenge(System.DateTime date)
        {
            string key = DateKeys.ToKey(date);
            int seed = DeterministicRandom.CombineSeed(date.Year, date.Month, date.Day, 424242);
            var rng = new DeterministicRandom(seed);
            var spec = new LevelSpec
            {
                LevelNumber = 1000 + date.DayOfYear, // outside the campaign range
                Seed = seed,
                ColorCount = 6 + rng.Next(0, 2),
                Capacity = 4,
                EmptyBolts = 2,
                Layout = rng.NextDouble() < 0.5 ? BoardLayout.Scattered : BoardLayout.Full,
                MinSolutionMoves = 16,
                MaxSolutionMoves = 45,
                Tier = DifficultyTier.Advanced,
                IsTutorial = false,
                CoinReward = 0,        // the challenge reward is granted separately, once per day
                ThreeStarBonus = 0
            };
            return _generator.Generate(spec);
        }

        public void ClearCache() => _cache.Clear();
    }
}
