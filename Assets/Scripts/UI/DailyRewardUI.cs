using System.Collections.Generic;
using NutCrown.Audio;
using NutCrown.Economy;
using NutCrown.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NutCrown.UI
{
    /// <summary>7-day login reward calendar with a single claim per calendar day.</summary>
    public sealed class DailyRewardUI : UIScreen
    {
        private readonly List<(Image bg, TextMeshProUGUI day, TextMeshProUGUI amount, Image check)> _tiles =
            new List<(Image, TextMeshProUGUI, TextMeshProUGUI, Image)>();
        private TextMeshProUGUI _title;
        private UIButton _claim;
        private TextMeshProUGUI _claimed;
        private CoinCounter _balance;

        public override bool IsPopup => true;

        protected override void Build()
        {
            Image dim = UIFactory.Image(Root, "Dim", null, UITheme.Dim);
            UIFactory.Stretch(dim.rectTransform, -200f, -200f, -200f, -200f);
            dim.raycastTarget = true;

            _balance = UIFactory.CoinPill(Root, new Vector2(0f, 1f), new Vector2(40f, -40f));

            RectTransform panel = UIFactory.Panel(Root, new Vector2(940f, 1180f), UITheme.PanelTop, UITheme.PanelBottom);
            UIFactory.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(940f, 1180f));
            PopTarget = panel;

            Image gift = UIFactory.Image(panel, "Gift", TextureFactory.Icon("gift"), UITheme.Yellow);
            UIFactory.Place(gift.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 10f), new Vector2(170f, 170f));
            _title = UIFactory.Heading(panel, "Daily Reward", UITheme.FontTitle, UITheme.Heading);
            UIFactory.Place(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(800f, 110f));

            UIButton close = UIFactory.RoundButton(panel, "close", UITheme.Red, 110f, () => UI.ClosePopup(this));
            UIFactory.Place(close.Rect, new Vector2(1f, 1f), new Vector2(10f, 10f), new Vector2(110f, 110f), new Vector2(0.5f, 0.5f));

            int days = Game.Config.Economy.DailyRewards.Length;
            for (int i = 0; i < days; i++)
            {
                int row = i < 4 ? 0 : 1;
                int inRow = row == 0 ? 4 : days - 4;
                int col = row == 0 ? i : i - 4;
                float w = 190f, h = 230f, gap = 20f;
                float x = (col - (inRow - 1) * 0.5f) * (w + gap);
                float y = -330f - row * (h + gap);
                bool big = i == days - 1;
                Image bg = UIFactory.Image(panel, "Day" + (i + 1), TextureFactory.RoundedRect, Color.white, true);
                UIFactory.Place(bg.rectTransform, new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(big ? w * 1.3f : w, h), new Vector2(0.5f, 1f));
                TextMeshProUGUI day = UIFactory.Text(bg.rectTransform, "Day " + (i + 1), 32f, UITheme.Outline);
                UIFactory.Place(day.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(w, 46f));
                Image coin = UIFactory.Image(bg.rectTransform, "Coin", TextureFactory.CoinSprite, Color.white);
                UIFactory.Place(coin.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(90f, 90f));
                TextMeshProUGUI amount = UIFactory.Text(bg.rectTransform, Game.Config.Economy.DailyRewards[i].ToString(), 40f, UITheme.Outline);
                UIFactory.Place(amount.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(w, 50f));
                Image check = UIFactory.Image(bg.rectTransform, "Check", TextureFactory.Icon("check"), UITheme.Green);
                UIFactory.Place(check.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 120f));
                _tiles.Add((bg, day, amount, check));
            }

            _claim = UIFactory.Button(panel, "CLAIM", UITheme.Green, new Vector2(600f, 160f), OnClaim, "gift", UITheme.FontTitle);
            UIFactory.Place(_claim.Rect, new Vector2(0.5f, 0f), new Vector2(0f, 130f), new Vector2(600f, 160f));
            _claimed = UIFactory.Text(panel, "", UITheme.FontBody, Color.white);
            UIFactory.Place(_claimed.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 130f), new Vector2(800f, 100f));
        }

        protected override void OnShow()
        {
            _balance.SetImmediate(Game.Currency.Balance);
            Refresh();
        }

        private void Refresh()
        {
            var loc = Game.Loc;
            _title.text = loc.Get("daily_reward");
            _claim.SetText(loc.Get("claim"));
            _claimed.text = loc.Get("claimed");
            bool canClaim = Game.Daily.CanClaim;
            int next = Game.Daily.NextStreakDay;           // the day that would be claimed now
            int claimedThrough = canClaim ? next - 1 : next; // days already collected in this streak
            for (int i = 0; i < _tiles.Count; i++)
            {
                int dayNum = i + 1;
                var t = _tiles[i];
                t.day.text = $"{loc.Get("day")} {dayNum}";
                bool done = dayNum <= claimedThrough;
                bool today = canClaim && dayNum == next;
                t.check.gameObject.SetActive(done);
                t.bg.color = today ? UITheme.Yellow : done ? new Color(0.75f, 0.95f, 0.75f) : new Color(0.92f, 0.92f, 1f);
                t.bg.rectTransform.localScale = today ? Vector3.one * 1.06f : Vector3.one;
            }
            _claim.gameObject.SetActive(canClaim);
            _claimed.gameObject.SetActive(!canClaim);
        }

        private void OnClaim()
        {
            int tileIndex = Game.Daily.NextStreakDay - 1;
            DailyClaimResult result = Game.Daily.Claim(out int amount);
            if (result != DailyClaimResult.Ok)
            {
                UI.Toast(Game.Loc.Get("claimed"));
                Refresh();
                return;
            }
            Game.SaveSoon();
            Game.Audio.Play(Sfx.Star);
            RectTransform from = tileIndex >= 0 && tileIndex < _tiles.Count ? _tiles[tileIndex].bg.rectTransform : _claim.Rect;
            UI.FlyCoins(RectTransformUtility.WorldToScreenPoint(null, from.position), _balance, 8, () => Game.Audio.Play(Sfx.Coin), null);
            _balance.SetTarget(Game.Currency.Balance);
            Refresh();
            if (Game.Daily.LastClaimGems > 0) UI.Toast($"+{Game.Daily.LastClaimGems} {Game.Loc.Get("gems")}!", 2.2f);
            Game.CheckAchievements();
            Game.RefreshMenus();
        }
    }
}
