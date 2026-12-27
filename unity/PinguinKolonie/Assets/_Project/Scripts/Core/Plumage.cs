using System;
using System.Collections.Generic;
using UnityEngine;

namespace SFE.Game
{
    /// <summary>
    /// Gemalte Bilder für Pinguine (ADR-34): Gefieder für Körper und Flügel, Augen. Jede Feder wird einzeln gerechnet und
    /// bekommt ihre Farbe als Ganzes – der Rand zwischen Bauch und Rücken franst darum von selbst Feder für Feder aus.
    /// Alles entsteht einmal beim Start aus Palettenfarben; keine fremden Bilder.
    /// </summary>
    public static class Plumage
    {
        /// <summary>Was an einem Bildpunkt vom Gefieder zu sehen ist.</summary>
        private struct Quill
        {
            /// <summary>Höhe (für die Struktur), Licht 0…1 (0 = im Schatten der Feder darüber), heller Saum an der Spitze, Zufall je Feder.</summary>
            public float Height, Light, Fringe, Chance;
            /// <summary>Mitte der Feder im Bild.</summary>
            public float U, V;
        }

        // Kopf und Hals: kleinere Federn als am Rumpf.
        private const int BodyColumns = 58;
        private const float HeadAt = 0.70f, BodyRows = 38f, HeadRows = 74f;

        private static float BodyRow(float v) => v < HeadAt ? v * BodyRows : HeadAt * BodyRows + (v - HeadAt) * HeadRows;
        private static float BodyRowInverse(float row) =>
            row < HeadAt * BodyRows ? row / BodyRows : HeadAt + (row - HeadAt * BodyRows) / HeadRows;

