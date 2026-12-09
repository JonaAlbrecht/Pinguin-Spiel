namespace SFE.SimCore.Process
{
    /// <summary>
    /// ZWILLIS Erkenntnis nach den Sternen in MG3 (Spec 006 FB-10, Interview Stefan L2): Welche Station arbeitet fast
    /// ununterbrochen (der Engpass), und welche wartet am meisten? Abgeleitet aus der Auslastung eines gerechneten Tages
    /// (<see cref="DayResult.Utilization"/>, gegen die Python-Referenz geprüft) – nicht fest getextet.
    /// </summary>
    public struct FactoryInsight
    {
        public int Busiest;
        /// <summary>Anteil der Schicht, in dem die Engpass-Station arbeitet (0…1).</summary>
        public double BusyShare;
        public int Idlest;
        /// <summary>Anteil der Schicht, in dem die ruhigste Station wartet (0…1).</summary>
        public double IdleShare;

        /// <summary>false, wenn es weniger als zwei Stationen gibt – dann gibt es nichts zu vergleichen.</summary>
        public static bool TryFrom(DayResult day, out FactoryInsight insight)
        {
            insight = default;
            var u = day?.Utilization;
            if (u == null || u.Length < 2) return false;
            int busiest = day.Bottleneck >= 0 ? day.Bottleneck : 0;
            int idlest = busiest == 0 ? 1 : 0;
            for (int s = 0; s < u.Length; s++)
                if (s != busiest && u[s] < u[idlest]) idlest = s;
            insight = new FactoryInsight { Busiest = busiest, BusyShare = u[busiest], Idlest = idlest, IdleShare = 1.0 - u[idlest] };
            return true;
        }
    }
}
