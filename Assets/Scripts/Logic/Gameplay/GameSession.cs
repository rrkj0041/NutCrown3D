using System;
using NutCrown.Progression;

namespace NutCrown.Gameplay
{
    public enum TapOutcomeType
    {
        /// <summary>Tap did nothing (e.g. empty bolt with nothing selected, or level finished).</summary>
        Ignored,
        Selected,
        Deselected,
        Moved,
        Invalid
    }

    public struct TapOutcome
    {
        public TapOutcomeType Type;
        public Move Move;
        public MoveResult Reason;
        public int Bolt;
        public int PreviousSelection;
    }

    /// <summary>
    /// One play-through of a level: current state, selection, move counter and undo.
    /// The Unity layer (PuzzleManager) calls into this and animates whatever it returns,
    /// which keeps every rule testable without the engine.
    /// </summary>
    public sealed class GameSession
    {
        private readonly UndoManager _undo = new UndoManager();

        public LevelData Level { get; }
        public PuzzleState State { get; private set; }
        public int SelectedBolt { get; private set; } = -1;
        public int MovesUsed { get; private set; }
        public int UndosUsed { get; private set; }
        public int HintsUsed { get; private set; }
        public bool IsComplete { get; private set; }

        public bool CanUndo => !IsComplete && _undo.CanUndo;

        public event Action<Move> MoveApplied;
        public event Action<Move> MoveUndone;
        public event Action Completed;

        public GameSession(LevelData level)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));
            State = level.CreatePlayState();
        }

        /// <summary>Handles a tap on a bolt (or on any nut of that bolt).</summary>
        public TapOutcome TapBolt(int bolt)
        {
            var outcome = new TapOutcome { Bolt = bolt, PreviousSelection = SelectedBolt };
            if (IsComplete || bolt < 0 || bolt >= State.BoltCount)
            {
                outcome.Type = TapOutcomeType.Ignored;
                return outcome;
            }

            if (SelectedBolt < 0)
            {
                if (State.IsEmpty(bolt))
                {
                    outcome.Type = TapOutcomeType.Ignored;
                    return outcome;
                }
                SelectedBolt = bolt;
                outcome.Type = TapOutcomeType.Selected;
                return outcome;
            }

            if (SelectedBolt == bolt)
            {
                SelectedBolt = -1;
                outcome.Type = TapOutcomeType.Deselected;
                return outcome;
            }

            int from = SelectedBolt;
            MoveResult result = MoveRules.Evaluate(State, from, bolt, out Move move);
            if (result == MoveResult.Ok)
            {
                SelectedBolt = -1;
                Commit(move);
                outcome.Type = TapOutcomeType.Moved;
                outcome.Move = move;
                return outcome;
            }

            outcome.Reason = result;
            outcome.Type = TapOutcomeType.Invalid;
            outcome.Move = new Move(from, bolt, 0);
            SelectedBolt = -1;
            return outcome;
        }

        /// <summary>Direct move (used by drag and drop and by hints).</summary>
        public MoveResult TryMove(int from, int to, out Move move)
        {
            move = default;
            if (IsComplete) return MoveResult.InvalidIndex;
            MoveResult result = MoveRules.Evaluate(State, from, to, out move);
            SelectedBolt = -1;
            if (result == MoveResult.Ok) Commit(move);
            return result;
        }

        private void Commit(Move move)
        {
            MoveRules.Apply(State, move);
            _undo.Record(move);
            MovesUsed++;
            MoveApplied?.Invoke(move);
            if (State.IsSolved())
            {
                IsComplete = true;
                Completed?.Invoke();
            }
        }

        public bool TryUndo(out Move undone)
        {
            undone = default;
            if (IsComplete || !_undo.TryPop(out undone)) return false;
            MoveRules.Revert(State, undone);
            SelectedBolt = -1;
            // Undoing gives the move back so the star rating reflects the final path.
            MovesUsed = Math.Max(0, MovesUsed - 1);
            UndosUsed++;
            MoveUndone?.Invoke(undone);
            return true;
        }

        public void ClearSelection() => SelectedBolt = -1;

        public void RegisterHintUsed() => HintsUsed++;

        public void Restart()
        {
            State = Level.CreatePlayState();
            _undo.Clear();
            SelectedBolt = -1;
            MovesUsed = 0;
            UndosUsed = 0;
            IsComplete = false;
        }

        /// <summary>True when no useful move exists and the puzzle is not solved (player must undo/restart).</summary>
        public bool IsStuck => !IsComplete && MoveRules.GetUsefulMoves(State).Count == 0;

        /// <summary>
        /// True when the level can no longer be finished from the current position: either no
        /// useful move is left, or the solver searched every reachable position without finding a
        /// solution. If the search runs out of <paramref name="nodeBudget"/> first, the position is
        /// treated as still solvable (never a false "game over").
        /// </summary>
        public bool IsDeadEnd(int nodeBudget = 20000)
        {
            if (IsComplete) return false;
            if (IsStuck) return true;
            SolveResult r = new PuzzleSolver(nodeBudget, 2).Solve(State);
            return !r.Solved && !r.Exhausted;
        }

        public int CalculateStars(float elapsedSeconds = float.MaxValue) =>
            StarRatingManager.CalculateStars(MovesUsed, Level.Stars, elapsedSeconds);
    }
}
