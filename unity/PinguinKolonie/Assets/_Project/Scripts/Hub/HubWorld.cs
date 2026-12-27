using System;
using System.Collections;
using System.Collections.Generic;
using SFE.SimCore.Thermal;
using UnityEngine;

namespace SFE.Game
{
    /// <summary>
    /// Hub-Ausschnitt „Huddle-Platz“ (Fragen C-01…C-04): Pip läuft per Klick/Tipp dorthin, wo man hinzeigt.
    /// Ein Klick auf eine Figur lässt Pip hinlaufen und startet das Gespräch. Ein gelbes „!“ zeigt,
    /// wer als Nächstes etwas will. Nach MG1 steht die vom Spieler geplante Siedlung auf der Scholle.
    /// </summary>
    public sealed class HubWorld : MonoBehaviour
    {
        private sealed class Npc
        {
            public string Id;
            public GameObject Go;
            public GameObject Marker;
            public Action OnInteract;
            public string IdleNode;
        }

        /// <summary>Begehbarer Kreis um die Hub-Mitte: Pip läuft bis 1 m davor (<see cref="KeepOnFloe"/>).</summary>
        public const float FloeRadius = 14f;
        /// <summary>Hier baut Kalle seine Siedlung – draußen neben seiner Baustelle, nicht im Labor.</summary>
        public static readonly Vector3 KallePlot = new Vector3(-8.6f, 0, 1.6f);
        /// <summary>Feldgröße von Kalles echter Siedlung in Metern (im Modell 2 m, hier passend zu den Figuren).</summary>
        /// <remarks>
        /// 0,7 m mit Bausteinen der Größe 0,91 ließ zwischen Laterne und Iglu kaum eine Handbreit – die Laternen wirkten
        /// wie ein Pulk (Spieltest 21.10.2026). Das Raster selbst (Leveldaten) bleibt; nur die Darstellung wird luftiger.
        /// </remarks>
        public const float KalleCell = 0.9f;
        /// <summary>Größe von Iglu, Laterne und Pfütze in Kalles Siedlung (unabhängig vom Feldabstand).</summary>
        public const float KallePiece = 0.9f;
        /// <summary>Kamera während Kalles Versuch: Blickpunkt (relativ zur Siedlung), Höhenwinkel, Abstand.</summary>
        public static readonly Vector3 KalleViewOffset = new Vector3(0.6f, 0.5f, 0);
        public const float KalleViewPitch = 24f, KalleViewDistance = 10f;
        private const float WalkSpeed = 4f;
        /// <summary>Ab diesem Abstand (Meter, flach) lässt sich eine Figur mit E ansprechen.</summary>
        private const float TalkRange = 1.8f;
        /// <summary>So nah kommt Pip einer Figur höchstens – kein Durchlaufen.</summary>
        private const float NpcRadius = 0.75f;
        /// <summary>So nah geht Pip nach einem Klick auf eine Figur heran.</summary>
        private const float TalkStop = 1.25f;
        private TextMesh _talkPrompt;

        private GameRoot _root;
        private GameObject _pip;
        /// <summary>Restlicher Weg zum angeklickten Ziel (<see cref="HubPath"/>); leer = Pip steht.</summary>
        private readonly List<Vector3> _path = new List<Vector3>();
        private Npc _pendingNpc;
        private readonly Dictionary<string, Npc> _npcs = new Dictionary<string, Npc>();
        private GameObject _settlement;
        private bool _active;
        private Transform _clickMarker;

        public Transform Pip => _pip.transform;

        public static HubWorld Create(GameRoot root)
        {
            var go = new GameObject("Hub_HuddlePlatz");
            var hub = go.AddComponent<HubWorld>();
            hub._root = root;
            hub.Build();
            go.SetActive(false);
            return hub;
        }

        /// <summary>Wo die Figuren im Hub stehen (Position, Blickrichtung) – Spiel und Stilprobe stellen sie gleich auf.</summary>
        public static readonly (string Id, Prims.Look Look, Vector3 Pos, float Yaw)[] NpcSpots =
        {
            ("grete", Prims.Look.Grete, new Vector3(-1.8f, 0, 5f), 160f),
            ("frieda", Prims.Look.Frieda, new Vector3(5.2f, 0, 0.8f), 230f),
            ("kalle", Prims.Look.Kalle, new Vector3(-5.2f, 0, -0.5f), 120f),
            // Neu in v0.2: Theo misst nach (Lernziel 5), Klara rechnet den Nutzen vor (Lernziel 4), Flocke fragt „warum?“
            ("theo", Prims.Look.Theo, new Vector3(8.6f, 0, 2.2f), 250f),
            ("klara", Prims.Look.Klara, new Vector3(-3.4f, 0, -4.6f), 30f),
            ("flocke", Prims.Look.Flocke, new Vector3(1.6f, 0, 6.4f), 190f),
            // Release 1: Tilda am Gleis (MG2), Olaf an der Küste (MG3) – erscheinen erst, wenn sie dran sind
            ("tilda", Prims.Look.Tilda, new Vector3(10.6f, 0, 1.2f), 250f),
            ("olaf", Prims.Look.Olaf, new Vector3(6.6f, 0, -9.8f), 330f),
        };

