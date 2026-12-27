using UnityEngine;

namespace SFE.Game
{
    /// <summary>
    /// Die Stilregeln des Spiels an einer Stelle (docs/07_Stilregeln.md). Alles, was gebaut wird, liest seine
    /// Schattierung, seinen Detailgrad und seine Maße von hier – wer hier dreht, ändert jedes Asset zugleich.
    /// Farben stehen weiter in <see cref="Palette"/>. Die Werte sind <c>static readonly</c> statt <c>const</c>,
    /// damit Abfragen wie <c>if (Shading.Flat)</c> keine Warnung zu unerreichbarem Code auslösen.
    /// </summary>
    public static class ArtStyle
    {
        /// <summary>
        /// Wie Licht auf die Formen fällt. Seit 19.10.2026 realistisch (ADR-27, Wunsch von Jona: „ultra realistisch“):
        /// weiche Rundungen, physikalische Oberflächen, tief stehende Polarsonne, Himmelslicht aus dem Himmel selbst.
        /// Vorher: matte Facetten unter weicher Wintersonne (Diorama-Look, ADR-16).
        /// </summary>
        public static class Shading
        {
            /// <summary>
            /// Facetten (true) oder weiche Rundungen (false). Realistisch heißt weich – die Segmentzahlen in
            /// <see cref="Detail"/> sind dafür hoch genug, dass man keine Kanten sieht.
            /// </summary>
            public static readonly bool Flat = false;

            /// <summary>Standard-Glanz für alles ohne eigene Oberfläche (Federn, Holz, Stoff): leicht seidig.</summary>
            public static readonly float Smoothness = 0.32f;

            // Licht in physikalischen Verhältnissen (linearer Farbraum, HDR, ACES-Tonemapping in RenderLook):
            // Die Sonne ist deutlich heller als das Himmelslicht, die Schatten bleiben trotzdem bläulich aufgehellt.
            public static readonly Color SunColor = new Color(1f, 0.93f, 0.84f);
            public static readonly float SunIntensity = 2.1f;
            /// <summary>Polarsonne: tief und seitlich – lange Schatten, Streiflicht auf Schnee.</summary>
            public static readonly Vector3 SunAngles = new Vector3(32f, -40f, 0f);
            /// <summary>Kühles Himmelslicht, nur als Rückfall ohne Himmel (RenderLook nimmt sonst den Himmel selbst).</summary>
            public static readonly Color Ambient = new Color(0.46f, 0.50f, 0.57f);
            public static readonly float AmbientIntensity = 1.05f;
            /// <summary>Echte Schatten sind satt; aufgehellt werden sie nur vom Himmelslicht und der Umgebungsverdeckung.</summary>
            public static readonly float ShadowStrength = 1f;
            /// <summary>
            /// So viele Laternen nahe am Blickpunkt werfen Schatten (Stufe „Hoch“; „Sparsam“: keine). Jede Punktlicht-
            /// Schattenquelle kostet sechs Schattenbilder pro Bild, und der 2048er-Schattenatlas fasst nur wenige in
            /// guter Auflösung (Grafik-Audit B-02). Weiter entfernte Laternen leuchten weiter, nur ohne Schatten.
            /// </summary>
            public static readonly int LanternShadows = 2;
            /// <summary>
            /// Laternenlicht bei Größe 1 (wächst mit der Fläche, also Größe²) und Reichweite in Metern (wächst mit der Größe).
            /// Am Tag nur ein warmer Schein: Bei 2,2 war der Schnee unter einer Laterne heller als in der Sonne, Iglus daneben
            /// fraßen gelb-weiß aus, und in Kalles Siedlung (zehn Laternen dicht beieinander) verschwand die ganze Fläche (ADR-29).
            /// </summary>
            public static readonly float LanternIntensity = 0.6f, LanternRange = 2.2f;

            public static void ApplyTo(Material m) => Surfaces.ApplyTo(m, Surface.Default);

            public static void ApplyTo(Light sun)
            {
                sun.color = SunColor;
                sun.intensity = SunIntensity;
                sun.transform.rotation = Quaternion.Euler(SunAngles);
                sun.shadowStrength = ShadowStrength;
                // Rückfall ohne Himmel (Stilprobe alter Art, Tests): flaches Himmelslicht. RenderLook schaltet auf den Himmel um.
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = Ambient;
            }
        }

        /// <summary>Oberflächenarten. Welche ein Teil hat, entscheidet der Bau (Prims) – die Werte stehen in <see cref="Surfaces"/>.</summary>
        public enum Surface { Default, Snow, Ice, Water, Glossy, Metal, Glow, Feather, Terrain, IceField, Wood, Painted, Fabric }

        /// <summary>
        /// Physikalische Oberflächen (URP Lit): Glanz, Metall, Struktur (prozedurale Normal-Map) und Leuchten.
        /// Werte nach realen Materialien: Neuschnee ist stumpf mit feiner Körnung, Eis glatt mit Schlieren,
        /// Wasser fast ein Spiegel mit Wellen, Laternenglas leuchtet über die Bloom-Schwelle hinaus.
        /// </summary>
        public static class Surfaces
        {
            public sealed class Spec
            {
                public float Smoothness;
                public float Metallic;
                /// <summary>Welche prozedurale Struktur (null = glatt) und wie stark.</summary>
                public SurfaceTextures.Kind? Normal;
                /// <summary>Struktur auch als Helligkeit (Maserung, Maschen): dunkelt die Palettenfarbe in den Vertiefungen ab.</summary>
                public bool Shade;
                public float NormalStrength = 1f;
                /// <summary>Wiederholungen der Struktur je Meter (Struktur bleibt gleich groß, egal wie groß das Teil ist).</summary>
                public float TilesPerMeter = 1f;
                /// <summary>Leuchtkraft relativ zur Grundfarbe (HDR; blüht im Bloom erst über <see cref="Atmosphere.BloomThreshold"/>).</summary>
                public float Emission;
                /// <summary>
                /// Bewegte Oberfläche (Wasser): Die Struktur wandert mit dieser Geschwindigkeit in m/s, eine zweite, feinere
                /// Lage (<see cref="DetailTiling"/>-mal so dicht) läuft quer dazu – so entsteht kein starres Muster.
                /// </summary>
                public float Flow;
                public float DetailTiling;
                /// <summary>Eigene Struktur für die zweite Lage (null = dieselbe wie <see cref="Normal"/>) und ihre Stärke.</summary>
                public SurfaceTextures.Kind? Detail;
                public float DetailStrength;
                /// <summary>
                /// Glanz je Stelle aus einem Bild (Alpha-Kanal, malgenommen mit <see cref="Smoothness"/>) statt überall gleich.
                /// Wer das setzt, muss dem Material ein <c>_MetallicGlossMap</c> geben (<see cref="ArcticLandscape"/>).
                /// </summary>
                public bool GlossMap;
                /// <summary>
                /// Helligkeit und Glanz aus einem gescannten Bild (ADR-34), sofern es eines gibt. Die Farbe kommt weiter aus der Palette.
                /// </summary>
                public bool Scan;
            }

