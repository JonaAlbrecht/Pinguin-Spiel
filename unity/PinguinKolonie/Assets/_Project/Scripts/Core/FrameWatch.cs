namespace SFE.Game
{
    /// <summary>
    /// Zählt Bilder je Sekunde und merkt, wenn das Spiel dauerhaft zu langsam läuft (ADR-43). Reine Rechnung ohne Unity –
    /// gefüttert wird sie von <see cref="SpeedMeter"/>. Einzelne Ruckler zählen nicht: Es muss über
    /// <see cref="Window"/> Sekunden im Mittel unter <see cref="Limit"/> Bildern liegen.
    /// </summary>
    public sealed class FrameWatch
    {
        /// <summary>So viele Sekunden am Stück werden gemittelt.</summary>
        public const float Window = 5f;
        /// <summary>
        /// Knapp unter dem Mindestziel von 30 Bildern (docs/04): Browser im Energiesparmodus und Bildschirme mit halbem Takt
        /// zeigen rund 30 mit Schwankungen, das ist noch in Ordnung.
        /// </summary>
        public const float Limit = 28f;
        /// <summary>Nach Start, Szenenwechsel und Pausen erst abwarten: Da laden Bilder und Oberflächen nach.</summary>
        public const float Settle = 3f;
        /// <summary>Längere Bilder sind eine Unterbrechung (Fenster verschoben, Browser-Reiter im Hintergrund), kein Ruckeln.</summary>
        public const float Interruption = 0.9f;

        private float _settle = Settle, _second, _window;
        private int _secondFrames, _windowFrames;

        /// <summary>Bilder in der letzten vollen Sekunde (0 = noch nichts gemessen).</summary>
        public float Fps { get; private set; }
        /// <summary>Schlechteste Sekunde seit <see cref="Reset"/> (0 = noch nichts gemessen).</summary>
        public float Lowest { get; private set; }
        /// <summary>Längstes einzelnes Bild seit <see cref="Reset"/>, in Sekunden.</summary>
        public float Longest { get; private set; }

        /// <summary>Neue Szene oder neue Bildqualität: Bestwerte vergessen und wieder abwarten.</summary>
        public void Reset()
        {
            Lowest = Longest = 0f;
            Pause();
        }

        /// <summary>
        /// Ein Bild ist fertig. <paramref name="counts"/> = false, solange die Bildrate nichts über den Rechner sagt (Blende,
        /// offenes Fenster, laufende Rechnung). Gibt true zurück, wenn es <see cref="Window"/> Sekunden lang zu langsam war.
        /// </summary>
        public bool Frame(float seconds, bool counts)
        {
            _second += seconds;
            _secondFrames++;
            bool fullSecond = _second >= 1f;
            if (fullSecond)
            {
                Fps = _secondFrames / _second;
                _second = 0f;
                _secondFrames = 0;
            }

            if (!counts || seconds > Interruption) { Pause(); return false; }
            if (_settle > 0f) { _settle -= seconds; return false; }

            if (seconds > Longest) Longest = seconds;
            if (fullSecond && (Lowest <= 0f || Fps < Lowest)) Lowest = Fps;
            _window += seconds;
            _windowFrames++;
            if (_window < Window) return false;
            bool slow = _windowFrames / _window < Limit;
            _window = 0f;
            _windowFrames = 0;
            return slow;
        }

        private void Pause()
        {
            _settle = Settle;
            _window = 0f;
            _windowFrames = 0;
        }
    }
}
