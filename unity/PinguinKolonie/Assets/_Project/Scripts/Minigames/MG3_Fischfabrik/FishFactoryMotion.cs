using UnityEngine;
using M = SFE.Game.ArtStyle.Motion;

namespace SFE.Game
{
    /// <summary>
    /// Bewegung einer Maschine der Fischfabrik (ADR-40): Sie läuft weich an und aus, während die Simulation sie als beschäftigt
    /// meldet – Fische rutschen über den Sortiertisch, das Sägeblatt dreht, die Presse schließt den Karton, das Band läuft.
    /// Nur Anzeige: Zahlen und Dauer kommen allein aus der Simulation.
    /// </summary>
    public sealed class FactoryMachine : MonoBehaviour
    {
        /// <summary>Arbeitet gerade (setzt <see cref="FishFactoryBoard"/>).</summary>
        [System.NonSerialized] public bool Busy;

        private Transform _blade, _hood, _box, _ribs;
        private Transform[] _fish = new Transform[0];
        private float _power, _phase;

        internal static void Add(Transform root)
        {
            var m = root.gameObject.AddComponent<FactoryMachine>();
            m._blade = root.Find("Blade");
            m._hood = root.Find("Hood");
            m._box = root.Find("Sushi");
            m._ribs = root.Find("Ribs");
            if (root.name == "Sorter")
            {
                var fish = new System.Collections.Generic.List<Transform>();
                for (int i = 0; i < root.childCount; i++)
                    if (root.GetChild(i).name == "Fish") fish.Add(root.GetChild(i));
                m._fish = fish.ToArray();
            }
        }

        private void Update()
        {
            _power = Mathf.MoveTowards(_power, Busy ? 1f : 0f, Time.deltaTime / M.MachineRamp);
            if (_power <= 0f) return;
            _phase += _power * Time.deltaTime;
            Pose(_phase);
        }

