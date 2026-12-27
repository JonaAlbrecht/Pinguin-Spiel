using System.Collections.Generic;
using UnityEngine;

namespace SFE.Game
{
    /// <summary>
    /// Strukturbilder (Normal-Maps) für realistische Oberflächen. Schnee, Holz und Metall kommen aus gescannten
    /// CC0-Bildern (ADR-34, <c>Resources/Surfaces</c>), alles andere entsteht per Code (ADR-27). Kachelbar (ganzzahlige Frequenzen, gewickeltes Rauschen), einmal je Art berechnet.
    /// Gespeichert als RGB mit Alpha 1: URP liest das über „RG oder AG“ auf allen Plattformen richtig.
    /// </summary>
    public static class SurfaceTextures
    {
        public enum Kind { Snow, Waves, Wood, Brushed, Knit, Feather }

        private const int Size = 256;
        private static readonly Dictionary<Kind, Texture2D> Cache = new Dictionary<Kind, Texture2D>();

        public static Texture2D Get(Kind kind)
        {
            if (Cache.TryGetValue(kind, out var t) && t != null) return t;
            t = Scan(kind, "Normal") ?? Procedural(kind);
            Cache[kind] = t;
            return t;
        }

        /// <summary>Gescanntes Bild zu dieser Struktur, sonst null (kein Scan vorhanden oder <c>ArtStyle.Surfaces.Scans</c> aus).</summary>
        public static Texture2D Scan(Kind kind, string part)
        {
            if (!ArtStyle.Surfaces.Scans) return null;
            string name = kind == Kind.Snow ? "Snow" : kind == Kind.Wood ? "Wood" : kind == Kind.Brushed ? "Metal" : null;
            if (name == null) return null;
            var t = Resources.Load<Texture2D>($"Surfaces/{name}_{part}");
            return t != null ? t : null; // Unitys „fehlt“ in ein echtes null übersetzen, damit ?? funktioniert
        }

        private static readonly Dictionary<Kind, Texture2D> Shades = new Dictionary<Kind, Texture2D>();

        /// <summary>
        /// Dieselbe Struktur als Helligkeit (ADR-33): hoch = weiß, Vertiefungen Richtung Deep Blue abgedunkelt (die einzige
        /// erlaubte Abdunklung, docs/07). Wird mit der Palettenfarbe malgenommen – der Farbton bleibt also der der Palette.
        /// </summary>
        public static Texture2D Shade(Kind kind)
        {
            if (Shades.TryGetValue(kind, out var t) && t != null) return t;
            t = Scan(kind, "Shade");
            if (t != null) return Shades[kind] = t;
            float depth = kind == Kind.Wood ? 0.42f : 0.5f;
            var h = Heights(kind);
            var px = new Color[h.Length];
            for (int i = 0; i < px.Length; i++) px[i] = Palette.Shade(Color.white, depth * (1f - Mathf.Clamp01(h[i])));
            t = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
            {
                name = "Shade_" + kind, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8,
            };
            t.SetPixels(px);
            t.Apply(true, true);
            Shades[kind] = t;
            return t;
        }