        private static float Chance(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        /// <summary>
        /// Dachziegelartig überlappende Federn, Spitze nach unten. <paramref name="row"/> = Höhe in Federreihen,
        /// <paramref name="columns"/> Federn nebeneinander über die Bildbreite.
        /// </summary>
        private static Quill Sample(float u, float row, int columns, Func<float, float> rowToV)
        {
            int top = Mathf.FloorToInt(row);
            for (int k = 2; k >= 0; k--)   // obere Reihen liegen auf den unteren
            {
                int root = top + k;
                float shift = (root & 1) == 0 ? 0f : 0.5f, across = u * columns + shift;
                int column = Mathf.FloorToInt(across);
                int id = ((column % columns) + columns) % columns;   // hinten schließt sich das Bild
                float chance = Chance(id, root), x = (across - column) * 2f - 1f;
                // runde, leicht ausgefranste Spitze – ein spitzer Bogen sähe nach Fischschuppe aus
                float ragged = 0.07f * Mathf.Sin(19f * x + 40f * chance) * Mathf.Abs(x);
                float length = 1.55f + 0.55f * chance - 0.80f * Mathf.Pow(Mathf.Abs(x), 2.8f) + ragged, down = root - row + 0.35f;
                if (down < 0f || down > length) continue;
                float t = down / length, side = Mathf.Abs(x);
                return new Quill
                {
                    Height = 0.12f + 0.42f * t + 0.18f * (1f - x * x) + 0.10f * Mathf.Max(0f, 1f - 8f * side)
                        + 0.035f * Mathf.Sin(2f * Mathf.PI * (4f * down + 3f * side)),
                    Light = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.85f, t)),
                    Fringe = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.80f, 0.97f, t)),
                    Chance = chance,
                    U = (column + 0.5f - shift) / columns,
                    V = rowToV(root - 0.9f),
                };
            }
            // Zwischen kurzen Federspitzen bleibt manchmal eine Lücke: dort das Gefieder darunter, sonst entstehen dunkle Punkte.
            return new Quill { Height = 0.3f, Light = 0.7f, U = u, V = rowToV(row) };
        }

        /// <summary>
        /// Farbe einer Stelle: im Schatten der oberen Feder dunkler (Richtung Deep Blue). Dunkles Gefieder bekommt helle
        /// Federsäume – so liest man auch auf fast Schwarzem die einzelne Feder.
        /// </summary>
        private static Color Tone(Color c, Quill q)
        {
            float bright = (c.r + c.g + c.b) / 3f;
            float k = ArtStyle.Feathers.Contrast, dark = Mathf.Lerp(0.50f, 0.13f, bright), rim = Mathf.Lerp(0.26f, 0f, bright);
            c = Palette.Shade(c, k * (dark * (1f - q.Light) + 0.05f * q.Chance));
            return Color.Lerp(c, Palette.PenguinWhite, k * rim * (q.Fringe + 0.25f * q.Chance));
        }

        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        private static Texture2D Cached(string key, Func<Texture2D> make)
        {
            if (Cache.TryGetValue(key, out var t) && t != null) return t;
            return Cache[key] = make();
        }

        // Die Federlage ist für alle Pinguine gleich und das Teure daran – einmal rechnen, für alle Farben nutzen. Nur
        // schwach gehalten: Nach dem Aufbau der Szene darf der Speicher (≈ 12 MB) wieder frei werden.
        private static readonly WeakReference<Quill[]> BodyLayout = new WeakReference<Quill[]>(null), WingLayout = new WeakReference<Quill[]>(null);

        private const int BodyW = 1024, BodyH = 512, WingSize = 512;

        private static Quill[] Layout(WeakReference<Quill[]> store, int w, int h, Func<float, float, Quill> at)
        {
            if (store.TryGetTarget(out var q)) return q;
            q = new Quill[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) q[y * w + x] = at((x + 0.5f) / w, (y + 0.5f) / h);
            store.SetTarget(q);
            return q;
        }

        private static Quill[] BodyQuills() => Layout(BodyLayout, BodyW, BodyH, (u, v) => Sample(u, BodyRow(v), BodyColumns, BodyRowInverse));
        private static Quill[] WingQuills() => Layout(WingLayout, WingSize, WingSize, (u, v) => Sample(u, v * WingRows, WingColumns, row => row / WingRows));

        private static Texture2D Feathers(string name, int w, int h, Quill[] quills, Func<float, float, Quill, Color> colorAt)
        {
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var q = quills[y * w + x];
                    px[y * w + x] = Tone(colorAt((x + 0.5f) / w, (y + 0.5f) / h, q), q);
                }
            return Upload(name, w, h, px, false);
        }

        private static Texture2D Upload(string name, int w, int h, Color32[] px, bool linear)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true, linear) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        private static Texture2D Colors(string name, int w, int h, Func<float, float, Color> at)
        {
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)   // zwei versetzte Proben glätten die Federkanten
                    px[y * w + x] = Color.Lerp(at((x + 0.25f) / w, (y + 0.25f) / h), at((x + 0.75f) / w, (y + 0.75f) / h), 0.5f);
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            t.SetPixels(px);
            t.Apply(true, true);
            return t;
        }

        /// <summary>
        /// Körper: u = Winkel (−180…180°, 0 = vorn), v = Höhe. <paramref name="colorAt"/> liefert die Farbe zu (Höhe, Winkel);
        /// gefragt wird überwiegend an der Federmitte, damit eine Feder einfarbig bleibt.
        /// </summary>
        public static Texture2D Body(string key, Func<float, float, Color> colorAt) => Cached("body" + key, () => Feathers("Gefieder", BodyW, BodyH, BodyQuills(),
            (u, v, q) => colorAt(Mathf.Lerp(v, q.V, 0.75f), -180f + 360f * Mathf.Lerp(u, q.U, 0.75f))));

        /// <summary>Struktur dazu (Normal-Map), für alle Pinguine dieselbe.</summary>
        public static Texture2D BodyNormal() => Cached("bodyNormal", () => Normal("Gefieder_Normal", BodyW, BodyH, 1.7f * ArtStyle.Feathers.Relief, BodyQuills()));

        private const int WingColumns = 16;
        private const float WingRows = 22f;

        /// <summary>Flügel: linke Bildhälfte außen (dunkel, heller Hinterrand), rechte innen (hell); v = 0 an der Spitze.</summary>
        public static Texture2D Wing(Color outside, Color inside) => Cached($"wing{outside}{inside}", () => Feathers("Fluegel", WingSize, WingSize, WingQuills(), (u, v, q) =>
        {
            // u = 0/1 Hinterkante, 0,5 Vorderkante; außen bis 0,5
            float at = Mathf.Lerp(u, q.U, 0.8f);
            return at > 0.04f && at < 0.53f ? outside : inside;
        }));

        public static Texture2D WingNormal() => Cached("wingNormal", () => Normal("Fluegel_Normal", WingSize, WingSize, 2f * ArtStyle.Feathers.Relief, WingQuills()));

        private static Texture2D Normal(string name, int w, int h, float strength, Quill[] quills)
        {
            float H(int x, int y) => quills[Mathf.Clamp(y, 0, h - 1) * w + (x + w) % w].Height;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var n = new Vector3((H(x - 1, y) - H(x + 1, y)) * strength, (H(x, y - 1) - H(x, y + 1)) * strength, 1f).normalized;
                    px[y * w + x] = new Color32((byte)((n.x * 0.5f + 0.5f) * 255), (byte)((n.y * 0.5f + 0.5f) * 255), (byte)((n.z * 0.5f + 0.5f) * 255), 255); // Stil-Lint: Rechnung
                }
            return Upload(name, w, h, px, true);
        }

        /// <summary>
        /// Auge von vorn: Pupille, Iris mit Strahlen und dunklem Rand, schmales Augenweiß, zwei Lichtpunkte.
        /// </summary>
        public static Texture2D Eye(Color iris) => Cached($"eye{iris}", () => Colors("Auge", 256, 256, (u, v) =>
        {
            float x = 2f * u - 1f, y = 2f * v - 1f, r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
            const float pupil = 0.36f, rim = 0.70f;
            float Dot(float cx, float cy, float size) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(size * 0.75f, size, new Vector2(x - cx, y - cy).magnitude));
            // Augenweiß, oben vom Lid beschattet
            var c = Palette.Shade(Palette.PenguinWhite, 0.10f + 0.25f * Mathf.Clamp01(y));
            float t = Mathf.InverseLerp(pupil, rim, r);
            float rays = Mathf.PerlinNoise(a * 9f + 40f, r * 3f) - 0.5f + 0.35f * Mathf.Sin(a * 23f);
            // unten heller: dort fällt das Licht hinein
            var inner = Palette.Shade(iris, Mathf.Clamp01(0.30f - 0.28f * y * r + 0.22f * rays * (1f - t) + 0.75f * Mathf.Pow(t, 5f)));
            c = Color.Lerp(inner, c, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(rim, rim + 0.05f, r)));
            c = Color.Lerp(Palette.EyePupil, c, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(pupil - 0.04f, pupil, r)));
            c = Color.Lerp(c, Palette.PenguinWhite, Mathf.Max(Dot(-0.20f, 0.26f, 0.15f), 0.7f * Dot(0.20f, -0.22f, 0.08f)));
            return c;
        }));
    }
}
