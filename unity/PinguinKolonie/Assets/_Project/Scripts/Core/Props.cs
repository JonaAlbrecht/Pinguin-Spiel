using System;
using System.Collections.Generic;
using SFE.SimCore.Flow;
using UnityEngine;

namespace SFE.Game
{
    /// <summary>
    /// Requisiten, die in mehreren Szenen stehen (ADR-33): Kisten, Schilder, Gleis, Schnee auf und neben den Dingen,
    /// Wandpaneele, Kalles Schlitten, Pips Zug. Jedes Material eines Teils ist ein einziges Mesh (<see cref="Prims.Part"/>).
    /// Maße in Metern. Bausteine, die nur die Fischfabrik braucht, stehen in <c>FishFactoryPieces</c>.
    /// </summary>
    public static class Props
    {
        // ---------- Schnee ----------

        /// <summary>
        /// Schneehaufen: unregelmäßiger Umriss, Grat, flach auslaufender Rand. Maße wie eine halbe Kugel (Breite, Höhe, Tiefe);
        /// <paramref name="seed"/> wählt eine von fünf Formen.
        /// </summary>
        public static GameObject SnowMound(Transform parent, Vector3 at, Vector3 size, int seed)
        {
            seed = ((seed % 5) + 5) % 5;
            var go = Prims.Part("mound" + seed, p => p.Grid(40, 14, (u, v) =>
            {
                float a = 2f * Mathf.PI * u, r = 1f - v;
                float cx = Mathf.Cos(a), cz = Mathf.Sin(a);
                float reach = 0.5f * (0.86f + 0.38f * Mathf.PerlinNoise(cx + 5f + seed * 7f, cz + 5f));
                float h = Mathf.Pow(1f - r * r, 1.4f);                                 // oben breit gerundet, unten auslaufend
                float x = cx * r * reach, z = cz * r * reach;
                h *= 0.80f + 0.45f * Mathf.PerlinNoise(x * 4f + 20f + seed * 3f, z * 4f + 20f);
                return new Vector3(x + 0.10f * (seed % 3 - 1) * h, 0.5f * h - 0.01f, z);
            }, Vector3.up, 75f), parent, at, Palette.Snow, "SnowPile", ArtStyle.Surface.Snow);
            go.transform.localScale = size;
            return go;
        }

        /// <summary>Eisscholle im Wasser: kantiger Umriss, flache Oberseite, Wasserlinie bei <paramref name="at"/>. Vier Formen.</summary>
        public static GameObject IceFloe(Transform parent, Vector3 at, float size, int seed)
        {
            seed = ((seed % 4) + 4) % 4;
            var go = Prims.Part("floe" + seed, p => p.Grid(9 + seed, 4, (u, v) =>
            {
                float a = 2f * Mathf.PI * u, cx = Mathf.Cos(a), cz = Mathf.Sin(a);
                float reach = 0.5f * (0.7f + 0.6f * Mathf.PerlinNoise(1.7f * cx + 9f + seed * 5f, 1.7f * cz + 9f));
                float r = v < 0.3f ? 1f : v < 0.6f ? 0.93f : (1f - v) / 0.4f * 0.93f;
                return new Vector3(cx * r * reach * 1.3f, v < 0.3f ? -0.05f : 0.10f, cz * r * reach);
            }, Vector3.up, 30f), parent, at, Palette.Snow, "IceFloe", ArtStyle.Surface.Snow);
            go.transform.localScale = new Vector3(size, Mathf.Min(1.4f, size), size);
            go.transform.localRotation = Quaternion.Euler(0, seed * 77f + size * 90f, 0);
            return go;
        }

