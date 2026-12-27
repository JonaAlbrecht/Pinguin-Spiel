using System.Collections;
using SFE.SimCore.Flow;
using UnityEngine;

namespace SFE.Game
{
    /// <summary>
    /// Draußen in der Tundra, in echt (kein Raster, kein ZWILLI, Kamera auf Augenhöhe) – wie Kalles Siedlung in MG1
    /// (<see cref="HubWorld.PlayKalleAttempt"/>), aber als eigene kleine Szene an eigenem Ort, damit der Hub unberührt
    /// bleibt. Kalles kastenförmiger Schlitten mit Motor und flacher Front kämpft gegen den Gegenwind und bleibt fast
    /// stehen; am Ende ein Foto für Schritt 4. Nach dem Minigame fährt hier Pips Zug (<see cref="PlayPlayerTrain"/>).
    /// Der Zug fährt nach links (−x), der Wind kommt von links – wie im Windkanal auf ZWILLIS Bildschirm.
    /// </summary>
    public sealed class PolarExpressOutdoor : MonoBehaviour
    {
        /// <summary>Fein-Einheit des Kanals in Metern draußen: Zughöhe 12 → knapp 1 m, Pinguine ~1 m.</summary>
        private const float Meter = 0.08f;

        private GameRoot _root;
        private System.Random _rnd;

        public static PolarExpressOutdoor Create(GameRoot root, Vector3 origin)
        {
            var go = new GameObject("MG2_Tundra");
            go.transform.position = origin;
            var o = go.AddComponent<PolarExpressOutdoor>();
            o._root = root;
            o._rnd = new System.Random(5);
            o.Build();
            return o;
        }

        private void Build()
        {
            var t = transform;
            Prims.SetSurface(Prims.Make(PrimitiveType.Cylinder, t, new Vector3(0, -0.05f, 0), new Vector3(60, 0.1f, 60), Palette.Mg2Tundra, "Tundra"),
                ArtStyle.Surface.Snow);
            ArcticLandscape.BuildTundra(t); // Verwehungen und Berge hinter dem Gleis (ADR-39)
            // Gleis: zwei Schienen auf Schwellen
            var track = new GameObject("Track").transform;
            track.SetParent(t, false);
            foreach (float x in new[] { -0.4f, 0.4f }) Props.Rail(track, new Vector3(x, 0.06f, 0), 90f, Palette.Mg2Rail);
            for (float z = -45; z <= 45; z += 0.9f) Props.Sleeper(track, new Vector3(0, 0.01f, z), 1.2f, Palette.Mg2Sleeper);
            Prims.Merge(track);
            track.localRotation = Quaternion.Euler(0, 90f, 0);
            for (int i = 0; i < 26; i++)
            {
                float x = -30 + (float)_rnd.NextDouble() * 60, z = 3 + (float)_rnd.NextDouble() * 14;
                if (i % 2 == 0) z = -z - 2f;
                float s = 0.6f + (float)_rnd.NextDouble() * 1.4f;
                Props.SnowMound(t, new Vector3(x, 0, z), new Vector3(s * 1.7f, s * 0.6f, s * 1.2f), i);
            }
            // Schnee im Gegenwind: von links nach rechts, schnelle Flocken ziehen Striche (ADR-32)
            RenderLook.AddOutdoor(gameObject);
            SnowParticles.Create(t, ArtStyle.SnowDrift.TundraCount, ArtStyle.SnowDrift.TundraBox, ArtStyle.SnowDrift.TundraWind, false);
        }

        private GameObject Stand(string name, Prims.Look look, Vector3 pos, float yaw, string speakerId)
        {
            var p = Prims.Penguin(transform, name, look, 1.3f);
            p.transform.localPosition = pos;
            p.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            if (speakerId != null && _root.Data.Speakers.TryGetValue(speakerId, out var sp))
            {
                var label = Prims.Label(p.transform, sp.Name, new Vector3(0, 1.15f, 0), 0.022f, sp.Color);
                label.fontStyle = FontStyle.Bold;
            }
            return p;
        }

        // ---------- Kalles Versuch ----------

