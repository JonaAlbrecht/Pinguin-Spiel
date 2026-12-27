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
            Color flipper = back;
            float sleeve = 1f;
            f.Dress(look, ref flipper, ref sleeve);
            f.Face(chick ? Palette.PenguinBlack : Palette.PenguinWhite);
            f.Flippers(flipper, sleeve);
            f.Feet();

            Prims.Make(PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.005f, 0), new Vector3(0.62f, 0.005f, 0.62f),
                Palette.Ring, "Ring");
            if (look == Prims.Look.Kalle) root.transform.localScale = Vector3.one * size * 1.25f;
            if (chick) root.transform.localScale = Vector3.one * size * 0.55f;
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
                    () => Shapes.Revolve(_outline.Rings(rings), segs, s.Depth));
                var torso = Part("Torso", smooth, Vector3.zero, Vector3.one * _h, Quaternion.identity, back);
                torso.GetComponent<Renderer>().sharedMaterial =
                    Prims.Textured(TorsoTexture(s, back, belly, head, hasFace ? face : head));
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

        private static readonly Dictionary<string, Texture2D> TorsoTextures = new Dictionary<string, Texture2D>();

        /// <summary>
        /// Farbbild des Körpers: u = Winkel (−180…180°, 0 = vorn), v = Höhe. Jeder Bildpunkt mittelt 4 × 4 Proben der
        /// Farbregeln aus <see cref="Region"/> – die Grenze zwischen Bauch und Rücken wird so weich wie gemalt.
        /// </summary>
        private static Texture2D TorsoTexture(PenguinShape s, Color back, Color belly, Color head, Color face)
        {
            string key = $"{s.GetHashCode()}_{back}_{belly}_{head}_{face}";
            Color accent = Palette.PenguinAccent;
            if (TorsoTextures.TryGetValue(key, out var cached) && cached != null) return cached;
            const int w = 512, h = 256, n = 4;
            Color[] bySlot = { back, belly, head, face };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var sum = Color.clear;
                    // Federkante statt Zirkelstrich: Die Farbgrenze franst um ein, zwei Federn aus.
                    float fringe = 2.4f * (Mathf.PerlinNoise(x * 0.3f + 3f, y * 0.4f + 3f) - 0.5f);
                    for (int sy = 0; sy < n; sy++)
                        for (int sx = 0; sx < n; sx++)
                        {
                            float u = (x + (sx + 0.5f) / n) / w, v = (y + (sy + 0.5f) / n) / h;
                            float a = Mathf.Abs(-180f + 360f * u) + fringe;
                            int slot = Region(s, v + 0.0016f * fringe, a, 2, 3);
                            var c = bySlot[slot];
                            if (s.EarPatches)
                            {
                                // Kaiserpinguin: gelber Fleck hinter dem Auge, der als schmaler Streifen zur Brust läuft und
                                // dort über der hellen Kehle ausklingt.
                                if (slot == BellySlot) c = Color.Lerp(c, accent, 0.6f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(s.BellyTop - 0.17f, s.BellyTop, v)));
                                else if (EarPatch(s, v, a)) c = accent;
                            }
                            sum += c;
                        }
                    px[y * w + x] = sum / (n * n);
                }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                name = "Torso", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8,
            };
            tex.SetPixels(px);
            tex.Apply(true, true);
            TorsoTextures[key] = tex;
            return tex;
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

        private void Face(Color pupil)
        {
            var s = _shape;
            for (int side = -1; side <= 1; side += 2)
            {
                string n = side < 0 ? "L" : "R";
                var at = Surface(s.EyeHeight, side * s.EyeAngle, out var normal);
                var turn = Quaternion.LookRotation(normal, Vector3.up);
                float d = s.EyeSize * _h;
                if (s.Sclera)
                {
                    var eye = Prims.Make(PrimitiveType.Sphere, _body, at, new Vector3(d, d, d * 0.45f), Palette.PenguinWhite, "Eye" + n,
                        segments: ArtStyle.Detail.SmallSegments);
                    eye.transform.localRotation = turn;
                    var p = Prims.Make(PrimitiveType.Sphere, eye.transform, new Vector3(0, -0.02f, 0.42f), new Vector3(0.55f, 0.6f, 0.5f),
                        Palette.PenguinBlack, "Pupil", segments: ArtStyle.Detail.SmallSegments);
                    p.transform.localRotation = Quaternion.identity;
                    Prims.SetSurface(eye, ArtStyle.Surface.Glossy); // feuchter Glanz im Auge (mit Pupille)
                }
                else
                {
                    var eye = Prims.Make(PrimitiveType.Sphere, _body, at, new Vector3(d * 0.7f, d * 0.8f, d * 0.4f), pupil, "Eye" + n,
                        segments: ArtStyle.Detail.SmallSegments);
                    eye.transform.localRotation = turn;
                    Prims.SetSurface(eye, ArtStyle.Surface.Glossy);
                }

                if (s.EarPatches && ArtStyle.Shading.Flat) // sonst aufgemalt (TorsoTexture)
                {
                    // Am Halsansatz hinter dem Auge, schräg nach vorn unten auslaufend – nicht auf Augenhöhe, sonst wirkt es wie ein Kopfhörer.
                    var ear = Surface(s.EyeHeight - 0.10f, side * 92f, out var en);
                    var patch = Prims.Make(PrimitiveType.Sphere, _body, ear, new Vector3(0.05f, 0.11f, 0.02f) * _h,
                        Palette.PenguinAccent, "Ear" + n, segments: ArtStyle.Detail.SmallSegments);
                    patch.transform.localRotation = Quaternion.LookRotation(en, Vector3.up) * Quaternion.Euler(0, 0, side * 30f);
                }
            }

            var front = Surface(s.BeakHeight, 0f, out _);
            // Ober- und Unterschnabel mit Spalt dazwischen; +Y zeigt nach vorn, +Z nach unten.
            Part("Beak", Shapes.Parts("beak", p => p
                .Loft(BeakHalf(1f, 1f, -0.06f)).Loft(BeakHalf(0.82f, 0.84f, 0.16f))), front - new Vector3(0, 0, 0.01f),
                new Vector3(s.BeakWidth, s.BeakLength, s.BeakWidth * 0.8f) * _h,
                Quaternion.Euler(90f + s.BeakTilt, 0, 0), Palette.Beak);
        }

        private static Vector3[][] BeakHalf(float width, float length, float down)
        {
            float[] y = { -0.1f, 0.12f, 0.45f, 0.78f, 0.95f, 1f }, r = { 0.5f, 0.47f, 0.33f, 0.18f, 0.08f, 0.02f };
            var s = new Vector3[y.Length][];
            for (int i = 0; i < y.Length; i++)
            {
                s[i] = new Vector3[14];
                for (int k = 0; k < 14; k++)
                {
                    float a = 2f * Mathf.PI * k / 14f;
                    // Zur Spitze hin leicht nach unten gebogen
                    s[i][k] = new Vector3(Mathf.Sin(a) * r[i] * width, y[i] * length, Mathf.Cos(a) * r[i] * 0.72f * width + down * (1f - y[i]) + 0.10f * y[i] * y[i]);
                }
            }
            return s;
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

        private void Flippers(Color color, float sleeve)
        {
            var s = _shape;
            var at = _outline.At(s.FlipperTop);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (at.y * sleeve + s.FlipperThickness * 0.3f) * _h;
                Part(side < 0 ? "FlipperL" : "FlipperR", Shapes.Flipper(ArtStyle.Detail.Segments),
                    new Vector3(x, s.FlipperTop * _h, at.z * _h),
                    new Vector3(s.FlipperThickness, s.FlipperLength, s.FlipperWidth) * _h,
                    Quaternion.Euler(0, 0, side * s.FlipperSpread), color, sleeve > 1f ? ArtStyle.Surface.Fabric : ArtStyle.Surface.Feather, ClothWeave / 2f);
            }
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

        private void Dress(Prims.Look look, ref Color flipper, ref float sleeve)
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
                    var yellow = Palette.FriedaTuft;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var at = Surface(0.93f, side * 36f, out _);
                        var dir = new Vector3(side * 0.6f, 0.55f, -0.6f).normalized;
                        float len = 0.12f * _h;
                        var tuft = Prims.Make(PrimitiveType.Capsule, _body, at + dir * len * 0.5f, new Vector3(0.025f * _h, len * 0.5f, 0.025f * _h),
                            yellow, side < 0 ? "TuftL" : "TuftR", segments: ArtStyle.Detail.SmallSegments);
                        tuft.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir);

                        var eye = Surface(s.EyeHeight, side * s.EyeAngle, out var n);
                        float d = s.EyeSize * _h * 1.7f;
                        Part(side < 0 ? "GlassL" : "GlassR", Shapes.Ring(ArtStyle.Detail.Segments, 0.72f), eye + n * 0.012f,
                            new Vector3(d, d * 0.35f, d), Quaternion.FromToRotation(Vector3.up, n), Palette.Glasses);
                    }
                    var bridge = Surface(s.EyeHeight + 0.01f, 0f, out var bn);
                    Prims.Make(PrimitiveType.Cube, _body, bridge + bn * 0.02f, new Vector3(0.06f, 0.008f, 0.008f), Palette.Glasses, "Bridge");
                    Shell("Coat", 0.10f, 0.70f, 26f, 334f, 1.08f, Palette.FriedaCoat, ArtStyle.Surface.Fabric);
                    flipper = Palette.FriedaCoat;
                    sleeve = 1.08f;
                    break;
                }
                case Prims.Look.Kalle:
                {
                    // Bauhelm mit Krempe, Hosenträger über dem Bauch
                    var yellow = Palette.KalleHelmet;
                    Shell("Helmet", 0.89f, 1.0f, -180f, 180f, 1.14f, yellow, ArtStyle.Surface.Painted);
                    var rim = _outline.At(0.89f);
                    Prims.Make(PrimitiveType.Cylinder, _body, new Vector3(0, 0.89f * _h, rim.z * _h),
                        new Vector3(rim.y * 2.6f * _h, 0.008f, rim.y * 2.6f * _h * s.Depth), yellow, "Brim");
                    var red = Palette.KalleBraces;
                    Shell("BraceL", 0.12f, 0.78f, -22f, -12f, 1.03f, red, ArtStyle.Surface.Fabric);
                    Shell("BraceR", 0.12f, 0.78f, 12f, 22f, 1.03f, red, ArtStyle.Surface.Fabric);
                    break;
                }
                case Prims.Look.Grete:
                {
                    var purple = Palette.GreteShawl;
                    Shell("Shawl", 0.56f, 0.75f, 38f, 322f, 1.12f, purple, ArtStyle.Surface.Fabric, 0.7f);
                    var knot = Surface(0.72f, 0f, out var n);
                    Prims.Make(PrimitiveType.Sphere, _body, knot + n * 0.03f, Vector3.one * 0.06f, purple, "Knot",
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
                    var peak = Surface(0.92f, 0f, out var n);
                    Prims.Make(PrimitiveType.Cube, _body, peak + n * 0.04f, new Vector3(0.14f, 0.012f, 0.08f), Palette.TheoCapPeak, "Peak");
                    break;
                }
                case Prims.Look.Klara:
                {
                    // Kassenwartin: grüner Augenschirm und Kassenbuch
                    var green = Palette.KlaraVisor;
                    Shell("Band", 0.90f, 0.95f, -180f, 180f, 1.07f, green);
                    var peak = Surface(0.93f, 0f, out var n);
                    Prims.Make(PrimitiveType.Cube, _body, peak + n * 0.05f, new Vector3(0.20f, 0.012f, 0.11f), green, "Visor")
                        .transform.localRotation = Quaternion.Euler(14f, 0, 0);
                    var ledger = Held("Ledger", PrimitiveType.Cube, 0.40f, -62f, new Vector3(0.05f, 0.20f, 0.15f), Palette.Ledger);
                    Prims.Make(PrimitiveType.Cube, ledger.transform, new Vector3(0, 0, 0.03f), new Vector3(0.7f, 1.02f, 1.0f), Palette.Page, "Pages");
                    break;
                }
                case Prims.Look.Tilda:
                {
                    // Lokführerin des Polar-Express: flache Mütze mit Schirm, Trillerpfeife in der Flosse
                    Shell("Cap", 0.88f, 1.0f, -180f, 180f, 1.10f, Palette.TildaCap, ArtStyle.Surface.Fabric);
                    var peak = Surface(0.90f, 0f, out var n);
                    Prims.Make(PrimitiveType.Cube, _body, peak + n * 0.05f, new Vector3(0.18f, 0.014f, 0.09f), Palette.TildaCapPeak, "Peak");
                    Held("Whistle", PrimitiveType.Cylinder, 0.42f, 60f, new Vector3(0.035f, 0.05f, 0.035f), Palette.TildaWhistle);
                    break;
                }
                case Prims.Look.Olaf:
                {
                    // Fischer: Südwester mit breiter Krempe, Schürze vor dem Bauch
                    Shell("Hat", 0.90f, 1.0f, -180f, 180f, 1.12f, Palette.OlafHat, ArtStyle.Surface.Painted);
                    var rim = _outline.At(0.90f);
                    Prims.Make(PrimitiveType.Cylinder, _body, new Vector3(0, 0.90f * _h, rim.z * _h),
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
