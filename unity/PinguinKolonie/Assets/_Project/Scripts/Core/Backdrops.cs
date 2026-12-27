using UnityEngine;

namespace SFE.Game
{
    /// <summary>
    /// Räume um die Spielbretter (ADR-39): Bisher schwebten ZWILLIS Bildschirme vor leerem Himmel. Jetzt liegen sie im Boden des
    /// Labors, und Kalles Fischfabrik steht als Halle am Kai. Der Raum bleibt ruhig – matte, helle Flächen, keine Kontraste
    /// neben dem Brett, nichts Hohes davor: Die Kamera schaut von Süden schräg herab, Möbel stehen darum hinten und seitlich.
    /// Alles steht fest und wird je Material zu einem Objekt zusammengefasst (<see cref="Prims.Merge"/>).
    /// </summary>
    public static class Backdrops
    {
        private const ArtStyle.Surface Painted = ArtStyle.Surface.Painted, Metal = ArtStyle.Surface.Metal, Wood = ArtStyle.Surface.Wood;

        /// <summary>Oberkante des Laborbodens: knapp unter den Bildschirmen (−0,01) und dem Wasser der Fischfabrik (−0,03).</summary>
        private const float FloorTop = -0.045f;

        // ---------- Labor ----------

        /// <summary>
        /// Labor um einen Bildschirm im Boden. <paramref name="screen"/> ist die freie Fläche (x, z) in den Maßen von
        /// <paramref name="parent"/>, <paramref name="sight"/> so viel Boden darum, dass man seinen Rand nie sieht.
        /// </summary>
        public static Transform Lab(Transform parent, Rect screen, float sight)
        {
            var root = new GameObject("Lab").transform;
            root.SetParent(parent, false);
            float wallZ = screen.yMax + 2.6f, x0 = screen.xMin - sight, x1 = screen.xMax + sight, mid = screen.center.x;
            Slabs(root, new Rect(x0, screen.yMin - sight, x1 - x0, wallZ - screen.yMin + sight), 3f, FloorTop, Palette.LabTile, Palette.LabJoint);
            Curb(root, screen);

            // Rückwand mit Fensterband
            const float height = 3.4f, bay = 4f;
            Props.PanelWall(root, new Vector3(mid, height / 2f + FloorTop, wallZ + 0.15f), new Vector3(x1 - x0, height, 0.3f), Palette.LabWall, "WallN", 1f);
            Prims.Part(System.FormattableString.Invariant($"labTrim{x1 - x0:0.0}"), p => p
                .Box(new Vector3(0, height, 0), new Vector3(x1 - x0, 0.16f, 0.4f)).Box(new Vector3(0, 0.12f, -0.17f), new Vector3(x1 - x0, 0.24f, 0.05f)),
                root, new Vector3(mid, FloorTop, wallZ + 0.15f), Palette.LabTrim, "Trim", Painted);
            // Dach dahinter: Aus der steilen Kamera sieht man über die Wand hinweg
            Prims.Part(System.FormattableString.Invariant($"labRoof{x1 - x0:0.0}"), p => p.Box(Vector3.zero, new Vector3(x1 - x0, 0.1f, 30f), Quaternion.identity, 0f), root,
                new Vector3(mid, height + FloorTop - 0.05f, wallZ + 15.2f), Palette.LabJoint, "Roof", Painted);
            int bays = Mathf.FloorToInt((x1 - x0) / 2f / bay);
            for (int i = -bays; i <= bays; i++)
            {
                float x = mid + i * bay;
                if (i % 2 != 0) { Props.Window(root, new Vector3(x, 2.05f, wallZ), 2.6f, 1.5f, Palette.LabTrim); continue; }
                Prims.Part("labPillar", p => p.Box(new Vector3(0, height / 2f, 0), new Vector3(0.45f, height, 0.3f)), root, new Vector3(x, FloorTop, wallZ - 0.02f), Palette.LabWall, "Pillar", Painted);
            }
            // Vor der Wand abwechselnd Arbeitsplätze, Rechnerschränke und Regale
            for (int i = -bays; i <= bays; i++)
            {
                var at = new Vector3(mid + i * bay, FloorTop, wallZ - 0.75f);
                switch (((i % 3) + 3) % 3)
                {
                    case 0: Workplace(root, at, 0f); break;
                    case 1: Computers(root, at + new Vector3(0, 0, 0.2f)); break;
                    default: Shelf(root, at + new Vector3(0, 0, 0.25f)); break;
                }
            }
            // Arbeitsplätze links vom Bildschirm, weit genug weg vom Team
            for (int i = 0; i < 4; i++)
                Workplace(root, new Vector3(screen.xMin - 6.5f - 3.2f * (i / 2), FloorTop, screen.yMax - 3f - 5f * (i % 2)), -90f);
            Prims.Merge(root);
            return root;
        }

