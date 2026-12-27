using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using P = SFE.Game.ArtStyle.Smoke;

namespace SFE.Game
{
    /// <summary>
    /// Rauch aus einem Auspuff oder Schornstein (ADR-35): weiche Ballen, die aufsteigen, wachsen, sich drehen und vom Wind
    /// mitgenommen werden. Ein Mesh, ein Zeichenaufruf, wie <see cref="SnowParticles"/>. Ort und Größe jedes Ballens folgen
    /// allein aus der Zeit – darum zeigt auch ein einzelnes Bild der Stilprobe eine fertige Fahne.
    /// </summary>
    public sealed class SmokeTrail
    {
        private static readonly List<SmokeTrail> All = new List<SmokeTrail>();
        private static Material _material;

        private readonly GameObject _go;
        private readonly Mesh _mesh;
        private readonly Vector3 _wind;
        private readonly Vector3[] _verts = new Vector3[P.Count * 4];
        private readonly Color32[] _colors = new Color32[P.Count * 4];

        /// <param name="at">Öffnung, aus der es raucht, in den Achsen von <paramref name="parent"/>.</param>
        /// <param name="wind">Wind in m/s; er greift erst nach und nach.</param>
        public static SmokeTrail Create(Transform parent, Vector3 at, Vector3 wind)
        {
            var s = new SmokeTrail(parent, at, wind);
            All.Add(s);
            return s;
        }

        private SmokeTrail(Transform parent, Vector3 at, Vector3 wind)
        {
            _wind = wind;
            var uv = new Vector2[_verts.Length];
            var tris = new int[P.Count * 6];
            for (int q = 0; q < P.Count; q++)
            {
                int v = q * 4, t = q * 6;
                uv[v + 1] = Vector2.right; uv[v + 2] = Vector2.one; uv[v + 3] = Vector2.up;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
                tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
            }
            _mesh = new Mesh { name = "Smoke" };
            _mesh.MarkDynamic();
            _mesh.vertices = _verts;
            _mesh.uv = uv;
            _mesh.triangles = tris;
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100f); // die Ballen wandern: feste Grenzen
            _go = new GameObject("Smoke");
            _go.transform.SetParent(parent, false);
            _go.transform.localPosition = at;
            _go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = _go.AddComponent<MeshRenderer>();
            r.sharedMaterial = Material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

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
                if (_material == null) _material = new Material(Prims.Unlit) { name = "Smoke", mainTexture = SurfaceTextures.SoftDot() };
                return _material;
            }
        }

        private void Tick(Camera cam, float now)
        {
            bool on = RenderLook.IsOn(LookEffect.Smoke);
            var renderer = _go.GetComponent<MeshRenderer>();
            if (renderer.enabled != on) renderer.enabled = on;
            if (!on) return;
            _go.transform.rotation = Quaternion.identity; // der Rauch rüttelt und kippt nicht mit dem Schlitten
            Vector3 right = cam.transform.right, up = cam.transform.up;
            for (int i = 0; i < P.Count; i++)
            {
                float turn = now / P.Seconds + (float)i / P.Count, age = Mathf.Repeat(turn, 1f), t = age * P.Seconds;
                float chance = Mathf.Repeat(Mathf.Floor(turn) * 0.618f + i * 0.382f, 1f), swirl = 6.28f * chance;
                var pos = new Vector3(Mathf.Sin(swirl + 2f * age), 0f, Mathf.Cos(swirl + 1.5f * age)) * (P.Spread * age)
                    + Vector3.up * (P.Rise * t * (1f - 0.35f * age)) + _wind * (t * age);
                float size = Mathf.Lerp(P.SizeStart, P.SizeEnd, Mathf.Sqrt(age)) * (0.8f + 0.4f * chance);
                float alpha = P.Opacity * Mathf.Clamp01(age * 12f) * (1f - age) * (1f - age);
                float a = swirl + age * (chance - 0.5f) * 3f;
                var x = (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * (0.5f * size);
                var y = (up * Mathf.Cos(a) - right * Mathf.Sin(a)) * (0.5f * size);
                int v = i * 4;
                _verts[v] = pos - x - y;
                _verts[v + 1] = pos + x - y;
                _verts[v + 2] = pos + x + y;
                _verts[v + 3] = pos - x + y;
                Color32 c = Palette.Alpha(Color.Lerp(Palette.Mg2Motor, Palette.Mg2Smoke, 0.35f + 0.65f * age), alpha);
                for (int k = 0; k < 4; k++) _colors[v + k] = c;
            }
            _mesh.vertices = _verts;
            _mesh.colors32 = _colors;
        }
    }
}
