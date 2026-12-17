using System;
using System.Collections;
using NutCrown.Audio;
using NutCrown.Data;
using NutCrown.Economy;
using NutCrown.Gameplay;
using NutCrown.Monetization;
using NutCrown.Progression;
using NutCrown.UI;
using NutCrown.Visuals;
using UnityEngine;

namespace NutCrown.Core
{
    /// <summary>
    /// Orchestrates the game flow (splash, menu, level select, play, victory, failure) and
    /// owns the service instances created by <see cref="GameBootstrapper"/>. Services are
    /// passed in explicitly instead of being global singletons.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        // ------------------------------------------------------------ Services
        public GameConfig Config { get; private set; }
        public SaveService Save { get; private set; }
        public PlayerData Data => Save.Data;
        public IClock Clock { get; private set; }
        public CurrencyManager Currency { get; private set; }
        public GemManager Gems { get; private set; }
        public LivesManager Lives { get; private set; }
        public AchievementManager Achievements { get; private set; }
        public RewardManager Rewards { get; private set; }
        public DailyRewardManager Daily { get; private set; }
        public LevelProgressManager Progress { get; private set; }
        public LevelManager LevelManager { get; private set; }
        public LevelRepository Levels => LevelManager.Repository;
        public AudioManager Audio { get; private set; }
        public AdsManager Ads { get; private set; }
        public PuzzleManager Puzzle { get; private set; }
        public HintManager Hints { get; private set; }
        public Localization Loc { get; private set; }
        public GameStateManager States { get; } = new GameStateManager();
        public UIManager UI { get; private set; }
        public CameraDirector CameraDirector { get; private set; }
        public ShowcaseRig Showcase { get; private set; }
        public ObjectSelectionManager Input { get; private set; }

        // ------------------------------------------------------------ Session state
        public bool IsDailyChallenge { get; private set; }
        public LevelResult LastResult { get; private set; }
        private DateTime _challengeDate;
        private bool _lifeTakenThisAttempt;

        public struct Services
        {
            public GameConfig Config;
            public SaveService Save;
            public IClock Clock;
            public LevelManager LevelManager;
            public AudioManager Audio;
            public AdsManager Ads;
            public PuzzleManager Puzzle;
            public UIManager UI;
            public CameraDirector CameraDirector;
            public ShowcaseRig Showcase;
            public ObjectSelectionManager Input;
        }

        public void Initialize(Services s)
        {
            Config = s.Config;
            Save = s.Save;
            Clock = s.Clock;
            LevelManager = s.LevelManager;
            Audio = s.Audio;
            Ads = s.Ads;
            Puzzle = s.Puzzle;
            UI = s.UI;
            CameraDirector = s.CameraDirector;
            Showcase = s.Showcase;
            Input = s.Input;

            Currency = new CurrencyManager(Data, Config.Economy);
            Currency.Changed += SaveSoon;
            Gems = new GemManager(Data, Config.Economy);
            Gems.Changed += SaveSoon;
            Lives = new LivesManager(Data, Config.Economy, Clock);
            Lives.Changed += SaveSoon;
            Achievements = new AchievementManager(Data, Gems);
            Rewards = new RewardManager(Currency, Config.Economy, Gems);
            Daily = new DailyRewardManager(Data, Currency, Config.Economy, Clock, Gems);
            Progress = new LevelProgressManager(Data, LevelManager.LevelCount);
            Progress.Changed += SaveSoon;
            Hints = new HintManager(Puzzle, Currency, Config.Economy);
            Loc = new Localization(Data.Settings.Language);
            Haptics.Enabled = Data.Settings.VibrationOn;
            Ads.Changed += SaveSoon;
            Ads.AdVisibilityChanged += showing => Audio.SetMusicPaused(showing);

            Puzzle.MovesChanged += _ => UI?.Gameplay.Refresh();
            Puzzle.Tapped += OnTapped;
            Puzzle.InvalidMove += OnInvalidMove;
            Puzzle.MoveFinished += _ => UI?.Gameplay.Tutorial.OnMoveFinished();
            Puzzle.LevelCompleted += OnLevelCompleted;
            Puzzle.Stuck += OnStuck;
            States.Changed += OnStateChanged;
        }