        /// <summary>Drei Pinguine der Kolonie, die auf dem Huddle-Platz umherwatscheln.</summary>
        public static readonly Vector3[] ColonySpots = { new Vector3(-0.6f, 0, 4.4f), new Vector3(0.1f, 0, 3.6f), new Vector3(0.8f, 0, 4.6f) };
        /// <summary>Hier steht Pip, wenn der Hub beginnt.</summary>
        public static readonly Vector3 PipStart = new Vector3(0, 0, -2f);

        private void Build()
        {
            var t = transform;
            var rnd = new System.Random(11);
            var ui = _root.Data;
            _lab = BuildScenery(t, ui, rnd);

            // Figuren
            foreach (var n in NpcSpots) AddNpc(n.Id, n.Look, n.Pos, n.Yaw);
            ShowNpc("tilda", false);
            ShowNpc("olaf", false);
            foreach (var p in ColonySpots)
            {
                var extra = Prims.Penguin(t, "Colony", Prims.Look.Plain, 1.3f);
                extra.transform.localPosition = p;
                extra.transform.localRotation = Quaternion.Euler(0, rnd.Next(0, 360), 0);
                extra.AddComponent<Wanderer>().Radius = 1.1f; // klein genug, um nicht durch Grete und Flocke zu laufen
            }

            _pip = Prims.Penguin(t, "Pip", Prims.Look.Pip, 1.25f);
            _pip.transform.localPosition = PipStart;
            AddWeather(t).KickUpUnder(_pip.transform);

            _clickMarker = Prims.Make(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.5f, 0.01f, 0.5f), Palette.Selected, "ClickMarker").transform;
            _clickMarker.gameObject.SetActive(false);

            _talkPrompt = Prims.Label(t, ui.Ui("hubTalkPrompt"), Vector3.zero, 0.03f, Palette.Text);
            _talkPrompt.fontStyle = FontStyle.Bold;
            _talkPrompt.gameObject.SetActive(false);
        }

        /// <summary>Treibender Schnee und Farbstimmung im Hub (ADR-32) – für Spiel und Stilprobe gleich.</summary>
        public static SnowParticles AddWeather(Transform hub)
        {
            RenderLook.AddOutdoor(hub.gameObject);
            return SnowParticles.Create(hub, ArtStyle.SnowDrift.HubCount, ArtStyle.SnowDrift.HubBox, ArtStyle.SnowDrift.HubWind, true);
        }

