namespace NutCrown.Gameplay
{
    public enum HintStatus
    {
        Ok,
        AlreadySolved,
        NoSolutionFromHere,
        TooComplex
    }

    /// <summary>Finds the next move towards a solution from the current state.</summary>
    public sealed class PuzzleHintService
    {
        private readonly PuzzleSolver _solver;

        public PuzzleHintService(int nodeBudget = 80000)
        {
            _solver = new PuzzleSolver(nodeBudget, 2);
        }

        public HintStatus GetHint(PuzzleState state, out Move move)
        {
            move = default;
            if (state.IsSolved()) return HintStatus.AlreadySolved;
            SolveResult r = _solver.Solve(state);
            if (r.Solved && r.Moves.Count > 0)
            {
                move = r.Moves[0];
                return HintStatus.Ok;
            }
            return r.Exhausted ? HintStatus.TooComplex : HintStatus.NoSolutionFromHere;
        }
    }
}