        /// <summary>Stellung nach <paramref name="t"/> Sekunden Lauf; 0 = Ruhestellung des Bausteins.</summary>
        public void Pose(float t)
        {
            if (_blade != null) _blade.localRotation = Quaternion.Euler(t * M.BladeSpeed % 360f, 0, 0);
            if (_ribs != null) _ribs.localPosition = new Vector3(Mathf.Repeat(t * M.BeltSpeed, FishFactoryPieces.BeltPitch), 0, 0);
            if (_hood != null)
            {
                // Haube hebt sich, der Karton fährt auf den Rollen heraus; der nächste erscheint unter der Haube
                float k = Mathf.Repeat(t / M.PressSeconds, 1f);
                _hood.localPosition = new Vector3(0, 0.05f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(k * 2f)), 0);
                float way = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.45f) / 0.45f));
                _box.localPosition = FishFactoryPieces.PackedBox + new Vector3(0, 0, Mathf.Lerp(0.1f, 0f, way));
                _box.localScale = Vector3.one * Mathf.Clamp01(k < 0.45f ? 1f - k * 6f : way * 3f);
            }
            for (int i = 0; i < _fish.Length; i++)
            {
                const float step = 0.22f;
                float x = Mathf.Repeat((i + 0.5f) * step + t * 0.16f, 3f * step);
                var at = _fish[i].localPosition;
                _fish[i].localPosition = new Vector3(x - 1.5f * step, at.y, at.z);
                _fish[i].localScale = Vector3.one * Mathf.Clamp01(Mathf.Min(x, 3f * step - x) / 0.07f);   // taucht am Rand auf und ab
            }
        }
    }

    /// <summary>
    /// Fahrt einer Robo-Robbe: anfahren, bremsen, Kiste abgeben, auf der Stelle wenden, leer zurück, neue Kiste nehmen. Einen
    /// begonnenen Weg fährt sie zu Ende, auch wenn die Simulation sie schon wieder als frei meldet – sonst spränge sie. Im
    /// Gedränge (zu viele Robben, docs/03 MG3) kommt sie nur stockend voran und ruckelt.
    /// </summary>
    public sealed class RoboSealMotion : MonoBehaviour
    {
        // Anteile einer Runde: hin, abgeben und wenden, zurück, aufnehmen und wenden
        private const float Out = 0.34f, Drop = 0.50f, Back = 0.84f;

        /// <summary>Hier bremst sie (nach drei Vierteln des Hin- und des Rückwegs).</summary>
        private const float BrakeOut = 0.75f * Out, BrakeBack = Drop + 0.75f * (Back - Drop);

        private Transform _crate;
        private float _trip = -1f; // 0…1, −1 = steht an ihrem Platz

        /// <summary>Zurück auf den Platz (neue Rechnung, neues Layout).</summary>
        public void Park()
        {
            _trip = -1f;
            if (_crate != null) _crate.gameObject.SetActive(false);
        }

        /// <summary>Ein Bild weiter; <paramref name="index"/> versetzt die Robben gegeneinander.</summary>
        public void Drive(Vector3 home, Vector3 target, bool busy, bool crowded, int index)
        {
            if (_trip < 0f)
            {
                if (!busy)
                {
                    transform.position = home;
                    return;
                }
                _trip = 0f;
            }
            float pace = 1f + 0.12f * Mathf.Sin(index * 2.4f);
            float jam = crowded ? Mathf.Clamp01(0.55f + 0.9f * Mathf.Sin(Time.time * 4.1f + index * 1.9f)) : 1f;
            float before = _trip;
            _trip += Time.deltaTime * pace * jam / M.SealTrip;
            // Kurz vor dem Halt, auf dem Hin- und auf dem Rückweg, stiebt Schnee auf
            if (Passed(before, _trip, BrakeOut)) Brake(target - home);
            else if (Passed(before, _trip, BrakeBack)) Brake(home - target);
            if (_trip >= 1f) _trip = busy ? _trip - 1f : -1f;
            Pose(home, target, Mathf.Max(0f, _trip), _trip >= 0f);
            if (crowded && _trip >= 0f)
                transform.position += new Vector3(Mathf.Sin(Time.time * 31f + index), 0, Mathf.Cos(Time.time * 27f + index)) * M.SealShake;
        }

        private static bool Passed(float before, float now, float mark) => before < mark && now >= mark;

        private void Brake(Vector3 way)
        {
            way.y = 0f;
            if (way.sqrMagnitude > 0.01f) Puffs.In(transform.parent).Brake(transform.position, way.normalized);
        }

        /// <summary>Stellung bei diesem Anteil der Runde.</summary>
        public void Pose(Vector3 home, Vector3 target, float trip, bool driving)
        {
            var way = target - home;
            way.y = 0f;
            if (way.sqrMagnitude < 0.01f) return;
            var there = Quaternion.LookRotation(way.normalized, Vector3.up);
            float along, turn, push, load;
            if (trip < Out) { float u = trip / Out; along = Ease(u); turn = 0f; push = Mathf.Cos(Mathf.PI * u); load = 1f; }
            else if (trip < Drop) { float u = (trip - Out) / (Drop - Out); along = 1f; turn = Ease(Mathf.Clamp01(u * 1.6f - 0.6f)); push = 0f; load = 1f - u * 3f; }
            else if (trip < Back) { float u = (trip - Drop) / (Back - Drop); along = 1f - Ease(u); turn = 1f; push = Mathf.Cos(Mathf.PI * u); load = 0f; }
            else { float u = (trip - Back) / (1f - Back); along = 0f; turn = 1f + Ease(Mathf.Clamp01(u * 1.6f)); push = 0f; load = (u - 0.6f) * 3f; }
            if (!driving) { along = 0f; turn = 0f; push = 0f; load = 0f; }
            transform.position = Vector3.Lerp(home, home + way, along);
            // Beim Anfahren hebt sich die Nase, beim Bremsen taucht sie ein
            transform.rotation = there * Quaternion.Euler(-M.SealPitch * push, 180f * turn, 0);

            load = Mathf.Clamp01(load);
            if (_crate == null)
            {
                if (load <= 0f) return;
                _crate = FishFactoryPieces.Crate(transform).transform;
                _crate.localPosition = FishFactoryPieces.SealTray;
            }
            _crate.gameObject.SetActive(load > 0f);
            _crate.localScale = Vector3.one * (0.8f * load);
        }

        private static float Ease(float u) => u * u * (3f - 2f * u);
    }
}
