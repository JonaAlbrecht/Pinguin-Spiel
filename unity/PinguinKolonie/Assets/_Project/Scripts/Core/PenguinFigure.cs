using System.Collections.Generic;
using UnityEngine;

namespace SFE.Game
{
    /// <summary>
    /// Baut einen Pinguin aus den Stilregeln (<see cref="ArtStyle"/>): ein durchgehender Körper ohne Hals mit hellem
    /// Bauch bis zur Kehle, Flossen, spitzer Schnabel, Augen mit Pupille, Füße mit drei Zehen. Zubehör der Figuren
    /// sitzt an Punkten auf dem Körperumriss statt an festen Koordinaten – ändern sich die Proportionen, rutscht es mit.
    /// Aufbau: Wurzel → „Body“ (wird zum Watscheln geneigt) → Teile. „Ring“ hängt an der Wurzel.
    /// </summary>
    public sealed class PenguinFigure
    {
        /// <summary>Teilmeshes des Körpers „Torso“: 0 Rücken, 1 Bauch (einfärbbar), danach ggf. Kopf und Gesicht.</summary>
        public const int BackSlot = 0, BellySlot = 1;

        private readonly PenguinShape _shape;
        private readonly Outline _outline;
        private readonly float _h;
        private readonly Transform _body;
        /// <summary>Seite des Flügels, der etwas hält (−1 links, 1 rechts, 0 keiner), und wohin seine Spitze greift.</summary>
        private int _holding;
        private Vector3 _holdAt;
        private PenguinMotion.Faces _faces;

        private PenguinFigure(PenguinShape shape, Transform body)
        {
            _shape = shape;
            _outline = OutlineOf(shape);
            _h = ArtStyle.Proportion.PenguinHeight;
            _body = body;
        }

        public static GameObject Build(Transform parent, string name, Prims.Look look, float size)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localScale = Vector3.one * size;
            var body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);

            bool chick = look == Prims.Look.Flocke;
            var shape = chick ? ArtStyle.Proportion.Chick : ArtStyle.Proportion.Adult;
            var f = new PenguinFigure(shape, body);

            Color back = Palette.PenguinBlack, belly = Palette.PenguinWhite, head = back, face = belly;
            if (look == Prims.Look.Grete) back = head = Palette.PenguinElder;
            if (chick) { back = Palette.ChickDown; belly = Palette.ChickBelly; head = Palette.PenguinBlack; face = Palette.PenguinWhite; }

            f.Torso(back, belly, head, face);
            f.Dress(look);
            f.Face(look, head);
            f.Flippers(back, belly, look == Prims.Look.Frieda ? Palette.FriedaCoat : (Color?)null);
            f.Tail(back);
            if (look == Prims.Look.Plain || look == Prims.Look.Pip || chick) f.Crest(head);
            f.Feet();

