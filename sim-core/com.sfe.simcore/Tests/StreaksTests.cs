using NUnit.Framework;

namespace SFE.SimCore.Tests
{
    /// <summary>Spec 006 FB-12: Serien als Bonus ohne Verlust.</summary>
    public class StreaksTests
    {
        [Test]
        public void Recall_CountsFirstTryAnswersInARow_AndKeepsTheBest()
        {
            var s = new Streaks();
            s.RecordRecall(true);
            s.RecordRecall(true);
            s.RecordRecall(true);
            Assert.AreEqual(3, s.RecallRun);
            s.RecordRecall(false);
            Assert.AreEqual(0, s.RecallRun);
            Assert.AreEqual(3, s.RecallBest, "Der Bestwert geht nicht verloren.");
            s.RecordRecall(true);
            Assert.AreEqual(1, s.RecallRun);
            Assert.AreEqual(3, s.RecallBest);
        }

        [Test]
        public void Stars_ReplayClosesAGap_AndNeverLowersAScore()
        {
            var s = new Streaks();
            s.RecordMinigame("mg1", 2);
            s.RecordMinigame("mg2", 0);
            s.RecordMinigame("mg3", 1);
            Assert.AreEqual(1, s.StarRun);
            Assert.AreEqual(3, s.TotalStars);
            s.RecordMinigame("mg2", 3);
            Assert.AreEqual(3, s.StarRun);
            Assert.AreEqual(6, s.TotalStars);
            s.RecordMinigame("mg1", 0);
            Assert.AreEqual(6, s.TotalStars, "Eine schwächere Wiederholung nimmt nichts weg.");
            Assert.AreEqual(3, s.MinigamesPlayed);
        }
    }
}
