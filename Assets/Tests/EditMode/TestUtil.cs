using System.Collections.Generic;
using NutCrown.Gameplay;
using NutCrown.Progression;

namespace NutCrown.Tests
{
    internal static class TestUtil
    {
        /// <summary>Builds a state from strings, bottom first, e.g. "aab" = red,red,blue (top).</summary>
        public static PuzzleState State(int capacity, params string[] bolts)
        {
            var list = new List<IList<int>>();
            foreach (string b in bolts)
            {
                var l = new List<int>();
                foreach (char c in b) l.Add(c - 'a');
                list.Add(l);
            }
            return new PuzzleState(capacity, list);
        }

        public static LevelData Level(PuzzleState state, int colors, int levelNumber = 1, int coinReward = 30, int bonus = 15)
        {
            var spec = new LevelSpec
            {
                LevelNumber = levelNumber,
                ColorCount = colors,
                Capacity = state.Capacity,
                EmptyBolts = 1,
                CoinReward = coinReward,
                ThreeStarBonus = bonus
            };
            SolveResult sol = new PuzzleSolver(200000, 1).Solve(state);
            return new LevelData
            {
                Spec = spec,
                InitialState = state,
                Solution = sol.Moves.ToArray(),
                Stars = new StarThresholds { ThreeStarMaxMoves = sol.Length + 1, TwoStarMaxMoves = sol.Length + 3 },
                DifficultyRating = 1
            };
        }
    }
}
