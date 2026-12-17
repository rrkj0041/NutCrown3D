namespace NutCrown.Progression
{
    /// <summary>Computes the 1-3 star rating of a finished level.</summary>
    public static class StarRatingManager
    {
        public const int MaxStars = 3;

        /// <param name="moves">Moves the player used (undone moves do not count).</param>
        /// <param name="thresholds">Per-level thresholds.</param>
        /// <param name="elapsedSeconds">Time taken; only used if the level defines a time bonus.</param>
        public static int CalculateStars(int moves, StarThresholds thresholds, float elapsedSeconds = float.MaxValue)
        {
            if (moves < 0) moves = 0;
            int stars;
            if (moves <= thresholds.ThreeStarMaxMoves) stars = 3;
            else if (moves <= thresholds.TwoStarMaxMoves) stars = 2;
            else stars = 1;

            if (stars == 2 && thresholds.TimeBonusSeconds > 0f && elapsedSeconds <= thresholds.TimeBonusSeconds)
                stars = 3;
            return stars;
        }

        /// <summary>0..1 efficiency score (par / moves), handy for analytics and UI.</summary>
        public static float Efficiency(int moves, int parMoves)
        {
            if (moves <= 0) return 1f;
            float e = (float)parMoves / moves;
            return e > 1f ? 1f : e;
        }
    }
}
