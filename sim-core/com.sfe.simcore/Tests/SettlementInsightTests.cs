using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SFE.SimCore.Data;
using SFE.SimCore.Thermal;

namespace SFE.SimCore.Tests
{
    /// <summary>ZWILLIS Erkenntnis nach den Sternen (Spec 006 FB-10): dieselben Zahlen wie die Python-Referenz.</summary>
    public class SettlementInsightTests
    {
        private static SettlementLevel Level =>
            SettlementLevel.FromJson(TestPaths.Read(TestPaths.Data("Levels/MG1_Huddle_Settlement.json")));

        private static SettlementMaterialSet Materials =>
            SettlementMaterialSet.FromJson(TestPaths.Read(TestPaths.Data("Materials/materials_settlement_v1.json")));

        public static IEnumerable<string> Cases()
        {
            foreach (var f in Directory.GetFiles(TestPaths.Golden("thermal"), "insight_*.json"))
                yield return Path.GetFileNameWithoutExtension(f);
        }

        [TestCaseSource(nameof(Cases))]
        public void Insight_MatchesPythonReference(string name)
        {
            var g = MiniJson.ParseObject(TestPaths.Read(TestPaths.Golden($"thermal/{name}.json")));
            double tol = g.Num("tolerance");
            var r = SettlementInsight.Compute(SettlementGrid.FromRows(g.StrArray("tiles")), Level, Materials);
            Assert.AreEqual(g.Int("igloos"), r.Igloos);
            Assert.AreEqual(g.Int("walls"), r.Walls);
            Assert.AreEqual(g.Int("lanterns"), r.Lanterns);
            Assert.AreEqual(g.Num("wallGain"), r.WallGain, tol * System.Math.Max(1.0, System.Math.Abs(g.Num("wallGain"))), "Wälle");
            Assert.AreEqual(g.Num("lanternGain"), r.LanternGain, tol * System.Math.Max(1.0, System.Math.Abs(g.Num("lanternGain"))), "Laterne");
            Assert.AreEqual(g.Num("lanternsLikeWalls"), r.LanternsLikeWalls, 1e-5, "Laternen wie Wälle");
        }

        [Test]
        public void Insight_HasGoldenCases()
        {
            CollectionAssert.IsNotEmpty(Cases());
        }
    }
}
