using NutCrown.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NutCrown.UI
{
    /// <summary>"No moves left" screen: Retry, Use Hint (rewinds to a solvable position) or Menu.</summary>
    public sealed class FailedUI : UIScreen
    {
        private TextMeshProUGUI _heading;
        private TextMeshProUGUI _body;
        private UIButton _retry;
        private UIButton _hint;
        private UIButton _menu;

        public override bool IsPopup => true;

        protected override void Build()
        {
            Image dim = UIFactory.Image(Root, "Dim", null, UITheme.Dim);
            UIFactory.Stretch(dim.rectTransform, -200f, -200f, -200f, -200f);
            dim.raycastTarget = true;

            RectTransform panel = UIFactory.Panel(Root, new Vector2(880f, 980f), UITheme.PanelTop, UITheme.PanelBottom);
            UIFactory.Place(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 980f));
            PopTarget = panel;

            _heading = UIFactory.Heading(panel, "NO MOVES LEFT", UITheme.FontTitle, new Color(1f, 0.55f, 0.6f));
            UIFactory.Place(_heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(800f, 120f));
            _body = UIFactory.Text(panel, "", UITheme.FontBody, Color.white, TextAlignmentOptions.Center, false);
            UIFactory.Place(_body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -270f), new Vector2(760f, 170f));

            _retry = UIFactory.Button(panel, "RETRY", UITheme.Green, new Vector2(640f, 150f), () => Game.RetryFromFailed(), "restart");
            UIFactory.Place(_retry.Rect, new Vector2(0.5f, 0f), new Vector2(0f, 470f), new Vector2(640f, 150f));
            _hint = UIFactory.Button(panel, "USE HINT", UITheme.Orange, new Vector2(640f, 150f), () => Game.HintFromFailed(), "hint");
            UIFactory.Place(_hint.Rect, new Vector2(0.5f, 0f), new Vector2(0f, 295f), new Vector2(640f, 150f));
            _menu = UIFactory.Button(panel, "MENU", UITheme.Blue, new Vector2(640f, 150f), () => Game.OpenMainMenu(), "home");
            UIFactory.Place(_menu.Rect, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(640f, 150f));
        }

        protected override void OnShow()
        {
            _heading.text = Game.Loc.Get("no_moves");
            _body.text = Game.Loc.Get("no_moves_body");
            _retry.SetText(Game.Loc.Get("retry"));
            string cost = Game.Hints.IsFree ? Game.Loc.Get("free") : Game.Hints.Cost.ToString();
            _hint.SetText($"{Game.Loc.Get("use_hint")} ({cost})");
            _menu.SetText(Game.Loc.Get("menu"));
        }

        public override bool OnBack()
        {
            Game.RetryFromFailed();
            return true;
        }
    }
}
