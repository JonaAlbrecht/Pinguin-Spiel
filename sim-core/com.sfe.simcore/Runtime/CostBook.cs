using System.Collections.Generic;

namespace SFE.SimCore
{
    /// <summary>
    /// Klaras Kostenbuch „Je später, desto teurer“ (Spec 006 FB-05, Interview Stefan L3, Lernziel 6): je Minigame,
    /// wie oft im Computer geändert wurde (fast umsonst) und was der Umbau nach dem Bau gekostet hat (Kalles Versuch,
    /// in Tagen Bauzeit). Spielwerte, keine Siemens-Zahlen. Keine Physik – darum ohne Python-Referenz (ADR-09).
    /// </summary>
    public sealed class CostBook
    {
        public sealed class Entry
        {
            public string Minigame;
            /// <summary>Simulationen im Computer, jede zählt – auch verworfene Varianten.</summary>
            public int ComputerRuns;
            /// <summary>Tage Bauzeit, die ein Umbau in echt gekostet hat.</summary>
            public int RebuildDays;
            /// <summary>Tage Stillstand durch eigene Umbauten nach „Halle bauen“ (Spec 006 FB-09).</summary>
            public int OwnRebuildDays;
            /// <summary>Was die eigenen Umbauten gekostet haben (Muscheln in MG3).</summary>
            public int OwnRebuildCost;
        }

        private readonly List<Entry> _entries = new List<Entry>();

        /// <summary>In der Reihenfolge, in der die Minigames zum ersten Mal etwas eingetragen haben.</summary>
        public IReadOnlyList<Entry> Entries => _entries;

        public Entry For(string minigame)
        {
            foreach (var e in _entries) if (e.Minigame == minigame) return e;
            var n = new Entry { Minigame = minigame };
            _entries.Add(n);
            return n;
        }

        public void RecordComputerRun(string minigame) => For(minigame).ComputerRuns++;

        /// <summary>
        /// Kalles Umbau. Beim erneuten Spielen eines Minigames sieht man Kalles Versuch noch einmal; er wird nur einmal
        /// gebucht, sonst wüchse die Rechnung mit jedem Neustart.
        /// </summary>
        public void RecordRebuild(string minigame, int days)
        {
            var e = For(minigame);
            if (e.RebuildDays == 0 && days > 0) e.RebuildDays = days;
        }

        /// <summary>Eigener Umbau nach dem Bau: zählt jedes Mal, anders als Kalles einmaliger Versuch.</summary>
        public void RecordOwnRebuild(string minigame, int days, int cost)
        {
            var e = For(minigame);
            if (days > 0) e.OwnRebuildDays += days;
            if (cost > 0) e.OwnRebuildCost += cost;
        }

        public int TotalComputerRuns
        {
            get { int n = 0; foreach (var e in _entries) n += e.ComputerRuns; return n; }
        }

        public int TotalRebuildDays
        {
            get { int n = 0; foreach (var e in _entries) n += e.RebuildDays + e.OwnRebuildDays; return n; }
        }
    }
}
