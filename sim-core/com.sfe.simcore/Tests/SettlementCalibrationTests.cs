using System.Collections.Generic;
using NUnit.Framework;
using SFE.SimCore.Data;
using SFE.SimCore.Thermal;

namespace SFE.SimCore.Tests
{
    /// <summary>
    /// „Modell abgleichen“ (Spec 006 FB-03/FB-04): dieselben Zahlen wie die Python-Referenz (Golden
    /// <c>calibration_settlement</c>), und nur der echte Wind passt zu Theos Messung.
    /// </summary>
    public class SettlementCalibrationTests
    {
        private static SettlementLevel Level =>
            SettlementLevel.FromJson(TestPaths.Read(TestPaths.Data("Levels/MG1_Huddle_Settlement.json")));

        private static SettlementMaterialSet Materials =>
            SettlementMaterialSet.FromJson(TestPaths.Read(TestPaths.Data("Materials/materials_settlement_v1.json")));

        [Test]
        public void Calibration_MatchesPythonReference()
        {
            var g = MiniJson.ParseObject(TestPaths.Read(TestPaths.Golden("thermal/calibration_settlement.json")));
            double tol = g.Num("tolerance");
            var level = Level;
            CollectionAssert.AreEqual(MiniJson.NumArray(g.Arr("measured")), level.Calibration.Measured);
            var cells = MiniJson.NumArray(g.Arr("cells"));
            var expected = g.Arr("predictions");
            var actual = SettlementCalibration.PredictAll(level, Materials);
            Assert.AreEqual(expected.Count, actual.Length);
            for (int w = 0; w < actual.Length; w++)
            {
                var e = (Dictionary<string, object>)expected[w];
                Assert.AreEqual(e.Num("wind"), actual[w].Wind);
                var igloos = MiniJson.NumArray(e.Arr("igloos"));
                for (int k = 0; k < cells.Length; k++)
                {
                    Assert.AreEqual((int)cells[k], actual[w].Cells[k], "Iglu-Reihenfolge");
                    Assert.AreEqual(igloos[k], actual[w].Igloos[k], tol * System.Math.Max(1.0, System.Math.Abs(igloos[k])), $"Wind {actual[w].Wind}, Iglu {k}");
                }
                Assert.AreEqual(e.Num("meanDeviation"), actual[w].MeanDeviation, tol * 10, "mittlerer Abstand");
                Assert.AreEqual(e.Num("maxDeviation"), actual[w].MaxDeviation, tol * 10, "größter Abstand");
                Assert.AreEqual((bool)e["fits"], actual[w].Fits, $"passt bei Wind {actual[w].Wind}");
            }
        }

        [Test]
        public void Calibration_OnlyTheRealWindFits()
        {
            var level = Level;
            var fitting = new List<double>();
            foreach (var p in SettlementCalibration.PredictAll(level, Materials))
            {
                if (p.Fits) fitting.Add(p.Wind);
                else Assert.Greater(p.MeanDeviation, 2.0, $"Wind {p.Wind} liegt nicht sichtbar daneben");
            }
            CollectionAssert.AreEqual(new[] { level.Wind }, fitting);
        }

        [Test]
        public void Calibration_IsNotTheExampleSolution()
        {
            var level = Level;
            CollectionAssert.AreNotEqual(level.HintTiles, SettlementCalibration.Tiles(level));
        }
    }
}
