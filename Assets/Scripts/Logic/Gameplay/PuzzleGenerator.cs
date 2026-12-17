using System;
using System.Collections.Generic;
using NutCrown.Progression;
using NutCrown.Util;

namespace NutCrown.Gameplay
{
    /// <summary>
    /// Generates levels from a <see cref="LevelSpec"/>.
    ///
    /// Approach: deal the nuts randomly with a deterministic seed, reject structurally
    /// bad boards (see <see cref="PuzzleValidator"/>), then run the solver. A level is only
    /// accepted with a proven solution, so impossible configurations never reach the player.
    /// The same spec always yields the same level on every platform.
    /// </summary>
    public sealed class PuzzleGenerator
    {
        public int MaxAttempts { get; set; } = 60;
        public int SolverNodeBudget { get; set; } = 120000;

        public LevelData Generate(LevelSpec spec)
        {
            if (spec == null) throw new ArgumentNullException(nameof(spec));
            if (spec.ColorCount < 1) throw new ArgumentException("ColorCount must be >= 1");
            if (spec.Capacity < 2) throw new ArgumentException("Capacity must be >= 2");
            if (spec.EmptyBolts < 1) throw new ArgumentException("At least one spare bolt is required");

            PuzzleState bestState = null;
            SolveResult bestSolution = null;
            int bestDistance = int.MaxValue;

            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                var rng = new DeterministicRandom(DeterministicRandom.CombineSeed(spec.Seed, attempt, 7919));
                PuzzleState candidate = Deal(spec, rng);
                if (PuzzleValidator.ValidateStructure(candidate, spec.ColorCount) != ValidationIssue.None) continue;

                var solver = new PuzzleSolver(SolverNodeBudget, spec.ColorCount <= 4 ? 1 : 2);
                SolveResult solution = solver.Solve(candidate);
                if (!solution.Solved) continue;

                int len = solution.Length;
                if (len >= spec.MinSolutionMoves && len <= spec.MaxSolutionMoves)
                    return Build(spec, candidate, solution);

                // Keep the closest candidate as a fallback in case no attempt hits the window.
                int distance = len < spec.MinSolutionMoves ? spec.MinSolutionMoves - len : len - spec.MaxSolutionMoves;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestState = candidate;
                    bestSolution = solution;
                }
            }

            if (bestState != null) return Build(spec, bestState, bestSolution);
            throw new InvalidOperationException($"Could not generate a solvable level for level {spec.LevelNumber}");
        }

        /// <summary>Randomly deals nuts according to the spec's layout.</summary>
        public static PuzzleState Deal(LevelSpec spec, DeterministicRandom rng)
        {
            int colors = spec.ColorCount;
            int cap = spec.Capacity;
            int boltCount = spec.BoltCount;
            var nuts = new int[colors * cap];
            for (int i = 0; i < nuts.Length; i++) nuts[i] = i / cap;
            rng.Shuffle(nuts);

            var bolts = new List<IList<int>>(boltCount);
            for (int i = 0; i < boltCount; i++) bolts.Add(new List<int>(cap));

            if (spec.Layout == BoardLayout.Full)
            {
                for (int i = 0; i < nuts.Length; i++) bolts[i / cap].Add(nuts[i]);
            }
            else
            {
                // Scattered: random heights, but always keep at least one bolt empty so the
                // first move is never forced into a dead end.
                int keepEmpty = rng.Next(0, boltCount);
                var open = new List<int>(boltCount);
                foreach (int nut in nuts)
                {
                    open.Clear();
                    for (int b = 0; b < boltCount; b++)
                        if (b != keepEmpty && bolts[b].Count < cap) open.Add(b);
                    int target = open[rng.Next(0, open.Count)];
                    bolts[target].Add(nut);
                }
            }
            return new PuzzleState(cap, bolts);
        }

        private static LevelData Build(LevelSpec spec, PuzzleState state, SolveResult solution)
        {
            int par = Math.Max(1, solution.Length);
            var thresholds = new StarThresholds
            {
                ThreeStarMaxMoves = par + Math.Max(1, par / 8),
                TwoStarMaxMoves = par + Math.Max(3, par / 2),
                TimeBonusSeconds = 0f
            };
            int rating = (int)Math.Round(1 + (spec.ColorCount - 2) * 0.8 + par / 8.0);
            if (rating < 1) rating = 1;
            if (rating > 10) rating = 10;

            return new LevelData
            {
                Spec = spec,
                InitialState = state,
                Solution = solution.Moves.ToArray(),
                Stars = thresholds,
                DifficultyRating = rating
            };
        }
    }
}
