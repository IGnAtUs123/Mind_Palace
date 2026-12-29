using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace KomnataPamyati.Tests
{
    public class RulesTests
    {
        static Session NewSession()
        {
            Content.Load(Application.streamingAssetsPath);
            return new Session(Content.Levels[0], 1);
        }

        static void SolveRiddles(Session s)
        {
            while (s.Phase == Phase.Search)
            {
                s.Player = Session.Center(s.Places[s.Current]);
                int item = s.Current;
                s.Select(item);
                s.Select(item);
            }
            s.Tick(3.1f);
        }

        [Test] public void AnswerIgnoresCaseSpacesAndSynonym()
        {
            var item = new ItemData { name = "часы", synonyms = new[] { "будильник" } };
            Assert.IsTrue(Rules.IsCorrect(item, "  ЧАСЫ "));
            Assert.IsTrue(Rules.IsCorrect(item, "Будильник"));
            Assert.IsFalse(Rules.IsCorrect(item, ""));
        }

        [Test] public void OnlyNextLevelIsUnlocked()
        {
            var p = new Progress();
            Assert.IsFalse(Rules.IsUnlocked(p, 2));
            Rules.Complete(p, 1, 500);
            Assert.IsTrue(Rules.IsUnlocked(p, 2));
            Assert.IsFalse(Rules.IsUnlocked(p, 3));
        }

        [Test] public void AllCorrectWins()
        {
            var s = NewSession();
            SolveRiddles(s);
            for (int i = 0; i < s.Items.Length; i++) s.Submit(i, s.Items[i].name);
            s.Check();
            Assert.AreEqual(Phase.Won, s.Phase);
            Assert.AreEqual(500, s.Score);
        }

        [Test] public void OneClickDoesNotConfirm()
        {
            var s = NewSession();
            s.Player = Session.Center(s.Places[s.Current]);
            s.Select(s.Current);
            Assert.AreEqual(0, s.Step);
        }

        [Test] public void WrongItemIsRevealedOnlyAtCheck()
        {
            var s = NewSession();
            int wrong = (s.Current + 1) % s.Items.Length;
            s.Player = Session.Center(s.Places[wrong]);
            s.Select(wrong);
            s.Select(wrong);
            Assert.AreEqual(1, s.Step);
            SolveRiddles(s);
            for (int i = 0; i < s.Items.Length; i++) s.Submit(i, s.Items[i].name);
            s.Check();
            Assert.AreEqual(Phase.Chase, s.Phase);
        }

        [Test] public void HidingUnseenReshuffles()
        {
            var s = NewSession();
            SolveRiddles(s);
            var riddle0 = s.Places[0];
            s.Check();
            var spot = s.Level.hidingSpots[0];
            s.Player = new Vector2(spot.x + 1.5f, spot.y + 0.5f);
            s.Hide(new Vector2Int(spot.x, spot.y));
            for (int i = 0; i < 400 && s.Phase == Phase.Chase; i++) s.Tick(0.05f);
            Assert.AreEqual(Phase.Search, s.Phase);
            Assert.AreNotEqual(riddle0, s.Places[0]);
        }

        [Test] public void CorruptedProgressIsRestoredFromBackup()
        {
            var dir = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            var save = new SaveSystem(dir);
            var p = new Progress();
            Rules.Complete(p, 1, 500);
            save.SaveProgress(p);
            save.SaveProgress(p);
            File.WriteAllText(Path.Combine(dir, "progress.json"), "сломано");
            Assert.IsTrue(save.LoadProgress().completedLevels.Contains(1));
            Directory.Delete(dir, true);
        }
    }
}
