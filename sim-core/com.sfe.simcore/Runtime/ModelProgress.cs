namespace SFE.SimCore
{
    /// <summary>
    /// ZWILLIS Modell entsteht (Spec 006 FB-02, Interview Stefan L2, Lernziel 4): Die ersten Schritte eines Minigames
    /// bauen das Modell auf (Mühe am Anfang), danach wird es für jede Variante wiederverwendet (fast umsonst).
    /// </summary>
    public sealed class ModelProgress
    {
        private readonly bool[] _done;

        public ModelProgress(int parts) { _done = new bool[parts]; }

        public int Parts => _done.Length;
        public bool IsDone(int part) => _done[part];

        public int DoneCount
        {
            get { int n = 0; foreach (bool d in _done) if (d) n++; return n; }
        }

        /// <summary>Alle Teile fertig: ab jetzt rechnet ZWILLI jede Variante in Sekunden.</summary>
        public bool IsReady => DoneCount == _done.Length;

        /// <summary>Wie viele Varianten mit dem fertigen Modell gerechnet wurden, jede zählt.</summary>
        public int Variants { get; private set; }

        /// <summary>Markiert einen Teil als fertig. true, wenn das Modell genau damit fertig wurde (einmaliges Signal).</summary>
        public bool Complete(int part)
        {
            if (_done[part]) return false;
            _done[part] = true;
            return IsReady;
        }

        /// <summary>Zählt eine gerechnete Variante. Vor dem fertigen Modell gibt es nichts zu zählen.</summary>
        public void RecordVariant()
        {
            if (IsReady) Variants++;
        }
    }
}
