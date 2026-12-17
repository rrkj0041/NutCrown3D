using NutCrown.Visuals;
using TMPro;
using UnityEngine;

namespace NutCrown.UI
{
    /// <summary>
    /// Main menu over the 3D crown showcase: Play, Levels, Daily Challenge, Daily Reward,
    /// Free Coins (rewarded ad), quick sound/music toggles, coin balance and Settings.
    /// </summary>
    public sealed class MainMenuUI : UIScreen
    {
        private CoinCounter _coins;
        private CoinCounter _gems;
        private TextMeshProUGUI _livesCount;
        private TextMeshProUGUI _livesTimer;
        private UIButton _trophies;
        private UIButton _play;
        private UIButton _levels;
        private UIButton _challenge;
        private UIButton _daily;
        private UIButton _freeCoins;
        private UIButton _sound;
        private UIButton _music;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _stars;
        private TextMeshProUGUI _challengeTimer;
        private float _timerTick;
        private string _dayKey;
        private float _time;
        private float _lastBack = -10f;

        public CoinCounter Coins => _coins;

        protected override void Build()
        {
            _coins = UIFactory.CoinPill(Root, new Vector2(0f, 1f), new Vector2(40f, -40f));
            _gems = UIFactory.IconPill(Root, new Vector2(0f, 1f), new Vector2(356f, -40f), TextureFactory.GemSprite, 220f);
            var lives = UIFactory.LivesPill(Root, new Vector2(0f, 1f), new Vector2(592f, -40f), () => Game.OpenLives(), 270f);
            _livesCount = lives.count;
            _livesTimer = lives.timer;
            UIButton settings = UIFactory.RoundButton(Root, "gear", UITheme.Purple, 120f, () => Game.OpenSettings());
            UIFactory.Place(settings.Rect, new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(120f, 120f), new Vector2(1f, 1f));

            _title = UIFactory.Heading(Root, "NUT CROWN", UITheme.FontHuge, UITheme.Heading);
            UIFactory.Place(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(1000f, 150f));
            TextMeshProUGUI sub = UIFactory.Heading(Root, "3D", UITheme.FontTitle, Color.white);
            UIFactory.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -360f), new Vector2(300f, 100f));