            /// <summary>Gescannte CC0-Oberflächen für Schnee, Holz und Metall (ADR-34). Aus = alles gerechnet wie in ADR-27/33.</summary>
            public static bool Scans = true;

            public static readonly Spec Default = new Spec { Smoothness = Shading.Smoothness };
            public static readonly Spec Snow = new Spec { Smoothness = 0.18f, Normal = SurfaceTextures.Kind.Snow, NormalStrength = 0.9f, TilesPerMeter = 0.6f, Scan = true };
            public static readonly Spec Ice = new Spec { Smoothness = 0.62f, Normal = SurfaceTextures.Kind.Snow, NormalStrength = 0.35f, TilesPerMeter = 0.35f };
            public static readonly Spec Water = new Spec
            {
                Smoothness = 0.94f, Normal = SurfaceTextures.Kind.Waves, NormalStrength = 0.3f, TilesPerMeter = 0.12f,
                Flow = 0.35f, DetailTiling = 2.3f,
            };
            public static readonly Spec Glossy = new Spec { Smoothness = 0.86f };
            public static readonly Spec Metal = new Spec
            {
                Smoothness = 0.58f, Metallic = 0.85f, Normal = SurfaceTextures.Kind.Brushed, NormalStrength = 0.8f, TilesPerMeter = 1.5f, Scan = true,
            };
            /// <summary>Holz: gesägtes Brett, stumpf, Maserung längs (ADR-33).</summary>
            public static readonly Spec Wood = new Spec
            {
                Smoothness = 0.2f, Normal = SurfaceTextures.Kind.Wood, NormalStrength = 0.9f, TilesPerMeter = 1.3f, Shade = true, Scan = true,
            };
            /// <summary>Lackiertes Blech: Wagenkästen, Maschinen, Bauhelm – glatt mit leicht unruhigem Glanz.</summary>
            public static readonly Spec Painted = new Spec
            {
                Smoothness = 0.6f, Normal = SurfaceTextures.Kind.Brushed, NormalStrength = 0.6f, TilesPerMeter = 1f, Scan = true,
            };
            /// <summary>Strick und Wolle: Maschen, kein Glanz. Kacheln je Umfang, nicht je Meter (Kleidung hat Dreh-UV).</summary>
            public static readonly Spec Fabric = new Spec
            {
                Smoothness = 0.08f, Normal = SurfaceTextures.Kind.Knit, NormalStrength = 0.8f, TilesPerMeter = 5f, Shade = true,
            };
            /// <summary>Laternenglas: deutlich heller als Schnee in der Sonne (≈ 1,5), damit nur die Lampe blüht, nicht der Schnee.</summary>
            public static readonly Spec Glow = new Spec { Smoothness = 0.7f, Emission = 10f };
            /// <summary>
            /// Gefieder: leichter Glanz wie bei echtem Pinguin-Gefieder (dicht, ölig). Die Federn selbst malt <see cref="Plumage"/>
            /// und setzt sie als erste Lage; hier steht der feine Flaum darüber. Gleiche Shader-Schalter wie Wasser (_NORMALMAP, _DETAIL_MULX2).
            /// </summary>
            public static readonly Spec Feather = new Spec { Smoothness = 0.36f, Normal = SurfaceTextures.Kind.Feather, NormalStrength = 1f, TilesPerMeter = 6f,
                Detail = SurfaceTextures.Kind.Feather, DetailStrength = 0.12f, DetailTiling = 11f };

            /// <summary>
            /// Gelände (ArcticLandscape): Schnee und Fels als gemaltes Farbbild über das ganze Netz, die Schneekörnung als
            /// zweite Lage (Detail-Normal-Map) mit eigener Kachelung – so geht Fels weich in Schnee über statt in Dreiecksstufen.
            /// Gleiche Shader-Schalter wie Wasser (_NORMALMAP, _DETAIL_MULX2).
            /// </summary>
            public static readonly Spec Terrain = new Spec { Smoothness = 0.2f, Normal = SurfaceTextures.Kind.Snow, NormalStrength = 0.5f, DetailTiling = 1f, Emission = SnowGlow.Strength };

            /// <summary>
            /// Eisfläche im Hub (ADR-32): blankes Eis und angewehter Schnee aus einem gemalten Farbbild, dazu eine
            /// Rauheitskarte – Eis glänzt, Schnee daneben nicht. Körnung als zweite Lage wie bei <see cref="Terrain"/>.
            /// </summary>
            public static readonly Spec IceField = new Spec { Smoothness = 0.9f, Normal = SurfaceTextures.Kind.Snow, NormalStrength = 0.4f, DetailTiling = 1f, GlossMap = true };

            public static Spec For(Surface s)
            {
                switch (s)
                {
                    case Surface.Snow: return Snow;
                    case Surface.Ice: return Ice;
                    case Surface.Water: return Water;
                    case Surface.Glossy: return Glossy;
                    case Surface.Metal: return Metal;
                    case Surface.Glow: return Glow;
                    case Surface.Feather: return Feather;
                    case Surface.Terrain: return Terrain;
                    case Surface.IceField: return IceField;
                    case Surface.Wood: return Wood;
                    case Surface.Painted: return Painted;
                    case Surface.Fabric: return Fabric;
                    default: return Default;
                }
            }

