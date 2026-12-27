using System.Collections.Generic;
using UnityEngine;

namespace SFE.Game
{
    /// <summary>
    /// Baut die Grafik aus Grundformen. Runde Formen kommen aus <see cref="Shapes"/> und folgen damit den
    /// Stilregeln in <see cref="ArtStyle"/> (Facetten, Segmentzahl). Materialien werden vom Standard-Material der
    /// Primitive abgeleitet, damit das Spiel in der Built-in-Pipeline und in URP ohne eigene Shader läuft.
    /// </summary>
    public static class Prims
    {
        private static Material _lit;
        private static Material _unlit;
        private static readonly Dictionary<(Color, ArtStyle.Surface, float), Material> Cache = new Dictionary<(Color, ArtStyle.Surface, float), Material>();
        /// <summary>Welche Oberfläche ein Material hat – damit Umfärben (SetColor) Schnee Schnee bleiben lässt.</summary>
        private static readonly Dictionary<Material, (ArtStyle.Surface, float)> SurfaceOf = new Dictionary<Material, (ArtStyle.Surface, float)>();

        private static Material LitBase
        {
            get
            {
                if (_lit == null)
                {
                    var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    _lit = tmp.GetComponent<Renderer>().sharedMaterial;
                    Kill(tmp);
                }
                return _lit;
            }
        }

        /// <summary>Unbeleuchtetes Material mit Vertex-Farben (für Wärmebild, Fäden, Markierungen).</summary>
        public static Material Unlit
        {
            get
            {
                if (_unlit == null)
                {
                    // Vom Editor-Menü „Prototyp-Szene erstellen“ angelegt, damit der Shader im Build enthalten ist.
                    var asset = Resources.Load<Material>("Materials/Unlit");
                    if (asset != null) return _unlit = asset;
                    var shader = Shader.Find("Sprites/Default");
                    if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
                    if (shader == null) shader = Shader.Find("Unlit/Texture");
                    _unlit = shader != null ? new Material(shader) : new Material(LitBase);
                }
                return _unlit;
            }
        }

        /// <summary>
        /// Ein Material je Farbe, geteilt. Farben werden auf 1/32 gerundet: Der frühere Prolog färbte Pinguine
        /// stufenlos nach Temperatur, ohne Rundung entstanden so rund 100 neue Materialien pro Sekunde,
        /// die der Cache nie freigab (Review zu PR #2). 32 Stufen je Kanal sieht man nicht als Sprung.
        /// </summary>
        public static Material Mat(Color color) => Mat(color, ArtStyle.Surfaces.ByColor(Quantize(color)), 1);

        /// <summary>
        /// Material mit physikalischer Oberfläche (ADR-27). <paramref name="tiling"/> = Wiederholungen der Struktur
        /// über das ganze Teil – aus der Größe in der Welt, damit Schneekörner auf Scholle und Iglu gleich groß sind.
        /// </summary>
        public static Material Mat(Color color, ArtStyle.Surface surface, float tiling)
        {
            color = Quantize(color);
            var key = (color, surface, tiling);
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(LitBase) { color = color };
            ArtStyle.Surfaces.ApplyTo(m, surface, tiling);
            Cache[key] = m;
            SurfaceOf[m] = (surface, tiling);
            if (ArtStyle.Surfaces.For(surface).Flow > 0f) RenderLook.AddFlowing(m, ArtStyle.Surfaces.For(surface));
            return m;
        }

        private static readonly Dictionary<Texture, Material> TexturedCache = new Dictionary<Texture, Material>();

        /// <summary>Material mit Farbbild statt Einzelfarbe (Pinguinkörper mit gemalten Farbgrenzen, ADR-27).</summary>
        /// <param name="surface">Oberfläche dazu – Gefieder für Pinguine, Gelände für die Landschaft.</param>
        /// <param name="normal">Eigene Struktur statt der allgemeinen dieser Oberfläche (Gefieder, das zum Farbbild passt).</param>
        public static Material Textured(Texture2D albedo, ArtStyle.Surface surface = ArtStyle.Surface.Feather, Texture2D normal = null)
        {
            if (TexturedCache.TryGetValue(albedo, out var m) && m != null) return m;
            m = new Material(LitBase) { color = Color.white, mainTexture = albedo };
            ArtStyle.Surfaces.ApplyTo(m, surface);
            if (normal != null && m.HasProperty("_BumpMap")) m.SetTexture("_BumpMap", normal);
            TexturedCache[albedo] = m;
            return m;
        }

