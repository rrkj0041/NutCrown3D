using System.Collections.Generic;

namespace NutCrown.Gameplay
{
    /// <summary>
    /// Move history for undo. Pure logic: it only records moves; the caller reverts the
    /// puzzle state and animates the visuals.
    /// </summary>
    public sealed class UndoManager
    {
        private readonly List<Move> _history = new List<Move>();

        /// <summary>0 = unlimited.</summary>
        public int MaxDepth { get; }

        public UndoManager(int maxDepth = 0)
        {
            MaxDepth = maxDepth;
        }

        public int Count => _history.Count;
        public bool CanUndo => _history.Count > 0;
        public IReadOnlyList<Move> History => _history;

        public void Record(Move move)
        {
            _history.Add(move);
            if (MaxDepth > 0 && _history.Count > MaxDepth) _history.RemoveAt(0);
        }

        public bool TryPop(out Move move)
        {
            if (_history.Count == 0)
            {
                move = default;
                return false;
            }
            move = _history[_history.Count - 1];
            _history.RemoveAt(_history.Count - 1);
            return true;
        }

        public void Clear() => _history.Clear();
    }
}
