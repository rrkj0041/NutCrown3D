using NutCrown.Economy;
using UnityEngine;

namespace NutCrown.Gameplay
{
    public enum HintRequestResult
    {
        Shown,
        NotEnoughCoins,
        NoSolution,
        NotAvailable
    }

    /// <summary>
    /// Hint button logic: charges coins (free on tutorial levels), asks the solver for the
    /// best next move from the current position and highlights it on the board.
    /// If the player has painted themselves into a corner, it undoes moves until a
    /// solution exists again before showing the hint (the "Use hint" option on the
    /// No Moves screen).
    /// </summary>
    public sealed class HintManager
    {
        private readonly PuzzleManager _puzzle;
        private readonly CurrencyManager _currency;
        private readonly EconomyConfig _economy;
        private readonly PuzzleHintService _service = new PuzzleHintService(90000);

        public HintManager(PuzzleManager puzzle, CurrencyManager currency, EconomyConfig economy)
        {
            _puzzle = puzzle;
            _currency = currency;
            _economy = economy;
        }

        public bool IsFree => _puzzle.Level != null && _puzzle.Level.Spec.IsTutorial;
        public int Cost => IsFree ? 0 : _economy.HintCost;

        public HintRequestResult RequestHint(bool recoverIfStuck)
        {
            GameSession s = _puzzle.Session;
            if (s == null || s.IsComplete || _puzzle.IsBusy) return HintRequestResult.NotAvailable;
            if (_puzzle.ActiveHint.HasValue) return HintRequestResult.Shown; // already showing, don't charge twice
            if (!IsFree && !_currency.CanAfford(Cost)) return HintRequestResult.NotEnoughCoins;

            HintStatus status = _service.GetHint(s.State, out Move move);
            if (status != HintStatus.Ok && recoverIfStuck)
            {
                // Rewind until the position is solvable again (at worst back to the start).
                bool undid = false;
                while (status != HintStatus.Ok && s.TryUndo(out _))
                {
                    undid = true;
                    status = _service.GetHint(s.State, out move);
                }
                if (undid) _puzzle.SyncVisualsInstant();
            }
            if (status != HintStatus.Ok) return HintRequestResult.NoSolution;

            if (!IsFree && _currency.Spend(Cost, SpendReason.Hint) != TransactionResult.Ok)
                return HintRequestResult.NotEnoughCoins;

            s.RegisterHintUsed();
            _puzzle.ShowHint(move);
            Debug.Log($"[NutCrown] Hint: {move}");
            return HintRequestResult.Shown;
        }

        /// <summary>Hint without charging (tutorial guidance).</summary>
        public bool TryGetFreeHint(out Move move)
        {
            move = default;
            GameSession s = _puzzle.Session;
            if (s == null || s.IsComplete) return false;
            return _service.GetHint(s.State, out move) == HintStatus.Ok;
        }
    }
}
