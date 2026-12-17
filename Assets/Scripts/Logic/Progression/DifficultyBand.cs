using System;
using System.Collections.Generic;
using NutCrown.Util;

namespace NutCrown.Progression
{
    /// <summary>
    /// Data-driven description of a range of levels. Designers tune these (via the
    /// LevelCatalog ScriptableObject in Unity) instead of editing generator code.
    /// Fields are public so Unity can serialize them.
    /// </summary>
    [Serializable]
    public sealed class DifficultyBand
    {
        public string Label = "Band";
        public DifficultyTier Tier = DifficultyTier.Easy;
        public int FirstLevel = 1;
        public int LastLevel = 10;
        public int MinColors = 2;
        public int MaxColors = 3;
        public int Capacity = 4;
        public int EmptyBolts = 2;
        /// <summary>0..1 chance that a level uses the scattered layout.</summary>
        public float ScatteredChance = 0f;
        public int MinSolutionMoves = 2;
        public int MaxSolutionMoves = 200;
        public int CoinReward = 30;
        public int ThreeStarBonus = 15;

        public bool Contains(int level) => level >= FirstLevel && level <= LastLevel;
    }

    /// <summary>
    /// Turns a level number into a <see cref="LevelSpec"/>. Levels beyond the last band
    /// are extrapolated from it, so the game can grow past 50 levels without code changes.
    /// </summary>
    public sealed class LevelCatalogDefinition
    {
        public const int CuratedLevelCount = 50;
        public const int TutorialLevelCount = 5;

        private readonly List<DifficultyBand> _bands;
        private readonly int _globalSeed;

        public IReadOnlyList<DifficultyBand> Bands => _bands;
        public int LevelCount { get; }

        public LevelCatalogDefinition(IEnumerable<DifficultyBand> bands, int levelCount = CuratedLevelCount, int globalSeed = 20261216)
        {
            _bands = new List<DifficultyBand>(bands);
            if (_bands.Count == 0) throw new ArgumentException("At least one difficulty band is required");
            _bands.Sort((a, b) => a.FirstLevel.CompareTo(b.FirstLevel));
            LevelCount = levelCount;
            _globalSeed = globalSeed;
        }

        /// <summary>The default 50-level progression requested in the design document.</summary>
        public static List<DifficultyBand> CreateDefaultBands()
        {
            return new List<DifficultyBand>
            {
                new DifficultyBand { Label = "Tutorial", Tier = DifficultyTier.Tutorial, FirstLevel = 1, LastLevel = 5,
                    MinColors = 2, MaxColors = 3, Capacity = 3, EmptyBolts = 1, ScatteredChance = 0f,
                    MinSolutionMoves = 2, MaxSolutionMoves = 8, CoinReward = 30, ThreeStarBonus = 10 },
                new DifficultyBand { Label = "Beginner", Tier = DifficultyTier.Tutorial, FirstLevel = 6, LastLevel = 10,
                    MinColors = 3, MaxColors = 4, Capacity = 4, EmptyBolts = 2, ScatteredChance = 0.2f,
                    MinSolutionMoves = 5, MaxSolutionMoves = 14, CoinReward = 30, ThreeStarBonus = 10 },
                new DifficultyBand { Label = "Easy", Tier = DifficultyTier.Easy, FirstLevel = 11, LastLevel = 20,
                    MinColors = 4, MaxColors = 5, Capacity = 4, EmptyBolts = 2, ScatteredChance = 0.3f,
                    MinSolutionMoves = 8, MaxSolutionMoves = 22, CoinReward = 30, ThreeStarBonus = 15 },
                new DifficultyBand { Label = "Medium", Tier = DifficultyTier.Medium, FirstLevel = 21, LastLevel = 30,
                    MinColors = 5, MaxColors = 6, Capacity = 4, EmptyBolts = 2, ScatteredChance = 0.3f,
                    MinSolutionMoves = 12, MaxSolutionMoves = 30, CoinReward = 35, ThreeStarBonus = 15 },
                new DifficultyBand { Label = "Advanced", Tier = DifficultyTier.Advanced, FirstLevel = 31, LastLevel = 40,
                    MinColors = 6, MaxColors = 7, Capacity = 4, EmptyBolts = 2, ScatteredChance = 0.35f,
                    MinSolutionMoves = 16, MaxSolutionMoves = 40, CoinReward = 40, ThreeStarBonus = 20 },
                new DifficultyBand { Label = "Challenging", Tier = DifficultyTier.Challenging, FirstLevel = 41, LastLevel = 50,
                    MinColors = 7, MaxColors = 9, Capacity = 4, EmptyBolts = 2, ScatteredChance = 0.35f,
                    MinSolutionMoves = 20, MaxSolutionMoves = 60, CoinReward = 50, ThreeStarBonus = 25 },
            };
        }

        public static LevelCatalogDefinition CreateDefault() => new LevelCatalogDefinition(CreateDefaultBands());

        public DifficultyBand GetBand(int level)
        {
            foreach (DifficultyBand b in _bands)
                if (b.Contains(level)) return b;
            return level < _bands[0].FirstLevel ? _bands[0] : _bands[_bands.Count - 1];
        }

        public LevelSpec BuildSpec(int level)
        {
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level));
            DifficultyBand band = GetBand(level);
            int seed = DeterministicRandom.CombineSeed(_globalSeed, level);
            var rng = new DeterministicRandom(seed);

            int span = Math.Max(1, band.LastLevel - band.FirstLevel);
            int stepInBand = Math.Max(0, Math.Min(level, band.LastLevel) - band.FirstLevel);
            float progress = (float)stepInBand / span;
            int colors = band.MinColors + (int)Math.Round(progress * (band.MaxColors - band.MinColors));
            int capacity = band.Capacity;
            int extraMoves = 0;

            // Endless extrapolation beyond the last band.
            if (level > band.LastLevel)
            {
                int over = level - band.LastLevel;
                colors = Math.Min(band.MaxColors + over / 10, 11);
                capacity = band.Capacity + (over >= 30 ? 1 : 0);
                extraMoves = over / 2;
            }

            // Tutorial levels are hand-shaped for teaching.
            if (level == 1) colors = 2;
            if (level == 2) colors = 2;
            if (level == 3 || level == 4) colors = 3;

            BoardLayout layout = (band.ScatteredChance > 0f && rng.NextDouble() < band.ScatteredChance)
                ? BoardLayout.Scattered
                : BoardLayout.Full;

            return new LevelSpec
            {
                LevelNumber = level,
                Seed = seed,
                ColorCount = colors,
                Capacity = capacity,
                EmptyBolts = band.EmptyBolts,
                Layout = layout,
                MinSolutionMoves = band.MinSolutionMoves + extraMoves,
                MaxSolutionMoves = band.MaxSolutionMoves + extraMoves * 2,
                Tier = level > LevelCount ? DifficultyTier.Expert : band.Tier,
                IsTutorial = level <= TutorialLevelCount,
                CoinReward = band.CoinReward,
                ThreeStarBonus = band.ThreeStarBonus
            };
        }
    }
}
