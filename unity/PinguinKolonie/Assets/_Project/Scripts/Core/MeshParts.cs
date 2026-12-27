using System;
using System.Collections.Generic;
using UnityEngine;

namespace SFE.Game
{
    /// <summary>
    /// Setzt ein Bauteil aus vielen Einzelteilen (Bretter, Rohre, Rümpfe) zu <b>einem</b> Mesh zusammen (ADR-33): Eine Kiste
    /// aus zwanzig Leisten kostet so einen Zeichenaufruf statt zwanzig. Zwei Dinge machen die Teile glaubwürdig:
    /// - Fasen: Keine echte Kante ist messerscharf. Jede Box hat ringsum eine schmale Schräge; die Flächen behalten ihre
    ///   eigene Richtung, die Schräge vermittelt dazwischen („Weighted Normals“) und fängt im Streiflicht einen Glanz.
    ///   Das kostet keine Eckpunkte mehr als Unitys Würfel (24).
    /// - UV in Metern: Maserung und Bürststriche sind überall gleich groß und laufen entlang der längeren Seite.
    /// Fertige Meshes gehören in <see cref="Shapes.Cached"/>.
    /// </summary>
    public sealed class MeshParts
    {
        private readonly List<Vector3> _v = new List<Vector3>();
        private readonly List<Vector3> _n = new List<Vector3>();
        private readonly List<Vector2> _uv = new List<Vector2>();
        private readonly List<int> _t = new List<int>();

        // ---------- Quader ----------

        public MeshParts Box(Vector3 center, Vector3 size) => Box(center, size, Quaternion.identity);

        /// <param name="bevel">Breite der Fase in Metern; negativ = <see cref="ArtStyle.Detail.Bevel"/>.</param>
        public MeshParts Box(Vector3 center, Vector3 size, Quaternion turn, float bevel = -1f)
        {
            int start = _v.Count;
            // Jedes Brett liest eine andere Stelle der Maserung.
            var shift = new Vector2(center.x * 1.7f + center.y * 3.1f, center.z * 2.3f + center.y * 1.3f);
            AddBox(size, size, bevel < 0f ? ArtStyle.Detail.Bevel : bevel, shift);
            for (int i = start; i < _v.Count; i++)
            {
                _v[i] = center + turn * _v[i];
                _n[i] = turn * _n[i];
            }
            return this;
        }

        /// <summary>
        /// Einheitswürfel mit Fase für ein Teil, das per Skalierung auf <paramref name="world"/> Meter kommt
        /// (<see cref="Prims.Make"/>): Fase und UV sind so verzerrt, dass sie nach dem Skalieren stimmen.
        /// </summary>
        public static Mesh UnitBox(Vector3 world)
        {
            var p = new MeshParts();
            p.AddBox(Vector3.one, world, ArtStyle.Detail.Bevel, Vector2.zero);
            return p.ToMesh();
        }

        private void AddBox(Vector3 size, Vector3 world, float bevel, Vector2 shift)
        {
            float b = Mathf.Min(bevel, 0.3f * Mathf.Min(world.x, world.y, world.z));
            int o = _v.Count;
            // Je Ecke drei Eckpunkte, einer für jede angrenzende Fläche: Index = Ecke × 3 + Achse.
            for (int c = 0; c < 8; c++)
            {
                for (int axis = 0; axis < 3; axis++)
                {
                    var p = Vector3.zero;
                    var n = Vector3.zero;
                    for (int k = 0; k < 3; k++)
                    {
                        float sign = (c >> k & 1) == 0 ? -1f : 1f;
                        float inset = k == axis || world[k] <= 0f ? 0f : b / world[k];
                        p[k] = sign * (0.5f - inset);
                        if (k == axis) n[k] = sign;
                    }
                    int u = (axis + 1) % 3, w = (axis + 2) % 3;
                    if (world[w] > world[u]) { int x = u; u = w; w = x; }
                    _v.Add(new Vector3(p.x * size.x, p.y * size.y, p.z * size.z));
                    _n.Add(n);
                    _uv.Add(new Vector2(p[u] * world[u], p[w] * world[w]) + shift);
                }
            }
            for (int axis = 0; axis < 3; axis++)
            {
                int u = (axis + 1) % 3, w = (axis + 2) % 3;
                for (int s = 0; s < 2; s++)
                {
                    int c = s << axis;
                    Quad(o + c * 3 + axis, o + (c | 1 << u) * 3 + axis, o + (c | 1 << u | 1 << w) * 3 + axis, o + (c | 1 << w) * 3 + axis);
                }
                if (b <= 0f) continue;
                // Vier Fasen parallel zu dieser Achse, zwischen den Flächen u und w
                for (int s = 0; s < 4; s++)
                {
                    int c0 = (s & 1) << u | (s >> 1) << w, c1 = c0 | 1 << axis;
                    Quad(o + c0 * 3 + u, o + c0 * 3 + w, o + c1 * 3 + w, o + c1 * 3 + u);
                }
            }
            if (b <= 0f) return;
            for (int c = 0; c < 8; c++) Tri(o + c * 3, o + c * 3 + 1, o + c * 3 + 2);
        }

