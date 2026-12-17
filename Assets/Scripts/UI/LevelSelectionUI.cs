using System.Collections.Generic;
using NutCrown.Progression;
using NutCrown.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NutCrown.UI
{
    /// <summary>Scrollable grid of levels with locks, 3-star ratings and a current-level marker.</summary>
    public sealed class LevelSelectionUI : UIScreen
    {
        private sealed class Cell
        {
            public int Level;
            public UIButton Button;
            public TextMeshProUGUI Number;
            public Image Lock;
            public Image[] Stars;
            public Image Glow;
        }

        private readonly List<Cell> _cells = new List<Cell>();
        private RectTransform _content;
        private ScrollRect _scroll;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _starTotal;
        private float _time;

        private const int Columns = 4;
        private const float CellW = 210f;
        private const float CellH = 230f;
        private const float Gap = 30f;

        protected override void Build()
        {
            UIFactory.Background(Root, UITheme.BgTop, UITheme.BgBottom);

            UIButton back = UIFactory.RoundButton(Root, "back", UITheme.Blue, 120f, () => Game.OpenMainMenu());
            UIFactory.Place(back.Rect, new Vector2(0f, 1f), new Vector2(40f, -40f), new Vector2(120f, 120f), new Vector2(0f, 1f));

            _title = UIFactory.Heading(Root, "Select Level", UITheme.FontTitle, UITheme.Heading);
            UIFactory.Place(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(640f, 110f));

            RectTransform starPill = UIFactory.Image(Root, "StarPill", TextureFactory.RoundedRect, UITheme.PanelDark, true).rectTransform;
            UIFactory.Place(starPill, new Vector2(1f, 1f), new Vector2(-40f, -52f), new Vector2(250f, 96f), new Vector2(1f, 1f));
            Image starIcon = UIFactory.Image(starPill, "Star", TextureFactory.StarSprite, Color.white);
            UIFactory.Place(starIcon.rectTransform, new Vector2(0f, 0.5f), new Vector2(46f, 0f), new Vector2(80f, 80f));
            _starTotal = UIFactory.Text(starPill, "0", UITheme.FontSmall, Color.white, TextAlignmentOptions.Right);
            UIFactory.Stretch(_starTotal.rectTransform, 90f, 24f, 6f, 6f);

            // Scroll view
            RectTransform viewport = UIFactory.Rect("Viewport", Root);
            UIFactory.Stretch(viewport, 20f, 20f, 220f, 40f);
            viewport.gameObject.AddComponent<RectMask2D>();
            Image hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);

            _content = UIFactory.Rect("Content", viewport);
            _content.anchorMin = new Vector2(0.5f, 1f);
            _content.anchorMax = new Vector2(0.5f, 1f);
            _content.pivot = new Vector2(0.5f, 1f);

            _scroll = Root.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = viewport;
            _scroll.content = _content;
            _scroll.horizontal = false;
            _scroll.vertical = true;
            _scroll.movementType = ScrollRect.MovementType.Elastic;
            _scroll.scrollSensitivity = 40f;
            _scroll.decelerationRate = 0.12f;
        }

        private void EnsureCells()
        {
            int count = Game.Levels.LevelCount;
            if (_cells.Count == count) return;
            foreach (Cell c in _cells)
            {
                Destroy(c.Button.gameObject);
                Destroy(c.Glow.gameObject);
            }
            _cells.Clear();

            int rows = Mathf.CeilToInt(count / (float)Columns);
            float width = Columns * CellW + (Columns - 1) * Gap;
            _content.sizeDelta = new Vector2(width, rows * (CellH + Gap) + Gap);

            for (int i = 0; i < count; i++)
            {
                int level = i + 1;
                int row = i / Columns;
                int col = i % Columns;
                // Glow sits behind the cell (sibling before the button) for the current level.
                Image glow = UIFactory.Image(_content, "Glow" + level, TextureFactory.Glow, new Color(1f, 0.9f, 0.4f, 0.9f));
                glow.rectTransform.anchorMin = glow.rectTransform.anchorMax = new Vector2(0f, 1f);
                glow.rectTransform.sizeDelta = new Vector2(CellW * 1.7f, CellH * 1.7f);
                glow.rectTransform.anchoredPosition = new Vector2(col * (CellW + Gap) + CellW * 0.5f, -Gap - row * (CellH + Gap) - CellH * 0.5f);

                UIButton b = UIFactory.Button(_content, "", TierColor(Game.Levels.Catalog.GetBand(level).Tier), new Vector2(CellW, CellH), () => OnCellClicked(level));
                b.Rect.anchorMin = b.Rect.anchorMax = new Vector2(0f, 1f);
                b.Rect.pivot = new Vector2(0f, 1f);
                b.Rect.anchoredPosition = new Vector2(col * (CellW + Gap), -Gap - row * (CellH + Gap));

                var cell = new Cell { Level = level, Button = b };
                cell.Glow = glow;

                cell.Number = UIFactory.Text(b.Rect, level.ToString(), UITheme.FontLarge, Color.white);
                cell.Number.outlineWidth = 0.2f;
                cell.Number.outlineColor = UITheme.Outline;
                UIFactory.Place(cell.Number.rectTransform, new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(CellW - 20f, 100f));

                cell.Lock = UIFactory.Image(b.Rect, "Lock", TextureFactory.Icon("lock"), new Color(1f, 1f, 1f, 0.9f));
                UIFactory.Place(cell.Lock.rectTransform, new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(90f, 90f));

                var starRoot = UIFactory.Rect("Stars", b.Rect);
                UIFactory.Place(starRoot, new Vector2(0.5f, 0.2f), Vector2.zero, new Vector2(CellW, 60f));
                cell.Stars = UIFactory.Stars(starRoot, 46f, 4f, 8f);
                _cells.Add(cell);
            }
        }

        private static Color TierColor(DifficultyTier tier)
        {
            switch (tier)
            {
                case DifficultyTier.Tutorial: return UITheme.Green;
                case DifficultyTier.Easy: return UITheme.Blue;
                case DifficultyTier.Medium: return UITheme.Purple;
                case DifficultyTier.Advanced: return UITheme.Orange;
                default: return UITheme.Pink;
            }
        }

        private void OnCellClicked(int level)
        {
            if (!Game.Progress.IsUnlocked(level))
            {
                UI.Toast(Game.Loc.Format("locked", level - 1));
                return;
            }
            Game.PlayLevel(level);
        }

        protected override void OnShow()
        {
            EnsureCells();
            Relocalize();
            int current = Game.Progress.CurrentLevel;
            foreach (Cell c in _cells)
            {
                bool unlocked = Game.Progress.IsUnlocked(c.Level);
                int stars = Game.Progress.GetStars(c.Level);
                c.Number.gameObject.SetActive(unlocked);
                c.Lock.gameObject.SetActive(!unlocked);
                c.Button.Background.color = unlocked ? Color.white : new Color(0.55f, 0.55f, 0.65f, 1f);
                for (int s = 0; s < 3; s++)
                {
                    c.Stars[s].sprite = s < stars ? TextureFactory.StarSprite : TextureFactory.StarEmptySprite;
                    c.Stars[s].gameObject.SetActive(unlocked);
                }
                c.Glow.gameObject.SetActive(c.Level == current && !Game.Progress.AllLevelsCompleted);
            }
            _starTotal.text = $"{Game.Progress.TotalStars}/{Game.Levels.LevelCount * 3}";

            // Scroll so the current level is visible.
            Canvas.ForceUpdateCanvases();
            int row = (current - 1) / Columns;
            int rows = Mathf.CeilToInt(_cells.Count / (float)Columns);
            _scroll.verticalNormalizedPosition = rows <= 1 ? 1f : Mathf.Clamp01(1f - (row - 1f) / (rows - 1f));
        }

        public override void Relocalize()
        {
            if (_title != null && Game != null) _title.text = Game.Loc.Get("select_level");
        }

        protected override void Update()
        {
            base.Update();
            if (!IsVisible) return;
            _time += Time.unscaledDeltaTime;
            float pulse = 0.85f + 0.15f * Mathf.Sin(_time * 4f);
            foreach (Cell c in _cells)
                if (c.Glow.gameObject.activeSelf) c.Glow.rectTransform.localScale = Vector3.one * pulse;
        }

        public override bool OnBack()
        {
            Game.OpenMainMenu();
            return true;
        }
    }
}
