using NUnit.Framework;
using NutCrown.Gameplay;

namespace NutCrown.Tests
{
    public class PuzzleRulesTests
    {
        [Test]
        public void MoveOntoEmptyBolt_IsValid_AndMovesWholeTopGroup()
        {
            PuzzleState s = TestUtil.State(4, "abbb", "", "aaab");
            Assert.AreEqual(MoveResult.Ok, MoveRules.Evaluate(s, 0, 1, out Move m));
            Assert.AreEqual(3, m.Count, "all three contiguous 'b' nuts move together");
            MoveRules.Apply(s, m);
            Assert.AreEqual(1, s.Count(0));
            Assert.AreEqual(3, s.Count(1));
        }

        [Test]
        public void MoveOntoMatchingColor_MovesOnlyWhatFits()
        {
            PuzzleState s = TestUtil.State(4, "abbb", "aab", "");
            Assert.AreEqual(MoveResult.Ok, MoveRules.Evaluate(s, 0, 1, out Move m));
            Assert.AreEqual(1, m.Count, "destination has one free slot");
        }

        [Test]
        public void InvalidMoves_AreRejectedWithReason()
        {
            PuzzleState s = TestUtil.State(3, "aab", "ba", "", "abb");
            Assert.AreEqual(MoveResult.ColorMismatch, MoveRules.Evaluate(s, 0, 1, out _));
            Assert.AreEqual(MoveResult.SourceEmpty, MoveRules.Evaluate(s, 2, 0, out _));
            Assert.AreEqual(MoveResult.SameBolt, MoveRules.Evaluate(s, 0, 0, out _));
            Assert.AreEqual(MoveResult.DestinationFull, MoveRules.Evaluate(s, 1, 3, out _));
            Assert.AreEqual(MoveResult.DestinationFull, MoveRules.Evaluate(s, 0, 3, out _));
            Assert.AreEqual(MoveResult.InvalidIndex, MoveRules.Evaluate(s, 0, 9, out _));
        }

        [Test]
        public void ApplyThenRevert_RestoresExactState()
        {
            PuzzleState s = TestUtil.State(4, "abcc", "c", "ab", "");
            string before = s.ToKey();
            Assert.AreEqual(MoveResult.Ok, MoveRules.Evaluate(s, 0, 1, out Move m));
            MoveRules.Apply(s, m);
            Assert.AreNotEqual(before, s.ToKey());
            MoveRules.Revert(s, m);
            Assert.AreEqual(before, s.ToKey());
        }

        [Test]
        public void SolvedDetection()
        {
            Assert.IsTrue(TestUtil.State(3, "aaa", "", "bbb").IsSolved());
            Assert.IsFalse(TestUtil.State(3, "aab", "b", "bba").IsSolved());
            Assert.IsFalse(TestUtil.State(3, "aa", "a", "bbb").IsSolved(), "a color split over two bolts is not solved");
        }

        [Test]
        public void CanonicalKey_IgnoresBoltOrder()
        {
            PuzzleState a = TestUtil.State(3, "ab", "", "ba");
            PuzzleState b = TestUtil.State(3, "ba", "ab", "");
            Assert.AreEqual(a.ToCanonicalKey(), b.ToCanonicalKey());
            Assert.AreNotEqual(a.ToKey(), b.ToKey());
        }
    }
}