            /// <summary>
            /// Oberfläche nach Farbe, wo die Farbe eindeutig ist (Eis, Meer, Wasser, Laternenlicht). Prims rundet Farben
            /// auf 1/32 (ADR-06) – darum werden die Palettenfarben hier genauso gerundet. Ohne das traf der Vergleich
            /// nie: Siemens-Werte wie #FFE270 liegen nicht auf dem 1/32-Raster, Meer, Eis und Lampen blieben „Default“.
            /// </summary>
            public static Surface ByColor(Color c)
            {
                c = Prims.Quantize(c);
                if (c == Prims.Quantize(Palette.Ice) || c == Prims.Quantize(Palette.IceShadow)) return Surface.Ice;
                if (c == Prims.Quantize(Palette.Sea) || c == Prims.Quantize(Palette.Water)) return Surface.Water;
                if (c == Prims.Quantize(Palette.LanternGlow)) return Surface.Glow;
                return Surface.Default;
            }

            /// <param name="tiling">Wiederholungen der Struktur über das ganze Teil (<see cref="Prims.TilingFor"/>).</param>
            public static void ApplyTo(Material m, Surface surface, float tiling = 1f)
            {
                var s = For(surface);
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", s.Smoothness);   // eingebaute Pipeline
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", s.Smoothness);   // URP
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", s.Metallic);
                if (!Mathf.Approximately(tiling, 1f)) m.mainTextureScale = new Vector2(tiling, tiling);
                bool scan = s.Scan && s.Normal.HasValue && SurfaceTextures.Scan(s.Normal.Value, "Shade") != null;
                if ((s.Shade || scan) && s.Normal.HasValue) m.mainTexture = SurfaceTextures.Shade(s.Normal.Value);
                if (scan && m.HasProperty("_SmoothnessTextureChannel"))
                {
                    // Glanz aus dem Alpha-Kanal desselben Bilds: Riefen und Poren sind matt, die Fläche dazwischen nicht.
                    m.SetFloat("_SmoothnessTextureChannel", 1f);
                    m.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
                }
                if (s.Normal.HasValue && m.HasProperty("_BumpMap"))
                {
                    m.SetTexture("_BumpMap", SurfaceTextures.Get(s.Normal.Value));
                    m.SetFloat("_BumpScale", s.NormalStrength);
                    m.EnableKeyword("_NORMALMAP");
                }
                // Zweite Wellenlage über die Detail-Normal-Map von URP Lit. Ohne Detail-Farbbild nimmt Lit ein neutrales
                // Grau (×2 = 1), die Farbe bleibt also unverändert. Die Detail-Kachelung rechnet Lit auf die schon
                // gekachelten Koordinaten – darum nur der Faktor, nicht noch einmal mal tiling.
                if (s.Normal.HasValue && s.DetailTiling > 0f && m.HasProperty("_DetailNormalMap"))
                {
                    m.SetTexture("_DetailNormalMap", SurfaceTextures.Get(s.Detail ?? s.Normal.Value));
                    m.SetFloat("_DetailNormalMapScale", s.Detail.HasValue ? s.DetailStrength : s.NormalStrength);
                    m.SetTextureScale("_DetailAlbedoMap", Vector2.one * s.DetailTiling);
                    m.EnableKeyword("_DETAIL_MULX2");
                }
                if (s.GlossMap) m.EnableKeyword("_METALLICSPECGLOSSMAP");
                if (s.Emission > 0f && m.HasProperty("_EmissionColor"))
                {
                    m.SetColor("_EmissionColor", m.color * s.Emission);
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
            }
        }

        /// <summary>
        /// Himmel, Dunst und Nachbearbeitung (RenderLook). Werte für einen klaren Polartag: tiefblauer Zenit,
        /// heller Horizont, leichter Dunst über dem Meer, ACES-Tonemapping wie im Film.
        /// </summary>
        public static class Atmosphere
        {
            public static readonly float SunSize = 0.035f;
            public static readonly float AtmosphereThickness = 0.7f;
            public static readonly float SkyExposure = 1.1f;
            /// <summary>
            /// Dunst (exponentiell²) als Produkt aus Dichte und Kameraabstand zum Blickpunkt: Am Blickpunkt liegen so
            /// immer ≈ 2 % Dunst, beim Sechsfachen des Abstands etwa die Hälfte – egal ob die Kamera 24 m (Hub) oder
            /// 70 m (Spielbrett) entfernt steht. Eine feste Dichte legte über das Spielbrett ≈ 19 % Schleier (Audit B-10).
            /// Im Hub ergibt das 0,15 / 24 m ≈ 0,0063, also den früheren festen Wert.
            /// </summary>
            public static readonly float FogAtFocus = 0.15f;
            /// <summary>Kürzester Abstand für die Dunst-Rechnung (Nahaufnahmen sollen nicht im Nebel versinken).</summary>
            public static readonly float FogMinDistance = 8f;
            /// <summary>Draußen mindestens so gerechnet wie aus der Hub-Kamera (24 m): Sonst verschluckt der Dunst die Berge hinter dem Polar-Express.</summary>
            public static readonly float FogMinDistanceOutdoor = 24f;

