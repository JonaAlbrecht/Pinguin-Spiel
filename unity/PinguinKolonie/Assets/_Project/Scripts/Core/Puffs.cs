using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using P = SFE.Game.ArtStyle.Puff;

namespace SFE.Game
{
    /// <summary>
    /// Kurze Wölkchen zu wichtigen Augenblicken (ADR-42): Dampf über einem schmelzenden Iglu, Schnee beim Aufstellen eines
    /// Bausteins, Schneestaub beim Bremsen einer Robo-Robbe. Je Szene ein Mesh, also ein Zeichenaufruf, und keiner, solange
    /// nichts zu sehen ist. Der Ort folgt allein aus dem Alter – darum kann die Stilprobe jeden Augenblick zeigen.
    /// </summary>
    public sealed class Puffs
    {
        private enum Kind { Snow, Steam }

        private struct Ball
        {
            public Vector3 Pos, Vel;
            public float Born, Life, SizeStart, SizeEnd, Turn;
            public Kind Kind;
        }

        private static readonly List<Puffs> All = new List<Puffs>();
        private static Material _material;

        private readonly Transform _scene;
        private readonly GameObject _go;
        private readonly Mesh _mesh;
        private readonly MeshRenderer _renderer;
        private readonly Ball[] _balls = new Ball[P.Count];
        private readonly Vector3[] _verts = new Vector3[P.Count * 4];
        private readonly Color32[] _colors = new Color32[P.Count * 4];
        private readonly System.Random _rnd = new System.Random(5);
        private int _next;

        /// <summary>Wölkchen dieser Szene; sie verschwinden mit ihr.</summary>
        public static Puffs In(Transform scene)
        {
            foreach (var p in All) if (p._go != null && p._scene == scene) return p;
            var made = new Puffs(scene);
            All.Add(made);
            return made;
        }

        private Puffs(Transform scene)
        {
            _scene = scene;
            for (int i = 0; i < _balls.Length; i++) _balls[i].Born = float.NegativeInfinity;
            var uv = new Vector2[_verts.Length];
            var tris = new int[P.Count * 6];
            for (int q = 0; q < P.Count; q++)
            {
                int v = q * 4, t = q * 6;
                uv[v + 1] = Vector2.right; uv[v + 2] = Vector2.one; uv[v + 3] = Vector2.up;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
                tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
            }
            _mesh = new Mesh { name = "Puffs" };
            _mesh.MarkDynamic();
            _mesh.vertices = _verts;
            _mesh.uv = uv;
            _mesh.triangles = tris;
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f); // die Punkte wandern: feste Grenzen
            _go = new GameObject("Puffs");
            _go.transform.SetParent(scene, false);
            _go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = _go.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = Material;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _renderer.enabled = false;
        }

        /// <summary>Ein Baustein setzt auf: Schnee stiebt ringsum flach zur Seite.</summary>
        /// <param name="at">Aufsetzpunkt am Boden (Welt).</param>
        /// <param name="age">Nur Stilprobe: so lange ist es schon her (s).</param>
        public void Snow(Vector3 at, float size = 1f, float age = 0f)
        {
            int n = Amount(P.SnowBalls);
            for (int i = 0; i < n; i++)
            {
                float a = 2f * Mathf.PI * (i + Next()) / n;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Add(Kind.Snow, at + (dir * P.SnowRing + Vector3.up * 0.06f) * size,
                    (dir * (P.SnowOut * (0.7f + 0.6f * Next())) + Vector3.up * (P.SnowUp * Next())) * size, P.SnowSeconds, P.SnowSize * size, age);
            }
        }

        /// <summary>Schneestaub, den Kufen oder Rollen beim Bremsen nach vorn werfen.</summary>
        public void Brake(Vector3 at, Vector3 forward, float age = 0f)
        {
            int n = Amount(P.BrakeBalls);
            var side = Vector3.Cross(Vector3.up, forward);
            for (int i = 0; i < n; i++)
            {
                float s = Next() * 2f - 1f;
                Add(Kind.Snow, at + forward * 0.18f + side * (0.14f * s) + Vector3.up * 0.04f,
                    forward * (P.BrakeOut * (0.6f + 0.6f * Next())) + side * (0.25f * s) + Vector3.up * (0.35f * Next()), P.SnowSeconds, P.BrakeSize, age);
            }
        }

