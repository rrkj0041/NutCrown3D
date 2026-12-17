using System.Collections.Generic;

namespace NutCrown.Gameplay
{
    /// <summary>Why a move was rejected (or Ok).</summary>
    public enum MoveResult
    {
        Ok,
        SameBolt,
        SourceEmpty,
        DestinationFull,
        ColorMismatch,
        InvalidIndex
    }

    /// <summary>
    /// The rules of the sorting puzzle, kept separate from the data model:
    ///  - You can only take nuts from the top of a bolt.
    ///  - All contiguous nuts of the top color move together, as many as fit.
    ///  - The destination must be empty or have the same color on top, and have space.
    /// </summary>
    public static class MoveRules
    {
        public static MoveResult Evaluate(PuzzleState state, int from, int to, out Move move)
        {
            move = default;
            if (from < 0 || to < 0 || from >= state.BoltCount || to >= state.BoltCount) return MoveResult.InvalidIndex;
            if (from == to) return MoveResult.SameBolt;
            if (state.IsEmpty(from)) return MoveResult.SourceEmpty;
            int free = state.FreeSpace(to);
            if (free <= 0) return MoveResult.DestinationFull;
            int color = state.Top(from);
            if (!state.IsEmpty(to) && state.Top(to) != color) return MoveResult.ColorMismatch;
            int count = state.TopGroupSize(from);
            if (count > free) count = free;
            move = new Move(from, to, count);
            return MoveResult.Ok;
        }

        public static bool IsValid(PuzzleState state, int from, int to) =>
            Evaluate(state, from, to, out _) == MoveResult.Ok;

        /// <summary>Applies a move that was produced by <see cref="Evaluate"/>.</summary>
        public static void Apply(PuzzleState state, Move move)
        {
            int color = state.Top(move.From);
            state.PopNuts(move.From, move.Count);
            state.PushNuts(move.To, color, move.Count);
        }

        /// <summary>Exactly undoes <see cref="Apply"/>.</summary>
        public static void Revert(PuzzleState state, Move move)
        {
            int color = state.Top(move.To);
            state.PopNuts(move.To, move.Count);
            state.PushNuts(move.From, color, move.Count);
        }

        /// <summary>All legal moves from a state.</summary>
        public static List<Move> GetLegalMoves(PuzzleState state)
        {
            var moves = new List<Move>();
            for (int from = 0; from < state.BoltCount; from++)
            {
                if (state.IsEmpty(from)) continue;
                for (int to = 0; to < state.BoltCount; to++)
                {
                    if (Evaluate(state, from, to, out Move m) == MoveResult.Ok) moves.Add(m);
                }
            }
            return moves;
        }

        /// <summary>
        /// Legal moves minus ones that can never help (used by the solver and the
        /// "stuck" detector): moving a complete bolt anywhere, or moving a whole uniform
        /// bolt onto an empty bolt (a pure relabeling).
        /// </summary>
        public static List<Move> GetUsefulMoves(PuzzleState state)
        {
            var moves = new List<Move>();
            bool triedEmptyTarget;
            for (int from = 0; from < state.BoltCount; from++)
            {
                if (state.IsEmpty(from) || state.IsBoltComplete(from)) continue;
                bool sourceUniform = state.IsUniform(from);
                triedEmptyTarget = false;
                for (int to = 0; to < state.BoltCount; to++)
                {
                    if (Evaluate(state, from, to, out Move m) != MoveResult.Ok) continue;
                    if (state.IsEmpty(to))
                    {
                        if (sourceUniform) continue;          // relabeling only
                        if (triedEmptyTarget) continue;       // all empty bolts are equivalent
                        triedEmptyTarget = true;
                    }
                    moves.Add(m);
                }
            }
            return moves;
        }

        public static bool HasAnyLegalMove(PuzzleState state)
        {
            for (int from = 0; from < state.BoltCount; from++)
            {
                if (state.IsEmpty(from)) continue;
                for (int to = 0; to < state.BoltCount; to++)
                    if (IsValid(state, from, to)) return true;
            }
            return false;
        }
    }
}