            /// <summary>Belichtung: Sonnenschnee (≈ 1,5 vor dem Tonemapping) soll Zeichnung behalten statt weiß auszufressen.</summary>
            public static readonly float PostExposure = -0.35f;
            public static readonly float Contrast = 14f;
            public static readonly float Saturation = 6f;
            /// <summary>
            /// Über Sonnenschnee (≈ 1,5), unter Laternenglas (≈ 9): Es blühen nur Lichtquellen. Bei 1,05 blühte jede
            /// besonnte Schneefläche und legte einen milchigen Schleier über das Bild (Grafik-Audit B-01).
            /// </summary>
            public static readonly float BloomThreshold = 2.6f;
            public static readonly float BloomIntensity = 0.4f;
            public static readonly float BloomScatter = 0.68f;
            public static readonly float Vignette = 0.2f;
            /// <summary>Umgebungsverdeckung (SSAO): dunkelt Fugen, Kontaktflächen und Ecken ab.</summary>
            public static readonly float AmbientOcclusion = 1.1f;
            /// <summary>Farbstimmung draußen (ADR-32): negativ = die warmen Lichter wiegen schwerer als die kühlen Schatten.</summary>
            public static readonly float GradeBalance = -10f;
            /// <summary>
            /// Lichtschein um Laternen im Freien: Durchmesser (m, bei Größe 1) und Deckkraft. Nur ein Hauch – ein kräftiger
            /// gelber Fleck wirkte wie das alte Glühbirnen-Symbol (ADR-29).
            /// </summary>
            public static readonly float HazeSize = 1.1f, HazeOpacity = 0.22f;
        }

        /// <summary>
        /// Wolkenschatten, die über die Landschaft ziehen (ADR-35). Von oben sieht man die Wolken selbst nicht, wohl aber ihre
        /// Schatten. Technik: Lichtmaske der Sonne (URP „Light Cookie“), kein eigener Shader, kein zusätzlicher Zeichenaufruf.
        /// </summary>
        public static class Clouds
        {
            /// <summary>Kantenlänge des kachelnden Wolkenbilds (m) und Zug der Wolken quer zur Sonne (m/s).</summary>
            public static readonly float TileMeters = 44f;
            public static readonly Vector2 Drift = new Vector2(0.55f, 0.20f);
            /// <summary>Ab hier (0…1) gilt der Himmel als bedeckt; Breite des weichen Rands.</summary>
            public static readonly float Threshold = 0.52f, Softness = 0.16f;
            /// <summary>So viel Sonne bleibt im Wolkenschatten – hell genug, dass Figuren und Schilder lesbar bleiben.</summary>
            public static readonly float LightLeft = 0.62f;
        }

        /// <summary>Oberfläche (<see cref="UIKit"/>, ADR-36). Maße in Einheiten der Referenzauflösung 1920 × 1080.</summary>
        public static class Ui
        {
            public const int ButtonRadius = 9, WindowRadius = 14, SmallRadius = 5;
            /// <summary>Stärke des Rahmens um Knöpfe.</summary>
            public const float Edge = 2f;
            /// <summary>Höhe des farbigen Streifens über Fenstern.</summary>
            public const float Stripe = 6f;
            /// <summary>Größe der Symbole über der Schrift in Werkzeugleisten.</summary>
            public const float ToolIcon = 40f;
            /// <summary>Schatten unter Fenstern: Breite, Versatz nach unten, Stärke.</summary>
            public const int ShadowSpread = 26;
            public const float ShadowDrop = 7f, ShadowStrength = 0.38f;
        }

        /// <summary>Porträts in der Sprechblase (<see cref="Portraits"/>); Längen in Metern bei Figurengröße 1.</summary>
        public static class Portrait
        {
            /// <summary>Drehung aus der Frontalen und Blick leicht von oben, in Grad.</summary>
            public static readonly float Turn = -18f, Pitch = 6f, FieldOfView = 20f;
            /// <summary>Höhe des Ausschnitts und Luft über dem Scheitel.</summary>
            public static readonly float CropHeight = 0.50f, Headroom = 0.05f;
        }

        /// <summary>
        /// Bewegung der Figuren (<see cref="PenguinMotion"/>, ADR-38). Längen als Anteil der Körperhöhe, Winkel in Grad, Zeiten in
        /// Sekunden. Ruhig halten: Die Figuren sollen leben, aber nicht vom Spielbrett ablenken.
        /// </summary>
        public static class Motion
        {
            /// <summary>Schrittlänge, Fußhöhe und Auf und Ab des Rumpfs.</summary>
            public static readonly float Stride = 0.15f, StepHeight = 0.07f, Bob = 0.022f;
            /// <summary>Schrittpaare je Sekunde: schneller als das Höchste rutschen die Füße lieber etwas, als zu flimmern.</summary>
            public static readonly float CadenceMin = 1.2f, CadenceMax = 2.4f;
            /// <summary>Neigung zum Standbein, Drehen der Schultern, Vorlage beim Gehen.</summary>
            public static readonly float Waddle = 7f, Sway = 6f, Lean = 4f;
            /// <summary>Flügel beim Gehen: abgespreizt und Ausschlag dazu.</summary>
            public static readonly float WingOut = 15f, WingSwing = 6f;
            /// <summary>Ab diesem Tempo (Figurengrößen je Sekunde) volles Watscheln; ab diesem gilt es als Versetzen.</summary>
            public static readonly float FullWalk = 0.5f, JumpSpeed = 12f;
            public static readonly float TurnSpeed = 260f, Blend = 0.18f;

            public static readonly float Breath = 0.014f, BreathRate = 1.7f, LookAround = 9f;
            public static readonly float BlinkEvery = 3.5f, BlinkSeconds = 0.17f, ShakeEvery = 16f, ShakeSeconds = 0.7f;

            /// <summary>Beim Sprechen: Nicken, Heben des Flügels nach vorn, Dauer nach Textlänge.</summary>
            public static readonly float Nod = 2.2f, Gesture = 42f, SecondsPerLetter = 0.055f, TalkMin = 1f, TalkMax = 6f;

            // ---------- Maschinen der Fischfabrik (FactoryMachine, RoboSealMotion, ADR-40) ----------
            /// <summary>So lange läuft eine Maschine an und aus; Drehzahl des Sägeblatts (Grad/s), Band (m/s), Takt der Presse.</summary>
            public static readonly float MachineRamp = 0.4f, BladeSpeed = 420f, BeltSpeed = 0.45f, PressSeconds = 1.5f;
            /// <summary>Robo-Robbe: Dauer einer Runde, Nicken beim Anfahren und Bremsen, Ruckeln im Gedränge (m).</summary>
            public static readonly float SealTrip = 3.6f, SealPitch = 5f, SealShake = 0.018f;
        }

