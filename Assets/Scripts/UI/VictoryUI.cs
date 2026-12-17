using System.Collections;
using NutCrown.Audio;
using NutCrown.Core;
using NutCrown.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NutCrown.UI
{
    /// <summary>
    /// Premium victory screen: dark navy/purple overlay, big yellow "LEVEL CLEARED!",
    /// stars popping in on a ribbon, the 3D golden crown floating above colorful nuts
    /// (the showcase rig, visible through the middle), sparkles, animated coin reward
    /// flying into the balance, optional x2 coins (rewarded ad) and Continue.
    /// </summary>
    public sealed class VictoryUI : UIScreen
    {
        private TextMeshProUGUI _heading;
        private Image[] _stars;
        private RectTransform _starRow;
        private TextMeshProUGUI _coinsEarned;
        private TextMeshProUGUI _details;
        private RectTransform _gemRow;
        private TextMeshProUGUI _gemsEarned;
        private TextMeshProUGUI _chestLine;
        private Image _chest;
        private CoinCounter _balance;
        private UIButton _continue;
        private UIButton _double;
        private RectTransform _card;
        private RectTransform _sparkleRoot;
        private Coroutine _sequence;
        private LevelResult _result;

        public override bool IsPopup => true;

        protected override void Build()
        {
            // Translucent gradient so the 3D crown shows through in the middle.
            Image dim = UIFactory.Image(Root, "Dim", null, Color.white);
            UIFactory.Stretch(dim.rectTransform, -200f, -200f, -200f, -200f);
            dim.gameObject.AddComponent<UIGradient>().Set(new Color(0.18f, 0.06f, 0.36f, 0.82f), new Color(0.03f, 0.03f, 0.14f, 0.9f));
            dim.raycastTarget = true;
            Image window = UIFactory.Image(Root, "Window", TextureFactory.Glow, new Color(0.9f, 0.55f, 1f, 0.35f));
            UIFactory.Place(window.rectTransform, new Vector2(0.5f, 0.56f), Vector2.zero, new Vector2(1100f, 1000f));

            _balance = UIFactory.CoinPill(Root, new Vector2(1f, 1f), new Vector2(-40f, -40f));

            // Ribbon with stars
            _starRow = UIFactory.Rect("StarRow", Root);
            UIFactory.Place(_starRow, new Vector2(0.5f, 1f), new Vector2(0f, -230f), new Vector2(800f, 220f));
            Image ribbon = UIFactory.Image(_starRow, "Ribbon", TextureFactory.RoundedRect, Color.white, true);
            ribbon.gameObject.AddComponent<UIGradient>().Set(UITheme.Lighten(UITheme.Ribbon, 0.2f), UITheme.Darken(UITheme.Ribbon, 0.75f));
            UIFactory.Place(ribbon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(760f, 110f));
            _stars = UIFactory.Stars(_starRow, 170f, 20f, 40f);

            _heading = UIFactory.Heading(Root, "LEVEL CLEARED!", UITheme.FontHuge, UITheme.Heading);
            UIFactory.Place(_heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -430f), new Vector2(1020f, 150f));

            _sparkleRoot = UIFactory.Rect("Sparkles", Root);
            UIFactory.Stretch(_sparkleRoot);

            // Reward card at the bottom
            _card = UIFactory.Panel(Root, new Vector2(900f, 760f), UITheme.PanelTop, UITheme.PanelBottom, "Card");
            UIFactory.Place(_card, new Vector2(0.5f, 0f), new Vector2(0f, 450f), new Vector2(900f, 760f));
            PopTarget = _card;

            Image coin = UIFactory.Image(_card, "Coin", TextureFactory.CoinSprite, Color.white);
            UIFactory.Place(coin.rectTransform, new Vector2(0.5f, 1f), new Vector2(-150f, -110f), new Vector2(130f, 130f));
            _coinsEarned = UIFactory.Heading(_card, "+0", UITheme.FontHuge, Color.white);
            _coinsEarned.alignment = TextAlignmentOptions.Left;
            UIFactory.Place(_coinsEarned.rectTransform, new Vector2(0.5f, 1f), new Vector2(150f, -110f), new Vector2(420f, 140f));

            _details = UIFactory.Text(_card, "", UITheme.FontSmall, Color.white);
            UIFactory.Place(_details.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -215f), new Vector2(820f, 60f));

            // Gems earned (3-star gem, treasure chest, daily challenge) and the chest line.
            _gemRow = UIFactory.Rect("GemRow", _card);
            UIFactory.Place(_gemRow, new Vector2(0.5f, 1f), new Vector2(0f, -290f), new Vector2(400f, 80f));
            Image gem = UIFactory.Image(_gemRow, "Gem", TextureFactory.GemSprite, Color.white);
            UIFactory.Place(gem.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-70f, 0f), new Vector2(80f, 80f));
            _gemsEarned = UIFactory.Heading(_gemRow, "+0", UITheme.FontLarge, Color.white);
            _gemsEarned.alignment = TextAlignmentOptions.Left;
            UIFactory.Place(_gemsEarned.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(80f, 0f), new Vector2(220f, 80f));

            _chest = UIFactory.Image(_card, "Chest", TextureFactory.ChestSprite, Color.white);
            UIFactory.Place(_chest.rectTransform, new Vector2(0.5f, 1f), new Vector2(-300f, -365f), new Vector2(90f, 90f));
            _chestLine = UIFactory.Text(_card, "", UITheme.FontSmall, UITheme.Yellow);
            UIFactory.Place(_chestLine.rectTransform, new Vector2(0.5f, 1f), new Vector2(40f, -365f), new Vector2(620f, 60f));

            _continue = UIFactory.Button(_card, "CONTINUE", UITheme.Green, new Vector2(620f, 160f), OnContinue, null, UITheme.FontTitle);
            UIFactory.Place(_continue.Rect, new Vector2(0.5f, 0f), new Vector2(0f, 250f), new Vector2(620f, 160f));

            _double = UIFactory.Button(_card, "x2 COINS", UITheme.Purple, new Vector2(420f, 120f), OnDouble, "video", UITheme.FontBody);
            UIFactory.Place(_double.Rect, new Vector2(0.5f, 0f), new Vector2(-110f, 95f), new Vector2(420f, 120f));
            UIButton home = UIFactory.RoundButton(_card, "home", UITheme.Blue, 120f, () => Game.OpenMainMenu());
            UIFactory.Place(home.Rect, new Vector2(0.5f, 0f), new Vector2(210f, 95f), new Vector2(120f, 120f));
        }

        public void Present(LevelResult result)
        {
            _result = result;
            UI.OpenPopup(this);
        }

        protected override void OnShow()
        {
            _heading.text = Game.Loc.Get("level_cleared");
            _continue.SetText(Game.Loc.Get("continue"));
            _double.SetText(Game.Loc.Get("double_coins"));
            _balance.SetImmediate(Game.Currency.Balance - _result.TotalCoins);
            _coinsEarned.text = "+0";
            string bonus = _result.Reward.StarBonusCoins > 0 ? $"  (+{_result.Reward.StarBonusCoins} 3-star bonus)" : "";
            _details.text = $"{Game.Loc.Get("moves")} {_result.Moves}{bonus}";
            int gems = _result.TotalGems;
            _gemRow.gameObject.SetActive(gems > 0);
            _gemsEarned.text = "+" + gems;
            bool chest = _result.Reward.ChestOpened;
            _chest.gameObject.SetActive(chest);
            _chestLine.gameObject.SetActive(chest);
            if (chest)
            {
                string gemPart = _result.Reward.ChestGems > 0 ? $" + {_result.Reward.ChestGems} {Game.Loc.Get("gems")}" : "";
                _chestLine.text = $"{Game.Loc.Get("chest_opened")}  +{_result.Reward.ChestCoins}{gemPart}";
            }
            for (int i = 0; i < 3; i++)
            {
                _stars[i].sprite = TextureFactory.StarEmptySprite;
                _stars[i].rectTransform.localScale = Vector3.one;
            }
            _double.gameObject.SetActive(_result.CanDouble && Game.Ads.CanShowRewarded);
            _continue.SetInteractable(false);
            if (_sequence != null) StopCoroutine(_sequence);
            _sequence = StartCoroutine(Sequence());
        }

        private IEnumerator Sequence()
        {
            _heading.rectTransform.localScale = Vector3.zero;
            yield return Tween.Scale(_heading.rectTransform, Vector3.zero, Vector3.one, 0.45f, Ease.OutBack);

            for (int i = 0; i < 3; i++)
            {
                if (i < _result.Stars)
                {
                    Image s = _stars[i];
                    s.sprite = TextureFactory.StarSprite;
                    Vector3 target = i == 1 ? Vector3.one * 1f : Vector3.one;
                    StartCoroutine(Tween.Scale(s.rectTransform, Vector3.one * 2.2f, target, 0.35f, Ease.OutBack));
                    Game.Audio.Play(Sfx.Star, 1f, 1f + i * 0.12f);
                    SpawnSparkles(s.rectTransform, 8);
                }
                yield return new WaitForSecondsRealtime(0.28f);
            }

            int total = _result.TotalCoins;
            if (total > 0)
            {
                yield return Tween.Run(0.6f, Ease.OutCubic, k => _coinsEarned.text = "+" + Mathf.RoundToInt(total * k));
                Vector2 from = RectTransformUtility.WorldToScreenPoint(null, _coinsEarned.rectTransform.position);
                bool done = false;
                UI.FlyCoins(from, _balance, Mathf.Clamp(total / 5, 4, 10), () => Game.Audio.Play(Sfx.Coin), () => done = true);
                _balance.SetTarget(Game.Currency.Balance);
                while (!done) yield return null;
            }
            else
            {
                _coinsEarned.text = _result.IsDailyChallenge ? "+0" : "+0";
            }
            if (_result.TotalGems > 0) StartCoroutine(Tween.Punch(_gemRow, 0.25f, 0.4f));
            if (_result.Reward.ChestOpened) StartCoroutine(Tween.Punch(_chest.rectTransform, 0.35f, 0.5f));
            _continue.SetInteractable(true);
            StartCoroutine(Tween.Punch(_continue.Rect, 0.12f, 0.3f));
            _sequence = null;
        }

        private void SpawnSparkles(RectTransform around, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Image sp = UIFactory.Image(_sparkleRoot, "Sparkle", TextureFactory.ToSprite(TextureFactory.Sparkle), new Color(1f, 0.95f, 0.6f));
                sp.rectTransform.position = around.position;
                sp.rectTransform.sizeDelta = Vector2.one * Random.Range(40f, 80f);
                Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(120f, 260f);
                Vector2 start = sp.rectTransform.anchoredPosition;
                StartCoroutine(Tween.Run(0.6f, Ease.OutCubic, k =>
                {
                    if (sp == null) return;
                    sp.rectTransform.anchoredPosition = start + dir * k;
                    sp.color = new Color(1f, 0.95f, 0.6f, 1f - k);
                    sp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, k * 180f);
                }, () => { if (sp != null) Destroy(sp.gameObject); }));
            }
        }

        private void OnContinue()
        {
            if (_sequence != null) return;
            Game.ContinueAfterVictory();
        }

        private void OnDouble()
        {
            _double.SetInteractable(false);
            Game.WatchAdForDouble(granted =>
            {
                _double.gameObject.SetActive(false);
                if (!granted) return;
                int amount = _result.Level.CoinReward;
                _coinsEarned.text = "+" + (_result.TotalCoins + amount);
                Vector2 from = RectTransformUtility.WorldToScreenPoint(null, _coinsEarned.rectTransform.position);
                UI.FlyCoins(from, _balance, 6, () => Game.Audio.Play(Sfx.Coin), null);
                _balance.SetTarget(Game.Currency.Balance);
            });
        }

        public override bool OnBack()
        {
            if (_sequence == null) Game.ContinueAfterVictory();
            return true;
        }
    }
}
