using System;
using System.Collections.Generic;
using System.Text;

namespace NutCrown.Gameplay
{
    /// <summary>
    /// A single move: take the top <see cref="Count"/> nuts from bolt <see cref="From"/>
    /// and screw them onto bolt <see cref="To"/>.
    /// </summary>
    [Serializable]
    public struct Move : IEquatable<Move>
    {
        public int From;
        public int To;
        public int Count;

        public Move(int from, int to, int count)
        {
            From = from;
            To = to;
            Count = count;
        }

        public bool Equals(Move other) => From == other.From && To == other.To && Count == other.Count;
        public override bool Equals(object obj) => obj is Move m && Equals(m);
        public override int GetHashCode() => (From * 397) ^ (To * 31) ^ Count;
        public override string ToString() => $"{From}->{To} x{Count}";
    }

    /// <summary>
    /// Pure data model of a puzzle board: a list of bolts, each holding a stack of nuts.
    /// Nut colors are small integers (0..ColorCount-1). Index 0 of each bolt is the bottom.
    /// This class has no Unity dependency so it can be unit tested and used by the solver.
    /// </summary>
    public sealed class PuzzleState
    {
        public const int EmptyColor = -1;

        private readonly List<int>[] _bolts;

        public int Capacity { get; }
        public int BoltCount => _bolts.Length;

        public PuzzleState(int capacity, IList<IList<int>> bolts)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (bolts == null) throw new ArgumentNullException(nameof(bolts));
            Capacity = capacity;
            _bolts = new List<int>[bolts.Count];
            for (int i = 0; i < bolts.Count; i++)
            {
                if (bolts[i].Count > capacity)
                    throw new ArgumentException($"Bolt {i} holds {bolts[i].Count} nuts but capacity is {capacity}");
                _bolts[i] = new List<int>(capacity);
                _bolts[i].AddRange(bolts[i]);
            }
        }

        private PuzzleState(int capacity, List<int>[] bolts)
        {
            Capacity = capacity;
            _bolts = bolts;
        }

        public PuzzleState Clone()
        {
            var copy = new List<int>[_bolts.Length];
            for (int i = 0; i < _bolts.Length; i++)
            {
                copy[i] = new List<int>(Capacity);
                copy[i].AddRange(_bolts[i]);
            }
            return new PuzzleState(Capacity, copy);
        }

        public IReadOnlyList<int> GetBolt(int index) => _bolts[index];

        public int Count(int bolt) => _bolts[bolt].Count;

        public int FreeSpace(int bolt) => Capacity - _bolts[bolt].Count;

        public bool IsEmpty(int bolt) => _bolts[bolt].Count == 0;

        public int Top(int bolt)
        {
            List<int> b = _bolts[bolt];
            return b.Count == 0 ? EmptyColor : b[b.Count - 1];
        }

        /// <summary>Number of contiguous nuts of the top color.</summary>
        public int TopGroupSize(int bolt)
        {
            List<int> b = _bolts[bolt];
            if (b.Count == 0) return 0;
            int color = b[b.Count - 1];
            int n = 0;
            for (int i = b.Count - 1; i >= 0 && b[i] == color; i--) n++;
            return n;
        }

        /// <summary>True when every nut on the bolt has the same color (empty counts as uniform).</summary>
        public bool IsUniform(int bolt) => TopGroupSize(bolt) == _bolts[bolt].Count;

        /// <summary>A bolt is complete when it is full and every nut has the same color.</summary>
        public bool IsBoltComplete(int bolt) => _bolts[bolt].Count == Capacity && IsUniform(bolt);

        /// <summary>Total number of nuts on the board.</summary>
        public int TotalNuts
        {
            get
            {
                int n = 0;
                foreach (List<int> b in _bolts) n += b.Count;
                return n;
            }
        }

        /// <summary>Number of distinct colors present on the board.</summary>
        public int ColorCount
        {
            get
            {
                var seen = new HashSet<int>();
                foreach (List<int> b in _bolts)
                    foreach (int c in b) seen.Add(c);
                return seen.Count;
            }
        }

        /// <summary>Number of contiguous same-color segments over all bolts.</summary>
        public int SegmentCount
        {
            get
            {
                int segments = 0;
                foreach (List<int> b in _bolts)
                {
                    for (int i = 0; i < b.Count; i++)
                        if (i == 0 || b[i] != b[i - 1]) segments++;
                }
                return segments;
            }
        }

        /// <summary>
        /// The target state: every bolt is either empty or full with a single color.
        /// Because each color has exactly <see cref="Capacity"/> nuts this means every color
        /// is gathered on its own bolt.
        /// </summary>
        public bool IsSolved()
        {
            for (int i = 0; i < _bolts.Length; i++)
            {
                if (_bolts[i].Count == 0) continue;
                if (!IsBoltComplete(i)) return false;
            }
            return true;
        }

        internal void PushNuts(int bolt, int color, int count)
        {
            for (int i = 0; i < count; i++) _bolts[bolt].Add(color);
        }

        internal void PopNuts(int bolt, int count)
        {
            List<int> b = _bolts[bolt];
            b.RemoveRange(b.Count - count, count);
        }

        /// <summary>Exact key: bolt order matters. Used for equality checks.</summary>
        public string ToKey()
        {
            var sb = new StringBuilder(_bolts.Length * (Capacity + 1));
            foreach (List<int> b in _bolts)
            {
                foreach (int c in b) sb.Append((char)('a' + c));
                sb.Append('|');
            }
            return sb.ToString();
        }

        /// <summary>
        /// Canonical key: bolts are interchangeable for solvability, so sorting the per-bolt
        /// strings collapses symmetric states and shrinks the solver's search space a lot.
        /// </summary>
        public string ToCanonicalKey()
        {
            var parts = new string[_bolts.Length];
            var sb = new StringBuilder(Capacity);
            for (int i = 0; i < _bolts.Length; i++)
            {
                sb.Clear();
                foreach (int c in _bolts[i]) sb.Append((char)('a' + c));
                parts[i] = sb.ToString();
            }
            Array.Sort(parts, StringComparer.Ordinal);
            return string.Join("|", parts);
        }

        public int[][] ToArrays()
        {
            var result = new int[_bolts.Length][];
            for (int i = 0; i < _bolts.Length; i++) result[i] = _bolts[i].ToArray();
            return result;
        }

        public static PuzzleState FromArrays(int capacity, int[][] bolts)
        {
            var list = new List<IList<int>>(bolts.Length);
            foreach (int[] b in bolts) list.Add(b);
            return new PuzzleState(capacity, list);
        }

        public override string ToString() => ToKey();
    }
}