        /// <summary>
        /// Gefieder (<see cref="Plumage"/>): 0 = glatt, 1 = jede Feder deutlich abgesetzt. Spieltest 27.12.2026: 1 war zu stark,
        /// die Federn sollen nur angedeutet sein.
        /// </summary>
        public static class Feathers
        {
            /// <summary>Helligkeitsunterschiede zwischen und in den Federn.</summary>
            public static readonly float Contrast = 0.30f;
            /// <summary>Wie plastisch die Federn im Licht wirken.</summary>
            public static readonly float Relief = 0.35f;
        }

        /// <summary>Rauchfahne (<see cref="SmokeTrail"/>, ADR-35). Maße in Metern und Sekunden.</summary>
        public static class Smoke
        {
            public static readonly int Count = 48;
            public static readonly float Seconds = 2.6f, Rise = 0.55f, Spread = 0.16f, SizeStart = 0.16f, SizeEnd = 0.95f, Opacity = 0.75f;
        }

        /// <summary>Wölkchen beim Schmelzen, Bauen und Bremsen (<see cref="Puffs"/>, ADR-42). Maße in Metern und Sekunden, Größe: Anfang und Ende.</summary>
        public static class Puff
        {
            /// <summary>So viele Ballen gibt es höchstens zugleich: 16 Iglus, die zusammen schmelzen, und etwas Luft.</summary>
            public static readonly int Count = 280;
            public static readonly float Brightness = 1.3f; // Schneewölkchen so hell wie Sonnenschnee (HDR), Dampf dunkler

            /// <summary>Dampf über einem schmelzenden Iglu.</summary>
            public static readonly float SteamEvery = 0.08f, SteamSeconds = 1.5f, SteamRise = 0.95f, SteamRing = 0.3f, SteamHeight = 0.3f, SteamOpacity = 0.95f;
            public static readonly Vector2 SteamSize = new Vector2(0.45f, 1.35f);

            /// <summary>Schnee beim Aufstellen: Ring um den Baustein, der rasch zum Stehen kommt.</summary>
            public static readonly int SnowBalls = 16;
            public static readonly float SnowSeconds = 0.6f, SnowRing = 0.4f, SnowOut = 1.6f, SnowUp = 0.7f, SnowDrag = 5f, SnowFall = 0.8f, SnowOpacity = 1f;
            public static readonly Vector2 SnowSize = new Vector2(0.25f, 0.6f);

            /// <summary>Bremsende Robo-Robbe.</summary>
            public static readonly int BrakeBalls = 8;
            public static readonly float BrakeOut = 1.1f;
            public static readonly Vector2 BrakeSize = new Vector2(0.16f, 0.42f);
        }

        /// <summary>
        /// Schnee leuchtet nach (ADR-32): Licht dringt in Schnee ein und tritt neben der beschienenen Stelle wieder aus. Die
        /// Lichtgrenze läuft darum weich aus statt hart abzubrechen. Ohne eigenen Shader: Die Sonne steht fest, also wird der
        /// Schein einmal in ein Leuchtbild des Geländes gerechnet (<see cref="ArcticLandscape"/>).
        /// </summary>
        public static class SnowGlow
        {
            /// <summary>Wie weit das Licht hinter die Lichtgrenze reicht (0 = gar nicht, 1 = bis zur Rückseite).</summary>
            public static readonly float Wrap = 0.5f;
            /// <summary>Leuchtkraft an der Lichtgrenze; deutlich unter Sonnenschnee (≈ 1,5), sonst verschwinden die Schatten.</summary>
            public static readonly float Strength = 0.22f;
        }

        /// <summary>Schnee in der Luft (<see cref="SnowParticles"/>, ADR-32). Maße in Metern und Sekunden.</summary>
        public static class SnowDrift
        {
            /// <summary>Hub: ein paar Flocken über dem Bildausschnitt, Wind aus Nordwest wie in den Leveldaten.</summary>
            public static readonly int HubCount = 260;
            public static readonly Vector3 HubBox = new Vector3(28f, 6f, 22f), HubWind = new Vector3(0.9f, -0.45f, -0.9f);
            /// <summary>MG2 draußen: kräftiger Gegenwind von links.</summary>
            public static readonly int TundraCount = 420;
            public static readonly Vector3 TundraBox = new Vector3(30f, 4f, 9f), TundraWind = new Vector3(6f, -0.35f, 0f);

            public static readonly float SizeMin = 0.03f, SizeMax = 0.075f, Sway = 0.12f, Opacity = 0.85f;
            /// <summary>Belichtungszeit: So lange zieht eine Flocke ihren Strich – nur Schnelles verwischt, das Bild bleibt scharf.</summary>
            public static readonly float Exposure = 0.03f;
            public static readonly float Brightness = 1.4f;

            /// <summary>Aufgewirbelter Schnee: alle so viele Meter so viele Wölkchen.</summary>
            public static readonly float StepLength = 0.32f;
            public static readonly int PuffsPerStep = 5, PuffCount = 60;
            public static readonly float PuffSize = 0.09f, PuffSeconds = 0.55f, PuffGravity = 3.2f;
        }

        /// <summary>
        /// Die arktische Landschaft um den Hub (<see cref="ArcticLandscape"/>, ADR-31): Eis unter dem Hub, verschneite
        /// Ebene mit Verwehungen, gestaffelte Bergketten ringsum, in Gleisrichtung ein Pass. Kein Meer – die Kolonie liegt
        /// im Inland (docs/02). Alle Maße in Metern, Winkel in Grad (0 = Norden/+Z, 90 = Osten/+X wie der Gierwinkel).
        /// </summary>
        public static class Landscape
        {
            /// <summary>Startwert des Rauschens: Gleicher Wert ergibt dieselbe Landschaft (Spiel, Stilprobe, jeder Start).</summary>
            public static readonly int Seed = 7;

