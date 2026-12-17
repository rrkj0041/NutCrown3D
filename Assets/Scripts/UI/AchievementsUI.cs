using System.Collections.Generic;
using NutCrown.Economy;
using NutCrown.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NutCrown.UI
{
    /// <summary>List of achievements with progress and their gem rewards.</summary>
    public sealed class AchievementsUI : UIScreen
    {
        private sealed class Row
        {
            public Achievement Data;
            public Image Bg;
            public Image Trophy;
            public TextMeshProUGUI Title;
            public TextMeshProUGUI Progress;
            public Image Check;
        }

        private readonly List<Row> _rows = new List<Row>();
        private TextMeshProUGUI _heading;
        private CoinCounter _gems;

        public override bool IsPopup => true;

        protected override void Build()
        {
            Image dim = UIFactory.Image(Root, "Dim", null, UITheme.Dim);
            UIFactory.Stretch(dim.rectTransform, -200f, -200f, -200f, -200f);
            dim.raycastTarget = true;

            _gems = UIFactory.IconPill(Root, new Vector2(0f, 1f), new Vector2(356f, -40f), TextureFactory.GemSprite, 220f);

            IReadOnlyList<Achievement> all = Game.Achievements.All;
            const float rowH = 108f;
            const float rowGap = 12f;
            float panelH = 230f + all.Count * (rowH + rowGap) + 40f;
            RectTransform panel = UIFactory.Panel(Root, new Vector2(940f, panelH), UITheme.PanelTop, UITheme.PanelBottom);
            UIFactory.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(940f, panelH));
            PopTarget = panel;

            Image cup = UIFactory.Image(panel, "Cup", TextureFactory.Icon("trophy"), UITheme.Yellow);
            UIFactory.Place(cup.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, 10f), new Vector2(150f, 150f));
            _heading = UIFactory.Heading(panel, "ACHIEVEMENTS", UITheme.FontTitle, UITheme.Heading);
            UIFactory.Place(_heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(860f, 100f));

            UIButton close = UIFactory.RoundButton(panel, "close", UITheme.Red, 110f, () => UI.ClosePopup(this));
            UIFactory.Place(close.Rect, new Vector2(1f, 1f), new Vector2(10f, 10f), new Vector2(110f, 110f), new Vector2(0.5f, 0.5f));

            for (int i = 0; i < all.Count; i++)
            {
                float y = -230f - i * (rowH + rowGap);
                var row = new Row { Data = all[i] };
                row.Bg = UIFactory.Image(panel, "Row", TextureFactory.RoundedRect, UITheme.PanelDark, true);
                UIFactory.Place(row.Bg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(860f, rowH), new Vector2(0.5f, 1f));
                RectTransform r = row.Bg.rectTransform;

                row.Trophy = UIFactory.Image(r, "Trophy", TextureFactory.Icon("trophy"), UITheme.Grey);
                UIFactory.Place(row.Trophy.rectTransform, new Vector2(0f, 0.5f), new Vector2(60f, 0f), new Vector2(76f, 76f));
                row.Title = UIFactory.Text(r, "", 36f, Color.white, TextAlignmentOptions.Left);
                UIFactory.Place(row.Title.rectTransform, new Vector2(0f, 0.5f), new Vector2(115f, 0f), new Vector2(470f, 80f), new Vector2(0f, 0.5f));

                row.Progress = UIFactory.Text(r, "", 34f, UITheme.TextSoft, TextAlignmentOptions.Right);
                UIFactory.Place(row.Progress.rectTransform, new Vector2(1f, 0.5f), new Vector2(-190f, 0f), new Vector2(110f, 70f), new Vector2(1f, 0.5f));
                row.Check = UIFactory.Image(r, "Check", TextureFactory.Icon("check"), UITheme.Green);
                UIFactory.Place(row.Check.rectTransform, new Vector2(1f, 0.5f), new Vector2(-230f, 0f), new Vector2(64f, 64f));

                Image gem = UIFactory.Image(r, "Gem", TextureFactory.GemSprite, Color.white);
                UIFactory.Place(gem.rectTransform, new Vector2(1f, 0.5f), new Vector2(-130f, 0f), new Vector2(64f, 64f));
                TextMeshProUGUI reward = UIFactory.Text(r, "+" + all[i].Gems, 38f, Color.white, TextAlignmentOptions.Left);
                UIFactory.Place(reward.rectTransform, new Vector2(1f, 0.5f), new Vector2(-92f, 0f), new Vector2(90f, 70f), new Vector2(0f, 0.5f));
                _rows.Add(row);
            }
        }

        protected override void OnShow()
        {
            _gems.SetImmediate(Game.Gems.Balance);
            Refresh();
        }

        public override void Relocalize()
        {
            if (IsVisible) Refresh();
        }

        private void Refresh()
        {
            _heading.text = $"{Game.Loc.Get("achievements")}  {Game.Achievements.UnlockedCount}/{Game.Achievements.All.Count}";
            foreach (Row row in _rows)
            {
                bool done = Game.Achievements.IsUnlocked(row.Data);
                row.Title.text = Game.AchievementTitle(row.Data);
                row.Progress.text = done ? "" : $"{Game.Achievements.ProgressOf(row.Data)}/{row.Data.Target}";
                row.Check.gameObject.SetActive(done);
                row.Trophy.color = done ? UITheme.Yellow : UITheme.Grey;
                row.Bg.color = done ? new Color(0.22f, 0.42f, 0.28f, 0.95f) : UITheme.PanelDark;
            }
        }

        public override bool OnBack()
        {
            UI.ClosePopup(this);
            return true;
        }
    }
}