        private void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        /// <summary>Dreieck so herum, dass seine Vorderseite zu den Normalen seiner Ecken passt.</summary>
        private void Tri(int a, int b, int c)
        {
            var face = Vector3.Cross(_v[b] - _v[a], _v[c] - _v[a]);
            if (Vector3.Dot(face, _n[a] + _n[b] + _n[c]) < 0f) { int x = b; b = c; c = x; }
            _t.Add(a); _t.Add(b); _t.Add(c);
        }

        /// <summary>Fertiges Mesh übernehmen, in seinen eigenen Achsen skaliert.</summary>
        public MeshParts Add(Mesh mesh, Vector3 at, Vector3 scale)
        {
            var v = mesh.vertices;
            var t = mesh.triangles;
            var soup = new List<Vector3>(t.Length);
            foreach (int i in t) soup.Add(at + new Vector3(v[i].x * scale.x, v[i].y * scale.y, v[i].z * scale.z));
            return Soup(soup, 35f);
        }

        // ---------- Rundes ----------

        /// <summary>Runder Stab von <paramref name="a"/> nach <paramref name="b"/>, Enden angefast.</summary>
        public MeshParts Rod(Vector3 a, Vector3 b, float radius, float endRadius = -1f)
        {
            if (endRadius < 0f) endRadius = radius;
            float len = (b - a).magnitude, f = Mathf.Min(ArtStyle.Detail.Bevel, 0.3f * Mathf.Min(radius, len));
            return Revolve(a, b - a, new Vector2(0f, 0f), new Vector2(0f, radius - f), new Vector2(f, radius),
                new Vector2(len - f, endRadius), new Vector2(len, Mathf.Max(0f, endRadius - f)), new Vector2(len, 0f));
        }

        /// <summary>Kugel oder Ellipsoid mit den Durchmessern <paramref name="size"/>.</summary>
        public MeshParts Ball(Vector3 center, Vector3 size)
        {
            int n = ArtStyle.Detail.SegmentsFor(Mathf.Max(size.x, Mathf.Max(size.y, size.z))), rings = Mathf.Max(4, n / 2);
            var sections = new List<Vector3[]>();
            for (int i = 0; i <= rings; i++)
            {
                float a = Mathf.PI * i / rings, r = 0.5f * Mathf.Sin(a);
                sections.Add(Ellipse(center, r * size.x, r * size.y, n, -0.5f * size.z * Mathf.Cos(a)));
            }
            return Loft(sections, 70f, false);
        }

        /// <summary>Drehteil: Profil aus (Abstand entlang der Achse, Radius) in Metern.</summary>
        public MeshParts Revolve(Vector3 origin, Vector3 axis, params Vector2[] profile)
        {
            var turn = Quaternion.FromToRotation(Vector3.forward, axis);
            float max = 0f;
            foreach (var p in profile) max = Mathf.Max(max, p.y);
            int n = ArtStyle.Detail.SegmentsFor(2f * max);
            var sections = new List<Vector3[]>();
            foreach (var p in profile)
                sections.Add(Ellipse(Vector3.zero, p.y, p.y, n, p.x));
            foreach (var s in sections)
                for (int i = 0; i < s.Length; i++) s[i] = origin + turn * s[i];
            return Loft(sections, 40f, false);
        }

        /// <summary>Ellipse quer zur z-Achse als Querschnitt für <see cref="Loft"/>.</summary>
        public static Vector3[] Ellipse(Vector3 center, float rx, float ry, int n, float z = 0f)
        {
            var s = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = 2f * Mathf.PI * i / n;
                s[i] = center + new Vector3(Mathf.Sin(a) * rx, Mathf.Cos(a) * ry, z);
            }
            return s;
        }