            // ---------- Grundriss ----------
            /// <summary>Bis hier liegt das Eis eben. Pip läuft bis 13 m (HubWorld.FloeRadius − 1) – die Kante der
            /// begehbaren Fläche sieht man darum nicht: Das Eis geht einfach weiter und wird erst dahinter verschneit.</summary>
            public static readonly float FlatRadius = 15f;
            /// <summary>
            /// Rand der Schneedecke: mittlerer Abstand, wie weit er ein- und ausbuchtet (Rauschmaßstab in m) und wie breit
            /// der weiche Wulst ist, mit dem der Schnee auf dem Eis aufliegt. Unregelmäßig, damit kein zweiter Kreis entsteht.
            /// </summary>
            public static readonly float SnowEdge = 19.5f, SnowEdgeJag = 6f, SnowEdgeScale = 9f, SnowBank = 1.3f;
            /// <summary>So tief liegt der Schnee unter dem Eis, wo er nicht zu sehen sein soll, und so hoch liegt die Ebene.</summary>
            public static readonly float UnderIce = 0.35f, SnowLevel = 0.45f;
            /// <summary>
            /// Nichts liegt weiter weg. Die Minigames bauen bei x = 200 und 400 (GameRoot), die Tundra von MG2 reicht bis
            /// x = 140 herein – so überdeckt die Landschaft nie etwas, selbst wenn der Hub einmal sichtbar bliebe.
            /// </summary>
            public static readonly float OuterRadius = 130f;
            /// <summary>Bis hier wirft die Landschaft Schatten (Verwehungen, Presseis); die Berge dahinter nicht (Leistung).</summary>
            public static readonly float NearRadius = 44f;
            /// <summary>So weit reicht das Eis; sein Rand liegt unter dem Schnee.</summary>
            public static readonly float IceRadius = 44f;

            // ---------- Gleis und Pass ----------
            /// <summary>
            /// Das Gleis des Polar-Express: Mitte des alten 9-m-Stücks am Bahnsteig und Richtung (20° nach Nordnordost).
            /// Von dort läuft es zur Küste – tausende Kilometer weit (docs/02), also durch einen Pass aus dem Bild.
            /// </summary>
            public static readonly Vector3 TrackOrigin = new Vector3(11.8f, 0f, -1f);
            public static readonly float TrackYaw = 20f;
            /// <summary>Bis hier (m entlang des Gleises) liegt es auf dem Eis; dahinter beginnen Damm und Tal.
            /// Es endet so weit von der Hub-Mitte entfernt – in der Senke hinter dem Sattel, also nie im Blick.</summary>
            public static readonly float TrackStart = 4.5f, TrackEndRadius = 116f;
            /// <summary>Bahndamm über der Schneeebene: Höhe und Anlauflänge vom Eis aus. Ohne ihn versänke das Gleis in den Dünen.</summary>
            public static readonly float EmbankmentHeight = 0.6f, EmbankmentRamp = 8f;
            /// <summary>Länge eines Schienenstücks hinter dem Bahnsteig: kurz genug, dass die Schienen der Talsohle ohne Knick folgen.</summary>
            public static readonly float TrackPiece = 3f;
            /// <summary>Damm unter den Schienen: halbe Breite der ebenen Krone, Übergang ins Gelände, Tiefe unter der Schwellenauflage.</summary>
            public static readonly float BedHalfWidth = 1.4f, BedBlend = 2.5f, BedDepth = 0.05f;
            /// <summary>
            /// Pass: Die Talsohle steigt ab <see cref="PassFrom"/> (m entlang des Gleises) bis zum Sattel bei <see cref="SaddleAt"/>
            /// um <see cref="PassHeight"/> und fällt dahinter um <see cref="PassDrop"/>. Der Sattel ist höher als jede Kamera im
            /// Tal – dahinter verschwindet das Gleis, das Ende der Landschaft sieht man nicht.
            /// </summary>
            public static readonly float PassFrom = 30f, SaddleAt = 105f, PassHeight = 10f, PassDrop = 4f;
            /// <summary>Halbe Breite der Talsohle und Abstand, ab dem die Berge wieder ganz stehen; beides wächst um
            /// <see cref="PassWiden"/> je Meter (Sohle um ein Drittel davon) – das Tal öffnet sich in die Ferne.</summary>
            public static readonly float PassFloorWidth = 3f, PassWallWidth = 10f, PassWiden = 0.18f;
            /// <summary>So weit hinter dem Sattel (m entlang des Gleises) stehen die Berge wieder ganz – eine ferne Kette quer zum Tal.</summary>
            public static readonly float PassClose = 20f;

            // ---------- Verwehungen ----------
            /// <summary>
            /// Wind aus Nordwest (Leveldaten MG1), weht nach <see cref="WindAzimuth"/>. Er formt zweierlei: Schneedünen quer
            /// zum Wind (Abstand der Kämme in Windrichtung, Länge quer dazu) und schmale Windgangeln längs des Windes (Länge,
            /// Breite). Nur längs wirkten sie unter der Südostsonne flach – quer liegende Kämme fangen Licht und Schatten.
            /// </summary>
            public static readonly float DriftHeight = 1.3f, WindAzimuth = 135f;
            public static readonly float DuneSpacing = 6f, DuneLength = 16f, DriftLength = 7f, DriftWidth = 2.2f;

