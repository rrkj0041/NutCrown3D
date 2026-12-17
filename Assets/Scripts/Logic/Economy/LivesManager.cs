using System;
using NutCrown.Data;

namespace NutCrown.Economy
{
    /// <summary>
    /// Lives: up to <see cref="PlayerData.MaxLives"/> (9). One life comes back every
    /// <see cref="EconomyConfig.LifeRegenSeconds"/> (1 hour) while below the maximum, also while
    /// the app is closed (based on saved timestamps). Setting the clock backwards never grants
    /// lives: the timer simply restarts from "now".
    /// </summary>
    public sealed class LivesManager
    {
        private readonly PlayerData _data;
        private readonly IClock _clock;
        private readonly int _regenSeconds;

        public event Action Changed;

        public LivesManager(PlayerData data, EconomyConfig config, IClock clock)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _regenSeconds = Math.Max(1, config?.LifeRegenSeconds ?? 3600);
        }

        public int Max => PlayerData.MaxLives;

        public int Lives
        {
            get
            {
                Refresh();
                return _data.Lives;
            }
        }

        public bool IsFull => Lives >= Max;

        /// <summary>Time until the next life (zero when full).</summary>
        public TimeSpan TimeToNextLife
        {
            get
            {
                Refresh();
                if (_data.Lives >= Max || _data.LivesTimerStartUnix <= 0) return TimeSpan.Zero;
                long left = _data.LivesTimerStartUnix + _regenSeconds - Now;
                return TimeSpan.FromSeconds(Math.Max(0, left));
            }
        }

        private long Now => DateKeys.ToUnixSeconds(_clock.Now);

        /// <summary>Applies regeneration up to now. Cheap; safe to call every frame.</summary>
        public void Refresh()
        {
            long now = Now;
            if (_data.Lives >= Max)
            {
                if (_data.Lives > Max) _data.Lives = Max;
                if (_data.LivesTimerStartUnix != 0)
                {
                    _data.LivesTimerStartUnix = 0;
                    Changed?.Invoke();
                }
                return;
            }
            if (_data.LivesTimerStartUnix <= 0 || _data.LivesTimerStartUnix > now)
            {
                // No timer yet, or the clock moved backwards: start counting from now.
                _data.LivesTimerStartUnix = now;
                Changed?.Invoke();
                return;
            }
            long gained = (now - _data.LivesTimerStartUnix) / _regenSeconds;
            if (gained <= 0) return;
            long lives = Math.Min(Max, _data.Lives + gained);
            _data.Lives = (int)lives;
            _data.LivesTimerStartUnix = _data.Lives >= Max ? 0 : _data.LivesTimerStartUnix + gained * _regenSeconds;
            Changed?.Invoke();
        }

        /// <summary>Takes one life. Returns false when none are left.</summary>
        public bool TryConsume()
        {
            Refresh();
            if (_data.Lives <= 0) return false;
            bool wasFull = _data.Lives >= Max;
            _data.Lives--;
            if (wasFull) _data.LivesTimerStartUnix = Now;
            Changed?.Invoke();
            return true;
        }

        public void Add(int amount)
        {
            if (amount <= 0) return;
            Refresh();
            _data.Lives = Math.Min(Max, _data.Lives + amount);
            if (_data.Lives >= Max) _data.LivesTimerStartUnix = 0;
            Changed?.Invoke();
        }

        public void RefillFull() => Add(Max);
    }
}