        public void SaveSoon() => Save.MarkDirty();

        // ------------------------------------------------------------ Boot
        public IEnumerator Boot()
        {
            States.Set(GameState.Splash);
            CameraDirector.SetShot(CameraShot.Showcase, true);
            UI.ShowScreen(UI.Splash);
            float started = Time.realtimeSinceStartup;

            UI.Splash.SetProgress(0.05f);
            yield return Audio.GenerateClips();
            UI.Splash.SetProgress(0.3f);
            Audio.ApplySettings();

            // Pre-generate the first levels so Play is instant (the rest generate on demand in ~1 ms each).
            yield return LevelManager.Prewarm(Mathf.Min(LevelManager.LevelCount, Progress.HighestUnlocked + 5),
                p => UI.Splash.SetProgress(0.3f + p * 0.65f));
            UI.Splash.SetProgress(1f);

            while (Time.realtimeSinceStartup - started < 1.8f || !UI.Splash.AnimationCaughtUp) yield return null;
            UI.Transition(() =>
            {
                OpenMainMenuImmediate();
                if (Daily.CanClaim) UI.OpenPopup(UI.DailyReward);
            });
        }

        // ------------------------------------------------------------ Navigation
        public void OpenMainMenu()
        {
            UI.Transition(OpenMainMenuImmediate);
        }

        private void OpenMainMenuImmediate()
        {
            Puzzle.ClearBoard();
            IsDailyChallenge = false;
            UI.Gameplay.Tutorial.Hide();
            States.Set(GameState.MainMenu);
            CameraDirector.SetShot(CameraShot.Showcase, true);
            UI.ShowScreen(UI.MainMenu);
            // Pays out achievements already reached (e.g. progress made before an update added them).
            StartCoroutine(Tween.Delay(1.2f, CheckAchievements));
        }

        public void OpenLevelSelect()
        {
            States.Set(GameState.LevelSelect);
            UI.ShowScreen(UI.LevelSelect);
        }

        public void OpenSettings() => UI.OpenPopup(UI.Settings);
        public void OpenDailyReward() => UI.OpenPopup(UI.DailyReward);

        public void RefreshMenus()
        {
            if (UI.MainMenu.IsVisible) UI.MainMenu.Refresh();
            if (UI.Gameplay.IsVisible) UI.Gameplay.Refresh();
        }

        // ------------------------------------------------------------ Playing
        public void PlayCurrentLevel()
        {
            if (Progress.AllLevelsCompleted)
            {
                UI.Toast(Loc.Get("all_complete"));
                OpenLevelSelect();
                return;
            }
            PlayLevel(Progress.CurrentLevel);
        }

        public void PlayLevel(int level)
        {
            if (!Progress.IsUnlocked(level)) return;
            LevelData data;
            try
            {
                data = Levels.GetLevel(level);
            }
            catch (Exception e)
            {
                Debug.LogError($"[NutCrown] Level {level} failed to generate: {e}");
                UI.Toast("Level unavailable");
                return;
            }
            if (!data.Spec.IsTutorial && !HasLifeOrPrompt()) return;
            IsDailyChallenge = false;
            StartLevel(data);
        }

        /// <summary>True if a life is available; otherwise opens the lives popup.</summary>
        private bool HasLifeOrPrompt()
        {
            if (Lives.Lives > 0) return true;
            UI.OpenPopup(UI.LivesPopup);
            return false;
        }

        public void OpenLives() => UI.OpenPopup(UI.LivesPopup);
        public void OpenAchievements()
        {
            CheckAchievements();
            UI.OpenPopup(UI.Achievements);
        }