            // ---------- Berge ----------
            /// <summary>Felsbuckel, die vor den Bergen aus dem Schnee ragen (ab diesem Abstand): Höhe und Abstand. Ihre steilen
            /// Flanken werden Fels – dunkle Tupfer, an denen das Auge Maß und Entfernung abliest.</summary>
            public static readonly float KnollHeight = 2.4f, KnollSpacing = 11f, KnollRadius = 23f;
            /// <summary>Drei gestaffelte Ketten: Vorberge, mittlere Kette, Hauptkamm (Abstand, Höhe). Die hinteren sind höher und
            /// liegen tiefer im Dunst – so lesen sie sich als Staffelung.</summary>
            public static readonly float FoothillRadius = 36f, FoothillHeight = 7f;
            public static readonly float RangeRadius = 70f, RangeHeight = 22f;
            public static readonly float PeakRadius = 108f, PeakHeight = 48f;
            /// <summary>Wie weit die Ketten je Richtung vor- und zurückspringen, damit sie keinen Kreis bilden.</summary>
            public static readonly float RangeJitter = 12f;
            /// <summary>Abstand der Gipfel (Rauschmaßstab) und Talboden als Anteil der Kammhöhe.</summary>
            public static readonly float PeakSpacing = 46f, ValleyFloor = 0.25f;
            /// <summary>Hinter dem Hauptkamm fällt das Gelände um diesen Anteil ab – der Kamm bleibt die Silhouette.</summary>
            public static readonly float BackDrop = 0.6f;
            /// <summary>Ab dieser Hangneigung liegt kein Schnee mehr: Fels – weich übergehend über ± RockBlend Grad.
            /// Nur in den Bergen; steile Flanken von Verwehungen bleiben Schnee.</summary>
            public static readonly float RockSlope = 38f, RockBlend = 7f;

            // ---------- Presseis ----------
            /// <summary>Presseisrücken auf dem Eis im Norden: Abstand zur Hub-Mitte, Richtungsbereich (Grad), Blockgröße.</summary>
            public static readonly float RidgeRadius = 17.5f, RidgeFrom = -28f, RidgeTo = 8f, RidgeBlockMin = 0.3f, RidgeBlockMax = 1.05f;
            /// <summary>Blöcke je Meter Rücken.</summary>
            public static readonly float RidgeDensity = 3.2f;

            // ---------- Eisfläche ----------
            /// <summary>
            /// Angewehter Schnee auf dem Eis: Länge und Breite der Schneefahnen (längs des Windes) und größte Deckung. Nie ganz
            /// deckend – Iglus und Schneehaufen (Light Sand) müssen sich weiter vom Boden abheben (ADR-29).
            /// </summary>
            public static readonly float IceSnowLength = 9f, IceSnowWidth = 2.6f, IceSnowCover = 0.7f;
            /// <summary>Risse im Eis: mittlere Größe der Platten und halbe Breite der Risse in Metern.</summary>
            public static readonly float CrackSpacing = 6f, CrackWidth = 0.09f;
            /// <summary>Kantenlänge des Farbbilds in Bildpunkten (über 2 × <see cref="IceRadius"/>, also ≈ 9 cm je Punkt).</summary>
            public static readonly int IceTexels = 1024;
            /// <summary>Glanz von Schnee im Verhältnis zu blankem Eis.</summary>
            public static readonly float SnowGloss = 0.2f;

            // ---------- Detail ----------
            /// <summary>
            /// Segmente rundum und Startradius des Geländenetzes. Die Ringe wachsen nach außen mit (Zellen bleiben etwa
            /// quadratisch): 0,4 m am Rand der begehbaren Fläche, gut 3 m bei den fernen Bergen – dort reicht das im Dunst.
            /// </summary>
            public static readonly int Segments = 240;
            public static readonly float InnerRadius = 13.5f;
            /// <summary>Halber Winkel des Geländes hinter dem Polar-Express (Kamera fest nach Norden, Bild ±26°).</summary>
            public static readonly float TundraHalfAngle = 60f;
            /// <summary>Berge dort niedriger als am Hub: Die Kamera steht tief und nah, sonst bliebe kein Himmel über ihnen.</summary>
            public static readonly float TundraMountains = 0.28f;
            /// <summary>Schneekörnung (Detail-Normal-Map) je Netzzelle: 0,4 ergibt am Rand der begehbaren Fläche etwa 1 m je
            /// Wiederholung wie <see cref="Surfaces.Snow"/>; weiter draußen wächst sie mit den Zellen (im Dunst unsichtbar).</summary>
            public static readonly float GrainPerCell = 0.4f;
        }

        /// <summary>
        /// Wie fein Rundungen aufgelöst werden. Regel: Die Facetten sollen auf dem Bildschirm ungefähr gleich groß
        /// wirken. Bauten und Gegenstände bekommen ihre Segmentzahl darum aus ihrer Größe (<see cref="SegmentsFor"/>):
        /// Eine Eisscholle von 20 m wird kein sichtbares Zwölfeck, eine Laternenkugel kein Kristall.
        /// Figuren haben feste Stufen, weil ihre Teile zueinander passen müssen.
        /// 0 bei <see cref="FacetLength"/> schaltet Bauten zurück auf Unitys runde Standardformen.
        /// </summary>
        public static class Detail
        {
            /// <summary>Segmente rundum für Figurenkörper und alles, was eng an ihnen anliegt (Kleidung).</summary>
            public static readonly int FigureSegments = 48;
            /// <summary>Ringe von den Füßen bis zum Scheitel einer Figur.</summary>
            public static readonly int FigureRings = 42;
            /// <summary>Segmente rundum für mittlere Teile der Figuren (Flossen, Brillenfassung).</summary>
            public static readonly int Segments = 32;
            /// <summary>Segmente rundum für Kleinteile kleiner als etwa eine Handbreit.</summary>
            public static readonly int SmallSegments = 20;

            /// <summary>Angestrebte Kantenlänge einer Facette am Umfang von Bauten, in Metern.</summary>
            public static readonly float FacetLength = 0.08f;
            /// <summary>Grenzen für Bauten: weich gerundet (realistisch, ADR-27) – unter 20 sähe man Kanten, über 128 keinen Unterschied.</summary>
            public static readonly int MinSegments = 20, MaxSegments = 128;

            /// <summary>
            /// Breite der Fase an jeder Kante eckiger Teile, in Metern (ADR-33). Etwa einen Zentimeter: aus der Nähe eine
            /// abgegriffene Kante, aus der Spielkamera ein feiner Lichtrand. 0 = messerscharfe Würfel wie früher.
            /// </summary>
            public static readonly float Bevel = 0.012f;

            /// <summary>Segmente rundum für eine runde Form mit diesem Durchmesser (Vielfaches von 4, damit sie symmetrisch bleibt).</summary>
            public static int SegmentsFor(float diameter)
            {
                if (FacetLength <= 0f) return 0;
                int n = Mathf.RoundToInt(Mathf.PI * diameter / FacetLength / 4f) * 4;
                return Mathf.Clamp(n, MinSegments, MaxSegments);
            }
        }