        /// <summary>
        /// Alles Feste im Hub: Boden und Landschaft, Schilder, Labor, Kalles Baustelle, Laternen, Gleis. Statisch, damit
        /// die Stilprobe genau denselben Hub aufstellt wie das Spiel (wie <see cref="KalleSpot"/>, ADR-29).
        /// Gibt das Labor zurück – seine Wände begrenzen Pips Weg.
        /// </summary>
        public static Building BuildScenery(Transform t, GameData ui, System.Random rnd)
        {
            // Eis, verschneite Ebene, Berge ringsum und der Pass in Gleisrichtung (ADR-31). Das Eis ist bis weit über
            // FloeRadius hinaus eben – die Grenze von Pips Weg ist keine sichtbare Kante mehr.
            ArcticLandscape.Build(t);
            Prims.Make(PrimitiveType.Cylinder, t, new Vector3(0, 0.005f, 4f), new Vector3(7f, 0.01f, 7f), Palette.IceShadow, "HuddlePlaza");

            // Schneehaufen und Eisbrocken
            for (int i = 0; i < 18; i++)
            {
                float a = (float)(rnd.NextDouble() * Math.PI * 2), r = 9f + (float)rnd.NextDouble() * 4f;
                float s = 0.6f + (float)rnd.NextDouble() * 1.2f;
                var at = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                if (Vector3.Distance(at, KallePlot) < 3.4f + s) continue; // Platz für Kalles Siedlung
                Props.SnowMound(t, at, new Vector3(s * 1.6f, s * 0.7f, s * 1.2f), i).transform.localRotation = Quaternion.Euler(0, i * 47f, 0);
            }

            // Schild mit Siemens-Geschäft (docs/00 Abschnitt 4, Berührungspunkt 1)
            var sign = new GameObject("Sign").transform;
            sign.SetParent(t, false);
            sign.localPosition = new Vector3(3.6f, 0, 6.5f);
            sign.localRotation = Quaternion.Euler(0, 200, 0);
            Props.SignBoard(sign, 1.75f, 2.8f, 1.1f);
            var l1 = Prims.Label(sign, ui.Ui("signPlaza"), new Vector3(0, 2.0f, -0.06f), 0.05f, Palette.Text);
            l1.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var l2 = Prims.Label(sign, ui.Ui("signBusiness"), new Vector3(0, 1.6f, -0.06f), 0.028f, Palette.SignAccent);
            l2.transform.localRotation = Quaternion.Euler(0, 180, 0);

            // Friedas Labor
            // Begehbar: Wände mit Tür zum Platz (Westen), Dach und Südwand blenden aus, sobald Pip drin ist.
            // v0.1 war ein geschlossener Block – Pip lief hinein und verschwand (Spieltest 17.10.2026).
            var lab = BuildLab(t, new Vector3(7f, 0, -1f), ui.Ui("signLab"));

            // Kalles Baustelle
            var site = new GameObject("KalleSite").transform;
            site.SetParent(t, false);
            site.localPosition = new Vector3(-7f, 0, -2f);
            for (int i = 0; i < 4; i++)
                Props.Crate(site, new Vector3(i % 2 * 0.9f, 0.35f + i / 2 * 0.7f, 0), Vector3.one * 0.7f, Palette.Crate, 4)
                    .transform.localRotation = Quaternion.Euler(0, i * 7f % 11f - 5f, 0); // von Hand gestapelt, nicht ausgerichtet
            for (int i = 0; i < 2; i++) Props.SnowCap(site, new Vector3(i * 0.9f, 1.4f, 0), 0.66f, 0.66f, 0.09f);
            Prims.Lantern(site, 1f, false).transform.localPosition = new Vector3(1.8f, 0, 0.5f);
            Prims.Lantern(site, 1f, false).transform.localPosition = new Vector3(2.3f, 0, -0.2f);

            // Laternen am Platz (Friedas neues Stromnetz)
            foreach (var p in new[] { new Vector3(-3.5f, 0, 2f), new Vector3(3.5f, 0, 2.2f), new Vector3(0, 0, 8.2f) })
                Prims.Lantern(t, 1.2f, true).transform.localPosition = p;

            // Gleis des Polar-Express: von Tildas Bahnsteig über das Eis, dann auf einem Damm durch den Pass in die Ferne –
            // zur Küste sind es tausende Kilometer (docs/02). Höhe und Länge kommen aus der Landschaft (ArcticLandscape).
            var track = new GameObject("Track").transform;
            track.SetParent(t, false);
            track.localPosition = ArtStyle.Landscape.TrackOrigin;
            track.localRotation = Quaternion.Euler(0, ArtStyle.Landscape.TrackYaw, 0);
            float start = ArtStyle.Landscape.TrackStart, end = ArcticLandscape.TrackLength;
            for (int side = -1; side <= 1; side += 2)
            {
                // Das alte Stück am Bahnsteig liegt eben auf dem Eis, danach folgen die Schienen der Höhe in kurzen Stücken.
                Props.Rail(track, new Vector3(side * 0.45f, 0.06f, 0), 2f * start, Palette.LanternPole);
                for (float s0 = start; s0 < end; s0 += ArtStyle.Landscape.TrackPiece)
                {
                    float s1 = Mathf.Min(s0 + ArtStyle.Landscape.TrackPiece, end);
                    float h0 = ArcticLandscape.TrackHeight(s0), h1 = ArcticLandscape.TrackHeight(s1);
                    var rail = Props.Rail(track, new Vector3(side * 0.45f, 0.5f * (h0 + h1) + 0.06f, 0.5f * (s0 + s1)),
                        Mathf.Sqrt((s1 - s0) * (s1 - s0) + (h1 - h0) * (h1 - h0)) + 0.02f, Palette.LanternPole);
                    rail.transform.localRotation = Quaternion.Euler(-Mathf.Atan2(h1 - h0, s1 - s0) * Mathf.Rad2Deg, 0, 0);
                }
            }
            for (float z = -4.2f; z < end; z += 0.75f)
                Props.Sleeper(track, new Vector3(0, ArcticLandscape.TrackHeight(z) + 0.005f, z), 1.3f, Palette.Wood);
            Prims.Merge(track); // zwei Objekte statt gut 300 Einzelteilen

            // Wegweiser zu Gleis und Küste (MG2, MG3)
            var future = new GameObject("FutureSign").transform;
            future.SetParent(t, false);
            future.localPosition = new Vector3(12f, 0, 3f);
            future.localRotation = Quaternion.Euler(0, 240, 0);
            Props.SignBoard(future, 1.5f, 2.4f, 0.8f);
            var fl = Prims.Label(future, ui.Ui("signFuture"), new Vector3(0, 1.5f, -0.05f), 0.026f, Palette.Text);
            fl.transform.localRotation = Quaternion.Euler(0, 180, 0);
            return lab;
        }

        /// <summary>Ein begehbares Gebäude: Grundriss für Wände und Tür, dazu was beim Betreten ausgeblendet wird.</summary>
        public sealed class Building
        {
            public Vector3 Center;
            public Vector2 Half;          // halbe Außenmaße (x, z)
            public float DoorZ, DoorHalf; // Tür in der Westwand
            public Renderer[] HideInside; // Dach, Südwand (zur Kamera hin)
            public bool Inside;
        }

        private const float WallThickness = 0.15f;
        private const float PipRadius = 0.3f;
        private Building _lab;

