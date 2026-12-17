using NutCrown.Core;
using NutCrown.Gameplay;
using NutCrown.Visuals;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NutCrown.UI
{
    /// <summary>
    /// Interactive tutorial for levels 1-5. A speech bubble explains the rule of the level
    /// and an animated arrow points at the bolt to tap next (driven by the solver), so new
    /// players learn by doing:
    ///  L1 select + move (fully guided)   L2 same-color rule   L3 empty bolts
    ///  L4 undo                           L5 hints and drag-and-drop
    /// </summary>
    public sealed class TutorialOverlay : MonoBehaviour
    {
        private GameManager _game;
        private GameplayUI _hud;
        private RectTransform _bubble;
        private TextMeshProUGUI _text;
        private RectTransform _arrow;
        private int _level;
        private bool _active;
        private bool _guideEveryMove;
        private int _guidedMovesLeft;
        private int _targetBolt = -1;
        private UIButton _pulseButton;
        private float _time;

        public bool IsActive => _active;

        public void Build(GameManager game, UIManager ui, GameplayUI hud)
        {
            _game = game;
            _hud = hud;
            var root = (RectTransform)transform;

            _bubble = UIFactory.Panel(root, new Vector2(900f, 170f), UITheme.PanelTop, UITheme.PanelBottom, "Bubble");
            UIFactory.Place(_bubble, new Vector2(0.5f, 0f), new Vector2(0f, 400f), new Vector2(900f, 170f));
            _text = UIFactory.Text(_bubble, "", UITheme.FontBody, Color.white);
            _text.outlineWidth = 0.15f;
            _text.outlineColor = UITheme.Outline;
            UIFactory.Stretch(_text.rectTransform, 30f, 30f, 16f, 16f);
            foreach (Graphic g in _bubble.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;

            Image arrow = UIFactory.Image(root, "Arrow", TextureFactory.Icon("pointer"), UITheme.Yellow);
            _arrow = arrow.rectTransform;
            _arrow.sizeDelta = new Vector2(130f, 130f);
            Hide();
        }

        public void Begin(int level, bool seenBefore)
        {
            Hide();
            _level = level;
            _active = level >= 1 && level <= 5;
            if (!_active) return;
            _guideEveryMove = level == 1;
            _guidedMovesLeft = level == 1 ? 99 : (seenBefore ? 0 : 1);
            string key;
            switch (level)
            {
                case 1: key = "tut_1"; break;
                case 2: key = "tut_3"; break;
                case 3: key = "tut_4"; break;
                case 4: key = "tut_5"; _pulseButton = _hud.UndoButton; break;
                default: key = "tut_6"; _pulseButton = _hud.HintButton; break;
            }
            ShowMessage(_game.Loc.Get(key));
            if (_guidedMovesLeft > 0) PointAtNextMove(false);
        }

        public void ShowMessage(string message)
        {
            _bubble.gameObject.SetActive(true);
            _text.text = message;
            StartCoroutine(Tween.Scale(_bubble, Vector3.one * 0.8f, Vector3.one, 0.3f, Ease.OutBack));
        }

        /// <summary>Called by the GameManager after every tap outcome.</summary>
        public void OnTap(TapOutcome outcome)
        {
            if (!_active) return;
            if (outcome.Type == TapOutcomeType.Selected && _guidedMovesLeft > 0)
            {
                if (_level == 1) ShowMessage(_game.Loc.Get("tut_2"));
                PointAtNextMove(true);
            }
            else if (outcome.Type == TapOutcomeType.Deselected || outcome.Type == TapOutcomeType.Invalid)
            {
                if (_guidedMovesLeft > 0) PointAtNextMove(false);
            }
        }

        /// <summary>Called after a move animation finishes.</summary>
        public void OnMoveFinished()
        {
            if (!_active) return;
            _guidedMovesLeft--;
            if (_level == 1 && _guidedMovesLeft > 0)
            {
                ShowMessage(_game.Loc.Get("tut_1"));
                PointAtNextMove(false);
            }
            else
            {
                _arrow.gameObject.SetActive(false);
                _targetBolt = -1;
                if (_level == 5) ShowMessage(_game.Loc.Get("tut_drag"));
                if (_level == 2 || _level == 3) ShowMessage(_game.Loc.Get("goal"));
            }
        }

        private void PointAtNextMove(bool destination)
        {
            if (!_game.Hints.TryGetFreeHint(out Move move))
            {
                _arrow.gameObject.SetActive(false);
                return;
            }
            int selected = _game.Puzzle.Session.SelectedBolt;
            if (destination && selected >= 0 && selected != move.From)
            {
                // Player picked another bolt: point to where that group can go, if anywhere.
                _targetBolt = -1;
                for (int b = 0; b < _game.Puzzle.Session.State.BoltCount; b++)
                    if (b != selected && MoveRules.IsValid(_game.Puzzle.Session.State, selected, b)) { _targetBolt = b; break; }
            }
            else
            {
                _targetBolt = destination ? move.To : move.From;
            }
            _arrow.gameObject.SetActive(_targetBolt >= 0);
        }

        public void Hide()
        {
            _active = false;
            _targetBolt = -1;
            if (_bubble != null) _bubble.gameObject.SetActive(false);
            if (_arrow != null) _arrow.gameObject.SetActive(false);
            if (_pulseButton != null) _pulseButton.Rect.localScale = Vector3.one;
            _pulseButton = null;
        }

        private void LateUpdate()
        {
            if (!_active) return;
            _time += Time.unscaledDeltaTime;
            if (_pulseButton != null) _pulseButton.Rect.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(_time * 6f));

            if (_targetBolt < 0 || _game.Puzzle.Session == null || _targetBolt >= _game.Puzzle.Bolts.Count) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 screen = cam.WorldToScreenPoint(_game.Puzzle.BoltTopWorld(_targetBolt));
            if (screen.z < 0f) return;
            var parent = (RectTransform)_arrow.parent;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out Vector2 local))
            {
                float bob = Mathf.Abs(Mathf.Sin(_time * 5f)) * 30f;
                _arrow.anchorMin = _arrow.anchorMax = new Vector2(0.5f, 0.5f);
                _arrow.anchoredPosition = local + new Vector2(0f, 90f + bob);
            }
        }
    }
}