        /// <summary>
        /// Maße. Alle Figurenmaße sind Anteile der Körperhöhe, damit eine Änderung der Größe alles mitzieht.
        /// Der Pinguin ist das Maß der Welt: Türen, Laternen und Iglus richten sich nach ihm.
        /// </summary>
        public static class Proportion
        {
            /// <summary>
            /// Scheitelhöhe eines Pinguins der Größe 1 in Metern. docs/04 nennt 0,6 m; die bisherigen Szenen sind
            /// auf 0,76 m eingerichtet (Kamera, Abstände im Huddle) – darum gilt bis zu einem Spieltest dieser Wert.
            /// </summary>
            public static readonly float PenguinHeight = 0.76f;

            /// <summary>Ausgewachsener Pinguin nach Art des Kaiserpinguins: kein abgesetzter Hals, weißer Bauch bis zur Kehle.</summary>
            public static readonly PenguinShape Adult = new PenguinShape
            {
                // Höhe, Radius, Versatz nach vorn – alles in Anteilen der Körperhöhe. Unten breit, oben schmal,
                // der Kopf sitzt ohne Hals auf dem Körper: Diese Kegelform liest man sofort als Pinguin.
                Profile = new[]
                {
                    new Vector3(0.03f, 0.000f, 0.000f), new Vector3(0.06f, 0.150f, 0.010f), new Vector3(0.14f, 0.235f, 0.020f),
                    new Vector3(0.28f, 0.265f, 0.025f), new Vector3(0.42f, 0.255f, 0.020f), new Vector3(0.56f, 0.215f, 0.010f),
                    new Vector3(0.68f, 0.165f, 0.005f), new Vector3(0.76f, 0.142f, 0.010f), new Vector3(0.84f, 0.152f, 0.020f),
                    new Vector3(0.92f, 0.130f, 0.015f), new Vector3(0.965f, 0.095f, 0.010f), new Vector3(0.99f, 0.050f, 0.007f), new Vector3(1.00f, 0.000f, 0.005f),
                },
            };

            /// <summary>Küken: rund, großer Kopf, kurze Flossen, graue Daunen mit schwarzer Kappe und weißer Maske.</summary>
            public static readonly PenguinShape Chick = new PenguinShape
            {
                Profile = new[]
                {
                    new Vector3(0.03f, 0.000f, 0.000f), new Vector3(0.07f, 0.170f, 0.000f), new Vector3(0.18f, 0.270f, 0.010f),
                    new Vector3(0.32f, 0.290f, 0.010f), new Vector3(0.46f, 0.265f, 0.010f), new Vector3(0.58f, 0.210f, 0.010f),
                    new Vector3(0.64f, 0.192f, 0.010f), new Vector3(0.74f, 0.215f, 0.020f), new Vector3(0.86f, 0.205f, 0.020f),
                    new Vector3(0.94f, 0.150f, 0.012f), new Vector3(0.985f, 0.075f, 0.008f), new Vector3(1.00f, 0.000f, 0.005f),
                },
                BellyTop = 0.60f, BellyWidthLow = 70f, BellyWidthHigh = 50f,
                HeadFrom = 0.62f,
                FaceFrom = 0.68f, FaceTo = 0.93f, FaceWidth = 58f,
                EyeHeight = 0.80f, EyeAngle = 30f, EyeSize = 0.075f, Sclera = false,
                BeakHeight = 0.77f, BeakLength = 0.08f,
                FlipperTop = 0.58f, FlipperLength = 0.31f, FlipperWidth = 0.16f, FlipperSpread = 30f,
                FootLength = 0.15f,
                EarPatches = false,
            };
        }
    }

    /// <summary>
    /// Bauplan eines Pinguinkörpers. Alle Werte sind Anteile der Körperhöhe, Winkel in Grad (0 = vorn).
    /// Die Vorgaben gelten für den ausgewachsenen Pinguin; Varianten überschreiben nur, was abweicht.
    /// </summary>
    public sealed class PenguinShape
    {
        /// <summary>Umriss von unten nach oben: (Höhe, Radius, Versatz nach vorn). Erster und letzter Radius 0.</summary>
        public Vector3[] Profile;
        /// <summary>Tiefe zu Breite des Querschnitts: Pinguine sind von vorn breiter als von der Seite.</summary>
        public float Depth = 0.88f;

        /// <summary>Bis zu dieser Höhe reicht der helle Bauch; seine halbe Breite verjüngt sich von unten nach oben.</summary>
        public float BellyTop = 0.80f, BellyWidthLow = 74f, BellyWidthHigh = 46f;
        /// <summary>Ab dieser Höhe zählt die Fläche als Kopf (eigene Farbe möglich, Küken: schwarze Kappe).</summary>
        public float HeadFrom = 0.80f;
        /// <summary>Helle Gesichtsmaske; Breite 0 = keine.</summary>
        public float FaceFrom, FaceTo, FaceWidth;

        public float EyeHeight = 0.875f, EyeAngle = 33f, EyeSize = 0.074f;
        /// <summary>Augenweiß um die Pupille. Ohne wirkt das Auge kleiner und tierhafter.</summary>
        public bool Sclera = true;
        public float BeakHeight = 0.845f, BeakLength = 0.14f, BeakWidth = 0.064f, BeakTilt = 12f;
        public float FlipperTop = 0.66f, FlipperLength = 0.47f, FlipperWidth = 0.18f, FlipperThickness = 0.034f, FlipperSpread = 25f;
        public float FootLength = 0.17f, FootSpread = 18f;
        /// <summary>Gelb-orange Flecken hinter den Augen wie beim Kaiserpinguin.</summary>
        public bool EarPatches = true;

        /// <summary>Weicher Umriss aus <see cref="Profile"/>, einmal berechnet (PenguinFigure).</summary>
        internal Outline CachedOutline;
    }
}
