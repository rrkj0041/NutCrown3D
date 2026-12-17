using NutCrown.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NutCrown.UI
{
    /// <summary>Scrollable text panel for the privacy policy and terms (or any info).</summary>
    public sealed class InfoPanelUI : UIScreen
    {
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _body;
        private RectTransform _content;
        private ScrollRect _scroll;

        public override bool IsPopup => true;

        protected override void Build()
        {
            Image dim = UIFactory.Image(Root, "Dim", null, UITheme.Dim);
            UIFactory.Stretch(dim.rectTransform, -200f, -200f, -200f, -200f);
            dim.raycastTarget = true;

            RectTransform panel = UIFactory.Panel(Root, new Vector2(940f, 1500f), UITheme.PanelTop, UITheme.PanelBottom);
            UIFactory.Place(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940f, 1500f));
            PopTarget = panel;

            _title = UIFactory.Heading(panel, "", UITheme.FontLarge, UITheme.Heading);
            UIFactory.Place(_title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(760f, 100f));
            UIButton close = UIFactory.RoundButton(panel, "close", UITheme.Red, 110f, () => UI.ClosePopup(this));
            UIFactory.Place(close.Rect, new Vector2(1f, 1f), new Vector2(10f, 10f), new Vector2(110f, 110f), new Vector2(0.5f, 0.5f));

            RectTransform viewport = UIFactory.Rect("Viewport", panel);
            UIFactory.Stretch(viewport, 50f, 50f, 170f, 60f);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.15f);

            _content = UIFactory.Rect("Content", viewport);
            _content.anchorMin = new Vector2(0f, 1f);
            _content.anchorMax = new Vector2(1f, 1f);
            _content.pivot = new Vector2(0.5f, 1f);
            _content.sizeDelta = new Vector2(0f, 2000f);

            _body = UIFactory.Text(_content, "", 34f, Color.white, TextAlignmentOptions.TopLeft, false);
            _body.enableAutoSizing = false;
            _body.fontSize = 34f;
            UIFactory.Stretch(_body.rectTransform, 24f, 24f, 20f, 20f);

            _scroll = viewport.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = viewport;
            _scroll.content = _content;
            _scroll.horizontal = false;
        }

        public void Present(string title, string body)
        {
            _title.text = title;
            _body.text = body;
            UI.OpenPopup(this);
        }

        protected override void OnShow()
        {
            _body.ForceMeshUpdate();
            float h = Mathf.Max(400f, _body.preferredHeight + 60f);
            _content.sizeDelta = new Vector2(0f, h);
            _scroll.verticalNormalizedPosition = 1f;
        }
    }
}
