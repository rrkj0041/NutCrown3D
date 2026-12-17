using NutCrown.Gameplay;
using NutCrown.Progression;
using NutCrown.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NutCrown.UI
{
    /// <summary>
    /// In-game HUD: level title, coins, settings, move counter + 3-star target, and the
    /// Undo / Hint / Restart buttons. Also hosts the tutorial overlay.
    /// </summary>
    public sealed class GameplayUI : UIScreen
    {
        private TextMeshProUGUI _levelTitle;
        private TextMeshProUGUI _tier;
        private TextMeshProUGUI _moves;
        private TextMeshProUGUI _target;
        private CoinCounter _coins;
        private UIButton _undo;
        private UIButton _hint;
        private UIButton _restart;
        private Image[] _miniStars;

        public CoinCounter Coins => _coins;
        public TutorialOverlay Tutorial { get; private set; }
        public UIButton UndoButton => _undo;
        public UIButton HintButton => _hint;

        protected override void Build()
        {
            // Top bar
            UIButton home = UIFactory.RoundButton(Root, "home", UITheme.Blue, 120f, () => Game.OpenMainMenu());
            UIFactory.Place(home.Rect, new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(120f, 120f), new Vector2(0f, 1f));
            UIButton settings = UIFactory.RoundButton(Root, "gear", UITheme.Purple, 120f, () => Game.OpenSettings());
            UIFactory.Place(settings.Rect, new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(120f, 120f), new Vector2(1f, 1f));

            RectTransform titlePill = UIFactory.Image(Root, "TitlePill", TextureFactory.RoundedRect, UITheme.PanelDark, true).rectTransform;
            UIFactory.Place(titlePill, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(520f, 130f), new Vector2(0.5f, 1f));
            _levelTitle = UIFactory.Heading(titlePill, "LEVEL 1", UITheme.FontLarge, UITheme.Heading);
            UIFactory.Stretch(_levelTitle.rectTransform, 20f, 20f, 8f, 40f);
            _tier = UIFactory.Text(titlePill, "", 30f, UITheme.TextSoft);
            UIFactory.Stretch(_tier.rectTransform, 20f, 20f, 86f, 6f);

            _coins = UIFactory.CoinPill(Root, new Vector2(0f, 1f), new Vector2(40f, -190f));

            RectTransform movePill = UIFactory.Image(Root, "MovePill", TextureFactory.RoundedRect, UITheme.PanelDark, true).rectTransform;
            UIFactory.Place(movePill, new Vector2(1f, 1f), new Vector2(-40f, -190f), new Vector2(340f, 96f), new Vector2(1f, 1f));
            _moves = UIFactory.Text(movePill, "Moves 0", UITheme.FontSmall, Color.white, TextAlignmentOptions.Left);
            UIFactory.Stretch(_moves.rectTransform, 24f, 140f, 6f, 6f);
            var starRow = UIFactory.Rect("MiniStars", movePill);
            UIFactory.Place(starRow, new Vector2(1f, 0.5f), new Vector2(-72f, 0f), new Vector2(130f, 60f));
            _miniStars = UIFactory.Stars(starRow, 36f, 2f);

            _target = UIFactory.Text(Root, "", 30f, UITheme.TextSoft, TextAlignmentOptions.Right);
            UIFactory.Place(_target.rectTransform, new Vector2(1f, 1f), new Vector2(-44f, -292f), new Vector2(500f, 44f), new Vector2(1f, 1f));

            // Bottom bar
            float y = 150f;
            _undo = UIFactory.RoundButton(Root, "undo", UITheme.Blue, UITheme.RoundButton, () => Game.UndoMove(), "Undo");
            UIFactory.Place(_undo.Rect, new Vector2(0.5f, 0f), new Vector2(-280f, y), Vector2.one * UITheme.RoundButton);
            _hint = UIFactory.RoundButton(Root, "hint", UITheme.Orange, UITheme.RoundButton * 1.12f, () => Game.RequestHint(false), "Hint");
            UIFactory.Place(_hint.Rect, new Vector2(0.5f, 0f), new Vector2(0f, y + 10f), Vector2.one * UITheme.RoundButton * 1.12f);
            _restart = UIFactory.RoundButton(Root, "restart", UITheme.Pink, UITheme.RoundButton, () => Game.RestartLevel(), "Restart");
            UIFactory.Place(_restart.Rect, new Vector2(0.5f, 0f), new Vector2(280f, y), Vector2.one * UITheme.RoundButton);

            var tutRoot = UIFactory.Rect("Tutorial", Root);
            UIFactory.Stretch(tutRoot);
            Tutorial = tutRoot.gameObject.AddComponent<TutorialOverlay>();
            Tutorial.Build(Game, UI, this);

            // HUD must not block taps on the board: the screen itself has no background.
            Group.blocksRaycasts = true;
        }

        protected override void OnShow()
        {
            Relocalize();
            _coins.SetImmediate(Game.Currency.Balance);
            Refresh();
        }

        public override void Relocalize()
        {
            if (Game == null) return;
            _undo.Label.text = Game.Loc.Get("undo");
            _hint.Label.text = Game.Loc.Get("hint");
            _restart.Label.text = Game.Loc.Get("restart");
            Refresh();
        }

        /// <summary>Updates every dynamic HUD element from the current session.</summary>
        public void Refresh()
        {
            if (Game == null || Game.Puzzle == null || Game.Puzzle.Session == null) return;
            GameSession s = Game.Puzzle.Session;
            LevelData level = s.Level;
            _levelTitle.text = Game.IsDailyChallenge ? Game.Loc.Get("daily_challenge") : $"{Game.Loc.Get("level")} {level.LevelNumber}";
            _tier.text = level.Spec.Tier + "  •  " + level.Spec.ColorCount + " colors";
            _moves.text = $"{Game.Loc.Get("moves")} {s.MovesUsed}";
            int stars = StarRatingManager.CalculateStars(s.MovesUsed, level.Stars);
            for (int i = 0; i < 3; i++) _miniStars[i].sprite = i < stars ? TextureFactory.StarSprite : TextureFactory.StarEmptySprite;
            _target.text = Game.Loc.Format("best", level.Stars.ThreeStarMaxMoves);
            _undo.SetInteractable(s.CanUndo);
            _hint.SetBadge(Game.Hints.IsFree ? Game.Loc.Get("free") : Game.Hints.Cost.ToString());
            _coins.SetTarget(Game.Currency.Balance);
        }

        protected override void Update()
        {
            base.Update();
            if (IsVisible) _coins.SetTarget(Game.Currency.Balance);
        }

        public override bool OnBack()
        {
            Game.OpenMainMenu();
            return true;
        }
    }
}
