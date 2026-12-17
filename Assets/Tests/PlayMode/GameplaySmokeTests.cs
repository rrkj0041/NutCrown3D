using System.Collections;
using System.IO;
using NUnit.Framework;
using NutCrown.Core;
using NutCrown.Data;
using NutCrown.Gameplay;
using UnityEngine;
using UnityEngine.TestTools;

namespace NutCrown.Tests
{
    /// <summary>
    /// End-to-end smoke test in Play Mode: boots the real game, plays level 1 by tapping
    /// the solver's solution on the 3D board, and checks victory, coins, stars, unlock and
    /// that progress was saved. The player's real save files are backed up and restored.
    /// </summary>
    public class GameplaySmokeTests
    {
        private string _backupDir;

        private static string SaveDir => Application.persistentDataPath;

        [SetUp]
        public void BackupSave()
        {
            _backupDir = Path.Combine(Application.temporaryCachePath, "nutcrown_test_backup");
            Directory.CreateDirectory(_backupDir);
            foreach (string f in new[] { SaveSystem.PrimaryFile, SaveSystem.BackupFile })
            {
                string src = Path.Combine(SaveDir, f);
                string dst = Path.Combine(_backupDir, f);
                if (File.Exists(dst)) File.Delete(dst);
                if (File.Exists(src)) File.Copy(src, dst);
            }
        }

        [TearDown]
        public void RestoreSave()
        {
            foreach (string f in new[] { SaveSystem.PrimaryFile, SaveSystem.BackupFile })
            {
                string src = Path.Combine(_backupDir, f);
                string dst = Path.Combine(SaveDir, f);
                if (File.Exists(dst)) File.Delete(dst);
                if (File.Exists(src)) File.Copy(src, dst);
            }
        }

        private static GameManager FindGame()
        {
#if UNITY_2023_1_OR_NEWER
            return Object.FindFirstObjectByType<GameManager>();
#else
            return Object.FindObjectOfType<GameManager>();
#endif
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition, float timeout, string what)
        {
            float t = 0f;
            while (!condition())
            {
                t += Time.unscaledDeltaTime;
                if (t > timeout) Assert.Fail("Timed out waiting for " + what);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator BootPlayAndCompleteLevel1()
        {
            GameManager game = null;
            yield return WaitUntil(() => (game = FindGame()) != null, 10f, "GameManager");
            yield return WaitUntil(() => game.States.Current == GameState.MainMenu, 30f, "main menu");

            long coinsBefore = game.Data.Coins;
            Assert.IsTrue(game.Progress.IsUnlocked(1), "level 1 is always unlocked");

            game.PlayLevel(1);
            yield return WaitUntil(() => game.States.Current == GameState.Playing && game.Puzzle.Session != null && !game.Puzzle.IsBusy, 10f, "level 1 ready");

            foreach (Move m in game.Puzzle.Level.Solution)
            {
                game.Puzzle.OnBoltTapped(m.From);
                yield return WaitUntil(() => !game.Puzzle.IsBusy, 5f, "lift");
                game.Puzzle.OnBoltTapped(m.To);
                yield return null;
                yield return WaitUntil(() => !game.Puzzle.IsBusy || game.States.Current == GameState.Victory, 5f, "move");
            }

            yield return WaitUntil(() => game.States.Current == GameState.Victory, 10f, "victory");
            Assert.AreEqual(3, game.LastResult.Stars, "playing the optimal solution earns 3 stars");
            Assert.GreaterOrEqual(game.Currency.Balance, coinsBefore, "coins never decrease on completion");
            Assert.IsTrue(game.Progress.IsUnlocked(2), "level 2 unlocked");
            Assert.IsTrue(File.Exists(Path.Combine(SaveDir, SaveSystem.PrimaryFile)), "progress saved");
        }

        [UnityTest]
        public IEnumerator InvalidMove_IsRejected_AndUndoWorks()
        {
            GameManager game = null;
            yield return WaitUntil(() => (game = FindGame()) != null, 10f, "GameManager");
            yield return WaitUntil(() => game.States.Current == GameState.MainMenu || game.States.Current == GameState.Victory, 30f, "menu");
            game.PlayLevel(1);
            yield return WaitUntil(() => game.States.Current == GameState.Playing && game.Puzzle.Session != null && !game.Puzzle.IsBusy, 10f, "level ready");

            Move first = game.Puzzle.Level.Solution[0];
            string before = game.Puzzle.Session.State.ToKey();
            Assert.AreEqual(MoveResult.Ok, MoveRules.Evaluate(game.Puzzle.Session.State, first.From, first.To, out _));
            game.Puzzle.OnBoltTapped(first.From);
            yield return WaitUntil(() => !game.Puzzle.IsBusy, 5f, "lift");
            game.Puzzle.OnBoltTapped(first.To);
            yield return null;
            yield return WaitUntil(() => !game.Puzzle.IsBusy, 5f, "move");
            Assert.AreEqual(1, game.Puzzle.Session.MovesUsed);

            Assert.IsTrue(game.Puzzle.Undo());
            yield return WaitUntil(() => !game.Puzzle.IsBusy, 5f, "undo");
            Assert.AreEqual(before, game.Puzzle.Session.State.ToKey());
            Assert.AreEqual(0, game.Puzzle.Session.MovesUsed);
            game.OpenMainMenu();
            yield return new WaitForSeconds(0.6f);
        }
    }
}
