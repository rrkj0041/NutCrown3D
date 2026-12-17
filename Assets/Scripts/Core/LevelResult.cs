using NutCrown.Economy;
using NutCrown.Progression;

namespace NutCrown.Core
{
    /// <summary>Outcome of a finished level, shown by the victory screen.</summary>
    public struct LevelResult
    {
        public LevelData Level;
        public int Stars;
        public int Moves;
        public float Seconds;
        public RewardBreakdown Reward;
        public bool IsDailyChallenge;
        public int ChallengeCoins;
        public int ChallengeGems;
        public bool NewBest;
        public bool CanDouble;

        public int TotalCoins => Reward.Total + ChallengeCoins;
        public int TotalGems => Reward.TotalGems + ChallengeGems;
    }
}
