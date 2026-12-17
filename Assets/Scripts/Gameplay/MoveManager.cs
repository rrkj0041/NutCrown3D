using UnityEngine;

namespace NutCrown.Gameplay
{
    /// <summary>
    /// Builds the motion of a nut travelling between bolts: rise off the thread, glide
    /// across above all bolts, then screw down onto the destination (spinning as it goes,
    /// like a real nut on a thread). Pure path math; the NutController plays it.
    /// </summary>
    public sealed class MoveManager
    {
        private readonly float _baseDuration;

        public MoveManager(float baseDuration)
        {
            _baseDuration = Mathf.Max(0.15f, baseDuration);
        }

        public Vector3[] BuildPath(Vector3 start, Vector3 dest, float travelY)
        {
            var up = new Vector3(start.x, travelY, start.z);
            var over = new Vector3(dest.x, travelY, dest.z);
            // Add a gentle arc point in the middle of the horizontal glide.
            Vector3 mid = (up + over) * 0.5f + Vector3.up * Mathf.Min(0.6f, Vector3.Distance(up, over) * 0.12f);
            return new[] { start, up, mid, over, dest };
        }

        /// <summary>Longer trips take a little longer, but stay snappy.</summary>
        public float DurationFor(Vector3[] path)
        {
            float length = 0f;
            for (int i = 1; i < path.Length; i++) length += Vector3.Distance(path[i - 1], path[i]);
            return Mathf.Clamp(_baseDuration * (0.6f + length * 0.08f), _baseDuration * 0.7f, _baseDuration * 1.6f);
        }

        /// <summary>Screw rotation proportional to the vertical distance travelled on the thread.</summary>
        public float SpinFor(float verticalDrop) => Mathf.Clamp(verticalDrop, 0f, 4f) * 260f;
    }
}