        /// <summary>
        /// Schneehaube auf einer waagerechten Fläche (Dach, Schild, Kiste): rund über die Kante gewölbt, ungleich hoch.
        /// <paramref name="at"/> ist die Mitte der Fläche.
        /// </summary>
        public static GameObject SnowCap(Transform parent, Vector3 at, float width, float depth, float height)
        {
            string key = FormattableString.Invariant($"cap{width}_{depth}_{height}");
            float edge = Mathf.Min(0.45f, 1.4f * height / Mathf.Min(width, depth));
            float Rise(float t)   // 0 am Rand, 1 innen – Viertelkreis über die Randbreite
            {
                float d = Mathf.Clamp01(Mathf.Min(t, 1f - t) / edge);
                return Mathf.Sqrt(1f - (1f - d) * (1f - d));
            }
            // Raster am Rand dichter: dort sitzt die Rundung.
            float Dense(float t) => t < 0.5f ? 2f * t * t : 1f - 2f * (1f - t) * (1f - t);
            int nu = Mathf.Clamp(Mathf.RoundToInt(width / 0.12f), 12, 36), nv = Mathf.Clamp(Mathf.RoundToInt(depth / 0.12f), 12, 36);
            var go = Prims.Part(key, p => p.Grid(nu, nv, (u, v) =>
            {
                float x = Dense(u), z = Dense(v), wx = (x - 0.5f) * width, wz = (z - 0.5f) * depth;
                float drift = 0.7f + 0.6f * Mathf.PerlinNoise(wx * 2.3f + 30f, wz * 2.3f + 30f + width);
                float sag = 0.03f * Mathf.PerlinNoise((wx + wz) * 6f + 50f, 3f);
                float h = Rise(x) * Rise(z);
                return new Vector3(wx, h > 0f ? h * height * drift : -sag * height * 6f, wz);
            }, Vector3.up, 80f), parent, at, Palette.Snow, "SnowCap", ArtStyle.Surface.Snow);
            return go;
        }

        // ---------- Holz ----------

        /// <summary>Lattenkiste: Innenkasten, Bretter mit Fugen auf allen Seiten, Eckleisten. Ursprung in der Mitte.</summary>
        public static GameObject Crate(Transform parent, Vector3 at, Vector3 size, Color color, int slats = 3)
        {
            string key = FormattableString.Invariant($"crate{size.x}_{size.y}_{size.z}_{slats}");
            return Prims.Part(key, p => CrateParts(p, size, slats), parent, at, color, "Crate", ArtStyle.Surface.Wood);
        }

        private static void CrateParts(MeshParts p, Vector3 s, int slats)
        {
            float board = Mathf.Min(0.045f, 0.07f * Mathf.Min(s.x, s.y, s.z)), post = 2.2f * board, gap = 0.35f * board;
            p.Box(Vector3.zero, s - Vector3.one * 2.4f * board);
            float slat = s.y / slats;
            for (int k = 0; k < slats; k++)
            {
                float y = -s.y / 2f + slat * (k + 0.5f), h = slat - gap;
                for (int side = -1; side <= 1; side += 2)
                {
                    p.Box(new Vector3(0, y, side * (s.z / 2f - board)), new Vector3(s.x - 2f * board, h, board));
                    p.Box(new Vector3(side * (s.x / 2f - board), y, 0), new Vector3(board, h, s.z - 2f * board));
                }
            }
            for (int side = -1; side <= 1; side += 2)
                Planks(p, new Vector3(0, side * (s.y / 2f - board / 2f), 0), new Vector3(s.x, board, s.z), Mathf.Max(2, slats), gap);
            for (int c = 0; c < 4; c++)
            {
                float x = c % 2 == 0 ? -1f : 1f, z = c < 2 ? -1f : 1f;
                p.Box(new Vector3(x * (s.x - post) / 2f, 0, z * (s.z - board) / 2f), new Vector3(post, s.y - 2.2f * board, board));
                p.Box(new Vector3(x * (s.x - board) / 2f, 0, z * (s.z - post) / 2f), new Vector3(board, s.y - 2.2f * board, post));
            }
        }

        /// <summary>Bretterfläche: <paramref name="count"/> Bretter nebeneinander entlang z, jedes läuft in x; Höhen minimal ungleich.</summary>
        public static MeshParts Planks(MeshParts p, Vector3 center, Vector3 size, int count, float gap)
        {
            float w = size.z / count;
            for (int i = 0; i < count; i++)
            {
                float uneven = size.y * 0.08f * (i * 5 % 3 - 1);
                p.Box(center + new Vector3(0, uneven, -size.z / 2f + w * (i + 0.5f)), new Vector3(size.x, size.y, w - gap));
            }
            return p;
        }

