using System.Collections.Generic;

namespace SFE.SimCore
{
    /// <summary>
    /// Serien als Bonus ohne Verlust (Spec 006 FB-12, Interview Stefan L5, docs/01 Entscheidung 4): richtige Antworten in
    /// „Kurz nachgedacht“ beim ersten Versuch hintereinander und Minigames mit Stern hintereinander. Es gibt keine
    /// Punkte, die man verliert, und keine Tages-Serie: Der Bestwert bleibt, und ein wiederholtes Minigame mit Stern
    /// schließt eine Lücke in der Sterne-Serie. Keine Physik – darum ohne Python-Referenz (ADR-09).
    /// </summary>
    public sealed class Streaks
    {
        /// <summary>Richtig beim ersten Versuch, hintereinander.</summary>
        public int RecallRun { get; private set; }
        public int RecallBest { get; private set; }

        private readonly List<string> _order = new List<string>();
        private readonly Dictionary<string, int> _stars = new Dictionary<string, int>();

        public void RecordRecall(bool firstTry)
        {
            if (!firstTry) { RecallRun = 0; return; }
            RecallRun++;
            if (RecallRun > RecallBest) RecallBest = RecallRun;
        }

        /// <summary>Ein Minigame ist fertig; es zählt die beste Wertung, auch über Wiederholungen hinweg.</summary>
        public void RecordMinigame(string id, int stars)
        {
            if (!_stars.TryGetValue(id, out int old)) { _order.Add(id); old = 0; }
            _stars[id] = stars > old ? stars : old;
        }

        /// <summary>Alle gesammelten Sterne (je Minigame die beste Wertung).</summary>
        public int TotalStars
        {
            get { int n = 0; foreach (var kv in _stars) n += kv.Value; return n; }
        }

        public int MinigamesPlayed => _order.Count;

        /// <summary>Längste Folge von Minigames (in der Reihenfolge des ersten Spielens) mit mindestens einem Stern.</summary>
        public int StarRun
        {
            get
            {
                int best = 0, run = 0;
                foreach (var id in _order)
                {
                    run = _stars[id] >= 1 ? run + 1 : 0;
                    if (run > best) best = run;
                }
                return best;
            }
        }
    }
}
