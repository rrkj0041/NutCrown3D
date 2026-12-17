using UnityEngine;

namespace NutCrown.Gameplay
{
    public enum CameraShot
    {
        Board,
        Showcase
    }

    /// <summary>
    /// Moves the single perspective camera between two shots:
    ///  - Board: frames the whole puzzle for any portrait aspect ratio (16:9 to 21:9 and
    ///    tablets), leaving room for the HUD bars.
    ///  - Showcase: the floating crown display used by the main menu and victory screen.
    /// Transitions are smoothed; re-fits automatically when the screen size changes.
    /// </summary>
    public sealed class CameraDirector : MonoBehaviour
    {
        public float Pitch = 50f;
        public float TopReserved = 0.15f;
        public float BottomReserved = 0.19f;
        public float Margin = 0.45f;

        private Camera _camera;
        private Bounds _bounds;
        private bool _hasBounds;
        private int _lastWidth;
        private int _lastHeight;
        private Vector3 _boardPos;
        private Quaternion _boardRot = Quaternion.identity;
        private Transform _showcaseAnchor;
        private bool _snap = true;

        public CameraShot Shot { get; private set; } = CameraShot.Showcase;

        public void Initialize(Camera cam, Transform showcaseAnchor)
        {
            _camera = cam;
            _showcaseAnchor = showcaseAnchor;
        }

        public void FitBoard(Bounds boardBounds)
        {
            _bounds = boardBounds;
            _hasBounds = true;
            ComputeBoardPose();
        }

        public void SetShot(CameraShot shot, bool instant = false)
        {
            Shot = shot;
            if (instant) _snap = true;
        }

        private void LateUpdate()
        {
            if (_camera == null) return;
            if (Screen.width != _lastWidth || Screen.height != _lastHeight)
            {
                _lastWidth = Screen.width;
                _lastHeight = Screen.height;
                if (_hasBounds) ComputeBoardPose();
            }

            Vector3 pos;
            Quaternion rot;
            if (Shot == CameraShot.Board && _hasBounds)
            {
                pos = _boardPos;
                rot = _boardRot;
            }
            else if (_showcaseAnchor != null)
            {
                // Pull back further on narrow screens so the crown always fits.
                float aspectFix = Mathf.Clamp(0.5625f / Mathf.Max(0.3f, _camera.aspect), 1f, 1.5f);
                rot = Quaternion.Euler(12f, 0f, 0f);
                pos = _showcaseAnchor.position + rot * new Vector3(0f, 0f, -7.0f * aspectFix);
            }
            else return;

            Transform t = _camera.transform;
            if (_snap)
            {
                t.SetPositionAndRotation(pos, rot);
                _snap = false;
                return;
            }
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 7f);
            t.SetPositionAndRotation(Vector3.Lerp(t.position, pos, k), Quaternion.Slerp(t.rotation, rot, k));
        }

        private void ComputeBoardPose()
        {
            float aspect = Mathf.Max(0.3f, _camera.aspect);
            float vfov = _camera.fieldOfView * Mathf.Deg2Rad;
            float usable = Mathf.Clamp(1f - TopReserved - BottomReserved, 0.4f, 1f);
            float tanV = Mathf.Tan(vfov * 0.5f) * usable;
            float tanH = Mathf.Tan(vfov * 0.5f) * aspect;

            float pitchRad = Pitch * Mathf.Deg2Rad;
            Vector3 size = _bounds.size;
            float halfWidth = size.x * 0.5f + Margin;
            float apparent = size.z * Mathf.Sin(pitchRad) + size.y * Mathf.Cos(pitchRad);
            float halfHeight = apparent * 0.5f + Margin;

            float dist = Mathf.Max(halfWidth / tanH, halfHeight / tanV) + size.z * 0.25f;

            Quaternion rot = Quaternion.Euler(Pitch, 0f, 0f);
            Vector3 target = _bounds.center;
            // Centre the board in the area between the HUD bars.
            float centreShift = (BottomReserved - TopReserved) * 0.5f;
            float viewHeight = 2f * dist * Mathf.Tan(vfov * 0.5f);
            target -= (rot * Vector3.up) * (centreShift * viewHeight);

            _boardRot = rot;
            _boardPos = target - rot * Vector3.forward * dist;
        }
    }
}
