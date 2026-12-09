using System;
using System.Collections.Generic;
using SFE.SimCore.Data;

namespace SFE.SimCore.Thermal
{
    /// <summary>
    /// „Modell abgleichen“ in MG1 (Spec 006 FB-03, Interview Stefan L1): Theo hat an den Iglus einer kleinen Siedlung
    /// gemessen; ZWILLI rechnet dieselbe Siedlung mit mehreren Windstärken. Nur bei der passenden Stärke liegen Rechnung
    /// und Messung beieinander. Die Messwerte sind Daten aus dem Level-JSON (Block <c>calibration</c>), nicht aus dem
    /// Modell gerechnet – sonst wäre der Abgleich zirkulär. Identisch zu <c>sim-reference/simref/settlement_calibration.py</c>.
    /// </summary>
    public sealed class SettlementCalibrationLesson
    {
        /// <summary>Schlüssel der „Was wäre, wenn …“-Siedlung, an der Theo gemessen hat.</summary>
        public string TilesFrom;
        public double[] Winds;
        /// <summary>Theos Messung je Iglu, zeilenweise von Nordwest.</summary>
        public double[] Measured;
        /// <summary>So weit darf jedes Iglu höchstens danebenliegen, damit die Rechnung „passt“.</summary>
        public double Tolerance;

        /// <summary>Liest den Block <c>calibration</c> des Siedlungs-Levels; null, wenn er fehlt.</summary>
        public static SettlementCalibrationLesson FromLevel(Dictionary<string, object> level)
        {
            if (!level.Has("calibration")) return null;
            var c = level.Obj("calibration");
            return new SettlementCalibrationLesson
            {
                TilesFrom = c.Str("tilesFrom"),
                Winds = MiniJson.NumArray(c.Arr("winds")),
                Measured = MiniJson.NumArray(c.Arr("measured")),
                Tolerance = c.Num("tolerance"),
            };
        }
    }

    /// <summary>ZWILLIS Rechnung für eine Windstärke, verglichen mit Theos Messung.</summary>
    public sealed class CalibrationPrediction
    {
        public double Wind;
        /// <summary>Zellindizes der Iglus (gleiche Reihenfolge wie die Messung).</summary>
        public int[] Cells;
        public double[] Igloos;
        public double MeanDeviation;
        public double MaxDeviation;
        /// <summary>Jedes Iglu liegt höchstens <see cref="SettlementCalibrationLesson.Tolerance"/> neben der Messung.</summary>
        public bool Fits;
        /// <summary>Das ganze Temperaturfeld, fürs Wärmebild.</summary>
        public double[] Temperatures;
    }

    public static class SettlementCalibration
    {
        public static string[] Tiles(SettlementLevel level)
        {
            var lesson = level.Calibration ?? throw new InvalidOperationException("Level hat keinen Block 'calibration'.");
            if (!level.WhatIf.TryGetValue(lesson.TilesFrom, out var w))
                throw new ArgumentException($"calibration.tilesFrom '{lesson.TilesFrom}' fehlt in whatIf.");
            return w.Tiles;
        }

        /// <summary>Rechnet die Abgleich-Siedlung mit einer Windstärke (sonst unverändertes Modell).</summary>
        public static CalibrationPrediction Predict(SettlementLevel level, SettlementMaterialSet mats, double wind)
        {
            var lesson = level.Calibration ?? throw new InvalidOperationException("Level hat keinen Block 'calibration'.");
            var grid = SettlementGrid.FromRows(Tiles(level));
            var cells = new List<int>();
            for (int i = 0; i < grid.CellCount; i++) if (grid[i] == Cell.Igloo) cells.Add(i);
            if (cells.Count != lesson.Measured.Length)
                throw new ArgumentException($"{cells.Count} Iglus, aber {lesson.Measured.Length} Messwerte.");

            var windLevel = level.With(new Dictionary<string, object> { { "wind", wind } });
            var sim = new SettlementSimulation(grid, windLevel, mats);
            sim.RunToEnd();
            var p = new CalibrationPrediction
            {
                Wind = wind,
                Cells = cells.ToArray(),
                Igloos = new double[cells.Count],
                Temperatures = (double[])sim.Temperatures.Clone(),
            };
            double sum = 0, max = 0;
            for (int k = 0; k < cells.Count; k++)
            {
                p.Igloos[k] = sim.Temperatures[cells[k]];
                double d = Math.Abs(p.Igloos[k] - lesson.Measured[k]);
                sum += d;
                if (d > max) max = d;
            }
            p.MeanDeviation = sum / cells.Count;
            p.MaxDeviation = max;
            p.Fits = max <= lesson.Tolerance;
            return p;
        }

        /// <summary>Eine Rechnung je Kärtchen (Windstärken aus dem Level).</summary>
        public static CalibrationPrediction[] PredictAll(SettlementLevel level, SettlementMaterialSet mats)
        {
            var winds = level.Calibration.Winds;
            var result = new CalibrationPrediction[winds.Length];
            for (int i = 0; i < winds.Length; i++) result[i] = Predict(level, mats, winds[i]);
            return result;
        }
    }
}
