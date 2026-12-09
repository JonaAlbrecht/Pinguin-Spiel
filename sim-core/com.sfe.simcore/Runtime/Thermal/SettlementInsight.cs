using System.Collections.Generic;

namespace SFE.SimCore.Thermal
{
    /// <summary>
    /// ZWILLIS Erkenntnis nach den Sternen in MG1 (Spec 006 FB-10, Interview Stefan L2): Simulation liefert mehr als
    /// „geschafft / nicht geschafft“. Die Siedlung des Spielers wird zusätzlich ohne ihre Schneewälle und je einmal ohne
    /// jede einzelne Laterne gerechnet (Gleichgewicht ohne Schmelzen). Identisch zu
    /// <c>sim-reference/simref/settlement_insight.py</c>.
    /// </summary>
    public sealed class SettlementInsight
    {
        public int Igloos, Walls, Lanterns;
        /// <summary>So viel Grad wärmer sind die Iglus im Mittel durch alle Schneewälle zusammen.</summary>
        public double WallGain;
        /// <summary>So viel Grad bringt eine Laterne den Iglus im Mittel.</summary>
        public double LanternGain;
        /// <summary>So viele Laternen bringen zusammen so viel wie alle Wälle (0 ohne Wälle).</summary>
        public double LanternsLikeWalls;

        public static SettlementInsight Compute(SettlementGrid grid, SettlementLevel level, SettlementMaterialSet mats)
        {
            var igloos = new List<int>();
            var walls = new List<int>();
            var lanterns = new List<int>();
            for (int i = 0; i < grid.CellCount; i++)
            {
                if (grid[i] == Cell.Igloo) igloos.Add(i);
                else if (grid[i] == Cell.Wall) walls.Add(i);
                else if (grid[i] == Cell.Lantern) lanterns.Add(i);
            }
            var r = new SettlementInsight { Igloos = igloos.Count, Walls = walls.Count, Lanterns = lanterns.Count };
            if (igloos.Count == 0) return r;

            var noMelt = level.With(new Dictionary<string, object> { { "maxMeltPasses", 0 } });
            double baseT = MeanIgloo(grid, noMelt, mats, igloos);
            if (walls.Count > 0) r.WallGain = baseT - MeanIgloo(Without(grid, walls), noMelt, mats, igloos);
            if (lanterns.Count > 0)
            {
                double sum = 0;
                foreach (int c in lanterns) sum += baseT - MeanIgloo(Without(grid, new List<int> { c }), noMelt, mats, igloos);
                r.LanternGain = sum / lanterns.Count;
            }
            r.LanternsLikeWalls = r.LanternGain > 0 ? r.WallGain / r.LanternGain : 0.0;
            return r;
        }

        private static SettlementGrid Without(SettlementGrid grid, List<int> cells)
        {
            var g = grid.Clone();
            foreach (int c in cells) g[c] = Cell.Ice;
            return g;
        }

        private static double MeanIgloo(SettlementGrid grid, SettlementLevel level, SettlementMaterialSet mats, List<int> igloos)
        {
            var sim = new SettlementSimulation(grid, level, mats);
            sim.RunToEnd();
            double sum = 0;
            foreach (int i in igloos) sum += sim.Temperatures[i];
            return sum / igloos.Count;
        }
    }
}