        public bool RefillLivesWithGems()
        {
            if (Lives.IsFull) return false;
            if (Gems.Spend(Config.Economy.RefillLivesGemCost, GemSpendReason.RefillLives) != TransactionResult.Ok)
            {
                UI.Toast(Loc.Get("not_enough_gems"));
                return false;
            }
            Lives.RefillFull();
            Audio.Play(Sfx.Star);
            UI.Toast(Loc.Get("lives_refilled"));
            RefreshMenus();
            return true;
        }

        public void WatchAdForLife(Action<bool> done)
        {
            if (Lives.IsFull || !Ads.CanShowRewarded)
            {
                if (!Ads.CanShowRewarded) UI.Toast(Loc.Get("ad_unavailable"));
                done?.Invoke(false);
                return;
            }
            Ads.ShowRewarded(earned =>
            {
                if (earned) Lives.Add(1);
                RefreshMenus();
                done?.Invoke(earned);
            });
        }

        /// <summary>Pays out achievements reached since the last check and announces them.</summary>
        public void CheckAchievements()
        {
            var unlocked = Achievements.CheckAndGrant();
            float delay = 0f;
            foreach (Achievement a in unlocked)
            {
                string text = $"{Loc.Get("achievement_unlocked")} {AchievementTitle(a)}  +{a.Gems} {Loc.Get("gems")}";
                if (delay <= 0f) UI.Toast(text, 2.5f);
                else StartCoroutine(Tween.Delay(delay, () => UI.Toast(text, 2.5f)));
                delay += 2.6f;
            }
            if (unlocked.Count > 0) RefreshMenus();
        }

        public string AchievementTitle(Achievement a) =>
            a.TitleKey == "ach_challenge" ? Loc.Get(a.TitleKey)
            : a.TitleKey == "ach_levels" && a.Target == 1 ? Loc.Get("ach_first_level")
            : Loc.Format(a.TitleKey, a.Target);

        public bool DailyChallengeAvailable => Data.DailyChallengeLastCompletedDate != DateKeys.ToKey(Clock.Now);

        /// <summary>Time until the daily challenge renews (next local midnight).</summary>
        public System.TimeSpan DailyChallengeRenewsIn => DateKeys.UntilNextDay(Clock.Now);

        public void PlayDailyChallenge()
        {
            if (!DailyChallengeAvailable)
            {
                UI.Toast(Loc.Get("challenge_done"));
                return;
            }
            if (!HasLifeOrPrompt()) return;
            _challengeDate = Clock.Now.Date;
            LevelData data = Levels.GetDailyChallenge(_challengeDate);
            IsDailyChallenge = true;
            StartLevel(data);
        }

        private void StartLevel(LevelData data)
        {
            if (PuzzleValidator.ValidateLevel(data) != ValidationIssue.None)
            {
                Debug.LogError($"[NutCrown] Level {data.LevelNumber} failed validation; refusing to load.");
                UI.Toast("Level unavailable");
                return;
            }
            _lifeTakenThisAttempt = false;
            UI.Transition(() =>
            {
                UI.CloseAllPopups();
                Puzzle.LoadLevel(data);
                States.Set(GameState.Playing);
                CameraDirector.SetShot(CameraShot.Board, true);
                UI.ShowScreen(UI.Gameplay);
                int n = data.LevelNumber;
                if (!IsDailyChallenge && data.Spec.IsTutorial) UI.Gameplay.Tutorial.Begin(n, Progress.HasSeenTutorial(n));
                else UI.Gameplay.Tutorial.Hide();
            });
        }

        public void UndoMove()
        {
            if (States.Current != GameState.Playing) return;
            Puzzle.Undo();
        }

        public void RestartLevel()
        {
            if (States.Current != GameState.Playing && States.Current != GameState.Failed) return;
            Puzzle.Restart();
            _lifeTakenThisAttempt = false;
            UI.Gameplay.Refresh();
        }