        /// <summary>Höhenbild der Struktur, etwa 0…1; u nach rechts, v nach oben.</summary>
        private static float[] Heights(Kind kind)
        {
            var h = new float[Size * Size];
            var rnd = new System.Random(kind == Kind.Snow ? 7 : 11);
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size, v = y / (float)Size;
                    h[y * Size + x] = Height(kind, u, v);
                }
            }
            // Ein paar einzelne Körner, die stärker hervortreten (Schnee glitzert punktuell, nicht flächig)
            if (kind == Kind.Snow)
                for (int k = 0; k < 900; k++) h[rnd.Next(h.Length)] += 0.35f;
            return h;
        }

        private static float Height(Kind kind, float u, float v)
        {
            switch (kind)
            {
                // Neuschnee: sanfte Verwehungen, dazu Körnung bis fast auf Pixelgröße (das Glitzern im Streiflicht)
                case Kind.Snow: return 0.55f * Tileable(u, v, 3, 0.3f) + 0.30f * Tileable(u, v, 11, 4.1f) + 0.15f * Tileable(u, v, 47, 9.7f);
                // Wasser: überlagerte Wellenzüge in verschiedenen Richtungen, dazu feines Kräuseln
                case Kind.Waves: return Waves(u, v) + 0.18f * Tileable(u, v, 23, 2.2f);
                case Kind.Wood: return Wood(u, v);
                // Blech: feine Striche längs, dazu ganz flache Beulen
                case Kind.Brushed: return 0.10f * Tileable(u, v, 3, 90, 1.7f) + 0.35f * Tileable(u, v, 4, 6.3f);
                case Kind.Knit: return Knit(u, v);
                default: return Feathers(u, v);
            }
        }

        /// <summary>Gesägtes Holz: Jahresringe als wellige Längslinien (entlang u), feine Fasern, einzelne dunkle Risse.</summary>
        private static float Wood(float u, float v)
        {
            float wave = 1.6f * Tileable(u, v, 2, 3, 3.1f);
            float ring = 0.5f + 0.5f * Mathf.Sin(Mathf.PI * 2f * (9f * v + wave));
            float fibre = Tileable(u, v, 5, 70, 8.4f);
            float crack = Mathf.Clamp01((Tileable(u, v, 3, 26, 5.2f) - 0.68f) * 6f);
            return Mathf.Clamp01(0.45f + 0.30f * ring + 0.45f * (fibre - 0.4f) - 0.6f * crack);
        }

        /// <summary>Rechte Maschen: Reihen kleiner V, 16 × 16 je Kachel.</summary>
        private static float Knit(float u, float v)
        {
            const float n = 16f;
            float x = Mathf.Repeat(u * n, 1f) * 2f - 1f;                  // −1…1 über die Masche
            float y = Mathf.Repeat(v * n - 0.8f * Mathf.Abs(x), 1f);      // beide Schenkel laufen schräg nach oben außen
            float leg = Mathf.Sin(Mathf.PI * Mathf.Abs(x));               // Mitte und Rand der Masche liegen tief
            return Mathf.Clamp01(Mathf.Sqrt(Mathf.Max(0f, leg)) * (0.55f + 0.45f * Mathf.Sin(Mathf.PI * y)));
        }

        /// <summary>Dachziegelartig überlappende Federn, Spitze nach unten: 8 Spalten × 8 Reihen, jede zweite versetzt.</summary>
        private static float Feathers(float u, float v)
        {
            const int n = 8;
            float row = v * n;
            for (int k = 2; k >= 0; k--)   // obere Reihen liegen auf den unteren
            {
                float root = Mathf.Floor(row) + k;
                float down = root - row + 0.4f;   // Abstand unter der Federwurzel, in Reihen
                bool odd = (((int)root % 2) + 2) % 2 == 1;
                float x = Mathf.Repeat(u * n + (odd ? 0.5f : 0f), 1f) * 2f - 1f;
                float length = 1.9f - 0.9f * x * x;
                if (down < 0f || down > length) continue;
                float shaft = 0.12f * Mathf.Max(0f, 1f - 7f * Mathf.Abs(x));
                float barbs = 0.05f * Mathf.Sin(Mathf.PI * 2f * (3f * down + 2.5f * Mathf.Abs(x)));
                return 0.15f + 0.45f * down / length + 0.2f * (1f - x * x) + shaft + barbs;
            }
            return 0f;
        }

        /// <summary>Gerechnete Struktur – auch für die Varianten-Assets, die nur irgendein Bild brauchen.</summary>
        public static Texture2D Procedural(Kind kind)
        {
            var h = Heights(kind);
            float strength = kind == Kind.Snow ? 6f : 3.5f;
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = H(h, x + 1, y) - H(h, x - 1, y);
                    float dy = H(h, x, y + 1) - H(h, x, y - 1);
                    var n = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
                    px[y * Size + x] = new Color32((byte)((n.x * 0.5f + 0.5f) * 255), (byte)((n.y * 0.5f + 0.5f) * 255), // Stil-Lint: Rechnung
                        (byte)((n.z * 0.5f + 0.5f) * 255), 255);
                }
            }
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true, true)
            {
                name = "Normal_" + kind,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8,
            };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        private static Texture2D _softDot;

        /// <summary>Weiche runde Scheibe, zum Rand hin durchsichtig (Schneeflocken, Lichtschein der Laternen).</summary>
        public static Texture2D SoftDot()
        {
            if (_softDot != null) return _softDot;
            const int n = 64;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f).magnitude / (n / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    px[y * n + x] = Palette.Alpha(Color.white, a * a * (3f - 2f * a));
                }
            _softDot = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "SoftDot", wrapMode = TextureWrapMode.Clamp };
            _softDot.SetPixels(px);
            _softDot.Apply(true, true);
            return _softDot;
        }

        private static Texture2D _clouds;

        /// <summary>Lichtmaske der Sonne: weiß = klarer Himmel, dunkler = Wolke davor (<see cref="ArtStyle.Clouds"/>). Kachelt.</summary>
        public static Texture2D Clouds()
        {
            if (_clouds != null) return _clouds;
            const int n = 256;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                    float h = 0.62f * Tileable(u, v, 3, 12.4f) + 0.26f * Tileable(u, v, 7, 31.7f) + 0.12f * Tileable(u, v, 17, 5.9f);
                    float cloud = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ArtStyle.Clouds.Threshold, ArtStyle.Clouds.Threshold + ArtStyle.Clouds.Softness, h));
                    px[y * n + x] = Palette.Alpha(Color.white * Mathf.Lerp(1f, ArtStyle.Clouds.LightLeft, cloud), 1f);
                }
            _clouds = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { name = "Clouds", wrapMode = TextureWrapMode.Repeat };
            _clouds.SetPixels(px);
            _clouds.Apply(true, true);
            return _clouds;
        }

        private static float H(float[] h, int x, int y) => h[((y + Size) % Size) * Size + (x + Size) % Size];

        /// <summary>Kachelbares Rauschen: vier versetzte Abtastungen, nach Lage gemischt – die Ränder passen nahtlos.</summary>
        private static float Tileable(float u, float v, float freq, float seed) => Tileable(u, v, freq, freq, seed);

        private static float Tileable(float u, float v, float fu, float fv, float seed)
        {
            float x = u * fu, y = v * fv;
            float a = Mathf.PerlinNoise(x + seed, y + seed);
            float b = Mathf.PerlinNoise(x - fu + seed, y + seed);
            float c = Mathf.PerlinNoise(x + seed, y - fv + seed);
            float d = Mathf.PerlinNoise(x - fu + seed, y - fv + seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        private static float Waves(float u, float v)
        {
            const float tau = Mathf.PI * 2f;
            return 0.40f * Mathf.Sin(tau * (3f * u + 1f * v)) +
                   0.25f * Mathf.Sin(tau * (-2f * u + 5f * v) + 1.3f) +
                   0.15f * Mathf.Sin(tau * (7f * u - 3f * v) + 2.1f) +
                   0.10f * Mathf.Sin(tau * (11f * u + 9f * v) + 0.4f);
        }
    }
}
