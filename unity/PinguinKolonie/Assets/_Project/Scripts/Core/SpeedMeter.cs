using System.Diagnostics;
using UnityEngine;
using UnityEngine.UI;

namespace SFE.Game
{
    /// <summary>
    /// Läuft das Spiel flüssig? (ADR-43) Zwei Aufgaben: Taste F8 blendet links am Rand eine Messanzeige ein (nur zum
    /// Testen), und wenn es dauerhaft ruckelt, schaltet das Spiel einmal von selbst auf „Sparsam“ und sagt Bescheid. Wer die
    /// Bildqualität selbst gewählt hat (<see cref="Settings.QualityChosen"/>), behält sie.
    /// </summary>
    public sealed class SpeedMeter
    {
        private const float RefreshSeconds = 0.5f, ToastSeconds = 8f;

        private static int _busyFrame = -10;

        private readonly GameData _data;
        private readonly Hud _hud;
        private readonly FrameWatch _watch = new FrameWatch();
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly float _buildSeconds;

        private GameObject _panel;
        private Text _text;
        private float _refresh, _sceneSeconds, _blackSeconds;
        private bool _wasFading, _high, _switched;

        /// <param name="buildSeconds">So lange hat der Aufbau der Welt beim Start gedauert.</param>
        public SpeedMeter(GameData data, Hud hud, float buildSeconds)
        {
            _data = data;
            _hud = hud;
            _buildSeconds = buildSeconds;
            _high = Settings.HighQuality;
        }

        /// <summary>
        /// In diesem Bild rechnet das Spiel absichtlich mit voller Kraft (Lauf des Polar-Express). Dann ist die niedrige
        /// Bildrate kein Zeichen für eine zu hohe Bildqualität.
        /// </summary>
        public static void Busy() => _busyFrame = Time.frameCount;

        public void Tick()
        {
            float seconds = (float)_clock.Elapsed.TotalSeconds; // eigene Uhr: Time.deltaTime ist bei Rucklern gekappt
            _clock.Restart();

            bool fading = _hud.Fading;
            if (fading) _blackSeconds = _wasFading ? Mathf.Max(_blackSeconds, seconds) : 0f;
            else if (_wasFading) { _sceneSeconds = _blackSeconds; _watch.Reset(); }
            _wasFading = fading;
            if (_high != Settings.HighQuality) { _high = Settings.HighQuality; _watch.Reset(); }

            // Busy meldet sich nach diesem Tick im selben Bild; gemessen wird hier das vorige.
            bool computing = Time.frameCount - _busyFrame <= 1;
            bool slow = _watch.Frame(seconds, !fading && !computing && !_hud.PopupOpen && !_hud.NotebookOpen);
            if (slow && Settings.HighQuality && !Settings.QualityChosen && !_switched)
            {
                _switched = true;
                Settings.HighQuality = false;
                _hud.Toast(_data.Ui("qualityLowered"), ToastSeconds);
            }

            if (InputHelper.MeterPressed) Toggle();
            _refresh -= seconds;
            if (_panel == null || !_panel.activeSelf || _refresh > 0f) return;
            _refresh = RefreshSeconds;
            _text.text = _data.Ui("meterText", Whole(_watch.Fps), Whole(_watch.Lowest), Fraction(_watch.Longest),
                _data.Ui(Settings.HighQuality ? "settingQualityHigh" : "settingQualityLow"), Fraction(_sceneSeconds), Fraction(_buildSeconds));
        }

        private void Toggle()
        {
            _refresh = 0f;
            if (_panel != null) { _panel.SetActive(!_panel.activeSelf); return; }
            // Eigene Leinwand über allem, damit sie auch auf Titel und Fenstern zu sehen ist. Klicks gehen hindurch.
            var canvas = UIKit.CreateCanvas("SpeedMeter", 100);
            _panel = canvas.gameObject;
            var box = UIKit.Board(canvas.transform, Palette.PanelSoft, "Meter");
            box.raycastTarget = false;
            UIKit.PlaceFixed(box.rectTransform, new Vector2(0, 0.5f), new Vector2(230, 0), new Vector2(430, 220));
            _text = UIKit.Label(box.transform, "", 22, Palette.TextLight, TextAnchor.MiddleLeft);
            _text.raycastTarget = false;
            UIKit.Place(_text.rectTransform, 0, 0, 1, 1, 20, 8, 12, 8);
        }

        private static string Whole(float value) => value > 0f ? value.ToString("N0", GameData.German) : "–";
        private static string Fraction(float value) => value > 0f ? value.ToString("N2", GameData.German) : "–";
    }
}