        /// <summary>
        /// Holzschild auf zwei Pfosten, Tafel aus Brettern mit Rahmen und Schneehaube. Schrift gehört vor z = −0,055.
        /// </summary>
        public static void SignBoard(Transform sign, float centerY, float width, float height)
        {
            string size = FormattableString.Invariant($"{centerY}_{width}_{height}");
            Prims.Part("signPosts" + size, p =>
            {
                for (int side = -1; side <= 1; side += 2)
                    p.Rod(new Vector3(side * 0.36f * width, -0.05f, 0.075f), new Vector3(side * 0.36f * width, centerY + height / 2f + 0.06f, 0.075f), 0.06f, 0.052f);
                float t = 0.07f;
                for (int side = -1; side <= 1; side += 2)
                {
                    p.Box(new Vector3(0, centerY + side * (height - t) / 2f, -0.012f), new Vector3(width + 0.04f, t, 0.075f));
                    p.Box(new Vector3(side * (width - t) / 2f, centerY, -0.01f), new Vector3(t, height - 2f * t, 0.07f));
                }
            }, sign, Vector3.zero, Palette.Wood, "Post", ArtStyle.Surface.Wood);
            Prims.Part("signBoard" + size, p =>
            {
                const int boards = 4;
                float h = (height - 0.1f) / boards;
                for (int i = 0; i < boards; i++)
                    p.Box(new Vector3(0, centerY - height / 2f + 0.05f + h * (i + 0.5f), 0), new Vector3(width - 0.1f, h - 0.006f, 0.07f));
            }, sign, Vector3.zero, Palette.SignBoard, "Board", ArtStyle.Surface.Painted);
            SnowCap(sign, new Vector3(0, centerY + height / 2f, 0), width + 0.06f, 0.13f, 0.07f);
        }

        // ---------- Gleis ----------

        /// <summary>Schiene entlang z mit Fuß, Steg und Kopf, Oberkante bei +0,04 (wie der frühere Vierkant 0,08 × 0,08).</summary>
        public static GameObject Rail(Transform parent, Vector3 at, float length, Color color)
        {
            length = Mathf.Round(length * 100f) / 100f;
            return Prims.Part(FormattableString.Invariant($"rail{length}"), p => p
                .Box(new Vector3(0, -0.032f, 0), new Vector3(0.13f, 0.016f, length), Quaternion.identity, 0.004f)
                .Box(new Vector3(0, -0.005f, 0), new Vector3(0.024f, 0.045f, length), Quaternion.identity, 0f)
                .Box(new Vector3(0, 0.027f, 0), new Vector3(0.07f, 0.026f, length), Quaternion.identity, 0.007f), parent, at, color, "Rail", ArtStyle.Surface.Metal);
        }

        /// <summary>Holzschwelle quer zum Gleis, mit den Platten, auf denen die Schienen liegen.</summary>
        public static GameObject Sleeper(Transform parent, Vector3 at, float width, Color color) =>
            Prims.Part(FormattableString.Invariant($"sleeper{width}"), p => p.Box(Vector3.zero, new Vector3(width, 0.07f, 0.24f)),
                parent, at, color, "Sleeper", ArtStyle.Surface.Wood);

        // ---------- Wände ----------

        /// <summary>
        /// Wand aus senkrechten Paneelen mit Fugen, Sockel und Abschlussleiste – füllt genau den Quader <paramref name="size"/>
        /// (Mitte bei <paramref name="at"/>), damit Laufwege und Anschlüsse gleich bleiben.
        /// </summary>
        public static GameObject PanelWall(Transform parent, Vector3 at, Vector3 size, Color color, string name, float panel = 0.4f)
        {
            string key = FormattableString.Invariant($"wall{size.x}_{size.y}_{size.z}_{panel}");
            return Prims.Part(key, p =>
            {
                bool alongX = size.x >= size.z;
                float length = alongX ? size.x : size.z, thick = alongX ? size.z : size.x;
                Vector3 Size(float l, float h, float t) => alongX ? new Vector3(l, h, t) : new Vector3(t, h, l);
                Vector3 At(float l, float y) => alongX ? new Vector3(l, y, 0) : new Vector3(0, y, l);
                p.Box(Vector3.zero, Size(length - 0.01f, size.y - 0.01f, thick * 0.78f));
                int n = Mathf.Max(1, Mathf.RoundToInt(length / panel));
                float w = length / n;
                for (int i = 0; i < n; i++)
                    p.Box(At(-length / 2f + w * (i + 0.5f), 0.02f * size.y), Size(w - 0.016f, size.y * 0.90f, thick * 0.9f));
                p.Box(At(0, -size.y / 2f + 0.05f * size.y), Size(length, 0.09f * size.y, thick));
                p.Box(At(0, size.y / 2f - 0.02f * size.y), Size(length, 0.04f * size.y, thick));
            }, parent, at, color, name, ArtStyle.Surface.Painted);
        }

