using System.Collections.Generic;
using NutCrown.Util;

namespace NutCrown.Gameplay
{
    /// <summary>Result of a solver run.</summary>
    public sealed class SolveResult
    {
        public bool Solved;
        /// <summary>True when the search ran out of budget before deciding.</summary>
        public bool Exhausted;
        public List<Move> Moves = new List<Move>();
        public int ExpandedNodes;

        public int Length => Moves.Count;
    }

    /// <summary>
    /// Weighted A* search over puzzle states.
    ///
    /// Heuristic: (segments - colors). Every move can merge at most one pair of segments,
    /// so with weight 1 this is admissible and the solution is optimal; the default
    /// weight trades a few extra moves for much faster solving on big boards.
    /// States are deduplicated with a canonical key (bolt order does not matter), and
    /// pointless moves are pruned via <see cref="MoveRules.GetUsefulMoves"/>.
    /// </summary>
    public sealed class PuzzleSolver
    {
        private sealed class Node
        {
            public PuzzleState State;
            public Node Parent;
            public Move Move;
            public int G;
        }

        public int MaxNodes { get; set; }
        public int Weight { get; set; }

        public PuzzleSolver(int maxNodes = 200000, int weight = 2)
        {
            MaxNodes = maxNodes;
            Weight = weight < 1 ? 1 : weight;
        }

        public static int Heuristic(PuzzleState s) => s.SegmentCount - s.ColorCount;

        public SolveResult Solve(PuzzleState start)
        {
            var result = new SolveResult();
            if (start.IsSolved())
            {
                result.Solved = true;
                return result;
            }

            int colorCount = start.ColorCount;
            var open = new MinHeap<Node>();
            var bestG = new Dictionary<string, int>();
            var root = new Node { State = start.Clone(), G = 0 };
            open.Push(root, Weight * (root.State.SegmentCount - colorCount));
            bestG[root.State.ToCanonicalKey()] = 0;

            while (open.Count > 0)
            {
                Node node = open.Pop();
                result.ExpandedNodes++;
                if (result.ExpandedNodes > MaxNodes)
                {
                    result.Exhausted = true;
                    return result;
                }

                foreach (Move m in MoveRules.GetUsefulMoves(node.State))
                {
                    PuzzleState next = node.State.Clone();
                    MoveRules.Apply(next, m);
                    int g = node.G + 1;
                    string key = next.ToCanonicalKey();
                    if (bestG.TryGetValue(key, out int known) && known <= g) continue;
                    bestG[key] = g;
                    var child = new Node { State = next, Parent = node, Move = m, G = g };
                    if (next.IsSolved())
                    {
                        result.Solved = true;
                        var path = new List<Move>();
                        for (Node n = child; n.Parent != null; n = n.Parent) path.Add(n.Move);
                        path.Reverse();
                        result.Moves = path;
                        return result;
                    }
                    int h = next.SegmentCount - colorCount;
                    open.Push(child, g + Weight * h);
                }
            }
            // Open list empty: the whole reachable space was explored without a solution.
            return result;
        }
    }
}