            Prims.Make(PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.005f, 0), new Vector3(0.62f, 0.005f, 0.62f),
                Palette.Ring, "Ring");
            if (look == Prims.Look.Kalle) root.transform.localScale = Vector3.one * size * 1.25f;
            if (chick) root.transform.localScale = Vector3.one * size * 0.55f;
            var motion = root.AddComponent<PenguinMotion>();
            motion.Speaker = look == Prims.Look.Plain ? null : look.ToString().ToLowerInvariant();
            motion.Setup(body, f._h, f._holding, f._faces);
            return root;
        }

        // ---------- Körper ----------

        private static Outline OutlineOf(PenguinShape s)
        {
            // Ein Umriss je Bauplan genügt; er ändert sich nur, wenn jemand die Stilregeln ändert.
            if (s.CachedOutline == null) s.CachedOutline = new Outline(s.Profile);
            return s.CachedOutline;
        }

        private void Torso(Color back, Color belly, Color head, Color face)
        {
            // Kopf und Gesicht bekommen nur dann eigene Teilmeshes, wenn sie anders gefärbt sind – spart Zeichenaufrufe.
            int headSlot = head == back ? BackSlot : 2;
            int faceSlot = face == belly ? BellySlot : (headSlot == 2 ? 3 : 2);
            bool hasFace = _shape.FaceWidth > 0f;
            int slots = Mathf.Max(2, Mathf.Max(headSlot, hasFace ? faceSlot : 0) + 1);
            var s = _shape;
            int segs = ArtStyle.Detail.FigureSegments, rings = ArtStyle.Detail.FigureRings;
            if (!ArtStyle.Shading.Flat)
            {
                // Realistisch (ADR-27): eine Form, Farben als Bild mit geglätteten Grenzen. Die Facetten-Stufen am
                // Bauch wirkten sonst bei weicher Schattierung wie Pixel-Treppen.
                var smooth = Shapes.Cached($"penguin{s.GetHashCode()}_{segs}_{rings}_uv",
                    () => Shapes.Revolve(_outline.Rings(rings), segs, s.Depth, relief: (y, a) => Relief(s, y, a)));
                var torso = Part("Torso", smooth, Vector3.zero, Vector3.one * _h, Quaternion.identity, back);
                torso.GetComponent<Renderer>().sharedMaterial =
                    Prims.Textured(Plumage.Body($"{s.GetHashCode()}_{back}_{belly}_{head}_{face}",
                        (v, a) => PaintAt(s, v, a, back, belly, head, hasFace ? face : head)), ArtStyle.Surface.Feather, Plumage.BodyNormal());
                return;
            }
            string key = $"penguin{s.GetHashCode()}_{segs}_{rings}_{headSlot}{faceSlot}{slots}";
            var mesh = Shapes.Cached(key, () => Shapes.Revolve(_outline.Rings(rings), segs, s.Depth,
                region: (y, a) => Region(s, y, a, headSlot, hasFace ? faceSlot : headSlot), submeshes: slots));

            var go = Part("Torso", mesh, Vector3.zero, Vector3.one * _h, Quaternion.identity, back);
            var mats = new Material[slots];
            for (int i = 0; i < slots; i++) mats[i] = Prims.Mat(back);
            mats[BellySlot] = Prims.Mat(belly);
            if (headSlot != BackSlot) mats[headSlot] = Prims.Mat(head);
            if (hasFace && faceSlot >= 2) mats[faceSlot] = Prims.Mat(face);
            go.GetComponent<Renderer>().sharedMaterials = mats;
        }

        /// <summary>Farbe des Gefieders in der Höhe <paramref name="v"/> beim Winkel <paramref name="a"/> (0 = vorn).</summary>
        private static Color PaintAt(PenguinShape s, float v, float a, Color back, Color belly, Color head, Color face)
        {
            int slot = Region(s, v, a, 2, 3);
            var c = slot == BackSlot ? back : slot == BellySlot ? belly : slot == 2 ? head : face;
            if (!s.EarPatches) return c;
            // Kaiserpinguin: gelber Fleck hinter dem Auge, der als schmaler Streifen zur Brust läuft und dort über der
            // hellen Kehle ausklingt.
            if (slot == BellySlot)
                return Color.Lerp(c, Palette.PenguinAccent, 0.6f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(s.BellyTop - 0.17f, s.BellyTop, v)));
            return EarPatch(s, v, Mathf.Abs(a)) ? Palette.PenguinAccent : c;
        }

        /// <summary>
        /// Relief des Kopfs in Anteilen der Körperhöhe: Wangen, Brauenbogen, Augenhöhlen und Schnabelansatz. Ohne das ist der
        /// Kopf eine glatte Kugel mit aufgesetzten Augen.
        /// </summary>
        private static float Relief(PenguinShape s, float y, float a)
        {
            float abs = Mathf.Abs(a);
            float Bump(float atY, float atA, float sizeY, float sizeA)
            {
                float dy = (y - atY) / sizeY, da = (abs - atA) / sizeA;
                return Mathf.Exp(-dy * dy - da * da);
            }
            return 0.016f * Bump(s.EyeHeight - 0.055f, s.EyeAngle + 22f, 0.035f, 24f)
                + 0.012f * Bump(s.EyeHeight + 0.045f, s.EyeAngle, 0.018f, 22f)
                - 0.013f * Bump(s.EyeHeight, s.EyeAngle, 0.030f, 15f)
                + 0.018f * Bump(s.BeakHeight, 0f, 0.030f, 17f);
        }

        /// <summary>Tropfenförmiger Ohrfleck: breit hinter dem Auge, spitz nach vorn unten zur Kehle.</summary>
        private static bool EarPatch(PenguinShape s, float v, float a)
        {
            float t = Mathf.InverseLerp(s.EyeHeight - 0.02f, s.BellyTop - 0.09f, v);   // 0 = oben am Kopf, 1 = Kehle
            if (t <= 0f || t >= 1f) return false;
            float middle = Mathf.Lerp(96f, 56f, t * t), half = 17f * Mathf.Sqrt(Mathf.Sin(Mathf.PI * Mathf.Pow(t, 0.55f))) * (1f - 0.55f * t);
            return Mathf.Abs(a - middle) < half;
        }

        private static int Region(PenguinShape s, float y, float a, int headSlot, int faceSlot)
        {
            float abs = Mathf.Abs(a);
            if (y >= s.HeadFrom)
                return s.FaceWidth > 0f && y >= s.FaceFrom && y <= s.FaceTo && abs < s.FaceWidth ? faceSlot : headSlot;
            if (y > s.BellyTop) return BackSlot;
            float w = Mathf.Lerp(s.BellyWidthLow, s.BellyWidthHigh, y / s.BellyTop);
            // Oben rund statt eckig auslaufen: die letzten 10 % der Höhe schließt der Bauch wie ein Bogen.
            float top = s.BellyTop * 0.9f;
            if (y > top) w *= Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((y - top) / (s.BellyTop - top), 2f)));
            return abs < w ? BellySlot : BackSlot;
        }

        // ---------- Gesicht ----------

        /// <summary>
        /// Ausdruck einer Figur. Lidwinkel in Grad über bzw. unter der Blickrichtung (90 = Lid nicht zu sehen);
        /// <c>Tilt</c> &gt; 0 senkt die Lider zum Schnabel hin (streng), &lt; 0 hebt sie dort (freundlich, besorgt).
        /// </summary>
        private struct Mood
        {
            public float Upper, Lower, Tilt, Brow;
            public Color Iris;
        }

        private static Mood MoodOf(Prims.Look look)
        {
            switch (look)
            {
                case Prims.Look.Pip: return new Mood { Upper = 58f, Lower = 64f, Tilt = -5f, Brow = 0.10f, Iris = Palette.IrisSea };       // neugierig
                case Prims.Look.Frieda: return new Mood { Upper = 48f, Lower = 56f, Tilt = 2f, Brow = 0.02f, Iris = Palette.IrisPetrol };
                case Prims.Look.Kalle: return new Mood { Upper = 34f, Lower = 52f, Tilt = 10f, Brow = 0f, Iris = Palette.IrisAmber };      // selbstsicher
                case Prims.Look.Grete: return new Mood { Upper = 30f, Lower = 38f, Tilt = -10f, Brow = 0.05f, Iris = Palette.IrisSea };    // alt, gütig
                case Prims.Look.Theo: return new Mood { Upper = 50f, Lower = 50f, Tilt = 0f, Brow = 0f, Iris = Palette.IrisGold };
                case Prims.Look.Klara: return new Mood { Upper = 38f, Lower = 46f, Tilt = 6f, Brow = 0f, Iris = Palette.IrisPetrol };      // genau
                case Prims.Look.Flocke: return new Mood { Upper = 70f, Lower = 75f, Tilt = -6f, Brow = 0.08f, Iris = Palette.IrisAmber };  // staunt
                case Prims.Look.Tilda: return new Mood { Upper = 44f, Lower = 54f, Tilt = 4f, Brow = 0f, Iris = Palette.IrisGold };
                case Prims.Look.Olaf: return new Mood { Upper = 36f, Lower = 40f, Tilt = -6f, Brow = 0f, Iris = Palette.IrisSea };         // wettergegerbt
                default: return new Mood { Upper = 48f, Lower = 56f, Tilt = 0f, Brow = 0.03f, Iris = Palette.IrisAmber };
            }
        }

        private void Face(Prims.Look look, Color head)
        {
            var s = _shape;
            var mood = MoodOf(look);
            float d = s.EyeSize * _h;
            for (int side = -1; side <= 1; side += 2)
            {
                string n = side < 0 ? "L" : "R";
                var at = Surface(s.EyeHeight, side * s.EyeAngle, out var normal);
                // Etwas nach vorn gedreht: Beide Augen blicken in dieselbe Richtung statt nach außen.
                var eye = Part("Eye" + n, EyeMesh(), at, new Vector3(d, d, d), EyeTurn(normal), Palette.PenguinWhite);
                eye.GetComponent<Renderer>().sharedMaterial = Prims.Textured(Plumage.Eye(mood.Iris), ArtStyle.Surface.Glossy);

                if (s.EarPatches && ArtStyle.Shading.Flat) // sonst aufgemalt (PaintAt)
                {
                    // Am Halsansatz hinter dem Auge, schräg nach vorn unten auslaufend – nicht auf Augenhöhe, sonst wirkt es wie ein Kopfhörer.
                    var ear = Surface(s.EyeHeight - 0.10f, side * 92f, out var en);
                    var patch = Prims.Make(PrimitiveType.Sphere, _body, ear, new Vector3(0.05f, 0.11f, 0.02f) * _h,
                        Palette.PenguinAccent, "Ear" + n, segments: ArtStyle.Detail.SmallSegments);
                    patch.transform.localRotation = Quaternion.LookRotation(en, Vector3.up) * Quaternion.Euler(0, 0, side * 30f);
                }
            }
            // Lider und Brauen beider Augen: ein Teil. Eine Spur heller als der Kopf, sonst verschwinden sie im Dunkeln.
            Mesh LidsMesh(string state, Mood m) => Shapes.Parts($"lids{state}{s.GetHashCode()}_{look}", p => { Lids(p, m, -1); Lids(p, m, 1); });
            Mood half = mood, shut = mood;
            half.Upper = Mathf.Lerp(mood.Upper, -18f, 0.55f);
            shut.Upper = -18f;                                 // die Lider treffen sich unter der Augenmitte
            shut.Lower = 17f;
            shut.Tilt = 0f;
            _faces.LidsOpen = LidsMesh("", mood);
            _faces.LidsHalf = LidsMesh("Half", half);
            _faces.LidsShut = LidsMesh("Shut", shut);
            Part("Lids", _faces.LidsOpen, Vector3.zero, Vector3.one, Quaternion.identity, Color.Lerp(head, Palette.PenguinWhite, 0.16f));

            // +Y zeigt nach vorn, +Z nach unten.
            var front = Surface(s.BeakHeight, 0f, out _) - new Vector3(0, 0, 0.012f);
            var size = new Vector3(s.BeakWidth, s.BeakLength, s.BeakWidth * 0.8f) * _h;
            var turn = Quaternion.Euler(90f + s.BeakTilt, 0, 0);
            const float gape = 0.62f; // so weit klappt der Unterschnabel beim Sprechen auf
            _faces.BeakShut = Shapes.Parts("beak", p => p.Loft(BeakHalf(1f, 1f, -0.06f)).Loft(BeakHalf(0.80f, 0.86f, 0.20f)));
            _faces.BeakOpen = Shapes.Parts("beakOpen", p => p.Loft(BeakHalf(1f, 1f, -0.06f)).Loft(BeakHalf(0.80f, 0.86f, 0.20f, gape)));
            _faces.GapShut = Shapes.Parts("beakDark", p => BeakDark(p, 0f));
            _faces.GapOpen = Shapes.Parts("beakDarkOpen", p => BeakDark(p, 0.55f * gape));
            Part("Beak", _faces.BeakShut, front, size, turn, Palette.Beak);
            Part("BeakDark", _faces.GapShut, front, size, turn, Palette.PenguinBlack, ArtStyle.Surface.Glossy);
        }

        private static Quaternion EyeTurn(Vector3 normal) => Quaternion.LookRotation((normal + new Vector3(0, 0, 0.55f)).normalized, Vector3.up);

        /// <summary>Augapfel: flache Kuppel nach +Z, Durchmesser 1, mit Bild von vorn (<see cref="Plumage.Eye"/>).</summary>
        private static Mesh EyeMesh() => Shapes.Cached("eyeball", () =>
        {
            const int rings = 6, around = 20;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            for (int i = 0; i <= rings; i++)
                for (int k = 0; k <= around; k++)
                {
                    float b = 0.5f * Mathf.PI * i / rings, a = 2f * Mathf.PI * k / around, r = Mathf.Sin(b);
                    v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, EyeDepth * Mathf.Cos(b)) * 0.5f);
                    uv.Add(new Vector2(0.5f + 0.5f * Mathf.Cos(a) * r, 0.5f + 0.5f * Mathf.Sin(a) * r));
                    if (i == rings || k == around) continue;
                    int o = i * (around + 1) + k;
                    t.Add(o); t.Add(o + around + 1); t.Add(o + around + 2);
                    t.Add(o); t.Add(o + around + 2); t.Add(o + 1);
                }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetNormals(v.ConvertAll(p => new Vector3(p.x, p.y, p.z / (EyeDepth * EyeDepth)).normalized));
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        });

        /// <summary>So weit (Grad) zeigt die Außenseite der Flügel nach vorn.</summary>
        private const float WingTurn = 48f;

        /// <summary>Tiefe des Augapfels zu seinem Durchmesser.</summary>
        private const float EyeDepth = 0.72f;

        /// <summary>Ober- und Unterlid als Schalen über dem Augapfel, darüber die Braue; in Körperkoordinaten.</summary>
        private void Lids(MeshParts p, Mood mood, int side)
        {
            var s = _shape;
            var at = Surface(s.EyeHeight, side * s.EyeAngle, out var normal);
            var turn = EyeTurn(normal);
            float r = 0.5f * s.EyeSize * _h;
            Vector3 On(float across, float up, float grow)   // Winkel auf der Kuppel; across > 0 = zum Schnabel
            {
                float a = across * Mathf.Deg2Rad, b = up * Mathf.Deg2Rad;
                return at + turn * new Vector3(-side * Mathf.Sin(a), Mathf.Cos(a) * Mathf.Sin(b), EyeDepth * Mathf.Cos(a) * Mathf.Cos(b)) * (r * grow);
            }
            for (int lid = 0; lid < 2; lid++)
            {
                float sign = lid == 0 ? 1f : -1f, open = lid == 0 ? mood.Upper : mood.Lower, tilt = lid == 0 ? mood.Tilt : 0f;
                p.Grid(10, 4, (u, v) =>
                {
                    float across = Mathf.Lerp(-89f, 89f, u);
                    float edge = open - tilt * Mathf.Sin(across * Mathf.Deg2Rad);
                    // v = 0: Lidkante, die auf dem Augapfel aufliegt
                    float w = Mathf.Max(0f, v * 4f - 1f) / 3f;
                    return On(across, sign * Mathf.Lerp(edge, 125f, w), v <= 0f ? 1.0f : 1.13f + 0.03f * Mathf.Sin(Mathf.PI * w));
                }, normal);
            }
            // Braue: drei kurze Federn, die sich überlappen, von innen nach außen
            for (int k = 0; k < 3; k++)
            {
                var sections = new List<Vector3[]>();
                float from = 48f - 34f * k;
                for (int i = 0; i <= 4; i++)
                {
                    float t = i / 4f, across = from - 46f * t;
                    float lift = 1.22f + mood.Brow + 0.10f * t - 0.006f * mood.Tilt * Mathf.Sin(across * Mathf.Deg2Rad);
                    var c = On(across, 74f, lift);
                    var y = (On(across, 78f, lift + 0.12f) - c).normalized;
                    var z = turn * Vector3.forward;
                    float w = r * (0.02f + 0.15f * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Min(1f, t + 0.12f), 0.8f)));
                    var ring = new Vector3[6];
                    for (int q = 0; q < 6; q++) ring[q] = c + y * (Mathf.Sin(q * Mathf.PI / 3f) * w) + z * (Mathf.Cos(q * Mathf.PI / 3f) * w * 0.8f);
                    sections.Add(ring);
                }
                p.Loft(sections, 60f);
            }
        }

        private static readonly float[] BeakAt = { -0.1f, 0.12f, 0.45f, 0.78f, 0.95f, 1f }, BeakRadius = { 0.5f, 0.47f, 0.33f, 0.18f, 0.08f, 0.02f };

        /// <param name="gape">Öffnung: klappt nach unten, je weiter vorn, desto mehr.</param>
        private static Vector3[] BeakSection(float y, float r, float width, float length, float down, float flat = 0.72f, float gape = 0f)
        {
            var s = new Vector3[12];
            for (int k = 0; k < s.Length; k++)
            {
                float a = 2f * Mathf.PI * k / s.Length;
                // Zur Spitze hin leicht nach unten gebogen
                s[k] = new Vector3(Mathf.Sin(a) * r * width, y * length, Mathf.Cos(a) * r * flat * width + down * (1f - y) + 0.10f * y * y + gape * Mathf.Max(0f, y));
            }
            return s;
        }

        private static Vector3[][] BeakHalf(float width, float length, float down, float gape = 0f)
        {
            var s = new Vector3[BeakAt.Length][];
            for (int i = 0; i < s.Length; i++) s[i] = BeakSection(BeakAt[i], BeakRadius[i], width, length, down, gape: gape);
            return s;
        }

        /// <summary>Dunkles am Schnabel: Hornspitze, Mundspalt, Nasenlöcher.</summary>
        private static void BeakDark(MeshParts p, float gape)
        {
            p.Loft(new[] { BeakSection(0.80f, 0.172f, 1.03f, 1f, -0.06f), BeakSection(0.86f, 0.150f, 1.06f, 1f, -0.06f), BeakSection(0.96f, 0.085f, 1.1f, 1f, -0.06f), BeakSection(1.03f, 0.015f, 1f, 1f, -0.06f) }, 60f);
            var gap = new List<Vector3[]>();
            for (int i = 0; i < 5; i++) gap.Add(BeakSection(BeakAt[i], BeakRadius[i], gape > 0f ? 0.86f : 1.045f, gape > 0f ? 0.80f : 0.97f, 0.13f, 0.09f, gape));
            p.Loft(gap, 60f);
            for (int side = -1; side <= 1; side += 2)
                p.Loft(new[]
                {
                    MeshParts.Ellipse(new Vector3(side * 0.235f, 0.26f, -0.255f), 0.01f, 0.01f, 8), MeshParts.Ellipse(new Vector3(side * 0.225f, 0.33f, -0.250f), 0.05f, 0.05f, 8, -0.01f),
                    MeshParts.Ellipse(new Vector3(side * 0.19f, 0.44f, -0.225f), 0.01f, 0.01f, 8),
                }, 80f);
        }

        /// <summary>Fuß: Schwimmhaut mit drei gewölbten Zehen und Krallen, gleiche Maße wie <see cref="Shapes.Foot"/>.</summary>
        private static Mesh Foot() => Shapes.Parts("foot3", p =>
        {
            p.Add(Shapes.Foot(), new Vector3(0, 0, 0), new Vector3(1f, 0.55f, 1f));
            foreach (var tip in new[] { new Vector2(-0.44f, 0.50f), new Vector2(0f, 0.63f), new Vector2(0.44f, 0.50f) })
            {
                var heel = new Vector3(tip.x * 0.25f, 0.45f, -0.22f);
                var end = new Vector3(tip.x, 0.35f, tip.y);
                var sections = new List<Vector3[]>();
                float[] at = { 0f, 0.08f, 0.5f, 0.85f, 0.93f, 1.08f }, r = { 0.03f, 0.09f, 0.085f, 0.075f, 0.04f, 0.008f };
                for (int i = 0; i < at.Length; i++)
                    sections.Add(MeshParts.Ellipse(Vector3.LerpUnclamped(heel, end, at[i]), r[i], r[i] * 9f, 12));
                p.Loft(sections, 60f);
            }
        });

        // ---------- Flossen und Füße ----------

        /// <summary>
        /// Flügel, Maße in Anteilen der Körperhöhe, Schulter im Ursprung, Spitze nach −Y: flaches Paddel mit runder Vorderkante,
        /// Knick am Handgelenk und gezacktem Hinterrand aus Schwungfedern. <paramref name="from"/>…<paramref name="to"/>
        /// begrenzt die Länge, <paramref name="grow"/> macht dick (Ärmel).
        /// </summary>
        private static Mesh Wing(PenguinShape s, int side, float from, float to, float grow)
        {
            float[] at = { 0f, 0.06f, 0.18f, 0.38f, 0.60f, 0.80f, 0.93f, 1f }, chord = { 0.30f, 0.62f, 0.86f, 1f, 0.92f, 0.70f, 0.42f, 0.06f };
            const int along = 26, around = 12;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var tris = new List<int>();
            for (int i = 0; i <= along; i++)
            {
                float t = Mathf.Lerp(from, to, i / (float)along);
                int k = 1;
                while (k < at.Length - 1 && at[k] < t) k++;
                float c = Mathf.Lerp(chord[k - 1], chord[k], Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(at[k - 1], at[k], t))) * s.FlipperWidth * (0.5f + 0.5f * grow);
                // Schwungfedern: Der Hinterrand springt Feder für Feder ein wenig vor und zurück (nicht beim Ärmel).
                float notch = grow > 1f || t < 0.15f ? 0f : 0.09f * c * (1f - Mathf.Repeat(t * 13f, 1f));
                float thick = 0.5f * s.FlipperThickness * grow * Mathf.Lerp(1f, 0.45f, t) * (i == 0 || i == along ? 0.3f : 1f);
                float x = side * 0.06f * Mathf.Sin(0.9f * Mathf.PI * t), z = 0.03f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, 2f * t)) - 0.09f * t * t;
                for (int j = 0; j <= around; j++)
                {
                    float a = 2f * Mathf.PI * j / around, edge = -Mathf.Cos(a);          // −1 Hinterkante, +1 Vorderkante
                    // Tropfenquerschnitt: vorn dick, hinten dünn
                    float y = Mathf.Sin(a) * thick * (0.62f + 0.38f * edge);
                    float rear = edge < 0f ? notch * edge * edge : 0f;
                    v.Add(new Vector3(x + side * y, -t * s.FlipperLength, z + 0.5f * c * edge + rear));
                    uv.Add(new Vector2(j / (float)around, 1f - t));
                }
            }
            for (int i = 0; i < along; i++)
                for (int j = 0; j < around; j++)
                {
                    int o = i * (around + 1) + j, p = o + around + 1;
                    int b = side > 0 ? o + 1 : p, d = side > 0 ? p : o + 1;
                    tris.Add(o); tris.Add(b); tris.Add(p + 1);
                    tris.Add(o); tris.Add(p + 1); tris.Add(d);
                }
            var m = new Mesh();
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        private void Flippers(Color color, Color inside, Color? sleeve)
        {
            var s = _shape;
            var at = _outline.At(s.FlipperTop);
            for (int side = -1; side <= 1; side += 2)
            {
                int k = side;
                var shoulder = new Vector3(side * (at.y - 0.01f), s.FlipperTop, at.z) * _h;
                // Leicht nach vorn gedreht: So sieht man von vorn die breite Außenseite und nicht nur die Kante.
                var turn = Quaternion.Euler(-6f, 0, side * s.FlipperSpread) * Quaternion.Euler(0, -side * WingTurn, 0);
                if (_holding == side)
                {
                    // Der Flügel greift nach vorn an den Gegenstand; das Handgelenk dreht die Fläche zum Körper.
                    var rest = new Vector3(side * 0.02f, -s.FlipperLength, -0.09f) * _h;
                    turn = Quaternion.FromToRotation(rest, _holdAt - shoulder);
                }
                string n = side < 0 ? "L" : "R";
                var wing = Part("Flipper" + n, Shapes.Cached($"wing{s.GetHashCode()}_{side}", () => Wing(s, k, 0f, 1f, 1f)), shoulder, Vector3.one * _h, turn, color);
                if (!ArtStyle.Shading.Flat)
                    wing.GetComponent<Renderer>().sharedMaterial = Prims.Textured(Plumage.Wing(color, inside), ArtStyle.Surface.Feather, Plumage.WingNormal());
                if (sleeve.HasValue)
                    Part("Sleeve" + n, Shapes.Cached($"sleeve{s.GetHashCode()}_{side}", () => Wing(s, k, 0f, 0.72f, 1.35f)), shoulder, Vector3.one * _h, turn, sleeve.Value,
                        ArtStyle.Surface.Fabric, ClothWeave / 3f);
            }
        }

        /// <summary>Kurzer Schwanz aus steifen Federn: Pinguine stützen sich darauf.</summary>
        private void Tail(Color color)
        {
            var s = _shape;
            Prims.Part($"tail{s.GetHashCode()}", p =>
            {
                var root = Surface(0.13f, 180f, out _);
                for (int i = -3; i <= 3; i++)
                {
                    float a = i * 13f * Mathf.Deg2Rad, len = (0.17f - 0.008f * i * i) * _h;
                    var dir = new Vector3(Mathf.Sin(a) * 0.8f, -0.42f, -Mathf.Cos(a)).normalized;
                    var side = Vector3.Cross(dir, Vector3.up).normalized;
                    var up = Vector3.Cross(side, dir);
                    var sections = new List<Vector3[]>();
                    float[] t = { 0f, 0.3f, 0.7f, 0.92f, 1f }, w = { 0.018f, 0.024f, 0.021f, 0.011f, 0.002f };
                    for (int k = 0; k < t.Length; k++)
                    {
                        var c = root + new Vector3(0, 0.004f * (3 - Mathf.Abs(i)), 0.05f) * _h + dir * (len * (t[k] + 0.25f));
                        var ring = new Vector3[6];
                        for (int q = 0; q < 6; q++) ring[q] = c + (side * (Mathf.Sin(q * Mathf.PI / 3f) * w[k]) + up * (Mathf.Cos(q * Mathf.PI / 3f) * w[k] * 0.28f)) * _h;
                        sections.Add(ring);
                    }
                    p.Loft(sections, 50f);
                }
            }, _body, Vector3.zero, color, "Tail");
        }

        /// <summary>Gelber Schopf des Felsenpinguins: je Seite fünf lange Federn, die von der Braue nach hinten außen wehen.</summary>
        private void Tufts(MeshParts p)
        {
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 5; i++)
                {
                    var root = Surface(0.925f + 0.006f * i, side * (24f + 8f * i), out var n);
                    float len = (0.15f - 0.012f * Mathf.Abs(i - 2)) * _h;
                    var dir = new Vector3(side * (0.75f + 0.06f * i), 0.62f - 0.10f * i, -0.45f).normalized;
                    var sections = new List<Vector3[]>();
                    for (int k = 0; k <= 5; k++)
                    {
                        float t = k / 5f, r = 0.010f * _h * Mathf.Sin(Mathf.PI * Mathf.Min(0.97f, 0.22f + 0.75f * t));
                        var c = root - n * 0.01f + dir * (len * t) + Vector3.down * (0.42f * len * t * t);
                        var ring = new Vector3[6];
                        for (int q = 0; q < 6; q++) ring[q] = c + (Vector3.forward * Mathf.Sin(q * Mathf.PI / 3f) + Vector3.up * (0.7f * Mathf.Cos(q * Mathf.PI / 3f))) * r;
                        sections.Add(ring);
                    }
                    p.Loft(sections, 60f);
                }
        }

        /// <summary>
        /// Mützenschirm: gewölbte Scheibe, die der Stirn folgt und nach vorn ausläuft. <paramref name="half"/> = halber Winkel,
        /// <paramref name="reach"/> = Länge, <paramref name="tilt"/> = Neigung nach unten (Grad).
        /// </summary>
        private void Peak(float y, float half, float reach, float tilt, Color color)
        {
            var s = _shape;
            Prims.Part($"peak{s.GetHashCode()}_{y}_{half}_{reach}_{tilt}", p =>
            {
                const float thick = 0.010f;
                Vector3 At(float u, float v, float up)
                {
                    float a = Mathf.Lerp(-half, half, u), side = 2f * u - 1f;
                    var root = Surface(y, a, out _);
                    float len = reach * v * Mathf.Sqrt(Mathf.Max(0f, 1f - side * side * 0.96f));
                    return root + new Vector3(0, up - Mathf.Tan(tilt * Mathf.Deg2Rad) * len - 0.02f * side * side * v, len) * _h;
                }
                p.Grid(14, 3, (u, v) => At(u, v, thick), Vector3.up);
                p.Grid(14, 3, (u, v) => At(u, v, 0f), Vector3.down);
                p.Grid(14, 1, (u, v) => At(u, 1f, thick * v), Vector3.forward);
            }, _body, Vector3.zero, color, "Peak");
        }

        /// <summary>Kleiner Federschopf auf dem Scheitel, für Figuren ohne Hut.</summary>
        private void Crest(Color color)
        {
            var s = _shape;
            Prims.Part($"crest{s.GetHashCode()}", p =>
            {
                for (int i = 0; i < 5; i++)
                {
                    float a = (i - 2) * 24f * Mathf.Deg2Rad, len = (0.060f - 0.006f * Mathf.Abs(i - 2)) * _h;
                    var c = new Vector3(Mathf.Sin(a) * 0.022f, 0.985f, 0.004f - 0.010f * (i % 2)) * _h;
                    var sections = new List<Vector3[]>();
                    for (int k = 0; k <= 3; k++)
                    {
                        float t = k / 3f, r = 0.011f * _h * Mathf.Sin(Mathf.PI * Mathf.Min(0.97f, 0.25f + 0.72f * t));
                        var m = c + new Vector3(Mathf.Sin(a) * t * 0.9f, t * (1f - 0.35f * t), -t * t * 0.75f) * len;
                        var ring = new Vector3[6];
                        for (int q = 0; q < 6; q++) ring[q] = m + new Vector3(Mathf.Sin(q * Mathf.PI / 3f) * r, 0, Mathf.Cos(q * Mathf.PI / 3f) * r * 0.6f);
                        sections.Add(ring);
                    }
                    p.Loft(sections, 60f);
                }
            }, _body, Vector3.zero, color, "Crest");
        }

        private void Feet()
        {
            var s = _shape;
            float len = s.FootLength * _h;
            var bottom = _outline.At(0.08f);
            for (int side = -1; side <= 1; side += 2)
                Part(side < 0 ? "FootL" : "FootR", ArtStyle.Shading.Flat ? Shapes.Foot() : Foot(),
                    new Vector3(side * 0.075f * _h, 0f, (bottom.z + 0.10f) * _h),
                    new Vector3(len * 0.75f, 0.03f * _h, len),
                    Quaternion.Euler(0, side * s.FootSpread, 0), Palette.Beak);
        }

        // ---------- Zubehör der Figuren ----------

        private void Dress(Prims.Look look)
        {
            var s = _shape;
            switch (look)
            {
                case Prims.Look.Pip:
                {
                    var red = Palette.PipScarf;
                    Shell("Scarf", 0.69f, 0.80f, -180f, 180f, 1.17f, red, ArtStyle.Surface.Fabric, 1f);
                    var tail = Surface(0.66f, 140f, out var n);
                    Prims.Part("scarfTail", p =>
                    {
                        p.Box(Vector3.zero, new Vector3(0.07f, 0.16f, 0.022f));
                        for (int i = 0; i < 5; i++) p.Box(new Vector3(-0.028f + i * 0.014f, -0.095f, 0), new Vector3(0.008f, 0.04f, 0.010f)); // Fransen
                    }, _body, tail + n * 0.03f, red, "ScarfTail", ArtStyle.Surface.Fabric)
                        .transform.localRotation = Quaternion.LookRotation(n, Vector3.up) * Quaternion.Euler(0, 0, 12f);
                    var tablet = Held("Tablet", PrimitiveType.Cube, 0.40f, 62f, new Vector3(0.024f, 0.17f, 0.12f), Palette.ScreenFrame);
                    Prims.Make(PrimitiveType.Cube, tablet.transform, Vector3.zero, new Vector3(1.12f, 0.86f, 0.84f), Palette.PipTablet, "Display");
                    break;
                }
                case Prims.Look.Frieda:
                {
                    // Felsenpinguin-Schopf, Brille und offener Laborkittel mit weißen Ärmeln
                    Prims.Part("friedaTuft", Tufts, _body, Vector3.zero, Palette.FriedaTuft, "Tufts");
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var eye = Surface(s.EyeHeight, side * s.EyeAngle, out var n);
                        float d = s.EyeSize * _h * 1.7f;
                        Part(side < 0 ? "GlassL" : "GlassR", Shapes.Ring(ArtStyle.Detail.Segments, 0.72f), eye + n * 0.012f,
                            new Vector3(d, d * 0.35f, d), Quaternion.FromToRotation(Vector3.up, n), Palette.Glasses);
                    }
                    var bridge = Surface(s.EyeHeight + 0.01f, 0f, out var bn);
                    Prims.Make(PrimitiveType.Cube, _body, bridge + bn * 0.02f, new Vector3(0.06f, 0.008f, 0.008f), Palette.Glasses, "Bridge");
                    Shell("Coat", 0.10f, 0.70f, 26f, 334f, 1.08f, Palette.FriedaCoat, ArtStyle.Surface.Fabric);
                    break;
                }
                case Prims.Look.Kalle:
                {
                    // Bauhelm mit Krempe, Hosenträger über dem Bauch
                    var yellow = Palette.KalleHelmet;
                    Shell("Helmet", 0.915f, 1.0f, -180f, 180f, 1.14f, yellow, ArtStyle.Surface.Painted);
                    var rim = _outline.At(0.915f);
                    Prims.Make(PrimitiveType.Cylinder, _body, new Vector3(0, 0.915f * _h, rim.z * _h),
                        new Vector3(rim.y * 2.6f * _h, 0.008f, rim.y * 2.6f * _h * s.Depth), yellow, "Brim");
                    var red = Palette.KalleBraces;
                    Shell("BraceL", 0.12f, 0.78f, -22f, -12f, 1.03f, red, ArtStyle.Surface.Fabric);
                    Shell("BraceR", 0.12f, 0.78f, 12f, 22f, 1.03f, red, ArtStyle.Surface.Fabric);
                    break;
                }
                case Prims.Look.Grete:
                {
                    var purple = Palette.GreteShawl;
                    Shell("Shawl", 0.56f, 0.75f, 9f, 351f, 1.12f, purple, ArtStyle.Surface.Fabric, 0.7f);
                    var knot = Surface(0.70f, 0f, out var n);
                    Prims.Make(PrimitiveType.Sphere, _body, knot + n * 0.035f, Vector3.one * 0.06f, purple, "Knot",
                        segments: ArtStyle.Detail.SmallSegments);
                    break;
                }
                case Prims.Look.Theo:
                {
                    // Messpinguin: Thermometer in der Flosse, Kappe in Thermometer-Rot
                    var red = Palette.ThermometerRed;
                    var holder = Held("Thermometer", PrimitiveType.Cylinder, 0.40f, 64f, new Vector3(0.035f, 0.20f, 0.035f), Palette.Thermometer);
                    Prims.Make(PrimitiveType.Sphere, holder.transform, new Vector3(0, -1.05f, 0), new Vector3(2.2f, 0.4f, 2.2f), red, "Bulb",
                        segments: ArtStyle.Detail.SmallSegments);
                    Prims.Make(PrimitiveType.Cylinder, holder.transform, new Vector3(0, -0.45f, 0), new Vector3(1.15f, 0.55f, 1.15f), red, "Mercury",
                        segments: ArtStyle.Detail.SmallSegments);
                    Shell("Cap", 0.90f, 1.0f, -180f, 180f, 1.08f, Palette.TheoCap, ArtStyle.Surface.Fabric);
                    Peak(0.940f, 50f, 0.075f, -4f, Palette.TheoCapPeak);
                    break;
                }
                case Prims.Look.Klara:
                {
                    // Kassenwartin: grüner Augenschirm und Kassenbuch
                    var green = Palette.KlaraVisor;
                    Shell("Band", 0.90f, 0.95f, -180f, 180f, 1.07f, green);
                    Peak(0.940f, 62f, 0.090f, -2f, green);
                    var ledger = Held("Ledger", PrimitiveType.Cube, 0.40f, -62f, new Vector3(0.05f, 0.20f, 0.15f), Palette.Ledger);
                    Prims.Make(PrimitiveType.Cube, ledger.transform, new Vector3(0, 0, 0.03f), new Vector3(0.7f, 1.02f, 1.0f), Palette.Page, "Pages");
                    break;
                }
                case Prims.Look.Tilda:
                {
                    // Lokführerin des Polar-Express: flache Mütze mit Schirm, Trillerpfeife in der Flosse
                    Shell("Cap", 0.88f, 1.0f, -180f, 180f, 1.10f, Palette.TildaCap, ArtStyle.Surface.Fabric);
                    Peak(0.935f, 52f, 0.080f, 2f, Palette.TildaCapPeak);
                    Held("Whistle", PrimitiveType.Cylinder, 0.42f, 60f, new Vector3(0.035f, 0.05f, 0.035f), Palette.TildaWhistle);
                    break;
                }
                case Prims.Look.Olaf:
                {
                    // Fischer: Südwester mit breiter Krempe, Schürze vor dem Bauch
                    Shell("Hat", 0.92f, 1.0f, -180f, 180f, 1.12f, Palette.OlafHat, ArtStyle.Surface.Painted);
                    var rim = _outline.At(0.92f);
                    Prims.Make(PrimitiveType.Cylinder, _body, new Vector3(0, 0.92f * _h, rim.z * _h),
                        new Vector3(rim.y * 2.9f * _h, 0.008f, rim.y * 2.9f * _h * s.Depth), Palette.OlafHat, "HatBrim");
                    Shell("Apron", 0.12f, 0.62f, -50f, 50f, 1.05f, Palette.OlafApron, ArtStyle.Surface.Painted);
                    break;
                }
            }
        }

        /// <summary>Gegenstand in Flossenhöhe vor dem Körper (Tablet, Buch, Thermometer); Maße in Metern wie bisher.</summary>
        private GameObject Held(string name, PrimitiveType type, float y, float angle, Vector3 scale, Color color)
        {
            var at = Surface(y, angle, out var n);
            _holding = angle < 0f ? -1 : 1;
            _holdAt = Surface(y - 0.04f, angle + _holding * 8f, out var tip) + tip * 0.03f;
            var go = Prims.Make(type, _body, at + n * (0.5f * scale.x + 0.006f), scale, color, name);
            go.transform.localRotation = Quaternion.LookRotation(new Vector3(n.x, 0, n.z), Vector3.up) * Quaternion.Euler(0, 90f, 0);
            return go;
        }

        /// <summary>Kittel, Mützen, Hosenträger: so viel feiner gewebt als Schal und Tuch, dass man Stoff statt Maschen sieht.</summary>
        private const float ClothWeave = 4f;

        /// <summary>Kleidung, die eng am Körper sitzt: ein Stück Körperoberfläche zwischen zwei Höhen und Winkeln, etwas vergrößert.</summary>
        private void Shell(string name, float y0, float y1, float a0, float a1, float grow, Color color,
            ArtStyle.Surface surface = ArtStyle.Surface.Default, float puff = 0f)
        {
            var s = _shape;
            int segs = ArtStyle.Detail.FigureSegments;
            int rings = Mathf.Max(2, Mathf.RoundToInt(ArtStyle.Detail.FigureRings * (y1 - y0)) + 1);
            if (puff > 0f) rings = Mathf.Max(rings, 12); // für die runde Kante
            string key = $"shell{s.GetHashCode()}_{y0}_{y1}_{a0}_{a1}_{grow}_{puff}_{segs}_{rings}";
            var mesh = Shapes.Cached(key, () => ArtStyle.Shading.Flat
                ? Shapes.Revolve(_outline.Rings(rings, y0, y1), segs, s.Depth, a0, a1, grow: grow)
                : Shapes.Garment(_outline.Rings(rings, y0, y1), segs, s.Depth, a0, a1, grow, puff));
            Part(name, mesh, Vector3.zero, Vector3.one * _h, Quaternion.identity, color, surface, puff > 0f ? 1f : ClothWeave);
        }

        /// <summary>Punkt auf der Körperoberfläche (Höhe als Anteil, Winkel in Grad, 0 = vorn) und die Richtung nach außen.</summary>
        private Vector3 Surface(float y, float angleDeg, out Vector3 normal)
        {
            var p = _outline.At(y);
            float a = angleDeg * Mathf.Deg2Rad;
            float sx = Mathf.Sin(a), cz = Mathf.Cos(a);
            if (!ArtStyle.Shading.Flat) p.y += Relief(_shape, y, angleDeg);
            normal = new Vector3(sx, -_outline.Slope(y), cz / _shape.Depth).normalized;
            return new Vector3(sx * p.y, y, p.z + cz * p.y * _shape.Depth) * _h;
        }

        private GameObject Part(string name, Mesh mesh, Vector3 pos, Vector3 scale, Quaternion rot, Color color,
            ArtStyle.Surface surface = ArtStyle.Surface.Default, float weave = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_body, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            // Flossen und Kleidung haben Dreh-UV (0…1 über den Umfang): Kachelung je Umfang, nicht je Meter.
            go.AddComponent<MeshRenderer>().sharedMaterial = surface == ArtStyle.Surface.Default ? Prims.Mat(color)
                : Prims.Mat(color, surface, surface == ArtStyle.Surface.Fabric ? ArtStyle.Surfaces.Fabric.TilesPerMeter * weave : 1f);
            return go;
        }
    }
}
