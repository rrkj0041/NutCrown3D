using System;
using NutCrown.Gameplay;

namespace NutCrown.Progression
{
    public enum DifficultyTier
    {
        Tutorial,
        Easy,
        Medium,
        Advanced,
        Challenging,
        Expert
    }

    /// <summary>How nuts are dealt onto bolts when a level is generated.</summary>
    public enum BoardLayout
    {
        /// <summary>Every color bolt starts full, extra bolts start empty.</summary>
        Full,
        /// <summary>Nuts are scattered over all bolts with uneven heights.</summary>
        Scattered
    }

    /// <summary>Parameters that fully determine one generated level.</summary>
    [Serializable]
    public sealed class LevelSpec
    {
        public int LevelNumber;
        public int Seed;
        public int ColorCount;
        public int Capacity;
        public int EmptyBolts;
        public BoardLayout Layout;
        public int MinSolutionMoves;
        public int MaxSolutionMoves;
        public DifficultyTier Tier;
        public bool IsTutorial;
        public int CoinReward;
        public int ThreeStarBonus;

        /// <summary>Total bolts on the board (color bolts + spare bolts) for both layouts.</summary>
        public int BoltCount => ColorCount + EmptyBolts;

        public LevelSpec Clone() => (LevelSpec)MemberwiseClone();
    }

    /// <summary>Move thresholds for the star rating. Fewer moves = more stars.</summary>
    [Serializable]
    public struct StarThresholds
    {
        public int ThreeStarMaxMoves;
        public int TwoStarMaxMoves;
        /// <summary>Optional time bonus: finishing under this many seconds upgrades 2 stars to 3. 0 = disabled.</summary>
        public float TimeBonusSeconds;
    }

    /// <summary>
    /// A fully generated, validated level ready to be played: the start arrangement,
    /// a known solution (proof of solvability, also used as "par"), star thresholds,
    /// a difficulty rating and its rewards.
    /// </summary>
    public sealed class LevelData
    {
        public LevelSpec Spec;
        public PuzzleState InitialState;
        public Move[] Solution;
        public StarThresholds Stars;
        /// <summary>1 (trivial) .. 10 (very hard), derived from board size and solution length.</summary>
        public int DifficultyRating;

        public int LevelNumber => Spec.LevelNumber;
        public int ParMoves => Solution.Length;
        public int CoinReward => Spec.CoinReward;
        public int ThreeStarBonus => Spec.ThreeStarBonus;

        /// <summary>Human readable target: one bolt per color, filled to capacity.</summary>
        public string TargetDescription =>
            $"Sort {Spec.ColorCount} colors so each bolt holds {Spec.Capacity} nuts of one color";

        public PuzzleState CreatePlayState() => InitialState.Clone();
    }
}