        private static Building BuildLab(Transform parent, Vector3 pos, string sign)
        {
            var lab = new GameObject("Lab").transform;
            lab.SetParent(parent, false);
            lab.localPosition = pos;
            var wall = Palette.LabWall;
            var b = new Building { Center = pos, Half = new Vector2(1.6f, 1.3f), DoorZ = 0f, DoorHalf = 0.55f };
            float hx = b.Half.x, hz = b.Half.y, h = 1.8f, th = WallThickness;

            Prims.Make(PrimitiveType.Cube, lab, new Vector3(0, 0.01f, 0), new Vector3(hx * 2, 0.02f, hz * 2), Palette.LabFloor, "Floor");
            Props.PanelWall(lab, new Vector3(0, h / 2, hz - th / 2), new Vector3(hx * 2, h, th), wall, "WallN");
            Props.PanelWall(lab, new Vector3(hx - th / 2, h / 2, 0), new Vector3(th, h, hz * 2), wall, "WallE");
            var south = Props.PanelWall(lab, new Vector3(0, h / 2, -hz + th / 2), new Vector3(hx * 2, h, th), wall, "WallS");
            // Westwand in zwei Stücken – dazwischen die Tür zum Huddle-Platz
            float doorLow = b.DoorZ - b.DoorHalf, doorHigh = b.DoorZ + b.DoorHalf;
            Props.PanelWall(lab, new Vector3(-hx + th / 2, h / 2, (doorHigh + hz) / 2), new Vector3(th, h, hz - doorHigh), wall, "WallW1");
            Props.PanelWall(lab, new Vector3(-hx + th / 2, h / 2, (doorLow - hz) / 2), new Vector3(th, h, doorLow + hz), wall, "WallW2");
            Prims.Make(PrimitiveType.Cube, lab, new Vector3(-hx + th / 2, h - 0.15f, b.DoorZ), new Vector3(th, 0.3f, b.DoorHalf * 2), Palette.LabTrim, "DoorFrame");
            var roof = Prims.Make(PrimitiveType.Cube, lab, new Vector3(0, h + 0.12f, 0), new Vector3(hx * 2 + 0.3f, 0.25f, hz * 2 + 0.3f), Palette.LabTrim, "Roof");

            // Fenster zur Kamera, Schnee und Abzugsrohr auf dem Dach – verschwinden mit Südwand und Dach (HideInside).
            var outside = new List<GameObject> { roof, south };
            for (int side = -1; side <= 1; side += 2)
                outside.AddRange(Props.Window(lab, new Vector3(side * 0.75f, 1.05f, -hz), 0.8f, 0.6f, Palette.LabTrim));
            outside.Add(Props.SnowCap(lab, new Vector3(0, h + 0.245f, 0), hx * 2 + 0.3f, hz * 2 + 0.3f, 0.13f));
            outside.Add(Prims.Part("labPipe", p => p
                .Rod(Vector3.zero, new Vector3(0, 0.62f, 0), 0.07f).Rod(new Vector3(0, 0.30f, 0), new Vector3(0, 0.34f, 0), 0.085f)
                .Rod(new Vector3(0, 0.66f, 0), new Vector3(0, 0.72f, 0), 0.13f, 0.02f).Rod(new Vector3(0, 0.6f, 0), new Vector3(0, 0.68f, 0), 0.03f),
                lab, new Vector3(1.1f, h + 0.2f, 0.7f), Palette.DeskBase, "Pipe", ArtStyle.Surface.Metal));

            // Einrichtung: Arbeitstisch mit Bildschirm (Wärmebild) an der Nordwand
            Prims.Part("labDesk", p => Props.Planks(p, new Vector3(0, 0.4f, 0), new Vector3(1.6f, 0.06f, 0.6f), 3, 0.004f), lab, new Vector3(0.3f, 0, hz - 0.5f),
                Palette.Desk, "Desk", ArtStyle.Surface.Wood);
            Prims.Part("labDeskBase", p =>
            {
                p.Box(new Vector3(0.45f, 0.19f, 0), new Vector3(0.5f, 0.36f, 0.5f));                       // Schubladen
                for (int i = 0; i < 3; i++)
                {
                    p.Box(new Vector3(0.45f, 0.07f + i * 0.115f, -0.252f), new Vector3(0.46f, 0.10f, 0.02f));
                    p.Rod(new Vector3(0.38f, 0.07f + i * 0.115f, -0.272f), new Vector3(0.52f, 0.07f + i * 0.115f, -0.272f), 0.008f);
                }
                for (int side = -1; side <= 1; side += 2) p.Box(new Vector3(-0.72f, 0.185f, side * 0.24f), new Vector3(0.05f, 0.37f, 0.05f));
                p.Box(new Vector3(0, 0.55f, 0.26f), new Vector3(1.08f, 0.04f, 0.10f));                     // Fuß und Rahmen des Bildschirms
                p.Box(new Vector3(0, 0.85f, 0.315f), new Vector3(1.08f, 0.68f, 0.03f));
            }, lab, new Vector3(0.3f, 0, hz - 0.5f), Palette.DeskBase, "DeskBase", ArtStyle.Surface.Painted);
            Prims.Make(PrimitiveType.Cube, lab, new Vector3(0.3f, 0.85f, hz - th - 0.05f), new Vector3(1.0f, 0.6f, 0.04f), Palette.Screen, "Screen");
            Prims.Make(PrimitiveType.Cube, lab, new Vector3(0.05f, 0.9f, hz - th - 0.08f), new Vector3(0.25f, 0.2f, 0.02f), HeatColors.Comfy, "HeatSpot");
            Prims.Make(PrimitiveType.Cube, lab, new Vector3(0.55f, 0.78f, hz - th - 0.08f), new Vector3(0.3f, 0.2f, 0.02f), HeatColors.Cold, "ColdSpot");

            var label = Prims.Label(lab, sign, new Vector3(0, h + 0.7f, 0), 0.04f, Palette.Text);
            outside.Add(label.gameObject);
            b.HideInside = outside.ConvertAll(o => o.GetComponent<Renderer>()).ToArray();
            return b;
        }