        /// <summary>Wiederholungen der Struktur für ein Teil dieser Größe (Meter).</summary>
        public static int TilingFor(ArtStyle.Surface surface, float size) =>
            Mathf.Max(1, Mathf.RoundToInt(size * ArtStyle.Surfaces.For(surface).TilesPerMeter));

        /// <summary>Kachelung für dieses Mesh: UV in Metern → je Meter, sonst nach Größe des ganzen Teils.</summary>
        private static float TilingOf(Mesh mesh, ArtStyle.Surface surface, float size) =>
            Shapes.IsMetric(mesh) ? ArtStyle.Surfaces.For(surface).TilesPerMeter : TilingFor(surface, size);

        /// <summary>Oberfläche eines gebauten Teils (und aller Kinder) setzen, Farbe bleibt.</summary>
        public static void SetSurface(GameObject go, ArtStyle.Surface surface)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r.GetComponent<TextMesh>() != null) continue; // Schilder behalten ihre Schrift
                var b = r.bounds.size;
                r.sharedMaterial = Mat(r.sharedMaterial.color, surface, TilingOf(r.GetComponent<MeshFilter>().sharedMesh, surface, Mathf.Max(b.x, b.z)));
            }
        }

        /// <summary>
        /// Zusammengesetztes Bauteil (<see cref="MeshParts"/>, Maße in Metern): ein Mesh, ein Material, ein Zeichenaufruf.
        /// </summary>
        /// <param name="key">Eindeutig je Form – alle Maße, die <paramref name="build"/> benutzt, gehören hinein.</param>
        public static GameObject Part(string key, System.Action<MeshParts> build, Transform parent, Vector3 localPos, Color color, string name,
            ArtStyle.Surface surface = ArtStyle.Surface.Default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = Shapes.Parts(key, build);
            go.AddComponent<MeshRenderer>().sharedMaterial = Mat(color, surface, ArtStyle.Surfaces.For(surface).TilesPerMeter);
            return go;
        }

        internal static Color Quantize(Color c)
        {
            const float steps = 32f;
            return new Color(Mathf.Round(c.r * steps) / steps, Mathf.Round(c.g * steps) / steps,   // Stil-Lint: Rechnung
                Mathf.Round(c.b * steps) / steps, Mathf.Round(c.a * steps) / steps);
        }

        /// <param name="segments">Segmente rundum; 0 = nach Größe in der Welt (<see cref="ArtStyle.Detail.SegmentsFor"/>).</param>
        public static GameObject Make(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Color color,
            string name = null, bool keepCollider = false, int segments = 0)
        {
            var go = GameObject.CreatePrimitive(type);
            if (name != null) go.name = name;
            if (!keepCollider) Kill(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            // Der Collider bleibt Unitys glatte Form; nur das Sichtbare wird facettiert. Der Umfang zählt in der Welt,
            // damit eine Eisscholle von 20 m mehr Segmente bekommt als eine Laternenkugel.
            if (segments <= 0)
            {
                var s = go.transform.lossyScale;
                float diameter = type == PrimitiveType.Sphere ? Mathf.Max(s.x, s.y, s.z) : Mathf.Max(s.x, s.z);
                segments = ArtStyle.Detail.SegmentsFor(diameter);
            }
            var mesh = Shapes.ForPrimitive(type, segments);
            if (mesh != null) go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var surface = ArtStyle.Surfaces.ByColor(Quantize(color));
            var ws = go.transform.lossyScale;
            if (type == PrimitiveType.Cube && !ArtStyle.Shading.Flat && ArtStyle.Detail.Bevel > 0f)
                go.GetComponent<MeshFilter>().sharedMesh = mesh = Shapes.Box(ws);
            go.GetComponent<Renderer>().sharedMaterial = Mat(color, surface, TilingOf(mesh, surface, Mathf.Max(ws.x, ws.z)));
            return go;
        }

        /// <summary>Teil mit eigener Form aus <see cref="Shapes"/> (Drehprofil), sonst wie <see cref="Make"/>.</summary>
        private static GameObject Shaped(Mesh mesh, Transform parent, Vector3 localPos, Vector3 scale, Color color, string name)
        {
            var go = Make(PrimitiveType.Cube, parent, localPos, scale, color, name);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            return go;
        }

        /// <summary>Umfärben – die Oberfläche (Schnee, Eis …) bleibt, nur die Farbe wechselt.</summary>
        public static void SetColor(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            var (surface, tiling) = r.sharedMaterial != null && SurfaceOf.TryGetValue(r.sharedMaterial, out var st)
                ? st : (ArtStyle.Surfaces.ByColor(Quantize(color)), 1f);
            r.sharedMaterial = Mat(color, surface, tiling);
        }

        /// <summary>
        /// Fasst alle Teile unter <paramref name="group"/> mit gleichem Material zu einem Objekt zusammen – für feste Bauten
        /// aus vielen gleichen Teilen (Gleis: Schienen, Schwellen). Jedes Teil kostet sonst einen eigenen Zeichenaufruf
        /// (docs/04: unter 300). Schilder (TextMesh) bleiben einzeln. Danach lässt sich kein Einzelteil mehr bewegen.
        /// </summary>
        public static void Merge(Transform group)
        {
            var parts = new Dictionary<Material, List<CombineInstance>>();
            var used = new List<GameObject>();
            var toGroup = group.worldToLocalMatrix;
            foreach (var mf in group.GetComponentsInChildren<MeshFilter>())
            {
                var r = mf.GetComponent<MeshRenderer>();
                // Nicht lesbare Meshes lassen sich nicht zusammenfassen – sie bleiben einzeln stehen, statt zu verschwinden.
                if (r == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable || mf.GetComponent<TextMesh>() != null) continue;
                if (!parts.TryGetValue(r.sharedMaterial, out var list)) parts[r.sharedMaterial] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mf.sharedMesh, transform = toGroup * mf.transform.localToWorldMatrix });
                used.Add(mf.gameObject);
            }
            foreach (var kv in parts)
            {
                var mesh = new Mesh { name = group.name + "_" + kv.Key.name };
                int count = 0;
                foreach (var ci in kv.Value) count += ci.mesh.vertexCount;
                if (count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                var go = new GameObject(group.name + "Merged");
                go.transform.SetParent(group, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = kv.Key;
            }
            foreach (var go in used) Kill(go);
        }

        /// <summary>Destroy im Spiel, DestroyImmediate im Editor (Stilprobe baut Figuren ohne Play-Modus).</summary>
        public static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }

        public static TextMesh Label(Transform parent, string text, Vector3 localPos, float size, Color color)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = UIKit.Font;
            tm.text = text;
            // Die Schrift wird in fontSize gerastert und mit characterSize skaliert. 64 wirkte vergrößert unscharf;
            // 160 bei entsprechend kleinerem characterSize ergibt dieselbe Größe auf dem Bildschirm, aber scharf.
            const int raster = 160;
            tm.fontSize = raster;
            tm.characterSize = size * 64f / raster;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = UIKit.Font.material;
            go.AddComponent<Billboard>();
            return tm;
        }

        // ---------- Figuren ----------

        public enum Look { Plain, Pip, Frieda, Kalle, Grete, Theo, Klara, Flocke, Tilda, Olaf }

        /// <summary>Ein Pinguin nach den Stilregeln, ca. 0,76 m hoch (Größe 1).</summary>
        public static GameObject Penguin(Transform parent, string name, Look look = Look.Plain, float size = 1f) =>
            PenguinFigure.Build(parent, name, look, size);

        // ---------- Bausteine der Siedlung ----------

        /// <summary>Kuppel des Iglus: Halbachsen in Metern bei Größe 1 (Mitte auf dem Boden, untere Hälfte im Eis).</summary>
        private const float IglooRadius = 0.40f, IglooHeight = 0.31f;
        /// <summary>Schneeblock-Reihen übereinander und angestrebte Blocklänge (Meter) – daraus die Fugen.</summary>
        private const int IglooCourses = 4;
        private const float IglooBlockLength = 0.22f, IglooJointWidth = 0.013f;

        /// <summary>
        /// Iglu aus Schneeblöcken. Ein heller Iglu auf hellem Eis las man nur am Schatten (Spieltest 21.10.2026). Darum
        /// stehen dunklere Fugen (<see cref="Palette.IglooJoint"/>) zwischen den Blöcken – seit ADR-33 echte Vertiefungen
        /// statt aufgesetzter Stäbe –, und ein Tunnel mit dunklem Eingang zeigt die Vorderseite.
        /// Die Kuppel bleibt hell: Ihre Farbe zeigt in MG1 den Zustand (kalt, gemütlich, schmilzt) und heißt „Dome“.
        /// </summary>
        public static GameObject Igloo(Transform parent, float scale = 1f)
        {
            var root = new GameObject("Igloo");
            root.transform.SetParent(parent, false);
            root.transform.localScale = Vector3.one * scale;
            var t = root.transform;
            // Dunkler Kern: Man sieht ihn nur in den Fugen zwischen den Blöcken – dort, wo bei Schnee Schatten steht.
            Part("iglooCore", p => p
                .Revolve(Vector3.zero, Vector3.up, IglooCore())
                .Loft(new[] { Arch(0.125f, 0.150f, -0.452f), Arch(0.125f, 0.150f, -0.2f) }), t, Vector3.zero, Palette.IglooJoint, "Joint");
            Part("iglooDome", p => { DomeBlocks(p); TunnelBlocks(p); }, t, Vector3.zero, Palette.Igloo, "Dome", ArtStyle.Surface.Snow);
            // Eingang (heißt „Door“: MG1 färbt ihn warm) nach Süden (−z): weg vom Wind aus Nordwest (Leveldaten) und zur
            // Spielkamera hin – früher zeigte er nach Norden und man sah ihn nie. Nur knapp zurückgesetzt, damit man die
            // Farbe auch von schräg oben (50–64°) liest.
            Part("iglooDoor", p => p.Loft(new[] { Arch(0.088f, 0.112f, -0.460f), Arch(0.088f, 0.112f, -0.44f) }), t, Vector3.zero, Palette.Door, "Door");
            return root;
        }

        /// <summary>Halbkreisbogen (Halbachsen rx, ry) als Querschnitt bei z, unten geschlossen.</summary>
        private static Vector3[] Arch(float rx, float ry, float z)
        {
            var s = new Vector3[17];
            for (int i = 0; i < s.Length; i++)
            {
                float a = Mathf.PI * i / (s.Length - 1);
                s[i] = new Vector3(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry, z);
            }
            return s;
        }

        private static Vector2[] IglooCore()
        {
            var profile = new Vector2[13];
            for (int i = 0; i < profile.Length; i++)
            {
                float a = 0.5f * Mathf.PI * i / (profile.Length - 1);
                profile[i] = new Vector2(Mathf.Sin(a) * IglooHeight, Mathf.Cos(a) * IglooRadius) * 0.965f;
            }
            return profile;
        }

        /// <summary>Kuppel aus einzelnen Schneeblöcken: Reihen im Verband, jeder Block gewölbt, mit weicher Kante und etwas ungleich.</summary>
        private static void DomeBlocks(MeshParts p)
        {
            var rnd = new System.Random(3);
            Vector3 On(float deg, float y, float grow)
            {
                float r = IglooRing(y);
                return new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * r, y, Mathf.Cos(deg * Mathf.Deg2Rad) * r) * grow;
            }
            for (int c = 0; c < IglooCourses - 1; c++)
            {
                float y0 = IglooHeight * c / IglooCourses, y1 = IglooHeight * (c + 1) / IglooCourses;
                int n = Mathf.Max(4, Mathf.RoundToInt(2f * Mathf.PI * IglooRing(0.5f * (y0 + y1)) / IglooBlockLength));
                float gap = 0.5f * IglooJointWidth / IglooRing(0.5f * (y0 + y1)) * Mathf.Rad2Deg;
                for (int i = 0; i < n; i++)
                {
                    float a0 = (i - 0.5f + 0.5f * (c % 2)) * 360f / n + gap, a1 = (i + 0.5f + 0.5f * (c % 2)) * 360f / n - gap;
                    float uneven = 1f + 0.018f * (float)rnd.NextDouble();
                    float low = c == 0 ? 0f : y0 + 0.4f * IglooJointWidth, high = y1 - 0.4f * IglooJointWidth;
                    p.Pillow(7, 4, 0.07f, (u, v, d) => On(Mathf.Lerp(a0, a1, u), Mathf.Lerp(low, high, v), Mathf.Lerp(uneven, 0.95f, d)),
                        On(0.5f * (a0 + a1), 0.5f * (y0 + y1), 1f));
                }
            }
            // Schlussstein: eine Kappe mit runder Kante
            float yTop = IglooHeight * (IglooCourses - 1) / IglooCourses + 0.4f * IglooJointWidth;
            p.Grid(28, 7, (u, v) =>
            {
                float edge = Mathf.Max(0f, v * 7f - 1f) / 6f;   // erste Reihe = eingesunkener Rand
                float y = Mathf.Lerp(yTop, IglooHeight, 1f - (1f - edge) * (1f - edge));
                return On(360f * u, y, v <= 0f ? 0.95f : 1.008f);
            }, Vector3.up);
        }

        /// <summary>Tunnel vor der Kuppel: zwei Bögen aus Keilsteinen, vorn die Stirnseiten.</summary>
        private static void TunnelBlocks(MeshParts p)
        {
            const int stones = 5;
            const float front = -0.474f, mid = -0.375f, back = -0.27f, gap = 2.2f;
            Vector3 On(float deg, float rx, float ry, float z) => new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad) * rx, Mathf.Sin(deg * Mathf.Deg2Rad) * ry, z);
            for (int k = 0; k < stones; k++)
            {
                float a0 = 180f * k / stones + (k == 0 ? 0f : gap), a1 = 180f * (k + 1) / stones - (k == stones - 1 ? 0f : gap);
                var outward = On(0.5f * (a0 + a1), 1f, 1f, 0f);
                for (int ring = 0; ring < 2; ring++)
                {
                    float z0 = ring == 0 ? front : mid + 0.004f, z1 = ring == 0 ? mid - 0.004f : back;
                    p.Pillow(6, 3, 0.08f, (u, v, d) => On(Mathf.Lerp(a0, a1, u), 0.146f - 0.018f * d, 0.172f - 0.018f * d, Mathf.Lerp(z0, z1, v) + (v <= 0f ? 0.006f : 0f)), outward);
                }
                p.Pillow(6, 3, 0.1f, (u, v, d) => On(Mathf.Lerp(a0, a1, u), Mathf.Lerp(0.092f, 0.140f, v), Mathf.Lerp(0.117f, 0.166f, v), front + 0.022f * d), Vector3.back);
            }
        }

        /// <summary>Radius der Iglukuppel in Höhe <paramref name="y"/> (Ellipse aus <see cref="IglooRadius"/>, <see cref="IglooHeight"/>).</summary>
        private static float IglooRing(float y) => IglooRadius * Mathf.Sqrt(Mathf.Max(0f, 1f - (y / IglooHeight) * (y / IglooHeight)));

        /// <summary>
        /// Gusseiserner Mast als Drehprofil (Höhe, Radius) in Metern bei Größe 1, von unten nach oben: runder Sockel mit
        /// Stufe, ausgestellter Fuß, schlanker Schaft, Kragen unter dem Kopf. Doppelte Punkte = harte Kante.
        /// </summary>
        private static readonly Vector3[] LanternPost =
        {
            new Vector3(0f, 0f), new Vector3(0f, 0.14f), new Vector3(0f, 0.14f), new Vector3(0.045f, 0.14f), new Vector3(0.045f, 0.14f),
            new Vector3(0.045f, 0.115f), new Vector3(0.045f, 0.115f), new Vector3(0.075f, 0.098f), new Vector3(0.13f, 0.078f),
            new Vector3(0.19f, 0.062f), new Vector3(0.22f, 0.062f), new Vector3(0.245f, 0.045f), new Vector3(0.72f, 0.032f),
            new Vector3(0.735f, 0.05f), new Vector3(0.755f, 0.05f), new Vector3(0.78f, 0.07f), new Vector3(0.78f, 0.07f), new Vector3(0.78f, 0f),
        };
        /// <summary>Geschwungenes Laternendach mit Knauf, gleiche Schreibweise; sitzt auf der Deckplatte.</summary>
        private static readonly Vector3[] LanternRoof =
        {
            new Vector3(0f, 0f), new Vector3(0f, 0.118f), new Vector3(0f, 0.118f), new Vector3(0.012f, 0.118f), new Vector3(0.04f, 0.088f),
            new Vector3(0.075f, 0.045f), new Vector3(0.098f, 0.022f), new Vector3(0.105f, 0.018f), new Vector3(0.115f, 0.026f),
            new Vector3(0.13f, 0.022f), new Vector3(0.14f, 0f),
        };

        /// <summary>
        /// Laterne nach Art einer Straßenlaterne, ca. 1,15 m bei Größe 1: Mast und Dach aus Gusseisen (Metall), dazwischen
        /// ein Glaskasten, der leuchtet, mit Eckstreben. Das Dach ist kaum breiter als das Glas, damit man das Licht auch
        /// von schräg oben (Spielbrett, 50–64°) sieht. „Lamp“ ist das Glas.
        /// </summary>
        public static GameObject Lantern(Transform parent, float scale = 1f, bool withLight = true)
        {
            var root = new GameObject("Lantern");
            root.transform.SetParent(parent, false);
            root.transform.localScale = Vector3.one * scale;
            var t = root.transform;
            int segs = ArtStyle.Detail.SegmentsFor(0.28f * scale);
            SetSurface(Shaped(Shapes.Cached("lanternPost" + segs, () => Shapes.Revolve(LanternPost, segs)), t, Vector3.zero, Vector3.one,
                Palette.LanternPole, "Pole"), ArtStyle.Surface.Metal);
            // Boden und Glas werfen keinen Schatten: Das Licht sitzt im Glas, der Boden darunter würde sonst einen
            // dunklen Fleck unter die eigene Laterne legen.
            var tray = Make(PrimitiveType.Cube, t, new Vector3(0, 0.79f, 0), new Vector3(0.19f, 0.02f, 0.19f), Palette.LanternPole, "Base");
            SetSurface(tray, ArtStyle.Surface.Metal);
            tray.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var glass = Make(PrimitiveType.Cube, t, new Vector3(0, 0.895f, 0), new Vector3(0.13f, 0.19f, 0.13f), Palette.LanternGlow, "Lamp");
            glass.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < 4; i++)
            {
                var corner = new Vector3(i % 2 == 0 ? -0.07f : 0.07f, 0.895f, i < 2 ? -0.07f : 0.07f);
                SetSurface(Make(PrimitiveType.Cube, t, corner, new Vector3(0.022f, 0.21f, 0.022f), Palette.LanternPole, "Strut"), ArtStyle.Surface.Metal);
            }
            SetSurface(Make(PrimitiveType.Cube, t, new Vector3(0, 1.0f, 0), new Vector3(0.19f, 0.02f, 0.19f), Palette.LanternPole, "Cap"), ArtStyle.Surface.Metal);
            SetSurface(Shaped(Shapes.Cached("lanternRoof" + segs, () => Shapes.Revolve(LanternRoof, segs)), t, new Vector3(0, 1.01f, 0), Vector3.one,
                Palette.LanternPole, "Roof"), ArtStyle.Surface.Metal);
            if (withLight)
            {
                var l = new GameObject("Light").AddComponent<Light>();
                l.transform.SetParent(t, false);
                l.transform.localPosition = new Vector3(0, 0.895f, 0);
                l.type = LightType.Point;
                l.color = Palette.LanternGlow;
                l.range = ArtStyle.Shading.LanternRange * scale;
                l.intensity = ArtStyle.Shading.LanternIntensity * scale * scale;
                // Schatten bekommen nur die Laternen nahe am Blickpunkt – das entscheidet RenderLook pro Bild (Audit B-02).
                l.shadows = LightShadows.None;
                RenderLook.AddLantern(l);

                // Lichtschein: kalte Luft voller Eiskristalle leuchtet um die Lampe. RenderLook dreht ihn zur Kamera und
                // zeigt ihn nur draußen – auf dem Spielbrett zählt die Farbe des Wärmebilds.
                var haze = new GameObject("Haze");
                haze.transform.SetParent(t, false);
                haze.transform.localPosition = l.transform.localPosition;
                haze.transform.localScale = Vector3.one * ArtStyle.Atmosphere.HazeSize;
                haze.AddComponent<MeshFilter>().sharedMesh = Shapes.Quad();
                var hr = haze.AddComponent<MeshRenderer>();
                hr.sharedMaterial = HazeMaterial;
                hr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                hr.receiveShadows = false;
                hr.enabled = false;
                RenderLook.AddHaze(hr);
            }
            return root;
        }

        private static Material _haze;

        private static Material HazeMaterial
        {
            get
            {
                if (_haze == null)
                    _haze = new Material(Unlit)
                    {
                        name = "Haze", mainTexture = SurfaceTextures.SoftDot(),
                        color = Palette.Alpha(Palette.LanternGlow, ArtStyle.Atmosphere.HazeOpacity),
                    };
                return _haze;
            }
        }

        public static GameObject SnowWall(Transform parent, float scale = 1f)
        {
            var root = new GameObject("SnowWall");
            root.transform.SetParent(parent, false);
            root.transform.localScale = Vector3.one * scale;
            // Zwei Lagen im Verband, jeder Block etwas anders gedreht und groß; außen bleibt es ein Feld (0,92 m).
            Part("snowWall", p =>
            {
                var rnd = new System.Random(5);
                float R(float amount) => ((float)rnd.NextDouble() - 0.5f) * 2f * amount;
                for (int layer = 0; layer < 2; layer++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float split = 0.12f * side * (layer == 0 ? 1f : -1f), y = 0.11f + layer * 0.215f;
                        for (int half = -1; half <= 1; half += 2)
                        {
                            float w = 0.45f - half * split;
                            var at = new Vector3(half * (0.455f - w / 2f) + R(0.006f), y, side * 0.225f + R(0.006f));
                            var size = new Vector3(w, 0.205f, 0.44f);
                            if (layer == 1) { at = new Vector3(at.z, at.y, at.x); size = new Vector3(size.z, size.y, size.x); }
                            p.Box(at, size, Quaternion.Euler(0, R(1.2f), 0), 0.035f);
                        }
                    }
            }, root.transform, Vector3.zero, Palette.Wall, "Block", ArtStyle.Surface.Snow);
            Props.SnowCap(root.transform, new Vector3(0, 0.42f, 0), 0.86f, 0.86f, 0.075f).name = "Top";
            return root;
        }

        public static GameObject Puddle(Transform parent, float scale = 1f)
        {
            var root = new GameObject("Puddle");
            root.transform.SetParent(parent, false);
            root.transform.localScale = Vector3.one * scale;
            // Unregelmäßiger Umriss mit angetautem Eisrand – eine Schmelzpfütze ist kein Kreis.
            Vector3 Shore(float u, float grow, float y)
            {
                float a = 2f * Mathf.PI * u, cx = Mathf.Cos(a), cz = Mathf.Sin(a);
                float r = (0.80f + 0.42f * Mathf.PerlinNoise(cx * 1.4f + 9f, cz * 1.4f + 9f)) * grow;
                return new Vector3(cx * r * 0.42f, y, cz * r * 0.37f);
            }
            Part("puddle", p => p.Grid(48, 1, (u, v) => Shore(u, 1f - v, 0.014f), Vector3.up), root.transform, Vector3.zero, Palette.Water, "Water",
                ArtStyle.Surface.Water);
            Part("puddleRim", p => p.Grid(48, 6, (u, v) => Shore(u, 0.94f + 0.16f * v, 0.026f * Mathf.Sin(Mathf.PI * v)), Vector3.up), root.transform,
                Vector3.zero, Palette.IceShadow, "Rim", ArtStyle.Surface.Ice);
            return root;
        }
    }

    /// <summary>
    /// ZWILLI als Hologramm: ein leuchtend türkiser Pinguin, der flackert und zittert. Je kleiner
    /// <see cref="Glitch"/>, desto stabiler – ZWILLI „wächst“ mit jedem Schritt (docs/02).
    /// Ohne Transparenz gebaut: Durchsichtige Materialien bräuchten je nach Render-Pipeline eigene Shader.
    /// </summary>
    public sealed class Hologram : MonoBehaviour
    {
        public float Glitch = 0.6f;
        private Renderer[] _parts;
        private Vector3 _base;
        private float _nextFlicker;

        public static GameObject Create(Transform parent, float size = 1f)
        {
            var root = Prims.Penguin(parent, "ZWILLI", Prims.Look.Plain, size);
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = Prims.Mat(r.name == "Torso" && i == PenguinFigure.BellySlot ? Palette.HologramBelly : Palette.Hologram);
                r.sharedMaterials = mats;
            }
            Prims.Make(PrimitiveType.Cylinder, root.transform, new Vector3(0, -0.02f, 0), new Vector3(0.75f, 0.02f, 0.75f),
                Palette.HologramProjector, "Projector");
            root.AddComponent<Hologram>();
            return root;
        }

        private void Start()
        {
            _parts = GetComponentsInChildren<Renderer>();
            _base = transform.localPosition;
        }

        private void Update()
        {
            transform.localPosition = _base + Vector3.up * (0.12f + Mathf.Sin(Time.time * 2f) * 0.04f);
            if (Time.time < _nextFlicker) return;
            _nextFlicker = Time.time + Random.Range(0.05f, 0.3f);
            bool glitchNow = Random.value < Glitch * 0.5f;
            foreach (var r in _parts) if (r.name != "Projector") r.enabled = !glitchNow || Random.value > 0.5f;
            transform.localPosition += glitchNow ? new Vector3(Random.Range(-0.05f, 0.05f), 0, 0) * Glitch : Vector3.zero;
        }
    }

    /// <summary>Kolonie-Pinguine im Hub watscheln gemächlich umher und bleiben in ihrem Kreis.</summary>
    public sealed class Wanderer : MonoBehaviour
    {
        public Vector3 Home;
        public float Radius = 2.5f;
        private Vector3 _target;
        private float _wait;
        private Transform _body;

        private void Start()
        {
            Home = transform.localPosition;
            _target = Home;
            _body = transform.Find("Body");
        }

        private void Update()
        {
            if (_wait > 0) { _wait -= Time.deltaTime; if (_body != null) _body.localRotation = Quaternion.identity; return; }
            var to = _target - transform.localPosition;
            to.y = 0;
            if (to.magnitude < 0.05f)
            {
                var r = Random.insideUnitCircle * Radius;
                _target = Home + new Vector3(r.x, 0, r.y);
                _wait = Random.Range(1.5f, 4f);
                return;
            }
            transform.localPosition += to.normalized * Mathf.Min(0.8f * Time.deltaTime, to.magnitude);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(to.normalized, Vector3.up), 5f * Time.deltaTime);
            if (_body != null) _body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 12f) * 7f);
        }
    }

    /// <summary>Beschriftungen drehen sich immer zur Kamera.</summary>
    public sealed class Billboard : MonoBehaviour
    {
        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;
        }
    }
}
