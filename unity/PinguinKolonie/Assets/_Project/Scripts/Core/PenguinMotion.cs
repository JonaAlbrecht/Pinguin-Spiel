using UnityEngine;
using M = SFE.Game.ArtStyle.Motion;

namespace SFE.Game
{
    /// <summary>
    /// Bewegung eines Pinguins (ADR-38): atmen, blinzeln, umsehen, Flügel ausschütteln, watscheln mit Schritten und beim
    /// Sprechen gestikulieren. Sitzt an jeder Figur (<see cref="PenguinFigure"/>) und merkt selbst, was zu tun ist: Läuft die
    /// Figur, sieht sie das an ihrem Ort; spricht sie, meldet es das <see cref="Hud"/> über <see cref="Speak"/>.
    /// Kein Skelett, keine Animationsdateien: Flügel und Füße sind eigene Teile mit Drehpunkt an Schulter und Ferse, Lider und
    /// Schnabel wechseln zwischen fertigen Formen – das kostet keinen Zeichenaufruf. Werte in <see cref="ArtStyle.Motion"/>.
    /// </summary>
    public sealed class PenguinMotion : MonoBehaviour
    {
        /// <summary>Haltung in einem Augenblick. Das Spiel rechnet sie jedes Bild aus, die Stilprobe stellt sie fest ein.</summary>
        public struct Pose
        {
            /// <summary>Zeit für Atem und Gesten (s) und Schritt (Bogenmaß, 2π = links und rechts).</summary>
            public float Time, Step;
            /// <summary>Wie sehr die Figur läuft und spricht (0…1).</summary>
            public float Walk, Talk;
            /// <summary>0 = Augen offen, 1 = zu.</summary>
            public float Blink;
            public bool BeakOpen;
            /// <summary>Flügel ausschütteln (0…1).</summary>
            public float Shake;
        }

        /// <summary>Formen, die sich beim Blinzeln und Sprechen abwechseln.</summary>
        internal struct Faces
        {
            public Mesh LidsOpen, LidsHalf, LidsShut, BeakShut, BeakOpen, GapShut, GapOpen;
        }

        private sealed class Limb
        {
            public Transform T;
            public Vector3 Pos;
            public Quaternion Rot;
            public int Side;
        }

        /// <summary>Kennung aus der Dialogdatei; null = Figur ohne Text.</summary>
        internal string Speaker;
        /// <summary>ZWILLI schwebt und zittert – das darf nicht als Laufen gelten.</summary>
        internal bool Walks = true;

        private static string _talker;
        private static float _talkUntil;

        private Transform _body;
        private float _height;
        private Limb[] _wings, _feet;
        private int _holding;
        private Faces _faces;
        private MeshFilter _lids, _beak, _gap;

        private Vector3 _last;
        private float _walk, _talk, _step, _offset, _nextBlink, _blinkStart = -1f, _nextShake, _shakeStart = -1f;
        private Quaternion? _turnTo;

        /// <summary>Diese Figur spricht ab jetzt so lange, wie man für <paramref name="text"/> etwa braucht.</summary>
        public static void Speak(string speaker, string text)
        {
            _talker = speaker;
            _talkUntil = Time.time + Mathf.Clamp(text.Length * M.SecondsPerLetter, M.TalkMin, M.TalkMax);
        }

        /// <summary>Das Gespräch ist zu Ende.</summary>
        public static void Hush() => _talker = null;

        internal void Setup(Transform body, float height, int holding, Faces faces)
        {
            _body = body;
            _height = height;
            _holding = holding;
            _faces = faces;
            _lids = body.Find("Lids").GetComponent<MeshFilter>();
            _beak = body.Find("Beak").GetComponent<MeshFilter>();
            _gap = body.Find("BeakDark").GetComponent<MeshFilter>();
            _wings = new[] { Of("FlipperL", -1), Of("FlipperR", 1), Of("SleeveL", -1), Of("SleeveR", 1) };
            _feet = new[] { Of("FootL", -1), Of("FootR", 1) };
        }

        private Limb Of(string part, int side)
        {
            var t = _body.Find(part);
            return t == null ? null : new Limb { T = t, Pos = t.localPosition, Rot = t.localRotation, Side = side };
        }

        /// <summary>Dreht die Figur mit kleinen Schritten auf der Stelle in diese Richtung.</summary>
        public void TurnTo(Quaternion rotation) => _turnTo = rotation;

        private void OnEnable()
        {
            _last = transform.position;
            _offset = Random.Range(0f, 60f); // sonst atmet und blinzelt die ganze Kolonie im Gleichtakt
            _nextBlink = Time.time + Random.Range(0.5f, M.BlinkEvery);
            _nextShake = Time.time + Random.Range(3f, M.ShakeEvery);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime, now = Time.time;
            if (_body == null || dt <= 0f) return;

            var way = transform.position - _last;
            way.y = 0f;
            _last = transform.position;
            // In Figurenlängen gemessen: Ein Küken trippelt bei gleichem Tempo schneller als Kalle.
            float speed = Walks ? way.magnitude / dt / Mathf.Max(0.01f, transform.lossyScale.x) : 0f;
            if (speed > M.JumpSpeed) speed = 0f; // versetzt, nicht gelaufen
            float wanted = Mathf.Clamp01(speed / M.FullWalk);
            if (_turnTo.HasValue)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, _turnTo.Value, M.TurnSpeed * dt);
                if (Quaternion.Angle(transform.rotation, _turnTo.Value) < 0.5f) _turnTo = null;
                wanted = Mathf.Max(wanted, 0.45f);
            }
            _walk = Mathf.MoveTowards(_walk, wanted, dt / M.Blend);
            _step = Mathf.Repeat(_step + 2f * Mathf.PI * dt * Mathf.Clamp(speed / (2f * M.Stride * _height), M.CadenceMin, M.CadenceMax), 2f * Mathf.PI);