        /// <summary>
        /// Wände sind fest, die Tür ist offen. Ein Punkt ist gesperrt, wenn er im Wandband liegt (Wanddicke plus
        /// Pips Radius) und nicht in der Türöffnung. Achsenweise geprüft, damit Pip an Wänden entlanggleitet.
        /// </summary>
        private bool Blocked(Vector3 p) => InWall(_lab, p, PipRadius);

        /// <summary>Liegt der Punkt näher als <paramref name="room"/> an einer Wand? 0 = steckt er in ihr (Sicht).</summary>
        public static bool InWall(Building b, Vector3 p, float room)
        {
            if (b == null) return false;
            float lx = p.x - b.Center.x, lz = p.z - b.Center.z;
            float ox = b.Half.x + room, oz = b.Half.y + room;
            float ix = b.Half.x - WallThickness - room, iz = b.Half.y - WallThickness - room;
            bool inOuter = Mathf.Abs(lx) < ox && Mathf.Abs(lz) < oz;
            bool inInner = Mathf.Abs(lx) < ix && Mathf.Abs(lz) < iz;
            if (!inOuter || inInner) return false;
            bool inDoor = lx < -ix && Mathf.Abs(lz - b.DoorZ) < b.DoorHalf - room;
            return !inDoor;
        }

        /// <summary>Schritt von <paramref name="from"/> nach <paramref name="to"/>, an Wänden entlang statt hindurch.</summary>
        private Vector3 MoveWithWalls(Vector3 from, Vector3 to)
        {
            if (!Blocked(to)) return to;
            var xOnly = new Vector3(to.x, from.y, from.z);
            if (!Blocked(xOnly)) return xOnly;
            var zOnly = new Vector3(from.x, from.y, to.z);
            if (!Blocked(zOnly)) return zOnly;
            return from;
        }

        private void UpdateBuildings()
        {
            var b = _lab;
            if (b == null) return;
            float lx = Pip.position.x - b.Center.x, lz = Pip.position.z - b.Center.z;
            bool inside = Mathf.Abs(lx) < b.Half.x && Mathf.Abs(lz) < b.Half.y;
            if (inside == b.Inside) return;
            b.Inside = inside;
            foreach (var r in b.HideInside) r.enabled = !inside;
        }

        private void AddNpc(string id, Prims.Look look, Vector3 pos, float yaw)
        {
            var go = Prims.Penguin(transform, id, look, 1.4f);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            var marker = Prims.Label(go.transform, "!", new Vector3(0, 1.35f, 0), 0.06f, Palette.Marker);
            marker.fontStyle = FontStyle.Bold;
            marker.gameObject.AddComponent<Bobber>().Amplitude = 0.08f;
            marker.gameObject.SetActive(false);
            if (_root.Data.Speakers.TryGetValue(id, out var sp))
            {
                var name = Prims.Label(go.transform, sp.Name, new Vector3(0, 1.05f, 0), 0.022f, sp.Color);
                name.fontStyle = FontStyle.Bold;
            }
            _npcs[id] = new Npc { Id = id, Go = go, Marker = marker.gameObject };
        }

        public void Enter()
        {
            gameObject.SetActive(true);
            _active = true;
            _path.Clear();
            _root.Rig.Follow(_pip.transform, 50f, 24f);
        }

        public void Exit()
        {
            _active = false;
            gameObject.SetActive(false);
        }

        /// <summary>Wartet, bis Pip mit der Figur spricht (Klick auf die Figur). Andere Figuren plaudern.</summary>
        public IEnumerator WaitForTalk(string npcId)
        {
            bool talked = false;
            foreach (var n in _npcs.Values) { n.Marker.SetActive(n.Id == npcId); n.OnInteract = null; }
            _npcs[npcId].OnInteract = () => talked = true;
            while (!talked) yield return null;
            _npcs[npcId].Marker.SetActive(false);
            _npcs[npcId].OnInteract = null;
        }

        public void SetIdleNode(string npcId, string node) => _npcs[npcId].IdleNode = node;

        /// <summary>Figur ein- oder ausblenden (Tilda und Olaf kommen erst dazu, wenn ihr Minigame dran ist).</summary>
        public void ShowNpc(string npcId, bool visible) => _npcs[npcId].Go.SetActive(visible);

        private void Update()
        {
            if (!_active) return;
            bool free = !_root.Hud.Blocking;
            var move = free ? InputHelper.MoveInput : Vector2.zero;
            if (move.sqrMagnitude > 0.0001f) WalkByKeys(move);
            else
            {
                HandleClick(free);
                WalkToTarget();
            }
            UpdateTalkPrompt(free);
            UpdateBuildings();
        }

