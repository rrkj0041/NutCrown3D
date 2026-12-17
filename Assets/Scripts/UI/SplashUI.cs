using NutCrown.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NutCrown.UI
{
    /// <summary>Logo, title and an animated loading bar while levels and audio are prepared.</summary>
    public sealed class SplashUI : UIScreen
    {
        private RectTransform _logo;
        private RectTransform _fill;
        private TextMeshProUGUI _status;
        private float _progress;
        private float _shown;
        private float _time;

        protected override void Build()
        {
            UIFactory.Background(Root, UITheme.BgTop, UITheme.BgBottom);

            Image glow = UIFactory.Image(Root, "Glow", TextureFactory.Glow, new Color(1f, 0.75f, 0.35f, 0.45f));
            UIFactory.Place(glow.rectTransform, new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(900f, 900f));

            Image logo = UIFactory.Image(Root, "Logo", TextureFactory.CrownLogo, Color.white);
            _logo = logo.rectTransform;
            UIFactory.Place(_logo, new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(480f, 480f));

            TextMeshProUGUI title = UIFactory.Heading(Root, "NUT CROWN", UITheme.FontHuge, UITheme.Heading);
            UIFactory.Place(title.rectTransform, new Vector2(0.5f, 0.45f), Vector2.zero, new Vector2(980f, 150f));
            TextMeshProUGUI sub = UIFactory.Heading(Root, "3D", UITheme.FontTitle, Color.white);
            UIFactory.Place(sub.rectTransform, new Vector2(0.5f, 0.45f), new Vector2(0f, -120f), new Vector2(400f, 110f));

            RectTransform track = UIFactory.Image(Root, "Track", TextureFactory.RoundedRect, UITheme.PanelDark, true).rectTransform;
            UIFactory.Place(track, new Vector2(0.5f, 0.2f), Vector2.zero, new Vector2(700f, 56f));
            Image fill = UIFactory.Image(track, "Fill", TextureFactory.RoundedRect, Color.white, true);
            fill.gameObject.AddComponent<UIGradient>().Set(UITheme.Yellow, UITheme.Orange);
            _fill = fill.rectTransform;
            _fill.anchorMin = new Vector2(0f, 0f);
            _fill.anchorMax = new Vector2(0f, 1f);
            _fill.pivot = new Vector2(0f, 0.5f);
            _fill.offsetMin = new Vector2(6f, 6f);
            _fill.offsetMax = new Vector2(6f, -6f);

            _status = UIFactory.Text(Root, "Loading...", UITheme.FontSmall, UITheme.TextSoft);
            UIFactory.Place(_status.rectTransform, new Vector2(0.5f, 0.2f), new Vector2(0f, -70f), new Vector2(800f, 60f));
        }

        public void SetProgress(float value, string status = null)
        {
            _progress = Mathf.Clamp01(value);
            if (status != null) _status.text = status;
        }

        public bool AnimationCaughtUp => _shown >= _progress - 0.01f;

        protected override void OnShow()
        {
            _status.text = Game.Loc.Get("loading");
        }

        protected override void Update()
        {
            base.Update();
            _time += Time.unscaledDeltaTime;
            if (_logo != null)
            {
                float pop = Mathf.Min(1f, _time * 2.2f);
                _logo.localScale = Vector3.one * Ease.OutBack(pop) * (1f + 0.03f * Mathf.Sin(_time * 3f));
                _logo.anchoredPosition = new Vector2(0f, Mathf.Sin(_time * 2f) * 12f);
            }
            _shown = Mathf.MoveTowards(_shown, _progress, Time.unscaledDeltaTime * 1.4f);
            if (_fill != null)
            {
                float width = ((RectTransform)_fill.parent).rect.width - 12f;
                _fill.sizeDelta = new Vector2(Mathf.Max(40f, width * _shown), _fill.sizeDelta.y);
            }
        }
    }
}
