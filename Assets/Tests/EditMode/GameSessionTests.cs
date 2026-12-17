using NUnit.Framework;
using NutCrown.Gameplay;
using NutCrown.Progression;

namespace NutCrown.Tests
{
    public class GameSessionTests
    {
        private static GameSession NewSession() =>
            new GameSession(TestUtil.Level(TestUtil.State(2, "ab", "ba", ""), 2));

        [Test]
        public void TapSelectThenTapTarget_Moves()
        {
            GameSession g = NewSession();
            Assert.AreEqual(TapOutcomeType.Selected, g.TapBolt(0).Type);
            TapOutcome o = g.TapBolt(2);
            Assert.AreEqual(TapOutcomeType.Moved, o.Type);
            Assert.AreEqual(1, g.MovesUsed);
            Assert.AreEqual(-1, g.SelectedBolt);
        }

        [Test]
        public void TapEmptyBolt_WithNoSelection_IsIgnored()
        {
            Assert.AreEqual(TapOutcomeType.Ignored, NewSession().TapBolt(2).Type);
        }

        [Test]
        public void TapSameBoltTwice_Deselects()
        {
            GameSession g = NewSession();
            g.TapBolt(0);
            Assert.AreEqual(TapOutcomeType.Deselected, g.TapBolt(0).Type);
        }

        [Test]
        public void InvalidTarget_ReportsReason_AndDoesNotCountMove()
        {
            GameSession g = NewSession();
            g.TapBolt(0);              // top 'b'
            TapOutcome o = g.TapBolt(1); // top 'a', full
            Assert.AreEqual(TapOutcomeType.Invalid, o.Type);
            Assert.AreEqual(MoveResult.DestinationFull, o.Reason);
            Assert.AreEqual(0, g.MovesUsed);
        }

        [Test]
        public void Undo_RestoresStateAndMoveCount()
        {
            GameSession g = NewSession();
            string start = g.State.ToKey();
            Assert.AreEqual(MoveResult.Ok, g.TryMove(0, 2, out _));
            Assert.IsTrue(g.CanUndo);
            Assert.IsTrue(g.TryUndo(out Move undone));
            Assert.AreEqual(new Move(0, 2, 1), undone);
            Assert.AreEqual(start, g.State.ToKey());
            Assert.AreEqual(0, g.MovesUsed);
            Assert.IsFalse(g.TryUndo(out _));
        }

        [Test]
        public void PlayingTheSolution_CompletesLevel_AndFiresEvent()
        {
            GameSession g = NewSession();
            bool fired = false;
            g.Completed += () => fired = true;
            foreach (Move m in g.Level.Solution) Assert.AreEqual(MoveResult.Ok, g.TryMove(m.From, m.To, out _));
            Assert.IsTrue(g.IsComplete);
            Assert.IsTrue(fired);
            Assert.AreEqual(3, g.CalculateStars());
            Assert.AreEqual(TapOutcomeType.Ignored, g.TapBolt(0).Type, "input ignored after completion");
            Assert.IsFalse(g.CanUndo);
        }

        [Test]
        public void Restart_ResetsEverything()
        {
            GameSession g = NewSession();
            g.TryMove(0, 2, out _);
            g.Restart();
            Assert.AreEqual(0, g.MovesUsed);
            Assert.AreEqual(g.Level.InitialState.ToKey(), g.State.ToKey());
            Assert.IsFalse(g.CanUndo);
        }

        [Test]
        public void StuckDetection()
        {
            var level = TestUtil.Level(TestUtil.State(2, "ab", "ba", ""), 2);
            var g = new GameSession(level);
            Assert.IsFalse(g.IsStuck);
            // Fill the spare bolt so no move remains: a->2 then ... craft directly instead
            var stuck = new GameSession(new LevelData
            {
                Spec = level.Spec, InitialState = TestUtil.State(2, "ab", "ba"), Solution = new Move[0], Stars = level.Stars
            });
            Assert.IsTrue(stuck.IsStuck);
            Assert.IsTrue(stuck.IsDeadEnd());
        }

        [Test]
        public void DeadEnd_DetectedEvenWhenMovesRemain()
        {
            // Legal moves exist, but no sequence of moves can sort this board (found by brute force).
            var level = TestUtil.Level(TestUtil.State(3, "cbb", "ca", "ca", "ab"), 3);
            var g = new GameSession(level);
            Assert.IsFalse(g.IsStuck);
            Assert.IsTrue(g.IsDeadEnd());

            var fine = new GameSession(TestUtil.Level(TestUtil.State(2, "ab", "ba", ""), 2));
            Assert.IsFalse(fine.IsDeadEnd());
        }

        [Test]
        public void StarRating_UsesThresholds_AndOptionalTimeBonus()
        {
            var t = new StarThresholds { ThreeStarMaxMoves = 10, TwoStarMaxMoves = 15 };
            Assert.AreEqual(3, StarRatingManager.CalculateStars(10, t));
            Assert.AreEqual(2, StarRatingManager.CalculateStars(11, t));
            Assert.AreEqual(2, StarRatingManager.CalculateStars(15, t));
            Assert.AreEqual(1, StarRatingManager.CalculateStars(16, t));
            t.TimeBonusSeconds = 30f;
            Assert.AreEqual(3, StarRatingManager.CalculateStars(12, t, 20f));
            Assert.AreEqual(2, StarRatingManager.CalculateStars(12, t, 40f));
            Assert.AreEqual(1, StarRatingManager.CalculateStars(99, t, 1f), "time bonus never lifts a 1-star result");
        }
    }
}
