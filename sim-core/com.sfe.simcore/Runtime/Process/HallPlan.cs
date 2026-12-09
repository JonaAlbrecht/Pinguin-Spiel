namespace SFE.SimCore.Process
{
    /// <summary>
    /// „Planen vor dem Bauen“ in MG3 (Spec 006 FB-09, Interview Stefan L3 Frontloading): Solange die Halle nur im
    /// Computer steht, kostet Umstellen nichts. Nach „Halle bauen“ kostet jede Änderung Muscheln je geändertem Feld und
    /// Tage Stillstand. Spielwerte, keine Physik – darum ohne Python-Referenz (wie <see cref="CostBook"/>, ADR-09).
    /// </summary>
    public sealed class HallPlan
    {
        public readonly int CostPerChangedTile;
        public readonly int StandstillDaysPerRebuild;

        public bool Built { get; private set; }
        /// <summary>Wie oft nach dem Bau umgebaut wurde.</summary>
        public int Rebuilds { get; private set; }
        public int StandstillDays { get; private set; }
        public int RebuildCost { get; private set; }

        private string[] _built;

        public HallPlan(int costPerChangedTile, int standstillDaysPerRebuild)
        {
            CostPerChangedTile = costPerChangedTile;
            StandstillDaysPerRebuild = standstillDaysPerRebuild;
        }

        public void Build(string[] rows)
        {
            Built = true;
            _built = (string[])rows.Clone();
        }

        /// <summary>Felder, die sich zwischen zwei Aufbauten unterscheiden.</summary>
        public static int ChangedTiles(string[] a, string[] b)
        {
            int n = 0;
            int rows = System.Math.Max(a.Length, b.Length);
            for (int y = 0; y < rows; y++)
            {
                string ra = y < a.Length ? a[y] : "", rb = y < b.Length ? b[y] : "";
                int cols = System.Math.Max(ra.Length, rb.Length);
                for (int x = 0; x < cols; x++)
                {
                    char ca = x < ra.Length ? ra[x] : '\0', cb = x < rb.Length ? rb[x] : '\0';
                    if (ca != cb) n++;
                }
            }
            return n;
        }

        /// <summary>Was eine Änderung jetzt kosten würde – vor dem Bau immer nichts.</summary>
        public int CostOf(string[] rows) => Built ? ChangedTiles(_built, rows) * CostPerChangedTile : 0;

        /// <summary>
        /// Der Aufbau wird gerechnet. Vor dem Bau: kostenlos (Rückgabe 0). Nach dem Bau und mit Änderung: ein Umbau –
        /// Muscheln und Stillstand werden gebucht, der neue Aufbau gilt als gebaut. Rückgabe: geänderte Felder.
        /// </summary>
        public int Apply(string[] rows)
        {
            if (!Built) return 0;
            int changed = ChangedTiles(_built, rows);
            if (changed == 0) return 0;
            Rebuilds++;
            StandstillDays += StandstillDaysPerRebuild;
            RebuildCost += changed * CostPerChangedTile;
            _built = (string[])rows.Clone();
            return changed;
        }
    }
}