        public void RequestHint(bool recover)
        {
            if (Puzzle.Session == null) return;
            HintRequestResult r = Hints.RequestHint(recover);
            switch (r)
            {
                case HintRequestResult.NotEnoughCoins:
                    UI.Toast(Loc.Get("not_enough"));
                    Audio.Play(Sfx.Invalid);
                    break;
                case HintRequestResult.NoSolution:
                case HintRequestResult.NotAvailable:
                    UI.Toast(Loc.Get("no_hint"));
                    break;
            }
            UI.Gameplay.Refresh();
        }

        private void OnTapped(TapOutcome outcome)
        {
            UI.Gameplay.Tutorial.OnTap(outcome);
        }

        private void OnInvalidMove(MoveResult reason)
        {
            if (reason == MoveResult.ColorMismatch) UI.Toast(Loc.Get("colors_match"), 1.0f);
            else if (reason == MoveResult.DestinationFull) UI.Toast(Loc.Get("bolt_full"), 1.0f);
        }

        // ------------------------------------------------------------ Results
        private void OnLevelCompleted()
        {
            GameSession s = Puzzle.Session;
            LevelData level = s.Level;
            int stars = s.CalculateStars(Puzzle.ElapsedSeconds);
            var result = new LevelResult
            {
                Level = level,
                Stars = stars,
                Moves = s.MovesUsed,
                Seconds = Puzzle.ElapsedSeconds,
                IsDailyChallenge = IsDailyChallenge
            };

            if (IsDailyChallenge)
            {
                string key = DateKeys.ToKey(_challengeDate);
                if (Rewards.GrantDailyChallenge(key) == TransactionResult.Ok) result.ChallengeCoins = Config.Economy.DailyChallengeReward;
                result.ChallengeGems = Rewards.GrantDailyChallengeGems(key);
                Data.DailyChallengeLastCompletedDate = key;
            }
            else
            {
                LevelCompletionRecord rec = Progress.RecordCompletion(level.LevelNumber, stars, s.MovesUsed);
                result.NewBest = rec.NewBest;
                result.Reward = Rewards.GrantLevelReward(level, stars);
                if (level.Spec.IsTutorial) Progress.MarkTutorialSeen(level.LevelNumber, LevelCatalogDefinition.TutorialLevelCount);
                result.CanDouble = result.Reward.BaseCoins > 0 && !Currency.IsClaimed(RewardManager.DoubleKey(level.LevelNumber));
            }
            Ads.NotifyLevelCompleted();
            Save.SaveNow();
            LastResult = result;

            UI.Gameplay.Tutorial.Hide();
            States.Set(GameState.Victory);
            CameraDirector.SetShot(CameraShot.Showcase);
            Showcase.Celebrate();
            UI.Victory.Present(result);
            StartCoroutine(Tween.Delay(2.4f, CheckAchievements));
        }

        public void ContinueAfterVictory()
        {
            Ads.MaybeShowInterstitial(() =>
            {
                if (LastResult.IsDailyChallenge)
                {
                    OpenMainMenu();
                    return;
                }
                int next = LastResult.Level.LevelNumber + 1;
                if (next <= Levels.LevelCount && Progress.IsUnlocked(next)) PlayLevel(next);
                else
                {
                    OpenMainMenu();
                    UI.Toast(Loc.Get("all_complete"), 2.5f);
                }
            });
        }

        public void WatchAdForDouble(Action<bool> done)
        {
            LevelData level = LastResult.Level;
            Ads.ShowRewarded(earned =>
            {
                bool granted = earned && Rewards.GrantDoubleReward(level) == TransactionResult.Ok;
                if (!earned) UI.Toast(Loc.Get("ad_unavailable"));
                done?.Invoke(granted);
            });
        }

