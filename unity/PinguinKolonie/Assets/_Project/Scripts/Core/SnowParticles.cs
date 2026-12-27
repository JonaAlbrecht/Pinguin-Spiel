using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using P = SFE.Game.ArtStyle.SnowDrift;

namespace SFE.Game
{
    /// <summary>
    /// Schnee in der Luft (ADR-32): treibende Flocken und Schnee, den laufende Füße aufwirbeln. Ein einziges Mesh aus
    /// weichen Scheiben, also ein Zeichenaufruf – Unitys Partikelsystem steht nicht in der Paketliste, und ein Objekt je
    /// Flocke (früher in MG2) kostet je einen Zeichenaufruf. Schnelle Flocken werden zu Strichen in Flugrichtung.
    /// Den Takt gibt <see cref="RenderLook.Tick"/>, damit Spiel und Stilprobe dasselbe zeigen.
    /// </summary>
    public sealed class SnowParticles
    {
        private struct Puff { public Vector3 Pos, Vel; public float Born; }

        private static readonly List<SnowParticles> All = new List<SnowParticles>();
        private static Material _material;

        private readonly GameObject _go;
        private readonly Mesh _mesh;
        private readonly Vector3 _box, _wind;
        private readonly bool _followCamera;
        private readonly Vector3[] _seeds;
        private readonly Puff[] _puffs = new Puff[P.PuffCount];
        private readonly Vector3[] _verts;
        private readonly Color32[] _colors;
        private readonly System.Random _rnd = new System.Random(3);
        private Transform _walker;
        private Vector3 _lastStep;
        private int _nextPuff;
        private float _lastTime;

        /// <param name="box">Raum, in dem Flocken treiben (Meter); er steht auf dem Boden.</param>
        /// <param name="wind">Flug der Flocken in m/s, Fallen eingeschlossen.</param>
        /// <param name="followCamera">Raum wandert mit dem Blickpunkt (Hub) oder steht fest um <paramref name="parent"/> (MG2).</param>
        public static SnowParticles Create(Transform parent, int count, Vector3 box, Vector3 wind, bool followCamera)
        {
            var s = new SnowParticles(parent, count, box, wind, followCamera);
            All.Add(s);
            return s;
        }

        private SnowParticles(Transform parent, int count, Vector3 box, Vector3 wind, bool followCamera)
        {
            _box = box;
            _wind = wind;
            _followCamera = followCamera;
            _seeds = new Vector3[count];
            for (int i = 0; i < count; i++) _seeds[i] = new Vector3(Next() * box.x, Next() * box.y, Next() * box.z);
            for (int i = 0; i < _puffs.Length; i++) _puffs[i].Born = float.NegativeInfinity;

            int quads = count + _puffs.Length;
            _verts = new Vector3[quads * 4];
            _colors = new Color32[quads * 4];
            var uv = new Vector2[quads * 4];
            var tris = new int[quads * 6];
            for (int q = 0; q < quads; q++)
            {
                int v = q * 4, t = q * 6;
                uv[v + 1] = Vector2.right; uv[v + 2] = Vector2.one; uv[v + 3] = Vector2.up;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
                tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
            }
            _mesh = new Mesh { name = "SnowParticles" };
            _mesh.MarkDynamic();
            _mesh.vertices = _verts;
            _mesh.uv = uv;
            _mesh.triangles = tris;
            // Die Punkte wandern jedes Bild: großzügige feste Grenzen statt Neuberechnung
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);

            _go = new GameObject("SnowParticles");
            _go.transform.SetParent(parent, false);
            _go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = _go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>Unter den Füßen dieser Figur stiebt beim Laufen Schnee auf.</summary>
        public void KickUpUnder(Transform walker)
        {
            _walker = walker;
            _lastStep = walker.position;
        }

        /// <summary>Alle sichtbaren Schneefelder für dieses Bild neu aufbauen; zerstörte Szenen aufräumen.</summary>
        internal static void TickAll(Camera cam, Vector3 focus)
        {
            for (int i = All.Count - 1; i >= 0; i--)
            {
                var s = All[i];
                if (s._go == null) { Prims.Kill(s._mesh); All.RemoveAt(i); }
                else if (s._go.activeInHierarchy) s.Tick(cam, focus, Time.time);
            }
        }

        private static Material Material
        {
            get
            {
                if (_material != null) return _material;
                _material = new Material(Prims.Unlit) { name = "SnowParticles", mainTexture = SurfaceTextures.SoftDot() };
                // Sonnenschnee liegt im HDR-Puffer über 1 – ungehellt wären Flocken davor graue Punkte.
                _material.color = Palette.Alpha(Color.white * P.Brightness, 1f);
                return _material;
            }
        }

        private float Next() => (float)_rnd.NextDouble();

