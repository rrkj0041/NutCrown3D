using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using NutCrown.Gameplay;
using NutCrown.Progression;

namespace NutCrown.Tests
{
    public class SolverAndGeneratorTests
    {
        [Test]
        public void Solver_FindsOptimalSolution_ForSmallPuzzle()
        {
            PuzzleState s = TestUtil.State(2, "ab", "ba", "");
            SolveResult r = new PuzzleSolver(10000, 1).Solve(s);
            Assert.IsTrue(r.Solved);
            Assert.AreEqual(3, r.Length);
            Assert.IsTrue(PuzzleValidator.VerifySolution(s, r.Moves));
        }

        [Test]
        public void Solver_ReportsUnsolvable()
        {
            // Two full bolts, no space anywhere: no legal move.
            PuzzleState s = TestUtil.State(2, "ab", "ba");
            SolveResult r = new PuzzleSolver(10000, 1).Solve(s);
            Assert.IsFalse(r.Solved);
            Assert.IsFalse(r.Exhausted);
        }

        [Test]
        public void Generator_IsDeterministic()
        {
            LevelSpec spec = LevelCatalogDefinition.CreateDefault().BuildSpec(17);
            LevelData a = new PuzzleGenerator().Generate(spec);
            LevelData b = new PuzzleGenerator().Generate(spec.Clone());
            Assert.AreEqual(a.InitialState.ToKey(), b.InitialState.ToKey());
            Assert.AreEqual(a.Solution.Length, b.Solution.Length);
        }

        [Test]
        public void AllCampaignLevels_AreValidSolvableAndUnique()
        {
            var repo = new LevelRepository(LevelCatalogDefinition.CreateDefault());
            var seen = new HashSet<string>();
            var sw = Stopwatch.StartNew();
            for (int i = 1; i <= repo.LevelCount; i++)
            {
                LevelData level = repo.GetLevel(i);
                Assert.AreEqual(ValidationIssue.None, PuzzleValidator.ValidateLevel(level), "level " + i);
                Assert.IsTrue(seen.Add(level.InitialState.ToCanonicalKey()), "level " + i + " duplicates another level");
                Assert.That(level.DifficultyRating, Is.InRange(1, 10));
                Assert.Greater(level.Stars.TwoStarMaxMoves, level.Stars.ThreeStarMaxMoves - 1);
                Assert.GreaterOrEqual(level.Stars.ThreeStarMaxMoves, level.ParMoves);
                Assert.AreEqual(i <= 5, level.Spec.IsTutorial);
            }
            TestContext.WriteLine($"Generated and validated {repo.LevelCount} levels in {sw.ElapsedMilliseconds} ms");
        }

        [Test]
        public void Difficulty_GrowsAcrossBands()
        {
            var repo = new LevelRepository(LevelCatalogDefinition.CreateDefault());
            Assert.Less(repo.GetLevel(1).Spec.ColorCount, repo.GetLevel(15).Spec.ColorCount);
            Assert.Less(repo.GetLevel(15).Spec.ColorCount, repo.GetLevel(45).Spec.ColorCount);
            double early = 0, late = 0;
            for (int i = 1; i <= 10; i++) early += repo.GetLevel(i).ParMoves;
            for (int i = 41; i <= 50; i++) late += repo.GetLevel(i).ParMoves;
            Assert.Greater(late, early * 2);
        }

        [Test]
        public void EndlessLevels_BeyondCatalog_StillGenerate()
        {
            var repo = new LevelRepository(LevelCatalogDefinition.CreateDefault());
            LevelData l = repo.GetLevel(75);
            Assert.AreEqual(ValidationIssue.None, PuzzleValidator.ValidateLevel(l));
            Assert.AreEqual(DifficultyTier.Expert, l.Spec.Tier);
        }

        [Test]
        public void DailyChallenge_IsSolvable_AndStablePerDate()
        {
            var repo = new LevelRepository(LevelCatalogDefinition.CreateDefault());
            var date = new System.DateTime(2026, 12, 16);
            LevelData a = repo.GetDailyChallenge(date);
            LevelData b = repo.GetDailyChallenge(date);
            Assert.AreEqual(a.InitialState.ToKey(), b.InitialState.ToKey());
            Assert.AreEqual(ValidationIssue.None, PuzzleValidator.ValidateLevel(a));
        }

        [Test]
        public void Validator_RejectsBadBoards()
        {
            Assert.AreEqual(ValidationIssue.AlreadySolved,
                PuzzleValidator.ValidateStructure(TestUtil.State(2, "aa", "bb", ""), 2));
            Assert.AreEqual(ValidationIssue.WrongNutCount,
                PuzzleValidator.ValidateStructure(TestUtil.State(2, "ab", "b", ""), 2));
            Assert.AreEqual(ValidationIssue.NoLegalMoves,
                PuzzleValidator.ValidateStructure(TestUtil.State(2, "ab", "ba"), 2));
            Assert.AreEqual(ValidationIssue.StartsWithCompleteBolt,
                PuzzleValidator.ValidateStructure(TestUtil.State(2, "aa", "bc", "cb", ""), 3));
        }

        [Test]
        public void Hint_ReturnsAMoveThatProgressesTowardSolution()
        {
            PuzzleState s = TestUtil.State(3, "abb", "aab", "", "");
            var hints = new PuzzleHintService();
            int guard = 0;
            while (!s.IsSolved() && guard++ < 50)
            {
                Assert.AreEqual(HintStatus.Ok, hints.GetHint(s, out Move m));
                Assert.AreEqual(MoveResult.Ok, MoveRules.Evaluate(s, m.From, m.To, out Move legal));
                MoveRules.Apply(s, legal);
            }
            Assert.IsTrue(s.IsSolved(), "following hints solves the puzzle");
        }
    }
}
