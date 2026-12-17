using System.Collections.Generic;
using NutCrown.Progression;

namespace NutCrown.Gameplay
{
    public enum ValidationIssue
    {
        None,
        WrongNutCount,
        BoltOverCapacity,
        AlreadySolved,
        StartsWithCompleteBolt,
        NoLegalMoves,
        Unsolvable,
        SolutionDoesNotSolve
    }

    /// <summary>
    /// Guards against impossible or degenerate puzzles. Used by the generator before a
    /// level is accepted, by tests, and at runtime as a last safety net before a level loads.
    /// </summary>
    public static class PuzzleValidator
    {
        /// <summary>Cheap structural checks (no search).</summary>
        public static ValidationIssue ValidateStructure(PuzzleState state, int expectedColors)
        {
            var counts = new Dictionary<int, int>();
            for (int b = 0; b < state.BoltCount; b++)
            {
                if (state.Count(b) > state.Capacity) return ValidationIssue.BoltOverCapacity;
                foreach (int c in state.GetBolt(b))
                {
                    counts.TryGetValue(c, out int n);
                    counts[c] = n + 1;
                }
            }
            if (counts.Count != expectedColors) return ValidationIssue.WrongNutCount;
            foreach (KeyValuePair<int, int> kv in counts)
            {
                if (kv.Key < 0 || kv.Key >= expectedColors) return ValidationIssue.WrongNutCount;
                if (kv.Value != state.Capacity) return ValidationIssue.WrongNutCount;
            }
            if (state.IsSolved()) return ValidationIssue.AlreadySolved;
            for (int b = 0; b < state.BoltCount; b++)
                if (state.IsBoltComplete(b)) return ValidationIssue.StartsWithCompleteBolt;
            if (MoveRules.GetUsefulMoves(state).Count == 0) return ValidationIssue.NoLegalMoves;
            return ValidationIssue.None;
        }

        /// <summary>Replays a move list and checks that every move is legal and the end state is solved.</summary>
        public static bool VerifySolution(PuzzleState start, IList<Move> moves)
        {
            PuzzleState s = start.Clone();
            foreach (Move m in moves)
            {
                if (MoveRules.Evaluate(s, m.From, m.To, out Move legal) != MoveResult.Ok) return false;
                if (legal.Count != m.Count) return false;
                MoveRules.Apply(s, legal);
            }
            return s.IsSolved();
        }

        /// <summary>Full validation of a generated level, including solution replay.</summary>
        public static ValidationIssue ValidateLevel(LevelData level)
        {
            ValidationIssue structural = ValidateStructure(level.InitialState, level.Spec.ColorCount);
            if (structural != ValidationIssue.None) return structural;
            if (level.Solution == null || level.Solution.Length == 0) return ValidationIssue.Unsolvable;
            if (!VerifySolution(level.InitialState, level.Solution)) return ValidationIssue.SolutionDoesNotSolve;
            return ValidationIssue.None;
        }

        public static bool IsSolvable(PuzzleState state, int nodeBudget = 150000)
        {
            return new PuzzleSolver(nodeBudget, 2).Solve(state).Solved;
        }
    }
}
