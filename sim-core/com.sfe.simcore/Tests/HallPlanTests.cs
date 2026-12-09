using NUnit.Framework;
using SFE.SimCore.Process;

namespace SFE.SimCore.Tests
{
    /// <summary>Spec 006 FB-09: Vor dem Bau ist Umstellen kostenlos, danach kostet jede Änderung.</summary>
    public class HallPlanTests
    {
        private static readonly string[] A = { "D.S.F", "..P.T" };
        private static readonly string[] B = { "D.SBF", "...PT" };

        [Test]
        public void BeforeBuilding_ChangesAreFree()
        {
            var h = new HallPlan(50, 1);
            Assert.AreEqual(0, h.CostOf(B));
            Assert.AreEqual(0, h.Apply(A));
            Assert.AreEqual(0, h.Apply(B));
            Assert.AreEqual(0, h.Rebuilds);
            Assert.AreEqual(0, h.StandstillDays);
            Assert.AreEqual(0, h.RebuildCost);
        }

        [Test]
        public void AfterBuilding_EachChangeCostsShellsAndStandstill()
        {
            var h = new HallPlan(50, 1);
            h.Build(A);
            Assert.AreEqual(3, HallPlan.ChangedTiles(A, B));
            Assert.AreEqual(150, h.CostOf(B));
            Assert.AreEqual(3, h.Apply(B));
            Assert.AreEqual(1, h.Rebuilds);
            Assert.AreEqual(1, h.StandstillDays);
            Assert.AreEqual(150, h.RebuildCost);
            // Unverändert noch einmal rechnen kostet nichts; der Umbau gilt jetzt als gebaut.
            Assert.AreEqual(0, h.Apply(B));
            Assert.AreEqual(1, h.Rebuilds);
            // Zurückbauen ist wieder ein Umbau.
            Assert.AreEqual(3, h.Apply(A));
            Assert.AreEqual(2, h.StandstillDays);
            Assert.AreEqual(300, h.RebuildCost);
        }

        [Test]
        public void Level_HasRebuildPrices()
        {
            var level = ProcessLevel.FromJson(TestPaths.Read(TestPaths.Data("Levels/MG3_Fischfabrik.json")));
            Assert.Greater(level.RebuildCostPerTile, 0);
            Assert.Greater(level.StandstillDaysPerRebuild, 0);
        }

        [Test]
        public void CostBook_CountsOwnRebuildsBesideKalle()
        {
            var book = new CostBook();
            book.RecordRebuild("mg3", 2);
            book.RecordOwnRebuild("mg3", 1, 80);
            book.RecordOwnRebuild("mg3", 1, 80);
            book.RecordRebuild("mg3", 2);
            Assert.AreEqual(2, book.For("mg3").RebuildDays);
            Assert.AreEqual(2, book.For("mg3").OwnRebuildDays);
            Assert.AreEqual(160, book.For("mg3").OwnRebuildCost);
            Assert.AreEqual(4, book.TotalRebuildDays);
        }
    }
}
