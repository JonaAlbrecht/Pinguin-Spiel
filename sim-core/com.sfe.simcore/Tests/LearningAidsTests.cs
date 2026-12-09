using NUnit.Framework;

namespace SFE.SimCore.Tests
{
    /// <summary>Kostenbuch und Modell-Fortschritt (Spec 006 FB-02, FB-05): Spielregeln ohne Physik.</summary>
    public class LearningAidsTests
    {
        [Test]
        public void CostBook_CountsEveryComputerRunAndSumsOverMinigames()
        {
            var book = new CostBook();
            book.RecordComputerRun("mg1");
            book.RecordComputerRun("mg1");
            book.RecordComputerRun("mg1");
            book.RecordComputerRun("mg3");
            Assert.AreEqual(3, book.For("mg1").ComputerRuns);
            Assert.AreEqual(4, book.TotalComputerRuns);
        }

        [Test]
        public void CostBook_BooksKallesRebuildOnlyOnce()
        {
            var book = new CostBook();
            book.RecordRebuild("mg1", 30);
            book.RecordRebuild("mg1", 30); // Minigame nochmal gespielt
            book.RecordRebuild("mg2", 5);
            Assert.AreEqual(30, book.For("mg1").RebuildDays);
            Assert.AreEqual(35, book.TotalRebuildDays);
        }

        [Test]
        public void CostBook_KeepsTheOrderOfTheMinigames()
        {
            var book = new CostBook();
            book.RecordRebuild("mg2", 5);
            book.RecordComputerRun("mg1");
            Assert.AreEqual("mg2", book.Entries[0].Minigame);
            Assert.AreEqual("mg1", book.Entries[1].Minigame);
        }

        [Test]
        public void ModelProgress_IsReadyOnlyWhenEveryPartIsDone_AndSignalsOnce()
        {
            var m = new ModelProgress(3);
            Assert.IsFalse(m.Complete(0));
            Assert.IsFalse(m.Complete(2));
            Assert.IsFalse(m.IsReady);
            Assert.IsTrue(m.Complete(1), "das letzte Teil meldet „Modell fertig“");
            Assert.IsFalse(m.Complete(1), "nur einmal");
            Assert.IsTrue(m.IsReady);
        }

        [Test]
        public void ModelProgress_CountsVariantsOnlyWithAFinishedModel()
        {
            var m = new ModelProgress(2);
            m.RecordVariant();
            Assert.AreEqual(0, m.Variants);
            m.Complete(0);
            m.Complete(1);
            m.RecordVariant();
            m.RecordVariant();
            Assert.AreEqual(2, m.Variants);
        }
    }
}
