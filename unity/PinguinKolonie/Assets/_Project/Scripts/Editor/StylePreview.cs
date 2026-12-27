using System;
using System.IO;
using SFE.SimCore.Flow;
using SFE.SimCore.Process;
using SFE.SimCore.Thermal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SFE.Game.EditorTools
{
    /// <summary>
    /// Stilprobe: stellt alle Figuren, die Bausteine der Siedlung und die Oberflächenfarben nach den aktuellen
    /// Stilregeln (ArtStyle, Palette) auf und speichert sechs Bilder nach <c>unity/PinguinKolonie/Stilprobe/</c>.
    /// Damit sieht man eine Änderung an Farben, Schattierung, Detailgrad oder Proportionen, ohne das Spiel
    /// durchzuklicken (docs/07_Stilregeln.md).
    /// <c>Unity -batchmode -quit -projectPath unity/PinguinKolonie -executeMethod SFE.Game.EditorTools.StylePreview.Render</c>
    /// </summary>
    public static class StylePreview
    {
        private const int Width = 1600, Height = 900;

        [MenuItem("Pinguin-Spiel/Stilprobe rendern", priority = 20)]
        public static void Render() => Run(true);

        /// <summary>Nur die Hub-Bilder (schneller beim Abstimmen der Landschaft).</summary>
        [MenuItem("Pinguin-Spiel/Stilprobe rendern (nur Hub)", priority = 21)]
        public static void RenderHub() => Run(false);

        private static void Run(bool all)
        {
            // Eine eigene, zusätzliche Szene: die offene Szene des Nutzers bleibt unberührt. Neben einer unbenannten
            // Szene (Batchmode, frisch geöffneter Editor) erlaubt Unity keine zusätzliche – dann ersetzt die Probe sie.
            var previous = SceneManager.GetActiveScene();
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            bool additive = !string.IsNullOrEmpty(previous.path);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, additive ? NewSceneMode.Additive : NewSceneMode.Single);
            SceneManager.SetActiveScene(scene);
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Stilprobe"));
            Directory.CreateDirectory(dir);
            // Sonst rendert das erste Bild mit Platzhalter-Shadern (grau), solange Unity Varianten im Hintergrund baut.
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            try
            {
                var world = new GameObject("Stilprobe").transform;
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.shadows = LightShadows.Soft;
                ArtStyle.Shading.ApplyTo(sun);

                var cam = new GameObject("Camera").AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Palette.Sky;
                cam.fieldOfView = 30f;
                cam.nearClipPlane = 0.3f;   // wie CameraRig: Was dort hinter der Sichtweite liegt, fehlt auch hier
                cam.farClipPlane = 300f;
                cam.allowMSAA = true;
                RenderLook.Apply(cam, sun); // derselbe Look wie im Spiel (ADR-27)

                ShootHub(cam, world, dir);
                if (!all)
                {
                    Debug.Log("Stilprobe (Hub) gespeichert: " + dir);
                    return;
                }

                var lineup = Group(world, "Figuren");
                Ground(lineup);
                var looks = (Prims.Look[])Enum.GetValues(typeof(Prims.Look));
                float step = 0.95f, x0 = -(looks.Length) * step / 2f;
                for (int i = 0; i < looks.Length; i++)
                    Face(Prims.Penguin(lineup, looks[i].ToString(), looks[i], 1.3f), new Vector3(x0 + i * step, 0, 0));
                Face(Hologram.Create(lineup, 1.3f), new Vector3(x0 + looks.Length * step, 0, 0));
                Shoot(cam, lineup, new Vector3(0, 0.6f, 0), 9.5f, 22f, 0f, Path.Combine(dir, "figuren.png"));

                var turn = Group(world, "Pinguin");
                Ground(turn);
                float[] angles = { 0f, 35f, 90f, 180f };
                for (int i = 0; i < angles.Length; i++)
                {
                    var p = Prims.Penguin(turn, "Plain" + i, Prims.Look.Plain, 1f).transform;
                    p.localPosition = new Vector3((i - 1.5f) * 0.65f, 0, 0);
                    p.localRotation = Quaternion.Euler(0, 180f + angles[i], 0);
                }
                Shoot(cam, turn, new Vector3(0, 0.4f, 0), 3.6f, 10f, 0f, Path.Combine(dir, "pinguin.png"));

                // Siedlung auf einer Scholle im Meer (Stilprobe der Bausteine, nicht der Hub): zeigt auch, wie große Rundungen facettiert werden.
                var village = Group(world, "Siedlung");
                Prims.Make(PrimitiveType.Cylinder, village, new Vector3(0, -0.6f, 0), new Vector3(120, 0.1f, 120), Palette.Sea, "Sea");
                Prims.Make(PrimitiveType.Cylinder, village, new Vector3(0, -0.25f, 0), new Vector3(9f, 0.25f, 9f), Palette.Ice, "Floe");
                Prims.Make(PrimitiveType.Cylinder, village, new Vector3(0, 0.005f, -0.6f), new Vector3(3.2f, 0.01f, 3.2f), Palette.IceShadow, "Plaza");
                for (int i = 0; i < 5; i++)
                {
                    float a = 2.2f + i * 0.45f, s = 0.4f + 0.12f * (i % 3);
                    Props.SnowMound(village, new Vector3(Mathf.Cos(a) * 3.8f, 0, Mathf.Sin(a) * 3.8f), new Vector3(s * 1.6f, s * 0.7f, s * 1.2f), i);
                }
                Prims.Igloo(village, 1.6f).transform.localPosition = new Vector3(-1.6f, 0, 0);
                // Mit Licht: zeigt, ob die Lampe blüht (und nur sie) und wie ihr Schatten fällt.
                Prims.Lantern(village, 1.2f, true).transform.localPosition = new Vector3(-0.2f, 0, 0.4f);
                Prims.SnowWall(village, 1f).transform.localPosition = new Vector3(0.9f, 0, -0.2f);
                Prims.Puddle(village, 1f).transform.localPosition = new Vector3(2.0f, 0, 0.5f);
                Face(Prims.Penguin(village, "Pip", Prims.Look.Pip, 1.25f), new Vector3(-0.6f, 0, -1.0f));
                Face(Prims.Penguin(village, "Grete", Prims.Look.Grete, 1.3f), new Vector3(0.3f, 0, -1.1f));
                Face(Prims.Penguin(village, "Flocke", Prims.Look.Flocke, 0.8f), new Vector3(0.75f, 0, -1.3f));
                Shoot(cam, village, new Vector3(0, 0.4f, -0.3f), 8f, 28f, 20f, Path.Combine(dir, "siedlung.png"));
                // So groß wie im Hub (CameraRig.Follow: 50 Grad, 24 m): Was hier nicht mehr zu sehen ist, lohnt kein Detail.
                Shoot(cam, village, new Vector3(0, 0.4f, -0.3f), 24f, 50f, 0f, Path.Combine(dir, "spielansicht.png"));
                // Dieselbe Ansicht in der Stufe „Sparsam“: soll gleich aussehen, nur einfacher (ohne Bloom, SSAO, Laternen-Schatten).
                Settings.HighQuality = false;
                try
                {
                    RenderLook.SetupCamera(cam);
                    Shoot(cam, village, new Vector3(0, 0.4f, -0.3f), 8f, 28f, 20f, Path.Combine(dir, "siedlung_sparsam.png"));
                }
                finally
                {
                    Settings.HighQuality = true;
                    RenderLook.SetupCamera(cam);
                }

                // Bausteine der Fischfabrik und Fahrzeuge aus der Nähe (ADR-33).
                var factory = Group(world, "Fabrikteile");
                Ground(factory);
                char[] codes = { 'S', 'F', 'P', FactoryLayout.Regal, FactoryLayout.Belt, FactoryLayout.Robot, FactoryLayout.Pillar };
                for (int i = 0; i < codes.Length; i++)
                    FishFactoryPieces.Create(codes[i], factory).transform.localPosition = new Vector3(-3.6f + i * 1.2f, 0, 1.2f);
                FishFactoryPieces.Crate(factory).transform.localPosition = new Vector3(-3.6f, 0.12f, -0.6f);
                FishFactoryPieces.SushiBox(factory).transform.localPosition = new Vector3(-3f, 0.07f, -0.6f);
                FishFactoryPieces.Pier(factory).transform.localPosition = new Vector3(-2f, 0, -0.6f);
                FishFactoryPieces.Platform(factory).transform.localPosition = new Vector3(-0.8f, 0, -0.6f);
                FishFactoryPieces.Gull(factory).transform.localPosition = new Vector3(-2f, 0.6f, -1.7f);
                var boat = FishFactoryPieces.Boat(factory).transform;
                boat.localPosition = new Vector3(0.8f, 0, -0.9f);
                boat.localRotation = Quaternion.Euler(0, 60f, 0);
                var train = FishFactoryPieces.TrainSet(factory).transform;
                train.localPosition = new Vector3(2.4f, 0, -1f);
                train.localRotation = Quaternion.Euler(0, 35f, 0);
                Shoot(cam, factory, new Vector3(0, 0.3f, 0), 9.5f, 38f, 0f, Path.Combine(dir, "fabrikteile.png"));

                var vehicles = Group(world, "Fahrzeuge");
                Ground(vehicles);
                var polar = PolarExpressLevel.FromJson(GameData.Text("Data/Levels/MG2_PolarExpress"));
                Props.KalleSled(vehicles).localPosition = new Vector3(-2.6f, 0, -1.2f);
                Props.OutdoorTrain(vehicles, polar.Shapes["hint"], polar, 0.08f).localPosition = new Vector3(-3.4f, 0, 2.6f);
                Props.Crate(vehicles, new Vector3(1.6f, 0.35f, -1.2f), Vector3.one * 0.7f, Palette.Crate, 4);
                Shoot(cam, vehicles, new Vector3(0, 0.8f, 0), 13f, 20f, 0f, Path.Combine(dir, "fahrzeuge.png"));

                // Kalles Versuch draußen (HubWorld.PlayKalleAttempt): dasselbe Raster, dieselben Bausteine, dieselbe Kamera.
                var kalleScene = Group(world, "KalleSiedlung");
                ArcticLandscape.Build(kalleScene); // dieselbe Landschaft wie im Hub (ADR-31)
                HubWorld.AddWeather(kalleScene);
                var site = Group(kalleScene, "KalleSettlement");
                site.localPosition = HubWorld.KallePlot;
                var kalleGrid = SettlementGrid.FromRows(GameData.Load().Settlement.KalleTiles);
                HubWorld.KalleBounds(kalleGrid, out int kx0, out int kx1, out int ky0, out int ky1);
                for (int y = ky0; y <= ky1; y++)
                    for (int x = kx0; x <= kx1; x++)
                    {
                        var piece = HubWorld.KallePieceFor(site, kalleGrid[x, y]);
                        if (piece != null) piece.transform.localPosition = HubWorld.KalleSpot(kalleGrid, x, y);
                    }
                var kalleFig = Prims.Penguin(kalleScene, "Kalle", Prims.Look.Kalle, 1f).transform;
                kalleFig.localPosition = new Vector3(-5.2f, 0, -0.5f);
                kalleFig.localRotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(HubWorld.KallePlot - kalleFig.localPosition, Vector3.up), Vector3.up);
                Shoot(cam, kalleScene, HubWorld.KallePlot + HubWorld.KalleViewOffset, HubWorld.KalleViewDistance, HubWorld.KalleViewPitch, 0f,
                    Path.Combine(dir, "kalle_siedlung.png"));

                // Laterne nah von der Seite und so wie auf dem Spielbrett in der Rechentafel (PairLessonView: 50°, 6,5 m),
                // daneben ein Iglu im Feldabstand des Bretts (1 m).
                var lanternScene = Group(world, "Laterne");
                Ground(lanternScene);
                Prims.Lantern(lanternScene, 1f, true).transform.localPosition = new Vector3(-0.5f, 0, 0);
                Prims.Igloo(lanternScene, 1f).transform.localPosition = new Vector3(0.5f, 0, 0);
                Prims.Lantern(lanternScene, 1f, true).transform.localPosition = new Vector3(-1.5f, 0, 1f);
                Prims.Igloo(lanternScene, 1f).transform.localPosition = new Vector3(-0.5f, 0, 1f);
                Shoot(cam, lanternScene, new Vector3(-0.5f, 0.55f, 0), 3.2f, 8f, 25f, Path.Combine(dir, "laterne.png"));
                Shoot(cam, lanternScene, new Vector3(0, 0, 1.1f), 6.5f, 50f, 0f, Path.Combine(dir, "laterne_brett.png"));

                ShootMotion(cam, world, dir);
                ShootPuffs(cam, world, dir);
                ShootBackdrops(cam, world, dir);
                ShootUi(cam, world, Path.Combine(dir, "oberflaeche.png"));
                ShootPortraits(cam, Path.Combine(dir, "portraets.png"));
                Debug.Log("Stilprobe gespeichert: " + dir);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = async;
                if (additive)
                {
                    EditorSceneManager.CloseScene(scene, true);
                    if (previous.IsValid()) SceneManager.SetActiveScene(previous);
                }
            }
        }

        /// <summary>Bewegungen als Bildreihe (ADR-38, ADR-40): Schritte, Sprechen und Blinzeln, Robo-Robbe und Maschinen im Lauf.</summary>
        private static void ShootMotion(Camera cam, Transform world, string dir)
        {
            var steps = Group(world, "Bewegung");
            Ground(steps);
            void Show(Prims.Look look, float x, float z, float yaw, PenguinMotion.Pose pose)
            {
                var p = Prims.Penguin(steps, look.ToString(), look, 1f).transform;
                p.localPosition = new Vector3(x, 0, z);
                p.localRotation = Quaternion.Euler(0, yaw, 0);
                p.GetComponent<PenguinMotion>().Apply(pose);
            }
            for (int i = 0; i < 6; i++)
                Show(Prims.Look.Pip, -2.2f + i * 0.85f, 1f, 130f, new PenguinMotion.Pose { Time = 1f, Step = i * Mathf.PI / 3f, Walk = 1f });
            for (int i = 0; i < 3; i++)
                Show(Prims.Look.Pip, -2.2f + i * 0.85f, -0.4f, 175f, new PenguinMotion.Pose { Time = 1.2f + i * 1.4f, Talk = 1f, BeakOpen = i != 1 });
            for (int i = 0; i < 3; i++)
                Show(Prims.Look.Grete, 0.35f + i * 0.85f, -0.4f, 175f, new PenguinMotion.Pose { Blink = i * 0.5f });
            Shoot(cam, steps, new Vector3(0, 0.4f, 0.2f), 6.6f, 16f, 0f, Path.Combine(dir, "bewegung.png"));

            var run = Group(world, "Betrieb");
            Ground(run);
            float[] trips = { 0.03f, 0.17f, 0.31f, 0.43f, 0.52f, 0.67f };
            for (int i = 0; i < trips.Length; i++)
            {
                var home = run.position + new Vector3(-2.6f + i * 0.95f, 0, 1f);
                FishFactoryPieces.Create(FactoryLayout.Robot, run).GetComponent<RoboSealMotion>().Pose(home, home + new Vector3(0.5f, 0, -0.8f), trips[i], true);
            }
            char[] codes = { 'S', 'F', 'P', FactoryLayout.Belt, FactoryLayout.Belt };
            for (int i = 0; i < codes.Length; i++)
            {
                var m = FishFactoryPieces.Create(codes[i], run);
                m.transform.localPosition = new Vector3(i < 3 ? -2.3f + i * 1.2f : -1.8f + i, 0, -1f);
                m.GetComponent<FactoryMachine>().Pose(1.13f);
            }
            Shoot(cam, run, new Vector3(0, 0.3f, 0), 6.5f, 30f, 0f, Path.Combine(dir, "betrieb.png"));
        }

        /// <summary>
        /// Wölkchen (ADR-42) in drei Augenblicken von links nach rechts: hinten ein schmelzendes Iglu, in der Mitte ein gerade
        /// aufgestelltes, vorn eine bremsende Robo-Robbe.
        /// </summary>
        private static void ShootPuffs(Camera cam, Transform world, string dir)
        {
            var g = Group(world, "Effekte");
            Ground(g);
            var puffs = Puffs.In(g);
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 2f, melted = 0.25f + 0.3f * i;
                var melting = Prims.Igloo(g).transform;
                melting.localPosition = new Vector3(x, 0, 1.6f);
                melting.localScale = new Vector3(1f + 0.25f * melted, 1f - melted, 1f + 0.25f * melted);
                for (float age = 0f; age < 0.9f * melted; age += ArtStyle.Puff.SteamEvery) puffs.Steam(melting.position, 1f, age);

                var placed = Prims.Igloo(g).transform;
                placed.localPosition = new Vector3(x, 0, 0);
                puffs.Snow(placed.position, 1f, 0.06f + 0.14f * i);

                var home = g.position + new Vector3(x - 0.8f, 0, -1.5f);
                var way = new Vector3(1.4f, 0, 0);
                var seal = FishFactoryPieces.Create(FactoryLayout.Robot, g).GetComponent<RoboSealMotion>();
                seal.Pose(home, home + way, 0.26f + 0.02f * i, true);
                puffs.Brake(seal.transform.position, way.normalized, 0.06f + 0.14f * i);
            }
            Shoot(cam, g, new Vector3(0, 0.4f, 0), 6f, 30f, 0f, Path.Combine(dir, "effekte.png"));
        }

        /// <summary>Hintergründe (ADR-39) aus den Kameras des Spiels: Labor, Halle, Tundra.</summary>
        private static void ShootBackdrops(Camera cam, Transform world, string dir)
        {
            var lab = Group(world, "Labor");
            Backdrops.Lab(lab, new Rect(-0.9f, -0.9f, 19.8f, 19.8f), 36f);
            Prims.Make(PrimitiveType.Cube, lab, new Vector3(9f, -0.26f, 9f), new Vector3(19.8f, 0.5f, 19.8f), Palette.ScreenFrame, "ScreenFrame");
            Prims.Make(PrimitiveType.Cube, lab, new Vector3(9f, 0f, 9f), new Vector3(18f, 0.02f, 18f), Palette.ScreenIce, "Screen");
            Shoot(cam, lab, new Vector3(9.6f, 0, 7.5f), 45f, 64f, 0f, Path.Combine(dir, "labor.png"));

            var hall = Group(world, "Halle");
            Backdrops.Hall(hall, 12, 7);
            Prims.Make(PrimitiveType.Cube, hall, new Vector3(-30f, -0.08f, 8.5f), new Vector3(59.9f, 0.1f, 90f), Palette.Sea, "Water");
            Shoot(cam, hall, new Vector3(6f, 0, 1.9f), 34f, 40f, 0f, Path.Combine(dir, "halle.png"));

            var tundra = Group(world, "Tundra");
            Prims.SetSurface(Prims.Make(PrimitiveType.Cylinder, tundra, new Vector3(0, -0.05f, 0), new Vector3(60, 0.1f, 60), Palette.Mg2Tundra, "Ground"), ArtStyle.Surface.Snow);
            ArcticLandscape.BuildTundra(tundra);
            RenderLook.AddOutdoor(tundra.gameObject);
            Props.KalleSled(tundra).localPosition = new Vector3(3f, 0, 0);
            Face(Prims.Penguin(tundra, "Pip", Prims.Look.Pip, 1.3f), new Vector3(0.5f, 0, -2.8f));
            Shoot(cam, tundra, new Vector3(1.2f, 0.8f, 0), 12f, 8f, 0f, Path.Combine(dir, "tundra.png"));
        }

        /// <summary>
        /// Der Hub so wie im Spiel (HubWorld.BuildScenery, Figuren an ihren Plätzen) mit Landschaft:
        /// hub.png – Spielkamera (50°, 24 m) über dem Huddle-Platz; hub_rand.png – Pip am Nordostrand der begehbaren
        /// Fläche, Blick Richtung Gleis; hub_west.png – Pip am Westrand vor Kalles Baustelle;
        /// hub_weit.png – vom Pass zurück auf Hub, Ebene und Berge; hub_pass.png – aus Augenhöhe am Bahnsteig das Gleis entlang
        /// in den Pass: Es soll über den Sattel in der Ferne verschwinden.
        /// </summary>
        private static void ShootHub(Camera cam, Transform world, string dir)
        {
            var hub = Group(world, "Hub");
            var data = GameData.Load();
            HubWorld.BuildScenery(hub, data, new System.Random(11));
            foreach (var n in HubWorld.NpcSpots)
            {
                if (n.Id == "tilda" || n.Id == "olaf") continue; // erscheinen erst später (HubWorld.Build)
                var npc = Prims.Penguin(hub, n.Id, n.Look, 1.4f).transform;
                npc.localPosition = n.Pos;
                npc.localRotation = Quaternion.Euler(0, n.Yaw, 0);
            }
            foreach (var p in HubWorld.ColonySpots)
                Face(Prims.Penguin(hub, "Colony", Prims.Look.Plain, 1.3f), p);
            var pip = Prims.Penguin(hub, "Pip", Prims.Look.Pip, 1.25f).transform;
            HubWorld.AddWeather(hub);
            LogCost(hub.Find("Landscape"));
            LogCost(hub.Find("Track"));

            pip.localPosition = HubWorld.PipStart;
            Shoot(cam, hub, new Vector3(0, 0, 4f), 24f, 50f, 0f, Path.Combine(dir, "hub.png"));
            // Rand: Pip so weit nach Nordosten, wie HubWorld.KeepOnFloe ihn lässt – die Kamera folgt ihm wie im Spiel.
            var edge = Quaternion.Euler(0, 40f, 0) * Vector3.forward * (HubWorld.FloeRadius - 1f);
            pip.localPosition = edge;
            Shoot(cam, hub, edge, 24f, 50f, 0f, Path.Combine(dir, "hub_rand.png"));
            var west = Quaternion.Euler(0, -95f, 0) * Vector3.forward * (HubWorld.FloeRadius - 1f);
            pip.localPosition = west;
            Shoot(cam, hub, west, 24f, 50f, 0f, Path.Combine(dir, "hub_west.png"));
            pip.localPosition = HubWorld.PipStart;
            // Vom Pass zurück: Die Kamera steht über der Talsohle auf der Gleislinie (Gierwinkel = Gleis + 180°).
            Shoot(cam, hub, new Vector3(0, 1f, 0), 88f, 12f, ArtStyle.Landscape.TrackYaw + 185f, Path.Combine(dir, "hub_weit.png"));
            // Das Gleis entlang: Blickpunkt 40 m weiter auf dem Gleis, Kamera knapp hinter dem Bahnsteig in Augenhöhe.
            Shoot(cam, hub, ArcticLandscape.TrackPoint(45f) + Vector3.up * 1.5f, 40f, 4f, ArtStyle.Landscape.TrackYaw, Path.Combine(dir, "hub_pass.png"));
            ShootEffects(cam, hub, dir);
        }

        /// <summary>
        /// Was jede Bildwirkung beiträgt (ADR-32): derselbe Blick auf den Huddle-Platz, erst ohne alle, dann kommt Bild für
        /// Bild eine dazu. Flacher als die Spielkamera, damit man Glanz und Schneerand sieht.
        /// </summary>
        private static void ShootEffects(Camera cam, Transform hub, string dir)
        {
            var effects = (LookEffect[])Enum.GetValues(typeof(LookEffect));
            try
            {
                foreach (var e in effects) RenderLook.SetEffect(e, false);
                Shoot(cam, hub, new Vector3(0, 0.5f, 5f), 17f, 22f, 0f, Path.Combine(dir, "wirkung_0_ohne.png"));
                for (int i = 0; i < effects.Length; i++)
                {
                    RenderLook.SetEffect(effects[i], true);
                    Shoot(cam, hub, new Vector3(0, 0.5f, 5f), 17f, 22f, 0f, Path.Combine(dir, $"wirkung_{i + 1}_{effects[i]}.png"));
                }
            }
            finally
            {
                foreach (var e in effects) RenderLook.SetEffect(e, true);
            }
        }

        /// <summary>Objekte, Teilmeshes (≈ Zeichenaufrufe) und Dreiecke eines Teils – für das Leistungsbudget (docs/04).</summary>
        private static void LogCost(Transform part)
        {
            if (part == null) return;
            int objects = 0, submeshes = 0, triangles = 0, shadows = 0;
            foreach (var mf in part.GetComponentsInChildren<MeshFilter>())
            {
                objects++;
                submeshes += mf.sharedMesh.subMeshCount;
                for (int i = 0; i < mf.sharedMesh.subMeshCount; i++) triangles += (int)mf.sharedMesh.GetIndexCount(i) / 3;
                if (mf.GetComponent<Renderer>().shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) shadows++;
            }
            Debug.Log($"Stilprobe {part.name}: {objects} Objekte, {submeshes} Teilmeshes, {triangles} Dreiecke, {shadows} mit Schatten");
        }

        /// <summary>Figuren schauen zur Kamera; die Spielkamera blickt von −Z nach +Z (CameraRig, Gierwinkel 0).</summary>
        private static void Face(GameObject go, Vector3 pos)
        {
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, 180f, 0);
        }

        private static Transform Group(Transform world, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(world, false);
            return t;
        }

        private static void Ground(Transform group) =>
            Prims.Make(PrimitiveType.Cube, group, new Vector3(0, -0.05f, 0), new Vector3(40f, 0.1f, 40f), Palette.Ice, "Ground");

        /// <summary>Zeigt nur <paramref name="show"/> und rendert es aus Abstand, Höhenwinkel und Seitenwinkel.</summary>
        private static void Shoot(Camera cam, Transform show, Vector3 target, float distance, float pitch, float yaw, string file)
        {
            foreach (Transform g in show.parent) g.gameObject.SetActive(g == show);
            var rot = Quaternion.Euler(pitch, yaw, 0);
            cam.transform.position = target - rot * Vector3.forward * distance;
            cam.transform.rotation = rot;
            RenderLook.Tick(cam); // Dunst und Laternen-Schatten wie im Spiel nach der Kameraposition
            Capture(cam, file);
        }

        /// <summary>
        /// Oberflächenfarben auf einen Blick: Titel und Knöpfe, helles Dialogfenster mit allen Sprechernamen,
        /// dunkles Fenster mit Ampeln, die Wärmeskala und die Siemens-Primärfarben. Beschriftet mit den Namen
        /// der Einträge in Palette.cs, damit man weiß, wo man dreht.
        /// </summary>
        private static void ShootUi(Camera cam, Transform world, string file)
        {
            foreach (Transform g in world) g.gameObject.SetActive(false);
            var canvas = UIKit.CreateCanvas("Oberflaeche", 0);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            var root = canvas.transform;
            UIKit.Fill(UIKit.Panel(root, Palette.Page, nameof(Palette.Page)).rectTransform);

            var title = UIKit.Panel(root, Palette.TitleBackground, nameof(Palette.TitleBackground));
            UIKit.Place(title.rectTransform, 0, 0.6f, 1, 1);
            UIKit.Place(UIKit.Label(title.transform, nameof(Palette.TitleBackground), 56, Palette.TextLight, TextAnchor.UpperLeft, FontStyle.Bold).rectTransform,
                0, 0, 1, 1, 48, 0, 48, 30);
            UIKit.Place(UIKit.Label(title.transform, nameof(Palette.TitleSub), 32, Palette.TitleSub, TextAnchor.UpperLeft).rectTransform,
                0, 0, 1, 1, 48, 0, 48, 105);
            var looks = (ButtonLook[])System.Enum.GetValues(typeof(ButtonLook));
            for (int i = 0; i < looks.Length; i++)
                UIKit.PlaceFixed((RectTransform)UIKit.Button(title.transform, looks[i].ToString(), null, looks[i], 24,
                        looks[i] == ButtonLook.Primary ? Icon.Play : looks[i] == ButtonLook.Side ? Icon.Book : Icon.None).transform,
                    new Vector2(0, 0), new Vector2(150 + i * 230, 190), new Vector2(215, 70));
            // Alle Symbole, dazu Schalter, Schieberegler und Auswahl
            var icons = (Icon[])System.Enum.GetValues(typeof(Icon));
            for (int i = 1; i < icons.Length; i++)
                UIKit.PlaceFixed((RectTransform)UIKit.Button(title.transform, "", null, ButtonLook.Tool, 36, icons[i]).transform,
                    new Vector2(0, 0), new Vector2(76 + (i - 1) * 73, 80), new Vector2(66, 66));
            bool on = true;
            int picked = 0;
            UIKit.PlaceFixed(UIKit.Switch(title.transform, () => on, v => on = v), new Vector2(0, 1), new Vector2(900, -80), new Vector2(92, 48));
            UIKit.PlaceFixed((RectTransform)UIKit.Slider(title.transform, 0.6f, 10, v => { }).transform, new Vector2(0, 1), new Vector2(1120, -80), new Vector2(260, 44));
            UIKit.PlaceFixed(UIKit.Choice(title.transform, new[] { "A", "B" }, 100, () => picked, v => picked = v), new Vector2(0, 1), new Vector2(960, -160), new Vector2(208, 56));
            var primaries = new[]
            {
                Palette.Siemens.Petrol, Palette.Siemens.LightPetrol, Palette.Siemens.BoldGreen, Palette.Siemens.SoftGreen,
                Palette.Siemens.BoldBlue, Palette.Siemens.SoftBlue, Palette.Siemens.DeepBlue, Palette.Siemens.LightSand,
            };
            for (int i = 0; i < primaries.Length; i++)
                UIKit.PlaceFixed(UIKit.Panel(title.transform, primaries[i], "Primary").rectTransform,
                    new Vector2(1, 1), new Vector2(-560 + i * 70, -80), new Vector2(62, 62));

            var dialog = UIKit.Window(root, nameof(Palette.PanelLight));
            UIKit.Place(dialog.rectTransform, 0.03f, 0.06f, 0.47f, 0.55f);
            var data = GameData.Load();
            int row = 0;
            foreach (var sp in data.Speakers.Values)
            {
                var t = UIKit.Label(dialog.transform, sp.Name, 30, sp.Color, TextAnchor.UpperLeft, FontStyle.Bold);
                UIKit.Place(t.rectTransform, 0, 0, 0.5f, 1, 30, 0, 10, 24 + (row % 4) * 52);
                if (row >= 4) UIKit.Place(t.rectTransform, 0.5f, 0, 1, 1, 10, 0, 30, 24 + (row % 4) * 52);
                row++;
            }
            UIKit.Place(UIKit.Label(dialog.transform, nameof(Palette.Text), 30, Palette.Text, TextAnchor.LowerLeft).rectTransform, 0, 0, 0.5f, 1, 30, 20, 0, 0);
            UIKit.Place(UIKit.Label(dialog.transform, nameof(Palette.TextMuted), 26, Palette.TextMuted, TextAnchor.LowerRight).rectTransform, 0.5f, 0, 1, 1, 0, 20, 30, 0);

            var panel = UIKit.Board(root, Palette.Panel, nameof(Palette.Panel));
            UIKit.Place(panel.rectTransform, 0.53f, 0.30f, 0.97f, 0.55f);
            for (int i = 0; i < 3; i++)
                UIKit.PlaceFixed(UIKit.Lamp(panel.transform, 2 - i, 80).rectTransform, new Vector2(0, 0.5f), new Vector2(70 + i * 110, 0), new Vector2(80, 80));
            var sel = UIKit.Panel(panel.transform, Palette.Selected, nameof(Palette.Selected));
            UIKit.PlaceFixed(sel.rectTransform, new Vector2(0, 0.5f), new Vector2(400, 0), new Vector2(80, 80));
            UIKit.Place(UIKit.Label(panel.transform, nameof(Palette.TextTechLight), 26, Palette.TextTechLight, TextAnchor.MiddleRight).rectTransform,
                0.5f, 0, 1, 1, 0, 0, 24, 0);

            var heat = UIKit.Panel(root, Palette.PanelLight, "Heat");
            UIKit.Place(heat.rectTransform, 0.53f, 0.06f, 0.97f, 0.26f);
            const int slices = 48;
            for (int i = 0; i < slices; i++)
            {
                double t = -30 + 45.0 * i / (slices - 1);
                var s = UIKit.Panel(heat.transform, HeatColors.For(t, -30, -8, 0), "Slice");
                UIKit.Place(s.rectTransform, (float)i / slices, 0, (float)(i + 1) / slices, 1, 0, 16, 0, 16);
            }

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Page;
            Capture(cam, file);
            Prims.Kill(canvas.gameObject);
        }

        /// <summary>Gruppenbild und alle Porträts aus dem Fotostudio, wie Titelbild und Sprechblase sie zeigen.</summary>
        private static void ShootPortraits(Camera cam, string file)
        {
            var speakers = GameData.Load().Speakers; // vor der Leinwand: das Studio benutzt eine eigene Kamera
            var canvas = UIKit.CreateCanvas("Portraets", 0);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            UIKit.Fill(UIKit.Panel(canvas.transform, Palette.TitleBackground, "Background").rectTransform);
            UIKit.PlaceFixed(UIKit.Picture(canvas.transform, Portraits.Group(1320, 1170), "Group").rectTransform,
                new Vector2(1, 0.5f), new Vector2(-480, 0), new Vector2(880, 780));
            int i = 0;
            foreach (var s in speakers)
            {
                var pos = new Vector2(150 + i % 4 * 220, -170 - i / 4 * 270);
                UIKit.PlaceFixed(UIKit.Picture(canvas.transform, Portraits.Of(s.Key, s.Value.Color), s.Key).rectTransform, new Vector2(0, 1), pos, new Vector2(180, 180));
                UIKit.PlaceFixed(UIKit.Label(canvas.transform, s.Value.Name, 24, Palette.TextLight).rectTransform, new Vector2(0, 1),
                    pos + new Vector2(0, -115), new Vector2(215, 40));
                i++;
            }
            Capture(cam, file);
            Prims.Kill(canvas.gameObject);
        }

        private static void Capture(Camera cam, string file)
        {
            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render(); // Aufwärmen: Schatten-Kaskaden und Nachbearbeitung stehen erst ab dem zweiten Bild
            cam.Render();
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = old;
            cam.targetTexture = null;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
