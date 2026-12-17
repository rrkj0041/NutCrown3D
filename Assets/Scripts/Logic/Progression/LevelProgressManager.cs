using System;
using NutCrown.Data;

namespace NutCrown.Progression
{
    public struct LevelCompletionRecord
    {
        public int Level;
        public int Stars;
        public int PreviousStars;
        public bool FirstCompletion;
        public bool UnlockedNext;
        public bool NewBest => Stars > PreviousStars;
    }

    /// <summary>Unlocks, best-star tracking and tutorial flags.</summary>
    public sealed class LevelProgressManager
    {
        private readonly PlayerData _data;
        public int MaxLevel { get; }

        public event Action Changed;

        public LevelProgressManager(PlayerData data, int maxLevel)
        {
            _data = data;
            MaxLevel = maxLevel;
        }

        public int HighestUnlocked => Math.Min(_data.HighestUnlockedLevel, MaxLevel);

        /// <summary>The level the Play button starts: first unlocked level not yet completed.</summary>
        public int CurrentLevel
        {
            get
            {
                int highest = HighestUnlocked;
                for (int i = 1; i <= highest; i++)
                    if (!_data.IsCompleted(i)) return i;
                return highest;
            }
        }

        public bool IsUnlocked(int level) => level >= 1 && level <= HighestUnlocked;
        public bool IsCompleted(int level) => _data.IsCompleted(level);
        public int GetStars(int level) => _data.GetStars(level);
        public int TotalStars => _data.TotalStars;
        public bool AllLevelsCompleted => _data.IsCompleted(MaxLevel);

        public LevelCompletionRecord RecordCompletion(int level, int stars, int moves)
        {
            if (!IsUnlocked(level)) throw new InvalidOperationException($"Level {level} is locked");
            stars = Math.Max(1, Math.Min(3, stars));
            var rec = new LevelCompletionRecord
            {
                Level = level,
                Stars = stars,
                PreviousStars = _data.GetStars(level),
                FirstCompletion = !_data.IsCompleted(level)
            };
            if (stars > rec.PreviousStars) _data.LevelStars[level] = stars;
            if (level == _data.HighestUnlockedLevel && level < MaxLevel)
            {
                _data.HighestUnlockedLevel = level + 1;
                rec.UnlockedNext = true;
            }
            if (rec.FirstCompletion) _data.TotalLevelsCompleted++;
            _data.TotalMoves += Math.Max(0, moves);
            Changed?.Invoke();
            return rec;
        }

        public bool HasSeenTutorial(int level) => _data.TutorialLevelsSeen.Contains(level);

        public void MarkTutorialSeen(int level, int tutorialLevelCount)
        {
            _data.TutorialLevelsSeen.Add(level);
            if (_data.TutorialLevelsSeen.Count >= tutorialLevelCount) _data.TutorialCompleted = true;
            Changed?.Invoke();
        }
    }
}
