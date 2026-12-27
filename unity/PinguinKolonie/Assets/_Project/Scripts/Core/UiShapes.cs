using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SFE.Game
{
    /// <summary>Symbole der Oberfläche, gezeichnet in <see cref="UiShapes"/> (die eingebaute Schrift hat keine).</summary>
    public enum Icon
    {
        None, Play, Undo, Reset, Book, Sliders, Search, Check, Cross, Bang, Star,
        Igloo, Lantern, Wall, Move, Erase, Sort, Fish, Box, Shelf, Belt, Robot,
        Next, Arrow, Info, Speech,
    }

    /// <summary>
    /// Formen der Oberfläche (ADR-36): abgerundete Flächen, Rahmen, Fenster mit Schatten und Symbole. Alles wird einmal
    /// gerechnet und ist weiß – die Farbe kommt von <c>Image.color</c>. Kein Bild im Projekt, keine Lizenz.
    /// </summary>
    public static class UiShapes
    {
        /// <summary>Bildpunkte je Einheit der Referenzauflösung: 2 hält Kanten auch in QHD und 4K scharf.</summary>
        private const int Density = 2;
        private const int IconPixels = 96;
        private const float IconStroke = 2.3f;

        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        /// <summary>Gefüllte Fläche mit runden Ecken, dehnbar.</summary>
        public static Sprite Rounded(int radius) => Sliced("rund" + radius, radius, 0, (inside, y) => inside);

        /// <summary>Nur der Rahmen, <see cref="ArtStyle.Ui.Edge"/> stark.</summary>
        public static Sprite Outline(int radius) => Sliced("rahmen" + radius, radius, 0,
            (inside, y) => inside, (d, y) => Cover(d) * (1f - Cover(d + ArtStyle.Ui.Edge)));

        /// <summary>Nur der farbige Streifen an der Oberkante eines Fensters.</summary>
        public static Sprite TopStripe(int radius, float height) => Sliced("streifen" + radius, radius, 0,
            (inside, y) => inside, (d, y) => Cover(d) * Mathf.Clamp01((height - y) * Density + 0.5f));

        /// <summary>
        /// Fläche samt weichem Schatten. Der Schatten liegt außerhalb des Rechtecks: <see cref="UiShadow"/> zieht das
        /// Bild um <see cref="ArtStyle.Ui.ShadowSpread"/> nach außen, Größe und Klickfläche bleiben unverändert.
        /// </summary>
        public static Sprite Raised(int radius) => Sliced("fenster" + radius, radius, ArtStyle.Ui.ShadowSpread, (inside, y) => inside);

        public static Sprite Circle()
        {
            return Cached("kreis", () => Build("Kreis", IconPixels, IconPixels, true, (x, y) =>
            {
                float r = IconPixels / 2f, dx = x - r, dy = y - r;
                return Mathf.Clamp01(r - 1f - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
            }, 0f));
        }

        public static Sprite Symbol(Icon icon) => Cached("symbol" + icon, () =>
        {
            var strokes = Parse(Paths[icon]);
            const float unit = 24f / IconPixels;
            return Build("Symbol_" + icon, IconPixels, IconPixels, true, (x, y) =>
            {
                var p = new Vector2(x * unit, 24f - y * unit);
                float d = float.MaxValue;
                foreach (var s in strokes) d = Mathf.Min(d, s(p));
                return Mathf.Clamp01(-d / unit + 0.5f);
            }, 0f);
        });

        // ---------------------------------------------------------------- Symbole im Raster 24 × 24, y nach unten

        // L = Linienzug · F = gefüllte Fläche · C = Kreislinie (Mitte, Radius) · A = Bogen (Mitte, Radius, von, bis in Grad) · D = Punkt
        private static readonly Dictionary<Icon, string> Paths = new Dictionary<Icon, string>
        {
            [Icon.Play] = "F 7 4 7 20 20 12",
            [Icon.Undo] = "L 9 4 4 9 9 14; L 4 9 14 9; A 14 14.5 5.5 -90 90; L 14 20 10 20",
            [Icon.Reset] = "A 12 12.5 8 -50 215; L 17.2 1.8 17.2 6.4 12.6 6.4",
            [Icon.Book] = "L 12 6.500 3.5 4.5 3.5 18 12 20 20.5 18 20.5 4.5 12 6.5 12 20",
            [Icon.Sliders] = "L 3.500 7 12 7; C 15 7 2.5; L 18 7 20.5 7; L 3.500 17 6 17; C 9 17 2.5; L 12 17 20.5 17",
            [Icon.Search] = "C 10.5 10.5 6.5; L 15.5 15.5 20.5 20.5",
            [Icon.Check] = "L 5 12.5 10 17.5 19 7.5",
            [Icon.Cross] = "L 6 6 18 18; L 18 6 6 18",
            [Icon.Bang] = "L 12 4.5 12 13.5; D 12 18.8 1.6",
            [Icon.Star] = "F 12 1.8 15.1 8.3 22.2 9.2 17 14.1 18.3 21.2 12 17.7 5.7 21.2 7 14.1 1.8 9.2 8.9 8.3",
            [Icon.Igloo] = "A 12 19.5 10 180 360; L 2 19.5 9 19.5; A 12 19.5 3 180 360; L 15 19.5 22 19.5; L 5 12.8 19 12.8; L 12 9.5 12 12.8",
            [Icon.Lantern] = "L 8.500 9 15.5 9 17 18 7 18 8.5 9; L 9 9 12 4 15 9; L 12 12.3 12 14.7; L 9 21.3 15 21.3",
            [Icon.Wall] = "L 3 6 21 6 21 18 3 18 3 6; L 3 12 21 12; L 9 6 9 12; L 15 6 15 12; L 12 12 12 18; L 6 12 6 18; L 18 12 18 18",
            [Icon.Move] = "L 12 3 12 21; L 3 12 21 12; L 9 6 12 3 15 6; L 9 18 12 21 15 18; L 6 9 3 12 6 15; L 18 9 21 12 18 15",
            [Icon.Erase] = "L 3.500 14.5 13 4.5 20 11 11.5 20 8.5 20 3.5 14.5; L 8.300 9.5 15.6 15.8; L 11.5 20 20.5 20",
            [Icon.Sort] = "L 4 6 20 6; L 7 12 17 12; L 10 18 14 18",
            [Icon.Fish] = "A 9.5 17 8.2 -142.4 -37.6; A 9.5 7 8.2 37.6 142.4; L 16 12 21 7 21 17 16 12; D 7 11.300 1.2",
            [Icon.Box] = "L 3.500 7.5 12 3 20.5 7.5 20.5 16.5 12 21 3.5 16.5 3.5 7.5 12 12 20.5 7.5; L 12 12 12 21",
            [Icon.Shelf] = "L 4 3 4 21; L 20 3 20 21; L 4 9 20 9; L 4 17.500 20 17.5; L 7.5 9 7.5 5 12 5 12 9; L 11.5 17.5 11.5 13 16.5 13 16.5 17.5",
            [Icon.Belt] = "C 6 16 3; C 18 16 3; L 6 13 18 13; L 6 19 18 19; L 8.500 13 8.5 5.5 15.5 5.5 15.5 13",
            [Icon.Next] = "L 9 5 16 12 9 19",
            [Icon.Arrow] = "L 4 12 20 12; L 14 6 20 12 14 18",
            [Icon.Info] = "C 12 12 9; L 12 11.5 12 16.5; D 12 7.600 1.4",
            [Icon.Speech] = "L 4 5 20 5 20 16 12.5 16 8 20.5 8 16 4 16 4 5",
            [Icon.Robot] = "L 4.5 9 19.5 9 19.5 20 4.5 20 4.5 9; L 12 9 12 5; D 12 4 1.8; D 9 13.300 1.5; D 15 13.300 1.5; L 9.500 16.8 14.5 16.8",
        };

        private static List<Func<Vector2, float>> Parse(string path)
        {
            var list = new List<Func<Vector2, float>>();
            const float half = IconStroke / 2f;
            foreach (string part in path.Split(';'))
            {
                var words = part.Trim().Split(' ');
                var n = new float[words.Length - 1];
                for (int i = 0; i < n.Length; i++) n[i] = float.Parse(words[i + 1], CultureInfo.InvariantCulture);
                switch (words[0])
                {
                    case "L":
                        for (int i = 0; i + 3 < n.Length; i += 2)
                        {
                            Vector2 a = new Vector2(n[i], n[i + 1]), b = new Vector2(n[i + 2], n[i + 3]);
                            list.Add(p => ToSegment(p, a, b) - half);
                        }
                        break;
                    case "C":
                        list.Add(p => Mathf.Abs(Vector2.Distance(p, new Vector2(n[0], n[1])) - n[2]) - half);
                        break;
                    case "D":
                        list.Add(p => Vector2.Distance(p, new Vector2(n[0], n[1])) - n[2]);
                        break;
                    case "A":
                        list.Add(p => ToArc(p, n) - half);
                        break;
                    case "F":
                        list.Add(p => ToPolygon(p, n) - 0.4f); // Ecken leicht gerundet
                        break;
                    default:
                        throw new FormatException("Unbekannter Symbolbefehl: " + words[0]);
                }
            }
            return list;
        }

        private static float ToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * t);
        }

        private static float ToArc(Vector2 p, float[] n)
        {
            var c = new Vector2(n[0], n[1]);
            float mid = (n[3] + n[4]) / 2f, span = (n[4] - n[3]) / 2f;
            float angle = Mathf.Atan2(p.y - c.y, p.x - c.x) * Mathf.Rad2Deg;
            float off = Mathf.DeltaAngle(mid, angle);
            if (Mathf.Abs(off) <= span) return Mathf.Abs(Vector2.Distance(p, c) - n[2]);
            float end = (mid + Mathf.Sign(off) * span) * Mathf.Deg2Rad;
            return Vector2.Distance(p, c + new Vector2(Mathf.Cos(end), Mathf.Sin(end)) * n[2]);
        }

        private static float ToPolygon(Vector2 p, float[] n)
        {
            float d = float.MaxValue;
            bool inside = false;
            int count = n.Length / 2;
            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                Vector2 a = new Vector2(n[2 * i], n[2 * i + 1]), b = new Vector2(n[2 * j], n[2 * j + 1]);
                d = Mathf.Min(d, ToSegment(p, a, b));
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside ? -d : d;
        }

        // ---------------------------------------------------------------- Dehnbare Flächen

        /// <summary>Deckung an einer Kante; <paramref name="d"/> in Einheiten, negativ = innen.</summary>
        private static float Cover(float d) => Mathf.Clamp01(-d * Density + 0.5f);

        private static Sprite Sliced(string key, int radius, int pad, Func<float, float, float> plain, Func<float, float, float> shape = null)
        {
            return Cached(key, () =>
            {
                int border = (radius + pad + 2) * Density, size = border * 2 + 2;
                float half = size / 2f / Density, box = half - pad;
                float Distance(float x, float y)
                {
                    float qx = Mathf.Abs(x) - box + radius, qy = Mathf.Abs(y) - box + radius;
                    float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                    return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                }
                return Build(key, size, size, false, (px, py) =>
                {
                    float x = px / Density - half, y = py / Density - half, d = Distance(x, y);
                    return shape != null ? shape(d, box - y) : plain(Cover(d), box - y);
                }, border, pad == 0 ? (Func<float, float, float>)null : (px, py) =>
                {
                    float x = px / Density - half, y = py / Density - half + ArtStyle.Ui.ShadowDrop;
                    float far = Mathf.Clamp01(1f - Mathf.Max(0f, Distance(x, y) + ArtStyle.Ui.ShadowDrop) / (pad - 1f));
                    return ArtStyle.Ui.ShadowStrength * far * far;
                });
            });
        }

        private static Sprite Cached(string key, Func<Sprite> build)
        {
            if (Cache.TryGetValue(key, out var s) && s != null) return s;
            return Cache[key] = build();
        }

        private static Sprite Build(string name, int w, int h, bool mips, Func<float, float, float> cover, float border,
            Func<float, float, float> shadow = null)
        {
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float a = cover(x + 0.5f, y + 0.5f), under = shadow == null ? 0f : shadow(x + 0.5f, y + 0.5f) * (1f - a);
                    var c = under <= 0f ? Color.white : Color.Lerp(Palette.UiShadow, Color.white, a / (a + under));
                    px[y * w + x] = Palette.Alpha(c, a + under);
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, mips) { name = "Ui_" + name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply(mips, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f * Density, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
            sprite.name = tex.name;
            return sprite;
        }
    }
}