        /// <summary>Boden aus großen Platten mit Fugen; Oberkante auf <paramref name="top"/>.</summary>
        private static void Slabs(Transform root, Rect area, float size, float top, Color tile, Color joint)
        {
            int nx = Mathf.Max(1, Mathf.RoundToInt(area.width / size)), nz = Mathf.Max(1, Mathf.RoundToInt(area.height / size));
            float w = area.width / nx, d = area.height / nz;
            var at = new Vector3(area.center.x, top, area.center.y);
            Prims.Part(System.FormattableString.Invariant($"joints{area.width}_{area.height}"), p =>
                p.Box(new Vector3(0, -0.06f, 0), new Vector3(area.width, 0.10f, area.height), Quaternion.identity, 0f), root, at, joint, "Joints", Painted);
            Prims.Part(System.FormattableString.Invariant($"slabs{area.width}_{area.height}_{nx}_{nz}"), p =>
            {
                for (int i = 0; i < nx; i++)
                    for (int k = 0; k < nz; k++)
                        p.Box(new Vector3((i + 0.5f - nx / 2f) * w, -0.05f, (k + 0.5f - nz / 2f) * d), new Vector3(w - 0.035f, 0.10f, d - 0.035f), Quaternion.identity, 0f);
            }, root, at, tile, "Slabs", Painted);
        }