        /// <summary>Fenster: Rahmen mit Sprosse, Bank und dunklem Glas, nach −z gerichtet; Mitte auf der Wandfläche.</summary>
        public static GameObject[] Window(Transform parent, Vector3 at, float width, float height, Color frame)
        {
            string key = FormattableString.Invariant($"{width}_{height}");
            const float t = 0.05f;
            var f = Prims.Part("window" + key, p =>
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    p.Box(new Vector3(side * (width - t) / 2f, 0, -0.012f), new Vector3(t, height, 0.05f));
                    p.Box(new Vector3(0, side * (height - t) / 2f, -0.012f), new Vector3(width - 2f * t, t, 0.05f));
                }
                p.Box(new Vector3(0, 0, -0.01f), new Vector3(0.03f, height, 0.035f));
                p.Box(new Vector3(0, -height / 2f - 0.02f, -0.035f), new Vector3(width + 0.08f, 0.03f, 0.10f));
            }, parent, at, frame, "WindowFrame", ArtStyle.Surface.Painted);
            var g = Prims.Part("pane" + key, p => p.Box(Vector3.zero, new Vector3(width - t, height - t, 0.03f)), parent, at, Palette.WindowGlass,
                "Pane", ArtStyle.Surface.Glossy);
            return new[] { f, g };
        }

        // ---------- Fahrzeuge ----------

        /// <summary>Öffnung des Auspuffs an <see cref="KalleSled"/>; dort beginnt bei laufendem Motor der Rauch.</summary>
        public static readonly Vector3 KalleExhaust = new Vector3(0.9f, 2.5f, 0);

        /// <summary>
        /// Kalles Schlitten: Bretterkasten auf Kufen, mit flacher Blechfront, Motor mit Kühlrippen und Auspuff
        /// (<see cref="KalleExhaust"/>). Fährt nach −x. Bleibt ein Kasten: Das ist die Geschichte.
        /// </summary>
        public static Transform KalleSled(Transform parent)
        {
            var root = new GameObject("KalleSled").transform;
            root.SetParent(parent, false);
            Prims.Part("sledRunners", p =>
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float z = side * 0.42f;
                    p.Box(new Vector3(0.1f, 0.10f, z), new Vector3(3.3f, 0.05f, 0.09f));
                    var last = new Vector3(-1.55f, 0.10f, z);
                    for (int i = 1; i <= 6; i++)   // hochgebogene Spitze
                    {
                        float a = i * 20f * Mathf.Deg2Rad;
                        var next = new Vector3(-1.55f - 0.26f * Mathf.Sin(a), 0.10f + 0.26f * (1f - Mathf.Cos(a)), z);
                        p.Rod(last, next, 0.032f);
                        last = next;
                    }
                    for (int i = 0; i < 4; i++) p.Rod(new Vector3(-1.2f + i * 0.85f, 0.1f, z), new Vector3(-1.2f + i * 0.85f, 0.2f, z), 0.03f);
                }
            }, root, Vector3.zero, Palette.Mg2Rail, "Runner", ArtStyle.Surface.Metal);
            Prims.Part("sledBox", p =>
            {
                p.Box(new Vector3(0, 0.95f, 0), new Vector3(3.1f, 1.5f, 1.2f));
                for (int i = 0; i < 6; i++)
                    for (int side = -1; side <= 1; side += 2)
                        p.Box(new Vector3(0, 0.29f + i * 0.262f, side * 0.625f), new Vector3(3.2f, 0.25f, 0.05f));
                Planks(p, new Vector3(0, 1.735f, 0), new Vector3(3.26f, 0.05f, 1.36f), 6, 0.012f);
                Planks(p, new Vector3(0, 0.175f, 0), new Vector3(3.2f, 0.05f, 1.3f), 4, 0.012f);
                foreach (float x in new[] { -1.55f, -0.4f, 0.4f, 1.55f })
                    for (int side = -1; side <= 1; side += 2)
                        p.Box(new Vector3(x, 0.95f, side * 0.66f), new Vector3(0.10f, 1.54f, 0.04f));
                for (int i = 0; i < 5; i++) p.Box(new Vector3(1.61f, 0.95f, -0.52f + i * 0.26f), new Vector3(0.05f, 1.5f, 0.25f));
            }, root, Vector3.zero, Palette.Mg2Sled, "Box", ArtStyle.Surface.Wood);
            Prims.Part("sledFront", p =>
            {
                p.Box(new Vector3(-1.62f, 0.95f, 0), new Vector3(0.06f, 1.62f, 1.36f));
                for (int y = 0; y < 5; y++)
                    for (int side = -1; side <= 1; side += 2)
                        p.Rod(new Vector3(-1.64f, 0.25f + y * 0.35f, side * 0.61f), new Vector3(-1.665f, 0.25f + y * 0.35f, side * 0.61f), 0.028f);
                p.Box(new Vector3(-1.65f, 0.95f, 0), new Vector3(0.03f, 0.08f, 1.3f));
            }, root, Vector3.zero, Palette.Mg2SledFront, "FlatFront", ArtStyle.Surface.Metal);
            Prims.Part("sledMotor", p =>
            {
                p.Box(new Vector3(0.6f, 1.80f, 0), new Vector3(1.05f, 0.08f, 0.95f));
                p.Box(new Vector3(0.6f, 2.02f, 0), new Vector3(0.80f, 0.42f, 0.62f));
                for (int i = 0; i < 9; i++) p.Box(new Vector3(0.26f + i * 0.085f, 2.06f, 0), new Vector3(0.025f, 0.50f, 0.80f), Quaternion.identity, 0.006f);
                p.Rod(new Vector3(0.12f, 2.02f, 0), new Vector3(-0.02f, 2.02f, 0), 0.20f);
                p.Rod(new Vector3(-0.02f, 2.02f, 0), new Vector3(-0.07f, 2.02f, 0), 0.07f);
                p.Rod(new Vector3(0.9f, 2.2f, 0), new Vector3(0.9f, 2.44f, 0), 0.07f);
                p.Rod(new Vector3(0.9f, 2.42f, 0), new Vector3(0.9f, 2.47f, 0), 0.10f);
            }, root, Vector3.zero, Palette.Mg2Motor, "Motor", ArtStyle.Surface.Metal);
            for (int i = 0; i < 3; i++) Window(root, new Vector3(-0.8f + i * 0.8f, 1.2f, -0.655f), 0.48f, 0.44f, Palette.Mg2SledFront);
            SnowCap(root, new Vector3(-0.75f, 1.76f, 0), 1.5f, 1.2f, 0.08f);
            return root;
        }

        /// <summary>
        /// Pips Zug in echt: die Dachlinie der Simulation (<see cref="TrainGeometry.Profile"/>) als gewölbter Wagenkasten statt
        /// aus Scheiben – die Form bleibt Punkt für Punkt die vom Bildschirm. Offene Übergänge stehen als Faltenbalg über.
        /// Maße der Simulation × <paramref name="meter"/>; der Zug fährt nach −x.
        /// </summary>
        public static Transform OutdoorTrain(Transform parent, TrainShape shape, PolarExpressLevel level, float meter)
        {
            var root = new GameObject("PolarExpress").transform;
            root.SetParent(parent, false);
            const float floor = 0.15f, width = 1.1f;
            const double step = 0.5;
            float X(double x) => (float)(x - level.Start) * meter;
            float H(double x) => (float)TrainGeometry.Profile(shape, level, x) * meter;
            bool Open(double x) { int t = TrainGeometry.TransitionAt(level, x); return t >= 0 && !shape.Covered[t]; }
            // Querschnitt quer zur Fahrt: um 90° gedreht, damit die Loft-Achse entlang x läuft
            Vector3[] Section(double at, double sample)
            {
                float h = Mathf.Max(0.02f, H(sample));
                var s = MeshParts.RoundRect(new Vector3(0, floor + h / 2f, 0), width, h, 0.26f, 0.05f);
                for (int i = 0; i < s.Length; i++) s[i] = new Vector3(X(at), s[i].y, s[i].x);
                return s;
            }
            var closed = new MeshParts();
            var open = new MeshParts();
            var stripe = new MeshParts();
            bool anyOpen = false;
            double from = level.Start;
            while (from < level.End - 1e-6)
            {
                bool isOpen = Open(from + 1e-3);
                double to = from;
                while (to < level.End - 1e-6 && Open(to + 1e-3) == isOpen) to += step;
                to = Math.Min(to, level.End);
                var body = new List<Vector3[]>();
                var bands = new[] { new List<Vector3[]>(), new List<Vector3[]>() };
                for (double x = from; x <= to + 1e-6; x += step)
                {
                    double sample = Math.Min(Math.Max(x, from + 1e-3), to - 1e-3);
                    if (H(sample) <= 0f) continue;
                    body.Add(Section(x, sample));
                    if (isOpen || H(sample) < level.Headroom * level.Height * meter) continue;
                    float y = floor + H(sample) * 0.33f;
                    for (int side = 0; side < 2; side++)
                    {
                        float z = side == 0 ? -1f : 1f;
                        bands[side].Add(new[]
                        {
                            new Vector3(X(x), y - 0.045f, z * 0.54f), new Vector3(X(x), y - 0.045f, z * 0.558f),
                            new Vector3(X(x), y + 0.045f, z * 0.558f), new Vector3(X(x), y + 0.045f, z * 0.54f),
                        });
                    }
                }
                if (body.Count > 1) (isOpen ? open : closed).Loft(body);
                anyOpen |= isOpen && body.Count > 1;
                foreach (var b in bands) if (b.Count > 1) stripe.Loft(b);
                from = to;
            }
            // Eigene Meshes ohne Cache: Die Form hängt an Pips Entwurf und ist jedes Mal eine andere.
            Own(root, closed, Palette.Mg2TrainOutside, "Body", ArtStyle.Surface.Painted);
            if (anyOpen) Own(root, open, Palette.Mg2TransitionOpen, "Transition", ArtStyle.Surface.Fabric);
            Own(root, stripe, Palette.Mg2TrainStripe, "Stripe", ArtStyle.Surface.Painted);

            var glass = new MeshParts();
            var under = new MeshParts();
            float length = X(level.End);
            for (double x = level.Start + 3; x < level.End - 3; x += 6)
            {
                if (TrainGeometry.TransitionAt(level, x - 1.5) >= 0 || TrainGeometry.TransitionAt(level, x + 1.5) >= 0) continue;
                if (H(x - 1.5) < level.Headroom * level.Height * meter || H(x + 1.5) < level.Headroom * level.Height * meter) continue;
                for (int side = -1; side <= 1; side += 2)
                    glass.Box(new Vector3(X(x), floor + H(x) * 0.62f, side * 0.545f), new Vector3(0.26f, 0.2f, 0.03f));
            }
            Own(root, glass, Palette.Mg2Window, "Window", ArtStyle.Surface.Glossy);
            under.Box(new Vector3(length / 2f, 0.13f, 0), new Vector3(length * 0.9f, 0.06f, 0.7f));
            for (float x = 0.5f; x < length - 0.4f; x += 1.1f) Bogie(under, new Vector3(x, 0, 0), true);
            Own(root, under, Palette.Mg2Rail, "Bogie", ArtStyle.Surface.Metal);
            return root;
        }

        /// <summary>Drehgestell: zwei Radsätze und Rahmen, Radaufstand bei y = 0,10 (Schienenkopf); längs x oder z.</summary>
        public static MeshParts Bogie(MeshParts p, Vector3 at, bool alongX, float gauge = 0.4f, float radius = 0.085f)
        {
            Vector3 V(float along, float y, float across) => at + (alongX ? new Vector3(along, y, across) : new Vector3(across, y, along));
            for (int axle = -1; axle <= 1; axle += 2)
            {
                float a = axle * 1.35f * radius, y = 0.10f + radius;
                p.Rod(V(a, y, -gauge), V(a, y, gauge), 0.02f);
                for (int side = -1; side <= 1; side += 2)
                    p.Rod(V(a, y, side * (gauge - 0.025f)), V(a, y, side * (gauge + 0.025f)), radius);
            }
            return p;
        }

        private static void Own(Transform parent, MeshParts parts, Color color, string name, ArtStyle.Surface surface)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = parts.ToMesh();
            go.AddComponent<MeshRenderer>().sharedMaterial = Prims.Mat(color, surface, ArtStyle.Surfaces.For(surface).TilesPerMeter);
        }
    }
}