        /// <summary>Kalles Schlitten in echt: flache Front, großer Motor – im Gegenwind fast Stillstand. Danach ein Foto.</summary>
        public IEnumerator PlayKalleAttempt(Mg2Progress progress)
        {
            var sled = Props.KalleSled(transform);
            sled.localPosition = new Vector3(3f, 0, 0);
            Stand("Tilda", Prims.Look.Tilda, new Vector3(-1.5f, 0, -2.2f), 160f, "tilda");
            var kalle = Stand("Kalle", Prims.Look.Kalle, new Vector3(4.5f, 0, -2.4f), 200f, null);
            Stand("Pip", Prims.Look.Pip, new Vector3(0.5f, 0, -2.8f), 180f, null);
            _root.Rig.LookAt(transform.position + new Vector3(1.2f, 0.8f, 0), 8f, 12f, 0f, snap: true);
            yield return _root.Hud.FadeIn();
            yield return _root.Hud.Say("mg2_kalle_intro");

            // Kalle wirft den Motor an: Der Schlitten ruckt los – und der Wind drückt ihn gegen die flache Front zurück
            Sfx.Play(Sfx.Sound.Bleep, 0.6f);
            SmokeTrail.Create(sled, Props.KalleExhaust, new Vector3(0.45f * ArtStyle.SnowDrift.TundraWind.x, 0, 0));
            float v = 0f;
            for (float t = 0; t < 6.5f; t += Time.deltaTime)
            {
                float push = t < 1.2f ? 1.6f : 0.4f;           // Anfahren, dann reicht die Kraft kaum gegen den Wind
                float drag = 0.9f * v * v + 0.25f * ArtStyle.SnowDrift.TundraWind.x * 0.1f; // flache Front: viel Widerstand
                v = Mathf.Max(0.05f, v + (push - drag) * Time.deltaTime);
                sled.localPosition += Vector3.left * v * Time.deltaTime;
                sled.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 30f) * 0.6f);      // rüttelt
                yield return null;
            }
            sled.localRotation = Quaternion.identity;
            kalle.transform.localRotation = Quaternion.Euler(0, 250, 0);
            yield return new WaitForSeconds(0.6f);
            if (progress.KallePhoto != null) Destroy(progress.KallePhoto);
            progress.KallePhoto = Photo();
            yield return _root.Hud.Say("mg2_kalle_after");
            yield return _root.Hud.FadeOut();
        }

        // ---------- Pips Zug fährt ----------

        /// <summary>
        /// Nach dem Minigame: Pips Zug (beste Runde) fährt durch den Gegenwind davon; Kalles Schlitten steht am Rand.
        /// Die Fahrgeschwindigkeit folgt dem Ergebnis (schneller Zug = zügige Fahrt), Form aus der Dachlinie der Simulation.
        /// </summary>
        public IEnumerator PlayPlayerTrain(TrainShape shape, PolarExpressLevel level, TrainResult result)
        {
            var sled = Props.KalleSled(transform);
            sled.localPosition = new Vector3(8f, 0, 3.2f);
            var train = Props.OutdoorTrain(transform, shape, level, Meter);
            train.localPosition = new Vector3(4f, 0, 0);
            Stand("Tilda", Prims.Look.Tilda, new Vector3(-2f, 0, -2.4f), 160f, "tilda");
            Stand("Kalle", Prims.Look.Kalle, new Vector3(6f, 0, 2.0f), 200f, null);
            Stand("Pip", Prims.Look.Pip, new Vector3(0f, 0, -2.8f), 180f, null);
            _root.Rig.LookAt(transform.position + new Vector3(1f, 0.8f, 0), 8f, 13f, 0f, snap: true);
            yield return _root.Hud.FadeIn();
            yield return _root.Hud.Say("mg2_train_departs");
            Sfx.Play(Sfx.Sound.Success, 0.5f);
            float top = 3f + 6f * Mathf.Clamp01((float)(result.Speed / 0.15));
            float v = 0f;
            for (float t = 0; t < 5f; t += Time.deltaTime)
            {
                v = Mathf.Min(top, v + 3f * Mathf.SmoothStep(0f, 1f, t / 1.5f) * Time.deltaTime); // sanft anfahren
                float sway = Mathf.Clamp01(v / 3f);                                              // der Wagenkasten wiegt sich mit der Fahrt
                train.localPosition += Vector3.left * v * Time.deltaTime;
                train.localRotation = Quaternion.Euler(0.5f * sway * Mathf.Sin(t * 5.1f), 0, 0.15f * sway * Mathf.Sin(t * 7.3f));
                yield return null;
            }
            yield return _root.Hud.Say("mg2_train_gone");
            yield return _root.Hud.FadeOut();
        }

        /// <summary>Foto der aktuellen Ansicht ohne Oberfläche (wie <c>HubWorld.Photo</c>).</summary>
        private Texture2D Photo()
        {
            const int w = 640, h = 400;
            var cam = _root.Rig.Cam;
            var rt = RenderTexture.GetTemporary(w, h, 24);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prevTarget;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false) { filterMode = FilterMode.Bilinear };
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);
            return tex;
        }
    }
}
