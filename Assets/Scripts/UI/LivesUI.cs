using NutCrown.Data;
using NutCrown.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NutCrown.UI
{
    /// <summary>
    /// Lives popup: shows the current lives, the countdown to the next one, and offers a full
    /// refill for gems or +1 life for a rewarded (test) ad. Opens automatically when the player
    /// tries to start a level with no lives left.
    /// </summary>
    public sealed class LivesUI : UIScreen
    {
        private TextMeshProUGUI _heading;
        private TextMeshProUGUI _count;
        private TextMeshProUGUI _timer;
        private TextMeshProUGUI _info;
        private UIButton _refill;
        private UIButton _ad;
        private CoinCounter _gems;
        private RectTransform _heart;
        private float _tick;

        public override bool IsPopup => true;

        protected override void Build()
        {
            Image dim = UIFactory.Image(Root, "Dim", null, UITheme.Dim);
            UIFactory.Stretch(dim.rectTransform, -200f, -200f, -200f, -200f);
            dim.raycastTarget = true;

            _gems = UIFactory.IconPill(Root, new Vector2(0f, 1f), new Vector2(356f, -40f), TextureFactory.GemSprite, 220f);

            RectTransform panel = UIFactory.Panel(Root, new Vector2(880f, 1080f), UITheme.PanelTop, UITheme.PanelBottom);
            UIFactory.Place(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 1080f));
            PopTarget = panel;

            _heading = UIFactory.Heading(panel, "LIVES", UITheme.FontTitle, UITheme.Heading);
            UIFactory.Place(_heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(800f, 110f));

            UIButton close = UIFactory.RoundButton(panel, "close", UITheme.Red, 110f, () => UI.ClosePopup(this));
            UIFactory.Place(close.Rect, new Vector2(1f, 1f), new Vector2(10f, 10f), new Vector2(110f, 110f), new Vector2(0.5f, 0.5f));

            Image heart = UIFactory.Image(panel, "Heart", TextureFactory.HeartSprite, Color.white);
            UIFactory.Place(heart.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -300f), new Vector2(250f, 250f));
            _heart = heart.rectTransform;
            _count = UIFactory.Heading(heart.rectTransform, "9", UITheme.FontHuge, Color.white);
            UIFactory.Stretch(_count.rectTransform, 0f, 0f, 20f, 0f);

            _timer = UIFactory.Text(panel, "", UITheme.FontBody, Color.white);
            UIFactory.Place(_timer.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -470f), new Vector2(800f, 64f));
            _info = UIFactory.Text(panel, "", UITheme.FontSmall, UITheme.TextSoft, TextAlignmentOptions.Center, false);
            UIFactory.Place(_info.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -560f), new Vector2(780f, 110f));

            _refill = UIFactory.Button(panel, "REFILL", UITheme.Green, new Vector2(640f, 150f), OnRefill, "gem");
            UIFactory.Place(_refill.Rect, new Vector2(0.5f, 0f), new Vector2(0f, 300f), new Vector2(640f, 150f));
            _ad = UIFactory.Button(panel, "+1 LIFE", UITheme.Purple, new Vector2(640f, 150f), OnAd, "video");
            UIFactory.Place(_ad.Rect, new Vector2(0.5f, 0f), new Vector2(0f, 125f), new Vector2(640f, 150f));
        }

        protected override void OnShow()
        {
            _gems.SetImmediate(Game.Gems.Balance);
            Refresh();
            StartCoroutine(Tween.Punch(_heart, 0.15f, 0.35f));
        }

        private void Refresh()
        {
            var loc = Game.Loc;
            int lives = Game.Lives.Lives;
            _heading.text = lives > 0 ? loc.Get("lives") : loc.Get("no_lives");
            _count.text = lives.ToString();
            _timer.text = Game.Lives.IsFull
                ? loc.Get("lives_full")
                : $"{loc.Get("next_life")} {DateKeys.FormatCountdown(Game.Lives.TimeToNextLife)}";
            _info.text = loc.Get("lives_info");
            _refill.SetText($"{loc.Get("refill")}  {Game.Config.Economy.RefillLivesGemCost}");
            _refill.SetInteractable(!Game.Lives.IsFull && Game.Gems.CanAfford(Game.Config.Economy.RefillLivesGemCost));
            _ad.SetText(loc.Get("life_ad"));
            _ad.SetInteractable(!Game.Lives.IsFull && Game.Ads.CanShowRewarded);
            _gems.SetTarget(Game.Gems.Balance);
        }

        protected override void Update()
        {
            base.Update();
            if (!IsVisible) return;
            _tick += Time.unscaledDeltaTime;
            if (_tick < 0.25f) return;
            _tick = 0f;
            Refresh();
        }

        private void OnRefill()
        {
            if (Game.RefillLivesWithGems())
            {
                StartCoroutine(Tween.Punch(_heart, 0.3f, 0.4f));
                Refresh();
            }
        }

        private void OnAd()
        {
            _ad.SetInteractable(false);
            Game.WatchAdForLife(ok =>
            {
                if (ok) StartCoroutine(Tween.Punch(_heart, 0.3f, 0.4f));
                Refresh();
            });
        }

        public override bool OnBack()
        {
            UI.ClosePopup(this);
            return true;
        }
    }
}
