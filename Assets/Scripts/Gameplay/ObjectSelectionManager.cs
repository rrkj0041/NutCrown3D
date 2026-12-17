using UnityEngine;
using UnityEngine.EventSystems;

namespace NutCrown.Gameplay
{
    /// <summary>
    /// Touch + mouse input for the board: tap to select / move, or press on a bolt and
    /// drag the lifted nuts onto another bolt. Ignores touches that start over UI.
    /// Works with the classic Input Manager (mouse events are simulated from touches too).
    /// </summary>
    public sealed class ObjectSelectionManager : MonoBehaviour
    {
        private PuzzleManager _puzzle;
        private float _dragThreshold = 18f;
        private bool _pressing;
        private bool _dragging;
        private Vector2 _pressPos;
        private int _pressBolt = -1;
        private int _pointerId = -1;

        public bool Enabled { get; set; } = true;

        public void Initialize(PuzzleManager puzzle, float dragThresholdPixels)
        {
            _puzzle = puzzle;
            // Scale the threshold with screen density so it feels the same on all phones.
            float dpi = Screen.dpi > 0 ? Screen.dpi : 160f;
            _dragThreshold = Mathf.Max(dragThresholdPixels, dpi * 0.08f);
        }

        private void Update()
        {
            if (_puzzle == null) return;
            if (!Enabled)
            {
                Cancel();
                return;
            }

            if (Input.touchSupported && Input.touchCount > 0) HandleTouch();
            else HandleMouse();
        }

        private void HandleTouch()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (!_pressing && t.phase == TouchPhase.Began)
                {
                    if (IsOverUI(t.fingerId)) continue;
                    PressDown(t.position, t.fingerId);
                }
                else if (_pressing && t.fingerId == _pointerId)
                {
                    if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary) PressMove(t.position);
                    else if (t.phase == TouchPhase.Ended) PressUp(t.position);
                    else if (t.phase == TouchPhase.Canceled) Cancel();
                }
            }
        }

        private void HandleMouse()
        {
            Vector2 pos = Input.mousePosition;
            if (Input.GetMouseButtonDown(0) && !IsOverUI(-1)) PressDown(pos, -1);
            else if (_pressing && Input.GetMouseButton(0)) PressMove(pos);
            else if (_pressing && Input.GetMouseButtonUp(0)) PressUp(pos);
        }

        private static bool IsOverUI(int pointerId)
        {
            EventSystem es = EventSystem.current;
            if (es == null) return false;
            return pointerId >= 0 ? es.IsPointerOverGameObject(pointerId) : es.IsPointerOverGameObject();
        }

        private void PressDown(Vector2 pos, int pointerId)
        {
            _pressing = true;
            _dragging = false;
            _pressPos = pos;
            _pointerId = pointerId;
            _pressBolt = _puzzle.PickBolt(pos);
        }

        private void PressMove(Vector2 pos)
        {
            if (!_dragging && _pressBolt >= 0 && (pos - _pressPos).magnitude > _dragThreshold && _puzzle.CanAcceptInput)
            {
                _dragging = true;
                _puzzle.BeginDrag(_pressBolt);
                if (!_puzzle.IsDragging) _dragging = false;
            }
            if (_dragging) _puzzle.UpdateDrag(pos);
        }

        private void PressUp(Vector2 pos)
        {
            if (_dragging)
            {
                _puzzle.EndDrag(_puzzle.PickBolt(pos, 1.35f));
            }
            else
            {
                int bolt = _puzzle.PickBolt(pos);
                if (bolt >= 0 && bolt == _pressBolt) _puzzle.OnBoltTapped(bolt);
            }
            _pressing = false;
            _dragging = false;
            _pressBolt = -1;
            _pointerId = -1;
        }

        private void Cancel()
        {
            if (_dragging) _puzzle.EndDrag(-1);
            _pressing = false;
            _dragging = false;
            _pressBolt = -1;
            _pointerId = -1;
        }

        private void OnDisable() => Cancel();
    }
}