        /// <summary>Einfassung aus Metall um den Bildschirm: Er ist in den Boden eingelassen.</summary>
        private static void Curb(Transform root, Rect r)
        {
            const float w = 0.16f, h = 0.09f;
            Prims.Part(System.FormattableString.Invariant($"curb{r.width}_{r.height}"), p =>
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    p.Box(new Vector3(0, 0, side * (r.height + w) / 2f), new Vector3(r.width + 2f * w, h, w), Quaternion.identity, 0.02f);
                    p.Box(new Vector3(side * (r.width + w) / 2f, 0, 0), new Vector3(w, h, r.height), Quaternion.identity, 0.02f);
                }
            }, root, new Vector3(r.center.x, FloorTop + h / 2f, r.center.y), Palette.LabCurb, "Curb", Metal);
        }

        /// <summary>Schreibtisch mit zwei Bildschirmen und Hocker; man sitzt auf der −z-Seite.</summary>
        private static void Workplace(Transform parent, Vector3 at, float yaw)
        {
            var r = Spot(parent, "Workplace", at, yaw);
            Prims.Part("labDesk", p =>
            {
                p.Box(new Vector3(0, 0.62f, 0), new Vector3(2.2f, 0.06f, 0.85f));
                p.Box(new Vector3(0.78f, 0.42f, 0.02f), new Vector3(0.5f, 0.36f, 0.7f));
            }, r, Vector3.zero, Palette.LabDesk, "Desk", Wood);
            Prims.Part("labDeskMetal", p =>
            {
                for (int c = 0; c < 4; c++) p.Rod(new Vector3(c % 2 == 0 ? -1.02f : 1.02f, 0, c < 2 ? -0.35f : 0.35f), new Vector3(c % 2 == 0 ? -1.02f : 1.02f, 0.6f, c < 2 ? -0.35f : 0.35f), 0.028f);
                for (int i = 0; i < 2; i++)
                {
                    p.Rod(new Vector3(-0.55f + i * 0.8f, 0.64f, 0.2f), new Vector3(-0.55f + i * 0.8f, 0.9f, 0.2f), 0.025f);
                    p.Box(new Vector3(-0.55f + i * 0.8f, 1.02f, 0.18f), new Vector3(0.74f, 0.46f, 0.05f));
                }
                p.Rod(new Vector3(-0.15f, 0, -0.75f), new Vector3(-0.15f, 0.38f, -0.75f), 0.03f);
                p.Rod(new Vector3(-0.15f, 0, -0.75f), new Vector3(-0.15f, 0.025f, -0.75f), 0.2f);
            }, r, Vector3.zero, Palette.DeskBase, "DeskMetal", Metal);
            Prims.Part("labMonitors", p =>
            {
                for (int i = 0; i < 2; i++) p.Box(new Vector3(-0.55f + i * 0.8f, 1.02f, 0.152f), new Vector3(0.68f, 0.40f, 0.012f), Quaternion.identity, 0.002f);
            }, r, Vector3.zero, Palette.WindowGlass, "Monitors", ArtStyle.Surface.Glossy);
            Prims.Part("labSeat", p => p.Rod(new Vector3(-0.15f, 0.38f, -0.75f), new Vector3(-0.15f, 0.45f, -0.75f), 0.22f), r, Vector3.zero, Palette.LabTrim, "Seat", ArtStyle.Surface.Fabric);
        }

        /// <summary>Zwei Rechnerschränke mit Lüftungsgittern.</summary>
        private static void Computers(Transform parent, Vector3 at)
        {
            var r = Spot(parent, "Computers", at, 0f);
            Prims.Part("labRack", p =>
            {
                for (int i = 0; i < 3; i++) p.Box(new Vector3((i - 1) * 0.72f, 0.9f, 0), new Vector3(0.68f, 1.8f, 0.7f), Quaternion.identity, 0.02f);
            }, r, Vector3.zero, Palette.LabCabinet, "Rack", Painted);
            Prims.Part("labRackFront", p =>
            {
                for (int i = 0; i < 3; i++)
                    for (int k = 0; k < 9; k++) p.Box(new Vector3((i - 1) * 0.72f, 0.28f + k * 0.17f, -0.352f), new Vector3(0.54f, 0.08f, 0.012f), Quaternion.identity, 0.002f);
            }, r, Vector3.zero, Palette.DeskBase, "RackFront", Metal);
        }

        /// <summary>Offenes Regal mit Kisten und Ordnern.</summary>
        private static void Shelf(Transform parent, Vector3 at)
        {
            var r = Spot(parent, "Shelf", at, 0f);
            Prims.Part("labShelf", p =>
            {
                for (int i = 0; i < 4; i++) p.Box(new Vector3(0, 0.12f + i * 0.5f, 0), new Vector3(2.1f, 0.04f, 0.5f));
                for (int side = -1; side <= 1; side += 2) p.Box(new Vector3(side * 1.05f, 0.85f, 0), new Vector3(0.05f, 1.7f, 0.5f));
            }, r, Vector3.zero, Palette.LabDesk, "ShelfBoards", Wood);
            Prims.Part("labShelfStuff", p =>
            {
                for (int i = 0; i < 9; i++) p.Box(new Vector3(-0.85f + i * 0.09f, 0.80f, -0.03f), new Vector3(0.07f, 0.32f, 0.3f));
                p.Box(new Vector3(0.45f, 0.79f, 0), new Vector3(0.6f, 0.28f, 0.36f));
                for (int i = 0; i < 2; i++) p.Box(new Vector3(-0.5f + i * 0.95f, 0.30f, 0), new Vector3(0.7f, 0.32f, 0.38f));
                for (int i = 0; i < 6; i++) p.Box(new Vector3(0.35f + i * 0.09f, 1.30f, -0.03f), new Vector3(0.07f, 0.32f, 0.3f));
            }, r, Vector3.zero, Palette.LabBinder, "ShelfStuff", Painted);
        }

        private static Transform Spot(Transform parent, string name, Vector3 at, float yaw)
        {
            var r = new GameObject(name).transform;
            r.SetParent(parent, false);
            r.localPosition = at;
            r.localRotation = Quaternion.Euler(0, yaw, 0);
            return r;
        }

        // ---------- Fischfabrik ----------

        /// <summary>
        /// Halle der Fischfabrik am Kai: Plattenboden mit Fahrspuren, hohe Rückwand mit Fenstern und Lampen, Tor für den Zug, im
        /// Westen das Hafenbecken mit Eisschollen, ringsum verschneiter Hof. <paramref name="w"/> × <paramref name="h"/> Felder.
        /// Vorn und oben offen wie ein Puppenhaus, damit die Kamera hineinsieht.
        /// </summary>
        public static Transform Hall(Transform parent, int w, int h)
        {
            var root = new GameObject("HallBuilding").transform;
            root.SetParent(parent, false);
            const float height = 4.2f;
            float right = w + 1.55f;           // hinter dem Gleis (Mitte w + 0,8)
            float gate = w + 0.18f;            // ab hier Tor
            float left = -0.35f, back = h + 0.15f;

            Slabs(root, new Rect(0, -2.4f, w, h + 2.4f), 1f, 0f, Palette.Mg3HallFloor, Palette.Mg3HallFloorAlt);
            // Fahrspur der Robo-Robben: zwei Linien längs durch die Halle
            Prims.Part($"lanes{w}", p =>
            {
                foreach (float z in new[] { -0.12f, h + 0.02f - 0.10f }) p.Box(new Vector3(0, 0, z), new Vector3(w - 0.2f, 0.008f, 0.07f), Quaternion.identity, 0f);
            }, root, new Vector3(w / 2f, 0.004f, 0), Palette.Mg3HallLane, "Lanes", Painted);

            // Rückwand bis zum Tor, darüber der Sturz
            float span = gate - left;
            Props.PanelWall(root, new Vector3(left + span / 2f, height / 2f, back), new Vector3(span, height, 0.3f), Palette.Mg3HallWall, "WallN", 0.8f);
            Props.PanelWall(root, new Vector3((gate + right) / 2f, height - 1.3f, back), new Vector3(right - gate, 2.6f, 0.3f), Palette.Mg3HallWall, "Lintel", 0.8f);
            Prims.Part($"hallTrim{w}", p =>
            {
                float all = right - left;
                p.Box(new Vector3(all / 2f, height + 0.05f, 0), new Vector3(all + 0.3f, 0.2f, 0.5f));
                p.Box(new Vector3(span / 2f, 0.16f, -0.16f), new Vector3(span, 0.32f, 0.05f));
                p.Box(new Vector3(span + 0.03f, 0.8f, -0.02f), new Vector3(0.1f, 1.6f, 0.38f));       // Torrahmen
                p.Box(new Vector3(span + (right - gate) / 2f, 1.62f, -0.02f), new Vector3(right - gate, 0.12f, 0.38f));
            }, root, new Vector3(left, 0, back), Palette.Mg3HallTrim, "Trim", Painted);
            // Fenster hoch über dem Schild, Pfeiler dazwischen, Lampen an Auslegern
            for (int i = 0; i < 4; i++)
                Props.Window(root, new Vector3(w * (i + 0.5f) / 4f, 3.25f, back - 0.15f), 2.0f, 1.05f, Palette.Mg3HallTrim);
            Prims.Part($"hallFrame{w}_{h}", p =>
            {
                for (int i = 0; i <= 4; i++) p.Box(new Vector3(Mathf.Clamp(w * i / 4f, 0.1f, w - 0.1f), height / 2f, back - 0.2f), new Vector3(0.16f, height, 0.16f));
                // Ostwand nur als Pfosten mit Kranbahn, damit Gleis und Zug frei bleiben
                p.Box(new Vector3(right + 0.1f, height - 0.35f, back - 1.6f), new Vector3(0.14f, 0.24f, 3.2f));
                p.Box(new Vector3(right + 0.1f, height / 2f - 0.1f, back - 3.1f), new Vector3(0.16f, height - 0.2f, 0.16f));
            }, root, Vector3.zero, Palette.Mg3Pillar, "Frame", Metal);
            Prims.Part($"hallLamps{w}", p =>
            {
                for (int i = 1; i < 4; i++)
                {
                    float x = w * i / 4f;
                    p.Rod(new Vector3(x, 2.75f, back - 0.25f), new Vector3(x, 2.95f, back - 0.85f), 0.025f);
                    p.Revolve(new Vector3(x, 2.68f, back - 0.85f), Vector3.up, new Vector2(0f, 0.24f), new Vector2(0.06f, 0.20f), new Vector2(0.19f, 0f), new Vector2(0.17f, 0f), new Vector2(0f, 0.16f));
                }
            }, root, Vector3.zero, Palette.Mg3MachineDark, "Lamps", Metal);
            // An der Rückwand: gestapelte Kisten und Tonnen, wo keine Station stehen kann
            for (int i = 0; i < 5; i++)
                Props.Crate(root, new Vector3(w + 2.4f + 0.75f * (i % 2), 0.3f + 0.6f * (i / 2 % 2), h - 1.2f - 0.8f * (i / 2)), new Vector3(0.7f, 0.6f, 0.7f), Palette.Mg3Crate, 4);

            Yard(root, w, h);
            Prims.Merge(root);
            return root;
        }

        /// <summary>Verschneiter Hof und Hafenbecken um die Halle. Das Wasser reicht im Westen bis über den Bildrand.</summary>
        private static void Yard(Transform root, int w, int h)
        {
            const float quay = -0.12f; // Kaikante
            Prims.SetSurface(Prims.Make(PrimitiveType.Cube, root, new Vector3(35f + quay, -0.16f, h / 2f + 5f), new Vector3(70f, 0.2f, 90f), Palette.Snow, "Yard"), ArtStyle.Surface.Snow);
            // Das Wasser selbst baut die Fischfabrik (FishFactoryBoard): Hier steht nur, was darin und daran liegt.
            Prims.Part($"quay{h}", p => p.Box(new Vector3(0, -0.04f, 0), new Vector3(0.3f, 0.14f, 90f)), root, new Vector3(quay, 0, h / 2f + 5f), Palette.Mg3Pillar, "Quay", Painted);
            var rnd = new System.Random(11);
            float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
            for (int i = 0; i < 22; i++)   // Eisschollen: vorn am Kai bleibt die Fahrrinne des Kutters frei
            {
                float s = R(0.7f, 2.4f);
                Props.IceFloe(root, new Vector3(R(-24f, -4.2f), -0.03f, R(-9f, h + 22f)), s, i);
            }
            for (int i = 0; i < 16; i++)
            {
                float s = R(0.8f, 1.9f);
                var at = i % 2 == 0 ? new Vector3(R(w + 4.5f, w + 18f), -0.06f, R(-6f, h + 18f)) : new Vector3(R(1f, w), -0.06f, R(h + 2.5f, h + 16f));
                Props.SnowMound(root, at, new Vector3(s * 1.7f, s * 0.7f, s * 1.3f), i);
            }
            // Gleis hinter dem Tor und vor der Halle weiter
            foreach (float side in new[] { -0.22f, 0.22f }) Props.Rail(root, new Vector3(w + 0.8f + side, 0.0f, h / 2f), 60f, Palette.Mg3Rail);
            for (float z = -22f; z < h + 24f; z += 0.7f) Props.Sleeper(root, new Vector3(w + 0.8f, -0.035f, z), 0.8f, Palette.Mg2Sleeper);
        }
    }
}