        /// <summary>
        /// WASD/Pfeiltasten, bezogen auf die Kamera: „W“ läuft immer bildeinwärts, egal wie die Kamera steht.
        /// Tastatur schlägt ein angeklicktes Ziel – wer lenkt, will nicht zum alten Klickpunkt zurück.
        /// </summary>
        private void WalkByKeys(Vector2 move)
        {
            var cam = _root.Rig.Cam.transform;
            var fwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
            var right = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
            var dir = right * move.x + fwd * move.y;
            var next = MoveWithWalls(Pip.position, KeepOnFloe(KeepClearOfNpcs(Pip.position + dir * (WalkSpeed * Time.deltaTime))));
            Pip.position = next;
            Pip.rotation = Quaternion.Slerp(Pip.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), 10f * Time.deltaTime);
            _path.Clear();
            _pendingNpc = null;
            _clickMarker.gameObject.SetActive(false);
        }

        /// <summary>Pip läuft nicht durch Figuren hindurch, sondern wird an ihrem Rand entlanggeschoben.</summary>
        private Vector3 KeepClearOfNpcs(Vector3 p)
        {
            foreach (var n in _npcs.Values)
            {
                if (!n.Go.activeSelf) continue; // ausgeblendete Figuren (Tilda, Olaf vor ihrem Auftritt)
                var c = n.Go.transform.position;
                var d = new Vector3(p.x - c.x, 0, p.z - c.z);
                if (d.magnitude < NpcRadius && d.sqrMagnitude > 1e-6f) p = new Vector3(c.x, p.y, c.z) + d.normalized * NpcRadius;
            }
            return p;
        }

        private static Vector3 KeepOnFloe(Vector3 p)
        {
            var flat = new Vector2(p.x, p.z);
            if (flat.magnitude > FloeRadius - 1f) flat = flat.normalized * (FloeRadius - 1f);
            return new Vector3(flat.x, p.y, flat.y);
        }

        /// <summary>Steht Pip nah genug bei einer Figur, zeigt sie „E: ansprechen“ – und E/Leertaste/Enter spricht sie an.</summary>
        private void UpdateTalkPrompt(bool free)
        {
            Npc nearest = null;
            float best = TalkRange;
            if (free)
            {
                foreach (var n in _npcs.Values)
                {
                    if (!n.Go.activeSelf) continue;
                    var c = n.Go.transform.position;
                    float d = Vector2.Distance(new Vector2(c.x, c.z), new Vector2(Pip.position.x, Pip.position.z));
                    if (d < best && InSight(Pip.position, c)) { best = d; nearest = n; }
                }
            }
            _talkPrompt.gameObject.SetActive(nearest != null);
            if (nearest == null) return;
            _talkPrompt.transform.position = nearest.Go.transform.position + Vector3.up * 2.35f;
            if (InputHelper.ConfirmPressed && !_root.Hud.JustClosed)
            {
                _pendingNpc = null;
                _path.Clear();
                _clickMarker.gameObject.SetActive(false);
                Talk(nearest);
            }
        }

        private void Talk(Npc npc)
        {
            var look = Pip.position - npc.Go.transform.position;
            look.y = 0;
            if (look.sqrMagnitude > 0.01f) npc.Go.GetComponent<PenguinMotion>().TurnTo(Quaternion.LookRotation(look.normalized, Vector3.up));
            if (npc.OnInteract != null) npc.OnInteract();
            else if (npc.IdleNode != null) StartCoroutine(_root.Hud.Say(npc.IdleNode));
            else _root.Hud.Toast(_root.Data.Ui("hubNoTask", _root.Data.Speakers[npc.Id].Name), 2.5f);
        }

        private void HandleClick(bool free)
        {
            if (free && InputHelper.PointerDown && !InputHelper.PointerOverUI &&
                InputHelper.PointerOnGround(_root.Rig.Cam, out var p))
            {
                _pendingNpc = null;
                foreach (var n in _npcs.Values)
                {
                    if (!n.Go.activeSelf) continue;
                    var flat = n.Go.transform.position;
                    if (Vector2.Distance(new Vector2(flat.x, flat.z), new Vector2(p.x, p.z)) < 1.2f) _pendingNpc = n;
                }
                var npc = _pendingNpc;
                var npcPos = npc != null ? npc.Go.transform.position : Vector3.zero;
                _path.Clear();
                _path.AddRange(npc != null
                    ? HubPath.Find(Pip.position, npcPos, FloeRadius - 1f, TalkStop, Closed, at => InSight(at, npcPos), out bool reached)
                    : HubPath.Find(Pip.position, KeepOnFloe(p), FloeRadius - 1f, 0f, Closed, null, out reached));
                if (!reached) _pendingNpc = null; // nur hingehen, so weit es geht – kein Gespräch aus der Ferne
                bool marked = npc == null && _path.Count > 0;
                if (marked) _clickMarker.position = _path[_path.Count - 1] + Vector3.up * 0.01f;
                _clickMarker.gameObject.SetActive(marked);
            }
        }

        /// <summary>Gesperrt für die Wegsuche: Wände und Figuren.</summary>
        private bool Closed(Vector3 p)
        {
            if (InWall(_lab, p, PipRadius + 0.03f)) return true; // etwas Luft, damit Pip nicht an der Wand schrammt
            foreach (var n in _npcs.Values)
            {
                if (!n.Go.activeSelf) continue;
                var c = n.Go.transform.position;
                float dx = p.x - c.x, dz = p.z - c.z;
                if (dx * dx + dz * dz < NpcRadius * NpcRadius) return true;
            }
            return false;
        }

        /// <summary>Keine Wand dazwischen – sonst spräche Pip durch sie hindurch.</summary>
        private bool InSight(Vector3 from, Vector3 to) => HubPath.Clear(from, to, p => InWall(_lab, p, 0f));

        private void WalkToTarget()
        {
            var pos = Pip.position;
            var to = Vector3.zero;
            while (_path.Count > 0)
            {
                to = _path[0] - pos;
                to.y = 0;
                // Zwischenpunkte genau anlaufen: Wer die Ecke abkürzt, bleibt an der Wand hängen.
                if (to.magnitude > (_path.Count > 1 ? 0.002f : 0.05f)) break;
                _path.RemoveAt(0);
            }
            if (_path.Count > 0)
            {
                var step = to.normalized * Mathf.Min(WalkSpeed * Time.deltaTime, to.magnitude);
                var next = MoveWithWalls(pos, pos + step);
                // Sollte doch etwas im Weg sein, bleibt Pip stehen – ohne Gespräch aus der Ferne.
                if ((next - pos).sqrMagnitude < 1e-8f) { _path.Clear(); _pendingNpc = null; }
                Pip.position = next;
                Pip.rotation = Quaternion.Slerp(Pip.rotation, Quaternion.LookRotation(to.normalized, Vector3.up), 10f * Time.deltaTime);
            }
            else
            {
                _clickMarker.gameObject.SetActive(false);
                if (_pendingNpc != null)
                {
                    var npc = _pendingNpc;
                    _pendingNpc = null;
                    Talk(npc);
                }
            }
        }

        /// <summary>
        /// Kalles Versuch – in echt, draußen auf der Scholle: kein Raster, kein ZWILLI, Kamera auf Augenhöhe.
        /// Erst danach geht es ins Labor, wo dieselbe Siedlung nur noch auf ZWILLIS Bildschirm erscheint (Schritt 4).
        /// Was schmilzt, bestimmt dasselbe Modell wie im Labor – die „Wirklichkeit“ des Spiels.
        /// Am Ende ein Foto für den Vergleich in Schritt 4 (<see cref="GameState.KallePhoto"/>).
        /// </summary>
        public IEnumerator PlayKalleAttempt(SettlementLevel level, SettlementMaterialSet mats, GameState state)
        {
            _active = false;
            _pendingNpc = null;
            _talkPrompt.gameObject.SetActive(false);
            _clickMarker.gameObject.SetActive(false);

            var grid = SettlementGrid.FromRows(level.KalleTiles);
            KalleBounds(grid, out int minX, out int maxX, out int minY, out int maxY);
            var site = new GameObject("KalleSettlement").transform;
            site.SetParent(transform, false);
            site.localPosition = KallePlot;

            var kalle = _npcs["kalle"].Go.transform;
            kalle.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(site.position - kalle.position, Vector3.up).normalized, Vector3.up);
            _root.Rig.LookAt(site.position + KalleViewOffset, KalleViewPitch, KalleViewDistance, 0f);
            yield return _root.Hud.Say("kalle_intro");

            // Kalle baut – Stück für Stück, ohne zu rechnen
            var built = new Dictionary<int, GameObject>();
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    var go = KallePieceFor(site, grid[x, y]);
                    if (go == null) continue;
                    go.transform.localPosition = KalleSpot(grid, x, y);
                    built[y * grid.Width + x] = go;
                    Puffs.In(transform).Snow(go.transform.position, KallePiece);
                    Sfx.Play(Sfx.Sound.Plop, 0.5f);
                    yield return new WaitForSeconds(0.12f);
                }
            }
            yield return new WaitForSeconds(1.4f);

            var sim = new SettlementSimulation(grid, level, mats);
            sim.RunToEnd();
            int firstPuddle = -1;
            foreach (var pass in sim.MeltPasses)
            {
                state.Puddles += pass.Length;
                float steam = 0f;
                for (float t = 0; t < 1.4f; t += Time.deltaTime)
                {
                    float k = 1f - t / 1.4f;
                    if (t >= steam)
                    {
                        steam += ArtStyle.Puff.SteamEvery;
                        foreach (int i in pass) Puffs.In(transform).Steam(built[i].transform.position, KallePiece);
                    }
                    foreach (int i in pass)
                        built[i].transform.localScale = new Vector3(1f + 0.25f * (1 - k), Mathf.Max(0.05f, k), 1f + 0.25f * (1 - k)) * KallePiece;
                    yield return null;
                }
                if (pass.Length > 0) Sfx.Play(Sfx.Sound.Splash);
                foreach (int i in pass)
                {
                    var puddle = Prims.Puddle(site, KallePiece);
                    puddle.transform.localPosition = built[i].transform.localPosition;
                    Destroy(built[i]);
                    built[i] = puddle;
                    if (firstPuddle < 0) firstPuddle = i;
                }
                yield return new WaitForSeconds(0.4f);
            }

            // Flocke kommt angewatschelt und planscht in der ersten Pfütze (sie fragt gleich „warum?“)
            if (firstPuddle >= 0)
            {
                var flocke = _npcs["flocke"].Go.transform;
                flocke.position = built[firstPuddle].transform.position + new Vector3(-0.25f, 0, -0.9f);
                flocke.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            }
            yield return new WaitForSeconds(0.8f);
            state.KallePhoto = Photo();
            yield return _root.Hud.Say("kalle_after");

            _root.Rig.Follow(_pip.transform, 50f, 24f);
            _path.Clear();
            _active = true;
        }

        /// <summary>Bebauter Ausschnitt von Kalles Raster (die Stilprobe stellt ihn genauso auf wie das Spiel).</summary>
        public static void KalleBounds(SettlementGrid grid, out int minX, out int maxX, out int minY, out int maxY)
        {
            minX = grid.Width; maxX = -1; minY = grid.Height; maxY = -1;
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                    if (grid[x, y] != Cell.Ice)
                    { minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y); }
        }

        /// <summary>Platz eines Feldes in Kalles Siedlung, relativ zu ihrer Mitte.</summary>
        public static Vector3 KalleSpot(SettlementGrid grid, int x, int y)
        {
            KalleBounds(grid, out int minX, out int maxX, out int minY, out int maxY);
            return new Vector3((x - (minX + maxX) / 2f) * KalleCell, 0, -(y - (minY + maxY) / 2f) * KalleCell);
        }

        /// <summary>Was Kalle auf ein Feld baut (Iglu oder Laterne mit Licht); sonst null.</summary>
        public static GameObject KallePieceFor(Transform site, char cell)
        {
            if (cell == Cell.Igloo) return Prims.Igloo(site, KallePiece);
            if (cell == Cell.Lantern) return Prims.Lantern(site, KallePiece, true);
            return null;
        }

        /// <summary>Foto der aktuellen Ansicht ohne Oberfläche (das HUD liegt als Overlay darüber und kommt nicht mit).</summary>
        private Texture2D Photo()
        {
            const int w = 640, h = 400;
            var cam = _root.Rig.Cam;
            var rt = RenderTexture.GetTemporary(w, h, 24);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prevTarget;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false) { filterMode = FilterMode.Bilinear };
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prevActive;
            RenderTexture.ReleaseTemporary(rt);
            return tex;
        }

        /// <summary>
        /// Stellt die geplante Siedlung (beste Runde) im Kleinformat auf die Scholle (Frage C-04).
        /// Mit <paramref name="result"/> leuchten die Türen der gemütlichen Iglus, frierende sind bläulich –
        /// die Belohnung zeigt also, wie gut die Siedlung war, nicht nur, dass es sie gibt.
        /// </summary>
        public void ShowSettlement(string[] rows, SettlementResult result = null, string[] finalRows = null)
        {
            if (_settlement != null) Destroy(_settlement);
            if (rows == null) return;
            _settlement = new GameObject("Settlement");
            _settlement.transform.SetParent(transform, false);
            const float cell = 0.42f;
            int h = rows.Length, w = rows[0].Length;
            // Nur den bebauten Ausschnitt zeigen, mittig südlich vom Huddle-Platz
            int minX = w, maxX = -1, minY = h, maxY = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (rows[y][x] != Cell.Ice && rows[y][x] != Cell.Water)
                    { minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y); }
            if (maxX < 0) return;
            var center = new Vector3(0, 0, -7f);
            var origin = center - new Vector3((minX + maxX) / 2f * cell, 0, -(minY + maxY) / 2f * cell);
            Prims.Make(PrimitiveType.Cylinder, _settlement.transform, center + new Vector3(0, 0.004f, 0),
                new Vector3((maxX - minX + 3) * cell * 1.2f, 0.01f, (maxY - minY + 3) * cell * 1.2f), Palette.IceShadow, "Plot");
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    GameObject go = null;
                    switch (rows[y][x])
                    {
                        case Cell.Igloo:
                            go = Prims.Igloo(_settlement.transform, cell * 1.6f);
                            var states = result?.IglooStates;
                            int idx = y * w + x;
                            // IglooStates gilt nur für Felder, die im End-Raster noch Iglu sind; geschmolzene
                            // stehen dort als Wasser und tragen den Standardwert – sie bleiben hier normal weiß.
                            if (states != null && finalRows != null && idx < states.Length && finalRows[y][x] == Cell.Igloo)
                            {
                                if (states[idx] == IglooState.Comfortable)
                                    Prims.SetColor(go.transform.Find("Door").gameObject, Palette.LanternGlow);
                                else if (states[idx] == IglooState.Cold)
                                    Prims.SetColor(go.transform.Find("Dome").gameObject, Palette.IglooCold);
                            }
                            break;
                        case Cell.Lantern: go = Prims.Lantern(_settlement.transform, cell * 1.6f, false); break;
                        case Cell.Wall: go = Prims.SnowWall(_settlement.transform, cell * 1.4f); break;
                    }
                    if (go != null) go.transform.localPosition = origin + new Vector3(x * cell, 0, -y * cell);
                }
            }
        }
    }
}