            bool talking = Speaker != null && Speaker == _talker && now < _talkUntil;
            _talk = Mathf.MoveTowards(_talk, talking ? 1f : 0f, dt / M.Blend);

            if (now > _nextBlink)
            {
                _blinkStart = now;
                _nextBlink = now + (Random.value < 0.2f ? 0.35f : Random.Range(0.4f, 1.6f) * M.BlinkEvery); // manchmal doppelt
            }
            if (now > _nextShake)
            {
                _shakeStart = now;
                _nextShake = now + Random.Range(0.6f, 1.6f) * M.ShakeEvery;
            }
            Apply(new Pose
            {
                Time = now + _offset, Step = _step, Walk = _walk, Talk = _talk,
                Blink = Pulse(now - _blinkStart, M.BlinkSeconds), Shake = Pulse(now - _shakeStart, M.ShakeSeconds),
                BeakOpen = talking && Mathf.Sin(now * 19f) + 0.7f * Mathf.Sin(now * 11.3f) > 0.15f,
            });
        }

        /// <summary>0 → 1 → 0 über <paramref name="length"/> Sekunden.</summary>
        private static float Pulse(float since, float length) =>
            since < 0f || since > length ? 0f : Mathf.Sin(Mathf.PI * since / length);

        /// <summary>Stellt die Figur in diese Haltung.</summary>
        public void Apply(Pose p)
        {
            float still = 1f - p.Walk, swing = Mathf.Sin(p.Step), breath = Mathf.Sin(p.Time * M.BreathRate);

            // Rumpf: beim Gehen über das Standbein geneigt, im Stehen ruhiger Atem und ein Blick zur Seite.
            float roll = -M.Waddle * p.Walk * swing + 1.2f * still * Mathf.Sin(p.Time * 0.53f);
            float yaw = M.Sway * p.Walk * Mathf.Cos(p.Step)
                + M.LookAround * still * (1f - 0.6f * p.Talk) * Mathf.Sin(p.Time * 0.31f) * Mathf.Sin(p.Time * 0.19f + 1f);
            float pitch = M.Lean * p.Walk + p.Talk * (1.5f + M.Nod * Mathf.Sin(p.Time * 4.7f));
            _body.localRotation = Quaternion.Euler(pitch, yaw, roll);
            _body.localPosition = new Vector3(0f, M.Bob * _height * p.Walk * swing * swing, 0f);
            float chest = 1f + M.Breath * breath * still;
            _body.localScale = new Vector3(chest, 1f + 0.4f * M.Breath * breath * still, chest);

            foreach (var w in _wings)
            {
                if (w == null || w.Side == _holding) continue; // hält etwas: bleibt am Tablet, Buch, Thermometer
                // Beim Gehen etwas abgespreizt zum Balancieren, beim Sprechen abwechselnd nach vorn gehoben
                float turn = 0.45f + 0.55f * Mathf.Sin(p.Time * 1.1f + (w.Side > 0 ? 0f : Mathf.PI));
                float gesture = p.Talk * Mathf.Clamp01(_holding != 0 ? 0.6f + 0.4f * turn : turn);
                float spread = p.Walk * (M.WingOut + M.WingSwing * Mathf.Sin(p.Step * 2f)) + 1.5f * still * breath
                    + gesture * (10f + 8f * Mathf.Sin(p.Time * 5.3f)) + p.Shake * (18f + 14f * Mathf.Sin(p.Time * 38f));
                float forward = gesture * (M.Gesture + 12f * Mathf.Sin(p.Time * 3.7f)) - p.Walk * 6f * w.Side * swing;
                w.T.localRotation = Quaternion.Euler(-forward, 0f, w.Side * spread) * w.Rot;
            }

            // Füße stehen auf dem Boden, während sich der Rumpf darüber neigt: Lage im Raum der Figur, zurückgerechnet auf den Rumpf.
            var back = Quaternion.Inverse(_body.localRotation);
            foreach (var f in _feet)
            {
                float k = Mathf.Repeat(p.Step / (2f * Mathf.PI) + (f.Side > 0 ? 0f : 0.5f), 1f); // 0…0,5 steht, 0,5…1 schwingt vor
                float half = 0.5f * M.Stride * _height, along, lift = 0f;
                if (k < 0.5f) along = Mathf.Lerp(half, -half, 2f * k);
                else
                {
                    along = Mathf.SmoothStep(-half, half, 2f * k - 1f);
                    lift = Mathf.Sin(Mathf.PI * (2f * k - 1f));
                }
                var at = f.Pos + new Vector3(0f, M.StepHeight * _height * lift, along) * p.Walk - _body.localPosition;
                at = back * at;
                f.T.localPosition = new Vector3(at.x / _body.localScale.x, at.y / _body.localScale.y, at.z / _body.localScale.z);
                f.T.localRotation = back * Quaternion.Euler(-16f * lift * p.Walk, 0f, 0f) * f.Rot;
            }

            Show(_lids, p.Blink > 0.75f ? _faces.LidsShut : p.Blink > 0.3f ? _faces.LidsHalf : _faces.LidsOpen);
            Show(_beak, p.BeakOpen ? _faces.BeakOpen : _faces.BeakShut);
            Show(_gap, p.BeakOpen ? _faces.GapOpen : _faces.GapShut);
        }

        private static void Show(MeshFilter part, Mesh mesh)
        {
            if (part.sharedMesh != mesh) part.sharedMesh = mesh;
        }
    }
}
