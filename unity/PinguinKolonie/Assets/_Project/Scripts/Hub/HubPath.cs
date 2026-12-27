using System;
using System.Collections.Generic;
using UnityEngine;

namespace SFE.Game
{
    /// <summary>
    /// Wegsuche für Klicks im Hub (ADR-42): Pip geht um Wände und Figuren herum und durch die Tür, statt geradeaus gegen die Wand.
    /// Feines Raster über der Scholle, kürzester Weg (A*), danach zu wenigen geraden Stücken gestrafft. Kennt nur die Frage „ist
    /// dieser Punkt gesperrt?“ – neue Gebäude brauchen hier keine Änderung. Gerechnet wird einmal je Klick.
    /// </summary>
    public static class HubPath
    {
        /// <summary>Rasterweite (m): fein genug, dass mehrere Reihen durch die Labortür passen.</summary>
        private const float Step = 0.2f;
        private const float Sample = 0.05f;

        /// <summary>Freie gerade Strecke? Der Anfang zählt nicht mit – dort steht Pip schon.</summary>
        public static bool Clear(Vector3 from, Vector3 to, Func<Vector3, bool> blocked)
        {
            var way = to - from;
            way.y = 0f;
            int n = Mathf.Max(1, Mathf.CeilToInt(way.magnitude / Sample));
            for (int i = 1; i <= n; i++)
                if (blocked(from + way * ((float)i / n))) return false;
            return true;
        }

        /// <summary>
        /// Weg als Liste von Wegpunkten, ohne den Start; leer = Pip steht schon richtig.
        /// </summary>
        /// <param name="radius">Halbmesser der begehbaren Fläche um den Ursprung.</param>
        /// <param name="near">Es genügt, so nah an <paramref name="goal"/> zu kommen (Figuren); 0 = genau dorthin.</param>
        /// <param name="arrived">Zusätzliche Bedingung am Ziel (z. B. Sicht auf die Figur) oder null.</param>
        /// <param name="reached">Falsch, wenn das Ziel nicht erreichbar ist – dann endet der Weg am nächstgelegenen Punkt.</param>
        public static List<Vector3> Find(Vector3 start, Vector3 goal, float radius, float near, Func<Vector3, bool> blocked,
            Func<Vector3, bool> arrived, out bool reached)
        {
            start.y = goal.y = 0f;
            bool Done(Vector3 p) => near > 0f
                ? (p - goal).magnitude <= near && (arrived == null || arrived(p))
                : (p - goal).magnitude <= Step && Clear(p, goal, blocked);

            reached = true;
            if (near > 0f && !blocked(start) && Done(start)) return new List<Vector3>();
            var straight = near > 0f ? goal + (start - goal).normalized * (near - 0.05f) : goal;
            if (straight.magnitude <= radius && Clear(start, straight, blocked) && (near <= 0f || Done(straight))) return new List<Vector3> { straight };

            int half = Mathf.CeilToInt(radius / Step), size = 2 * half + 1;
            Vector3 At(int c) => new Vector3((c % size - half) * Step, 0f, (c / size - half) * Step);
            var known = new sbyte[size * size]; // 0 = ungeprüft, 1 = frei, −1 = gesperrt
            bool Free(int c)
            {
                if (known[c] == 0) known[c] = (sbyte)(At(c).magnitude <= radius && !blocked(At(c)) ? 1 : -1);
                return known[c] > 0;
            }

            // Nächstes freies Feld zum Start (Pip kann dicht an einer Wand oder Figur stehen); eins mit freier Strecke geht vor
            int first = -1;
            float bestStart = float.MaxValue;
            for (int c = 0; c < known.Length; c++)
            {
                float d = (At(c) - start).magnitude;
                if (d >= bestStart || d > 2f || !Free(c)) continue;
                float cost = Clear(start, At(c), blocked) ? d : d + 2f;
                if (cost < bestStart) { bestStart = cost; first = c; }
            }
            if (first < 0) { reached = false; return new List<Vector3>(); }

            var length = new float[known.Length];
            var from = new int[known.Length];
            for (int c = 0; c < length.Length; c++) { length[c] = float.MaxValue; from[c] = -1; }
            float Rest(int c) => Mathf.Max(0f, (At(c) - goal).magnitude - Mathf.Max(near, Step));
            var open = new Heap();
            length[first] = 0f;
            open.Push(first, Rest(first));
            int end = -1, closest = first;
            var settled = new bool[known.Length];
            while (open.Count > 0)
            {
                int c = open.Pop();
                if (settled[c]) continue;
                settled[c] = true;
                if (Done(At(c))) { end = c; break; }
                if ((At(c) - goal).sqrMagnitude < (At(closest) - goal).sqrMagnitude) closest = c;
                int x = c % size, y = c / size;
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if ((dx == 0 && dy == 0) || nx < 0 || ny < 0 || nx >= size || ny >= size) continue;
                        int n = ny * size + nx;
                        if (settled[n] || !Free(n)) continue;
                        if (dx != 0 && dy != 0 && (!Free(y * size + nx) || !Free(ny * size + x))) continue; // nicht über Ecken
                        float l = length[c] + (dx != 0 && dy != 0 ? 1.41421356f : 1f) * Step;
                        if (l >= length[n]) continue;
                        length[n] = l;
                        from[n] = c;
                        open.Push(n, l + Rest(n));
                    }
                }
            }
            reached = end >= 0;

            var raw = new List<Vector3>();
            for (int c = reached ? end : closest; c >= 0; c = from[c]) raw.Add(At(c));
            raw.Reverse();
            if (reached && near <= 0f) raw.Add(goal);

            // Straffen: von jedem Punkt so weit wie möglich geradeaus
            var path = new List<Vector3>();
            var here = start;
            for (int i = 0; i < raw.Count;)
            {
                int far = raw.Count - 1;
                while (far > i && !Clear(here, raw[far], blocked)) far--;
                path.Add(raw[far]);
                here = raw[far];
                i = far + 1;
            }
            return path;
        }

        /// <summary>Kleinster Wert zuerst (binärer Haufen).</summary>
        private sealed class Heap
        {
            private readonly List<(int Item, float Key)> _a = new List<(int, float)>();
            public int Count => _a.Count;

            public void Push(int item, float key)
            {
                _a.Add((item, key));
                for (int i = _a.Count - 1; i > 0;)
                {
                    int up = (i - 1) / 2;
                    if (_a[up].Key <= _a[i].Key) break;
                    (_a[up], _a[i]) = (_a[i], _a[up]);
                    i = up;
                }
            }

            public int Pop()
            {
                int top = _a[0].Item, last = _a.Count - 1;
                _a[0] = _a[last];
                _a.RemoveAt(last);
                for (int i = 0; ;)
                {
                    int l = 2 * i + 1, r = l + 1, min = i;
                    if (l < last && _a[l].Key < _a[min].Key) min = l;
                    if (r < last && _a[r].Key < _a[min].Key) min = r;
                    if (min == i) return top;
                    (_a[min], _a[i]) = (_a[i], _a[min]);
                    i = min;
                }
            }
        }
    }
}
