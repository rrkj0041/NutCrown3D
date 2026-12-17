using System.Collections;
using NutCrown.Visuals;
using UnityEngine;

namespace NutCrown.Gameplay
{
    /// <summary>
    /// Visual representation of one nut. Owns its own movement coroutines; the
    /// MoveManager decides where it goes. Pooled by <see cref="NutPool"/>.
    /// </summary>
    public sealed class NutController : MonoBehaviour
    {
        private MeshRenderer _renderer;
        private Coroutine _motion;
        private float _spin;

        public int ColorIndex { get; private set; }
        public bool IsMoving => _motion != null;

        public void Setup(Mesh mesh, Material material, int colorIndex)
        {
            if (_renderer == null)
            {
                gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                _renderer = gameObject.AddComponent<MeshRenderer>();
                _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }
            _renderer.sharedMaterial = material;
            ColorIndex = colorIndex;
            _spin = Random.Range(0f, 60f);
            transform.localRotation = Quaternion.Euler(0f, _spin, 0f);
            transform.localScale = Vector3.one;
        }

        public void StopMotion()
        {
            if (_motion != null) StopCoroutine(_motion);
            _motion = null;
        }

        public void Place(Vector3 localPos)
        {
            StopMotion();
            transform.localPosition = localPos;
        }

        /// <summary>Straight vertical move with a screwing spin (used for lift/drop).</summary>
        public Coroutine MoveVertical(Vector3 target, float duration, float spinDegrees, System.Action done = null)
        {
            StopMotion();
            _motion = StartCoroutine(MoveRoutine(new[] { transform.localPosition, target }, duration, spinDegrees, Ease.OutCubic, done));
            return _motion;
        }

        /// <summary>Moves along a polyline path (lift, travel, screw down) with easing per segment.</summary>
        public Coroutine MovePath(Vector3[] points, float duration, float spinDegrees, System.Action done = null)
        {
            StopMotion();
            _motion = StartCoroutine(MoveRoutine(points, duration, spinDegrees, Ease.InOutQuad, done));
            return _motion;
        }

        private IEnumerator MoveRoutine(Vector3[] pts, float duration, float spinDegrees, System.Func<float, float> ease, System.Action done)
        {
            float total = 0f;
            for (int i = 1; i < pts.Length; i++) total += Vector3.Distance(pts[i - 1], pts[i]);
            float startSpin = _spin;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = ease(Mathf.Clamp01(t / duration));
                transform.localPosition = Evaluate(pts, total, k);
                _spin = startSpin + spinDegrees * k;
                transform.localRotation = Quaternion.Euler(0f, _spin, 0f);
                yield return null;
            }
            transform.localPosition = pts[pts.Length - 1];
            _motion = null;
            done?.Invoke();
        }

        private static Vector3 Evaluate(Vector3[] pts, float total, float k)
        {
            if (total <= 0f || pts.Length == 1) return pts[pts.Length - 1];
            float d = k * total;
            for (int i = 1; i < pts.Length; i++)
            {
                float seg = Vector3.Distance(pts[i - 1], pts[i]);
                if (d <= seg || i == pts.Length - 1)
                    return Vector3.Lerp(pts[i - 1], pts[i], seg > 0f ? Mathf.Clamp01(d / seg) : 1f);
                d -= seg;
            }
            return pts[pts.Length - 1];
        }

        /// <summary>Small squash-and-stretch when a nut lands.</summary>
        public void Bounce()
        {
            StartCoroutine(Tween.Run(0.22f, Ease.Linear, k =>
            {
                float s = Mathf.Sin(k * Mathf.PI);
                transform.localScale = new Vector3(1f + 0.12f * s, 1f - 0.18f * s, 1f + 0.12f * s);
            }, () => transform.localScale = Vector3.one, unscaled: false));
        }
    }
}