        /// <summary>Rechteck mit runden Ecken quer zur z-Achse; <paramref name="top"/> = Eckradius oben, <paramref name="bottom"/> = unten.</summary>
        public static Vector3[] RoundRect(Vector3 center, float w, float h, float top, float bottom, int perCorner = 5)
        {
            var s = new List<Vector3>();
            for (int k = 0; k < 4; k++)
            {
                float sx = k < 2 ? 1f : -1f, sy = k == 0 || k == 3 ? 1f : -1f;
                float r = Mathf.Min(sy > 0 ? top : bottom, 0.5f * Mathf.Min(w, h));
                for (int i = 0; i < perCorner; i++)
                {
                    float a = (k * 90f + 90f * i / (perCorner - 1)) * Mathf.Deg2Rad;
                    s.Add(center + new Vector3(sx * (w / 2f - r) + Mathf.Sin(a) * r, sy * (h / 2f - r) + Mathf.Cos(a) * r, 0f));
                }
            }
            return s.ToArray();
        }

        /// <summary>
        /// Spannt eine Haut über Querschnitte (geschlossene Linienzüge mit gleich vielen Punkten): Rümpfe, Wagenkästen, Fische.
        /// Kanten flacher als <paramref name="angle"/> Grad werden rund schattiert, steilere bleiben Kanten.
        /// </summary>
        public MeshParts Loft(IList<Vector3[]> sections, float angle = 35f, bool caps = true)
        {
            var soup = new List<Vector3>();
            int n = sections[0].Length;
            var mid = new Vector3[sections.Count];
            for (int s = 0; s < mid.Length; s++)
            {
                foreach (var p in sections[s]) mid[s] += p;
                mid[s] /= n;
            }
            // Eine Drehrichtung für die ganze Haut, aus dem umschlossenen Rauminhalt bestimmt: Bei ein- und auswärts
            // laufenden Profilen (Laternendach, Räder) zeigt „weg von der Mitte“ nicht überall nach außen.
            float volume = 0f;
            for (int s = 0; s + 1 < sections.Count; s++)
            {
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    Vector3 a = sections[s][i], b = sections[s][j], c = sections[s + 1][i], d = sections[s + 1][j];
                    soup.Add(a); soup.Add(b); soup.Add(d);
                    soup.Add(a); soup.Add(d); soup.Add(c);
                }
            }
            if (caps)
            {
                int e = sections.Count - 1;
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    soup.Add(mid[0]); soup.Add(sections[0][j]); soup.Add(sections[0][i]);
                    soup.Add(mid[e]); soup.Add(sections[e][i]); soup.Add(sections[e][j]);
                }
            }
            for (int i = 0; i < soup.Count; i += 3)
                volume += Vector3.Dot(soup[i] - mid[0], Vector3.Cross(soup[i + 1] - mid[0], soup[i + 2] - mid[0]));
            if (volume < 0f)
                for (int i = 0; i < soup.Count; i += 3) { var x = soup[i + 1]; soup[i + 1] = soup[i + 2]; soup[i + 2] = x; }
            return Soup(soup, angle);
        }

        /// <summary>
        /// Gewölbte Fläche aus einem Raster (<paramref name="at"/> nimmt 0…1 × 0…1), Vorderseite nach <paramref name="outward"/>.
        /// </summary>
        public MeshParts Grid(int nu, int nv, Func<float, float, Vector3> at, Vector3 outward, float angle = 60f)
        {
            var p = new Vector3[(nu + 1) * (nv + 1)];
            for (int j = 0; j <= nv; j++)
                for (int i = 0; i <= nu; i++) p[j * (nu + 1) + i] = at((float)i / nu, (float)j / nv);
            var soup = new List<Vector3>();
            var sum = Vector3.zero;
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    Vector3 a = p[j * (nu + 1) + i], b = p[j * (nu + 1) + i + 1], c = p[(j + 1) * (nu + 1) + i], d = p[(j + 1) * (nu + 1) + i + 1];
                    soup.Add(a); soup.Add(b); soup.Add(d);
                    soup.Add(a); soup.Add(d); soup.Add(c);
                    sum += Vector3.Cross(b - a, d - a) + Vector3.Cross(d - a, c - a);
                }
            if (Vector3.Dot(sum, outward) < 0f)
                for (int i = 0; i < soup.Count; i += 3) { var x = soup[i + 1]; soup[i + 1] = soup[i + 2]; soup[i + 2] = x; }
            return Soup(soup, angle);
        }

        /// <summary>
        /// Block mit gerundetem Rand auf einer gekrümmten Fläche (Schneeblöcke): <paramref name="at"/> liefert den Ort zu
        /// (u, v, Tiefe); der Rand sinkt auf Tiefe 1, das Innere liegt auf 0.
        /// </summary>
        public MeshParts Pillow(int nu, int nv, float edge, Func<float, float, float, Vector3> at, Vector3 outward)
        {
            float Param(float x, int n) =>
                x < 0.5f / n ? 0f : x > 1f - 0.5f / n ? 1f : edge + (1f - 2f * edge) * (x * n - 1f) / Mathf.Max(1, n - 2);
            return Grid(nu, nv, (u, v) =>
            {
                float a = Param(u, nu), b = Param(v, nv);
                return at(a, b, a <= 0f || a >= 1f || b <= 0f || b >= 1f ? 1f : 0f);
            }, outward);
        }

        // ---------- Dreiecke mit Glättung nach Winkel ----------

        /// <summary>
        /// Einzelne Dreiecke übernehmen: Eckpunkte verschmelzen, Normalen nach Flächengröße gewichtet mitteln – aber nur
        /// über Kanten, die flacher als <paramref name="angle"/> sind (wie „Smooth by Angle“ in Blender).
        /// </summary>
        private MeshParts Soup(List<Vector3> soup, float angle)
        {
            float cos = Mathf.Cos(angle * Mathf.Deg2Rad);
            int faces = soup.Count / 3;
            var area = new Vector3[faces];
            var around = new Dictionary<(int, int, int), List<int>>();
            for (int f = 0; f < faces; f++)
            {
                area[f] = Vector3.Cross(soup[f * 3 + 1] - soup[f * 3], soup[f * 3 + 2] - soup[f * 3]);
                if (area[f].sqrMagnitude < 1e-14f) continue; // Pol: Dreieck ohne Fläche
                for (int k = 0; k < 3; k++)
                {
                    var key = Key(soup[f * 3 + k], 1e4f);
                    if (!around.TryGetValue(key, out var list)) around[key] = list = new List<int>();
                    list.Add(f);
                }
            }
            var merged = new Dictionary<((int, int, int), (int, int, int), int), int>();
            for (int f = 0; f < faces; f++)
            {
                if (area[f].sqrMagnitude < 1e-14f) continue;
                var dir = area[f] / area[f].magnitude;
                // Struktur entlang der Achse projiziert, auf die die Fläche am meisten zeigt; u läuft möglichst waagerecht.
                float ax = Mathf.Abs(dir.x), ay = Mathf.Abs(dir.y), az = Mathf.Abs(dir.z);
                int side = ay >= ax && ay >= az ? 1 : ax >= az ? 0 : 2;
                int first = _t.Count;
                for (int k = 0; k < 3; k++)
                {
                    var p = soup[f * 3 + k];
                    var pk = Key(p, 1e4f);
                    var n = Vector3.zero;
                    foreach (int g in around[pk])
                        if (Vector3.Dot(dir, area[g]) >= cos * area[g].magnitude) n += area[g];
                    n = n / Mathf.Max(n.magnitude, 1e-12f);
                    var key = (pk, Key(n, 100f), side);
                    if (!merged.TryGetValue(key, out int index))
                    {
                        merged[key] = index = _v.Count;
                        _v.Add(p);
                        _n.Add(n);
                        _uv.Add(side == 0 ? new Vector2(p.z, p.y) : side == 1 ? new Vector2(p.z, p.x) : new Vector2(p.x, p.y));
                    }
                    _t.Add(index);
                }
                // Winzige Dreiecke können beim Verschmelzen zusammenfallen.
                if (_t[first] == _t[first + 1] || _t[first + 1] == _t[first + 2] || _t[first] == _t[first + 2]) _t.RemoveRange(first, 3);
            }
            return this;
        }

        private static (int, int, int) Key(Vector3 p, float scale) =>
            (Mathf.RoundToInt(p.x * scale), Mathf.RoundToInt(p.y * scale), Mathf.RoundToInt(p.z * scale));

        public Mesh ToMesh()
        {
            var m = new Mesh();
            if (_v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(_v);
            m.SetNormals(_n);
            m.SetUVs(0, _uv);
            m.SetTriangles(_t, 0);
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }
    }
}
