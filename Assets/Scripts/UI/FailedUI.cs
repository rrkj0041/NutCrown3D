using NutCrown.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NutCrown.UI
{
    /// <summary>
    /// "Game over" popup shown when the level can no longer be solved from the current position
    /// (no useful moves left, or the solver proves there is no way out). Offers Undo, Restart and
    /// a Hint (which rewinds to the last solvable position), plus a Menu button.
    /// </summary>
    public sealed class FailedUI : UIScreen
    {
        private TextMeshProUGUI _heading;
        private TextMeshProUGUI _body;
        private UIButton _undo;
        private UIButton _restart;
        private UIButton _hint;

        public override bool IsPopup => true;

        protected override void Build()
        {
            Image dim = UIFactory.Image(Root, "Dim", null, UITheme.Dim);
            UIFactory.Stretch(dim.rectTransform, -200f, -200f, -200f, -200f);
            dim.raycastTarget = true;

            RectTransform panel = UIFactory.Panel(Root, new Vector2(880f, 1000f), UITheme.PanelTop, UITheme.PanelBottom);
            UIFactory.Place(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 1000f));
            PopTarget = panel;

            _heading = UIFactory.Heading(panel, "GAME OVER", UITheme.FontTitle, new Color(1f, 0.55f, 0.6f));
            UIFactory.Place(_heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(800f, 120f));
            _body = UIFactory.Text(panel, "", UITheme.FontBody, Color.white, TextAlignmentOptions.Center, false);
            UIFactory.Place(_body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -270f), new Vector2(760f, 170f));

            _undo = UIFactory.Button(panel, "UNDO", UITheme.Blue, new Vector2(640f, 150f), () => Game.UndoFromFailed(), "undo");
            UIFactory.Place(_undo.Rect, new Vector2(0.5f, 0f), new Vector2(0f, 480f), new Vector2(640f, 150f));
            _restart = UIFactory.Button(panel, "RESTART", UITheme.Green, new Vector2(640f, 150f), () => Game.RetryFromFailed(), "restart");
            UIFactory.Place(_restart.Rect, new Vector2(0.5f, 0f), new Vector2(0f, 305f), new Vector2(640f, 150f));
            _hint = UIFactory.Button(panel, "USE HINT", UITheme.Orange, new Vector2(640f, 150f), () => Game.HintFromFailed(), "hint");
            UIFactory.Place(_hint.Rect, new Vector2(0.5f, 0f), new Vector2(0f, 130f), new Vector2(640f, 150f));

            UIButton menu = UIFactory.RoundButton(panel, "home", UITheme.Purple, 110f, () => Game.OpenMainMenu());
            UIFactory.Place(menu.Rect, new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(110f, 110f), new Vector2(1f, 1f));
        }

        protected override void OnShow()
        {
            _heading.text = Game.Loc.Get("game_over");
            _body.text = Game.Loc.Get("game_over_body");
            _undo.SetText(Game.Loc.Get("undo").ToUpperInvariant());
            _restart.SetText(Game.Loc.Get("restart").ToUpperInvariant());
            string cost = Game.Hints.IsFree ? Game.Loc.Get("free") : Game.Hints.Cost.ToString();
            _hint.SetText($"{Game.Loc.Get("use_hint")} ({cost})");
        }

        public override bool OnBack()
        {
            Game.UndoFromFailed();
            return true;
        }
    }
}