        /// <summary>Ein Ballen Dampf. Während des Schmelzens alle <see cref="ArtStyle.Puff.SteamEvery"/> Sekunden rufen.</summary>
        public void Steam(Vector3 at, float size = 1f, float age = 0f)
        {
            float a = 2f * Mathf.PI * Next();
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Add(Kind.Steam, at + (dir * (P.SteamRing * Next()) + Vector3.up * P.SteamHeight) * size,
                (dir * 0.12f + Vector3.up * (P.SteamRise * (0.8f + 0.4f * Next()))) * size, P.SteamSeconds, P.SteamSize * size, age);
        }

        private static int Amount(int balls) => Settings.HighQuality ? balls : (balls + 1) / 2;
        private float Next() => (float)_rnd.NextDouble();

        private void Add(Kind kind, Vector3 pos, Vector3 vel, float life, Vector2 size, float age)
        {
            _balls[_next] = new Ball
            {
                Kind = kind, Pos = pos, Vel = vel, Born = Time.time - age, Life = life * (0.8f + 0.4f * Next()),
                SizeStart = size.x, SizeEnd = size.y * (0.8f + 0.4f * Next()), Turn = 6.28f * Next(),
            };
            _next = (_next + 1) % _balls.Length;
        }

        /// <summary>Alle sichtbaren Wölkchen für dieses Bild neu aufbauen; zerstörte Szenen aufräumen.</summary>
        internal static void TickAll(Camera cam)
        {
            for (int i = All.Count - 1; i >= 0; i--)
            {
                var s = All[i];
                if (s._go == null) { Prims.Kill(s._mesh); All.RemoveAt(i); }
                else if (s._go.activeInHierarchy) s.Tick(cam, Time.time);
            }
        }

        private static Material Material
        {
            get
            {
                if (_material != null) return _material;
                _material = new Material(Prims.Unlit) { name = "Puffs", mainTexture = SurfaceTextures.SoftDot() };
                _material.color = Palette.Alpha(Color.white * P.Brightness, 1f);
                return _material;
            }
        }

        private void Tick(Camera cam, float now)
        {
            bool any = false;
            Vector3 right = cam.transform.right, up = cam.transform.up;
            for (int i = 0; i < _balls.Length; i++)
            {
                int v = i * 4;
                if (!Shape(_balls[i], now, out var pos, out float size, out var color))
                {
                    _verts[v] = _verts[v + 1] = _verts[v + 2] = _verts[v + 3] = Vector3.zero;
                    continue;
                }
                any = true;
                float a = _balls[i].Turn;
                var x = (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * (0.5f * size);
                var y = (up * Mathf.Cos(a) - right * Mathf.Sin(a)) * (0.5f * size);
                _verts[v] = pos - x - y;
                _verts[v + 1] = pos + x - y;
                _verts[v + 2] = pos + x + y;
                _verts[v + 3] = pos - x + y;
                Color32 c = color;
                for (int k = 0; k < 4; k++) _colors[v + k] = c;
            }
            if (_renderer.enabled != any) _renderer.enabled = any;
            if (!any) return;
            _go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); // eigene Koordinaten = Welt
            _mesh.vertices = _verts;
            _mesh.colors32 = _colors;
        }

        /// <summary>Ort, Größe und Farbe eines Ballens in diesem Augenblick; falsch = nicht (mehr) da.</summary>
        private static bool Shape(in Ball b, float now, out Vector3 pos, out float size, out Color color)
        {
            float t = now - b.Born, age = t / b.Life;
            pos = Vector3.zero; size = 0f; color = default;
            if (!(age >= 0f && age < 1f)) return false;
            bool steam = b.Kind == Kind.Steam;
            // Luft bremst: Schnee kommt schnell zum Stehen und sinkt, Dampf steigt weiter
            float drag = steam ? 0.6f : P.SnowDrag;
            pos = b.Pos + b.Vel * ((1f - Mathf.Exp(-drag * t)) / drag);
            size = Mathf.Lerp(b.SizeStart, b.SizeEnd, Mathf.Sqrt(age));
            // Auf dem Boden liegen, nicht hinein: Sonst schneidet er die weichen Ballen hart ab
            if (!steam) pos.y = Mathf.Max(b.Pos.y + 0.36f * size, pos.y - 0.5f * P.SnowFall * t * t);
            float alpha = (steam ? P.SteamOpacity : P.SnowOpacity) * Mathf.Clamp01(age * 10f) * (1f - age) * (steam ? 1f - 0.5f * age : 1f);
            color = Palette.Alpha(steam ? Palette.Steam : Palette.SnowPuff, alpha);
            return true;
        }
    }
}