        private void Tick(Camera cam, Vector3 focus, float now)
        {
            bool on = RenderLook.IsOn(LookEffect.SnowDrift);
            var renderer = _go.GetComponent<MeshRenderer>();
            if (renderer.enabled != on) renderer.enabled = on;
            if (!on) return;
            // Eigene Koordinaten = Welt, damit Flocken stehen bleiben, wenn die Kamera schwenkt
            _go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            float dt = Mathf.Clamp(now - _lastTime, 0f, 0.05f);
            _lastTime = now;

            var centre = _followCamera ? focus : _go.transform.parent.position;
            var low = new Vector3(centre.x - _box.x * 0.5f, centre.y, centre.z - _box.z * 0.5f);
            var right = cam.transform.right;
            var up = cam.transform.up;
            int shown = Settings.HighQuality ? _seeds.Length : _seeds.Length / 2;
            for (int i = 0; i < _seeds.Length; i++)
            {
                if (i >= shown) { Hide(i); continue; }
                var free = _seeds[i] + _wind * now;
                free.x += Mathf.Sin(now * 1.3f + i) * P.Sway;
                free.z += Mathf.Cos(now * 1.1f + i * 1.7f) * P.Sway;
                var inBox = new Vector3(Mathf.Repeat(free.x - low.x, _box.x), Mathf.Repeat(free.y - low.y, _box.y), Mathf.Repeat(free.z - low.z, _box.z));
                // Zum Rand des Raums hin ausblenden, sonst springen Flocken beim Umsetzen sichtbar
                float fade = Edge(inBox.x, _box.x) * Edge(inBox.y, _box.y) * Edge(inBox.z, _box.z);
                float size = Mathf.Lerp(P.SizeMin, P.SizeMax, i * 0.618f % 1f);
                Put(i, low + inBox, _wind, size, P.Opacity * fade, right, up);
            }
            StepPuffs(now, dt, right, up);
            _mesh.vertices = _verts;
            _mesh.colors32 = _colors;
        }

        private void StepPuffs(float now, float dt, Vector3 right, Vector3 up)
        {
            if (_walker != null)
            {
                var step = _walker.position - _lastStep;
                float length = step.magnitude;
                if (length >= P.StepLength)
                {
                    // Szenenwechsel versetzen Pip in einem Bild über Meter – das ist kein Schritt
                    if (length < 3f * P.StepLength) Kick(_walker.position, step / length, now);
                    _lastStep = _walker.position;
                }
            }
            for (int k = 0; k < _puffs.Length; k++)
            {
                int q = _seeds.Length + k;
                float age = (now - _puffs[k].Born) / P.PuffSeconds;
                if (age < 0f || age >= 1f) { Hide(q); continue; }
                _puffs[k].Vel += Vector3.down * (P.PuffGravity * dt);
                _puffs[k].Pos += _puffs[k].Vel * dt;
                if (_puffs[k].Pos.y < 0.02f) _puffs[k].Pos.y = 0.02f;
                Put(q, _puffs[k].Pos, _puffs[k].Vel, P.PuffSize * (0.6f + age), P.Opacity * (1f - age), right, up);
            }
        }

        private void Kick(Vector3 foot, Vector3 dir, float now)
        {
            for (int n = 0; n < P.PuffsPerStep; n++)
            {
                var side = new Vector3(Next() - 0.5f, 0f, Next() - 0.5f);
                _puffs[_nextPuff] = new Puff
                {
                    Pos = foot + side * 0.3f + Vector3.up * 0.04f,
                    Vel = side * 1.2f - dir * 0.5f + Vector3.up * (0.6f + 0.7f * Next()),
                    Born = now,
                };
                _nextPuff = (_nextPuff + 1) % _puffs.Length;
            }
        }

        private static float Edge(float x, float size) => Mathf.Clamp01(Mathf.Min(x, size - x) / (0.12f * size));

        private void Hide(int quad)
        {
            for (int c = 0; c < 4; c++) _verts[quad * 4 + c] = Vector3.zero;
        }

        /// <summary>Scheibe zur Kamera; je schneller, desto länger in Flugrichtung und im gleichen Maß durchsichtiger.</summary>
        private void Put(int quad, Vector3 pos, Vector3 velocity, float size, float alpha, Vector3 right, Vector3 up)
        {
            var onScreen = right * Vector3.Dot(velocity, right) + up * Vector3.Dot(velocity, up);
            float speed = onScreen.magnitude;
            var along = speed > 0.01f ? onScreen / speed : right;
            var across = Vector3.Cross(along, Vector3.Cross(right, up)).normalized;
            float length = size + speed * P.Exposure;
            var a = along * (0.5f * length);
            var b = across * (0.5f * size);
            int v = quad * 4;
            _verts[v] = pos - a - b;
            _verts[v + 1] = pos + a - b;
            _verts[v + 2] = pos + a + b;
            _verts[v + 3] = pos - a + b;
            Color32 c = Palette.Alpha(Palette.SnowFlake, alpha * Mathf.Sqrt(size / length));
            for (int k = 0; k < 4; k++) _colors[v + k] = c;
        }
    }
}