            // Pill keeps the star count readable when the spinning crown passes behind it.
            UnityEngine.UI.Image starPill = UIFactory.Image(Root, "StarsPill", TextureFactory.RoundedRect, UITheme.Dim, true);
            starPill.raycastTarget = false;
            UIFactory.Place(starPill.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -440f), new Vector2(360f, 56f));
            _stars = UIFactory.Text(Root, "", UITheme.FontSmall, UITheme.TextSoft);
            UIFactory.Place(_stars.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -440f), new Vector2(700f, 60f));

            _play = UIFactory.Button(Root, "PLAY", UITheme.Green, new Vector2(760f, 190f), () => Game.PlayCurrentLevel(), "play", UITheme.FontTitle);
            UIFactory.Place(_play.Rect, new Vector2(0.5f, 0f), new Vector2(0f, 700f), new Vector2(760f, 190f));

            _levels = UIFactory.Button(Root, "LEVELS", UITheme.Blue, new Vector2(370f, 140f), () => Game.OpenLevelSelect(), "levels", UITheme.FontBody);
            UIFactory.Place(_levels.Rect, new Vector2(0.5f, 0f), new Vector2(-195f, 525f), new Vector2(370f, 140f));
            _challenge = UIFactory.Button(Root, "Daily Challenge", UITheme.Pink, new Vector2(370f, 140f), () => Game.PlayDailyChallenge(), "calendar", UITheme.FontSmall);
            UIFactory.Place(_challenge.Rect, new Vector2(0.5f, 0f), new Vector2(195f, 525f), new Vector2(370f, 140f));
            // Countdown to the next daily challenge (local midnight), just under the button.
            // Dark pill behind it keeps it readable over the colourful 3D nut pile.
            UnityEngine.UI.Image pill = UIFactory.Image(Root, "ChallengeTimerPill", TextureFactory.RoundedRect, UITheme.Dim, true);
            pill.raycastTarget = false;
            UIFactory.Place(pill.rectTransform, new Vector2(0.5f, 0f), new Vector2(195f, 428f), new Vector2(330f, 50f));
            _challengeTimer = UIFactory.Text(Root, "", 30f, UITheme.Yellow, TMPro.TextAlignmentOptions.Center, true, "ChallengeTimer");
            UIFactory.Place(_challengeTimer.rectTransform, new Vector2(0.5f, 0f), new Vector2(195f, 428f), new Vector2(330f, 46f));

            float y = 330f;
            _daily = UIFactory.RoundButton(Root, "gift", UITheme.Orange, 140f, () => Game.OpenDailyReward(), "Daily");
            UIFactory.Place(_daily.Rect, new Vector2(0.5f, 0f), new Vector2(-420f, y), new Vector2(140f, 140f));
            _freeCoins = UIFactory.RoundButton(Root, "video", UITheme.Purple, 140f, () => Game.WatchAdForCoins(), "Coins");
            UIFactory.Place(_freeCoins.Rect, new Vector2(0.5f, 0f), new Vector2(-210f, y), new Vector2(140f, 140f));
            _sound = UIFactory.RoundButton(Root, "sound", UITheme.Blue, 140f, () => { Game.SetSound(!Game.Data.Settings.SoundOn); Refresh(); }, "Sound");
            UIFactory.Place(_sound.Rect, new Vector2(0.5f, 0f), new Vector2(210f, y), new Vector2(140f, 140f));
            _music = UIFactory.RoundButton(Root, "music", UITheme.Blue, 140f, () => { Game.SetMusic(!Game.Data.Settings.MusicOn); Refresh(); }, "Music");
            UIFactory.Place(_music.Rect, new Vector2(0.5f, 0f), new Vector2(420f, y), new Vector2(140f, 140f));
            _trophies = UIFactory.RoundButton(Root, "trophy", UITheme.Yellow, 140f, () => Game.OpenAchievements(), "Trophies");
            UIFactory.Place(_trophies.Rect, new Vector2(0.5f, 0f), new Vector2(0f, y), new Vector2(140f, 140f));
        }

        private void UpdateLives()
        {
            Game.Lives.Refresh();
            _livesCount.text = Game.Lives.Lives.ToString();
            _livesTimer.text = Game.Lives.IsFull
                ? Game.Loc.Get("lives_full")
                : NutCrown.Data.DateKeys.FormatCountdown(Game.Lives.TimeToNextLife);
        }

        protected override void OnShow()
        {
            Refresh();
            _coins.SetImmediate(Game.Currency.Balance);
            _gems.SetImmediate(Game.Gems.Balance);
            UpdateLives();
        }

        public override void Relocalize()
        {
            if (IsVisible) Refresh();
        }

        public void Refresh()
        {
            var loc = Game.Loc;
            int current = Game.Progress.CurrentLevel;
            _play.SetText(Game.Progress.AllLevelsCompleted ? loc.Get("play") : $"{loc.Get("play")}  {current}");
            _levels.SetText(loc.Get("levels"));
            _trophies.Label.text = loc.Get("trophies");
            _trophies.SetBadge(Game.Achievements.UnlockedCount > 0 ? Game.Achievements.UnlockedCount.ToString() : null);
            _challenge.SetText(loc.Get("daily_challenge"));
            _challenge.SetBadge(Game.DailyChallengeAvailable ? "!" : null);
            _dayKey = NutCrown.Data.DateKeys.ToKey(Game.Clock.Now);
            UpdateChallengeTimer();
            _daily.Label.text = loc.Get("daily_reward").Split(' ')[0];
            _daily.SetBadge(Game.Daily.CanClaim ? "!" : null);
            _freeCoins.Label.text = loc.Get("free_coins").Split(' ')[0];
            _freeCoins.SetBadge(Game.Ads.CanShowRewarded ? "+" + Game.Config.Economy.RewardedAdCoins : null);
            _sound.Label.text = loc.Get("sound");
            _music.Label.text = loc.Get("music");
            _sound.Icon.color = Game.Data.Settings.SoundOn ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            _music.Icon.color = Game.Data.Settings.MusicOn ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            _stars.text = $"{Game.Progress.TotalStars} / {Game.Levels.LevelCount * 3}  stars";
            _coins.SetTarget(Game.Currency.Balance);
        }

        protected override void Update()
        {
            base.Update();
            if (!IsVisible) return;
            _time += Time.unscaledDeltaTime;
            // Gentle "breathing" on the play button to draw the eye.
            _play.Rect.localScale = Vector3.one * (1f + 0.025f * Mathf.Sin(_time * 3f));
            _coins.SetTarget(Game.Currency.Balance);
            _gems.SetTarget(Game.Gems.Balance);

            _timerTick += Time.unscaledDeltaTime;
            if (_timerTick >= 0.25f)
            {
                _timerTick = 0f;
                UpdateLives();
                // A new day renews the challenge: refresh badges as well as the timer.
                if (NutCrown.Data.DateKeys.ToKey(Game.Clock.Now) != _dayKey) Refresh();
                else UpdateChallengeTimer();
            }
        }

        private void UpdateChallengeTimer()
        {
            string time = NutCrown.Data.DateKeys.FormatCountdown(Game.DailyChallengeRenewsIn);
            string label = Game.DailyChallengeAvailable ? Game.Loc.Get("challenge_ends") : Game.Loc.Get("challenge_next");
            _challengeTimer.text = label + " " + time;
        }

        public override bool OnBack()
        {
            // Double-press back to quit (Android convention).
            if (Time.unscaledTime - _lastBack < 2f)
            {
                Application.Quit();
                return true;
            }
            _lastBack = Time.unscaledTime;
            UI.Toast(Game.Loc.Get("press_back"));
            return true;
        }
    }
}