        public void WatchAdForCoins()
        {
            if (!Ads.CanShowRewarded)
            {
                UI.Toast(Loc.Get("ad_unavailable"));
                return;
            }
            Ads.ShowRewarded(earned =>
            {
                if (!earned) return;
                // Unique key per completed view prevents a duplicated callback from paying twice.
                string key = $"ad:{DateKeys.ToKey(Clock.Now)}:{Data.RewardedAdsWatchedToday}";
                if (Currency.Earn(Config.Economy.RewardedAdCoins, CoinSource.RewardedAd, key) == TransactionResult.Ok)
                {
                    Audio.Play(Sfx.Coin);
                    UI.FlyCoins(new Vector2(Screen.width * 0.5f, Screen.height * 0.4f), UI.MainMenu.Coins, 6, null, null);
                }
                RefreshMenus();
            });
        }

        private void OnStuck()
        {
            if (States.Current != GameState.Playing) return;
            States.Set(GameState.Failed);
            // Game over costs one life (tutorial levels are free), at most once per attempt.
            bool tutorial = !IsDailyChallenge && Puzzle.Session != null && Puzzle.Session.Level.Spec.IsTutorial;
            if (!tutorial && !_lifeTakenThisAttempt && Lives.TryConsume())
            {
                _lifeTakenThisAttempt = true;
                UI.Toast(Loc.Get("life_lost"));
            }
            UI.OpenPopup(UI.Failed);
        }

        public void RetryFromFailed()
        {
            UI.ClosePopup(UI.Failed);
            States.Set(GameState.Playing);
            RestartLevel();
        }

        public void UndoFromFailed()
        {
            UI.ClosePopup(UI.Failed);
            States.Set(GameState.Playing);
            Puzzle.Undo();
        }

        public void HintFromFailed()
        {
            UI.ClosePopup(UI.Failed);
            States.Set(GameState.Playing);
            RequestHint(true);
        }

        // ------------------------------------------------------------ Settings
        public void SetMusic(bool on)
        {
            Data.Settings.MusicOn = on;
            Audio.ApplySettings();
            SaveSoon();
        }

        public void SetSound(bool on)
        {
            Data.Settings.SoundOn = on;
            SaveSoon();
        }

        public void SetVibration(bool on)
        {
            Data.Settings.VibrationOn = on;
            Haptics.Enabled = on;
            if (on) Haptics.Medium();
            SaveSoon();
        }

        public void SetLanguage(string code)
        {
            Data.Settings.Language = code;
            if (Loc.Code != code) Loc.SetLanguage(code);
            SaveSoon();
        }

        public void OpenPrivacy()
        {
            if (!string.IsNullOrEmpty(Config.PrivacyPolicyUrl)) Application.OpenURL(Config.PrivacyPolicyUrl);
            else UI.InfoPanel.Present(Loc.Get("privacy"), LegalTexts.PrivacyPolicy);
        }

        public void OpenTerms()
        {
            if (!string.IsNullOrEmpty(Config.TermsUrl)) Application.OpenURL(Config.TermsUrl);
            else UI.InfoPanel.Present(Loc.Get("terms"), LegalTexts.Terms);
        }

        // ------------------------------------------------------------ State side effects
        private void OnStateChanged(GameState from, GameState to)
        {
            Input.Enabled = to == GameState.Playing;
            switch (to)
            {
                case GameState.Playing: Ads.SetContext(AdPlacementContext.ActiveGameplay); break;
                case GameState.Victory: Ads.SetContext(AdPlacementContext.LevelComplete); break;
                case GameState.Failed: Ads.SetContext(AdPlacementContext.LevelFailed); break;
                case GameState.LevelSelect: Ads.SetContext(AdPlacementContext.LevelSelect); break;
                case GameState.Boot:
                case GameState.Splash: Ads.SetContext(AdPlacementContext.ActiveGameplay); break; // no ads on splash
                default: Ads.SetContext(AdPlacementContext.MainMenu); break;
            }
        }

        private void Update()
        {
            // Android back button (mapped to Escape by Unity).
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape) && States.Current != GameState.Splash && !Ads.IsShowingAd)
                UI.HandleBack();

            // Settings popup during gameplay pauses input on the board.
            if (States.Current == GameState.Playing)
                Input.Enabled = !UI.AnyPopupOpen;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) Save.SaveNow();
        }
    }
}
