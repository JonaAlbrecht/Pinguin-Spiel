using System.Collections.Generic;
using SFE.SimCore.Process;
using UnityEngine;

namespace SFE.Game
{
    /// <summary>
    /// Bausteine der Fischfabrik, je Material ein zusammengesetztes Mesh (<see cref="Prims.Part"/>, ADR-33), Maße in Feldern (1 = ein Rasterfeld).
    /// Jede Station hat ein Lämpchen „Lamp“: grün = arbeitet, rot = Störung, grau = wartet auf Fisch.
    /// </summary>
    public static class FishFactoryPieces
    {
        public static GameObject Create(char symbol, Transform parent)
        {
            var go = Build(symbol, parent);
            if (go == null) return null;
            if (symbol == FactoryLayout.Robot) go.AddComponent<RoboSealMotion>();
            else if (symbol == 'S' || symbol == 'F' || symbol == 'P' || symbol == FactoryLayout.Belt) FactoryMachine.Add(go.transform);
            return go;
        }

        private static GameObject Build(char symbol, Transform parent)
        {
            switch (symbol)
            {
                case 'S': return Sorter(parent);
                case 'F': return Filleter(parent);
                case 'P': return Packer(parent);
                case FactoryLayout.Regal: return Regal(parent);
                case FactoryLayout.Belt: return Belt(parent);
                case FactoryLayout.Robot: return RoboSeal(parent);
                case FactoryLayout.Pillar: return Pillar(parent);
                case FactoryLayout.Dock: return Pier(parent);
                case FactoryLayout.Train: return Platform(parent);
                default: return null;
            }
        }

        private static GameObject Root(string name, Transform parent)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            return root;
        }

        private const ArtStyle.Surface Wood = ArtStyle.Surface.Wood, Metal = ArtStyle.Surface.Metal, Painted = ArtStyle.Surface.Painted;

        private static void Lamp(Transform root, float height)
        {
            var at = new Vector3(0.28f, height, -0.28f);
            Prims.Part("lampSocket", p => p.Rod(new Vector3(0, -0.16f, 0), new Vector3(0, -0.05f, 0), 0.06f, 0.05f), root, at, Palette.Mg3MachineDark, "Socket", Metal);
            Prims.SetSurface(Prims.Make(PrimitiveType.Sphere, root, at, Vector3.one * 0.16f, Palette.Mg3LampIdle, "Lamp"), ArtStyle.Surface.Glossy);
        }

        /// <summary>Fisch, gut 0,3 lang, Kopf nach +z: spindelförmiger Körper, Schwanz- und Rückenflosse.</summary>
        public static GameObject Fish(Transform parent, Vector3 at, float yaw)
        {
            var go = Prims.Part("fish", p =>
            {
                float[] z = { -0.13f, -0.09f, -0.02f, 0.06f, 0.12f, 0.155f, 0.165f }, r = { 0.012f, 0.022f, 0.044f, 0.05f, 0.036f, 0.016f, 0.004f };
                var body = new Vector3[z.Length][];
                for (int i = 0; i < z.Length; i++) body[i] = MeshParts.Ellipse(Vector3.zero, r[i] * 0.75f, r[i], 14, z[i]);
                p.Loft(body, 70f);
                p.Loft(new[] { MeshParts.Ellipse(Vector3.zero, 0.007f, 0.014f, 8, -0.11f), MeshParts.Ellipse(Vector3.zero, 0.004f, 0.062f, 8, -0.19f) });
                p.Loft(new[] { MeshParts.Ellipse(new Vector3(0, 0.045f, 0), 0.004f, 0.03f, 8, -0.03f), MeshParts.Ellipse(new Vector3(0, 0.04f, 0), 0.004f, 0.012f, 8, 0.07f) });
            }, parent, at, Palette.Mg3Fish, "Fish", ArtStyle.Surface.Glossy);
            // Auf der Seite liegend: so liegen Fische auf dem Tisch
            go.transform.localRotation = Quaternion.Euler(0, yaw, 84f);
            return go;
        }

        /// <summary>Sortiertisch: Bretterplatte mit Rand auf vier Beinen, Fische darauf, Führungsschiene hinten.</summary>
        public static GameObject Sorter(Transform parent)
        {
            var r = Root("Sorter", parent).transform;
            Prims.Part("sorter", p =>
            {
                Props.Planks(p, new Vector3(0, 0.415f, 0), new Vector3(0.82f, 0.045f, 0.6f), 4, 0.01f);
                for (int c = 0; c < 4; c++)
                {
                    float x = c % 2 == 0 ? -1f : 1f, z = c < 2 ? -1f : 1f;
                    p.Box(new Vector3(x * 0.355f, 0.195f, z * 0.245f), new Vector3(0.07f, 0.39f, 0.07f));
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    p.Box(new Vector3(0, 0.445f, side * 0.29f), new Vector3(0.82f, 0.06f, 0.025f));
                    p.Box(new Vector3(side * 0.40f, 0.445f, 0), new Vector3(0.025f, 0.06f, 0.56f));
                    p.Box(new Vector3(0, 0.345f, side * 0.245f), new Vector3(0.66f, 0.07f, 0.03f));
                }
                p.Box(new Vector3(0, 0.12f, 0), new Vector3(0.70f, 0.025f, 0.48f));
            }, r, Vector3.zero, Palette.Mg3SortTable, "Table", Wood);
            for (int i = 0; i < 3; i++) Fish(r, new Vector3(-0.22f + i * 0.22f, 0.47f, 0), 20f * i);
            Prims.Part("sorterRail", p =>
            {
                p.Rod(new Vector3(-0.38f, 0.62f, 0.25f), new Vector3(0.38f, 0.62f, 0.25f), 0.022f);
                for (int i = -1; i <= 1; i++) p.Rod(new Vector3(i * 0.36f, 0.44f, 0.25f), new Vector3(i * 0.36f, 0.62f, 0.25f), 0.016f);
            }, r, Vector3.zero, Palette.Mg3MachineDark, "Rail", Metal);
            Lamp(r, 0.75f);
            return r.gameObject;
        }

        /// <summary>Blechgehäuse mit Füßen, Wartungsklappe und Lüftungsschlitzen vorn (−z); steht auf dem Boden.</summary>
        private static void Housing(Transform r, string key, Vector3 size)
        {
            Prims.Part(key + "Body", p =>
            {
                p.Box(new Vector3(0, 0.05f + (size.y - 0.05f) / 2f, 0), new Vector3(size.x, size.y - 0.05f, size.z), Quaternion.identity, 0.035f);
                p.Box(new Vector3(-0.12f * size.x, 0.52f * size.y, -size.z / 2f), new Vector3(0.52f * size.x, 0.56f * size.y, 0.02f));
            }, r, Vector3.zero, Palette.Mg3Machine, "Body", Painted);
            Prims.Part(key + "Trim", p =>
            {
                for (int c = 0; c < 4; c++)
                    p.Rod(new Vector3((c % 2 == 0 ? -1 : 1) * (size.x / 2f - 0.08f), 0, (c < 2 ? -1 : 1) * (size.z / 2f - 0.08f)),
                        new Vector3((c % 2 == 0 ? -1 : 1) * (size.x / 2f - 0.08f), 0.06f, (c < 2 ? -1 : 1) * (size.z / 2f - 0.08f)), 0.045f);
                for (int i = 0; i < 4; i++) p.Box(new Vector3(0.32f * size.x, (0.34f + 0.1f * i) * size.y, -size.z / 2f), new Vector3(0.2f * size.x, 0.02f, 0.016f), Quaternion.identity, 0.004f);
                p.Box(new Vector3(0.09f * size.x, 0.52f * size.y, -size.z / 2f - 0.016f), new Vector3(0.018f, 0.1f, 0.022f), Quaternion.identity, 0.005f);
            }, r, Vector3.zero, Palette.Mg3MachineDark, "Trim", Metal);
        }

        /// <summary>Filetiermaschine: Blechgehäuse, obenauf ein Sägeblatt in Halterung und die Einlaufrinne.</summary>
        public static GameObject Filleter(Transform parent)
        {
            var r = Root("Filleter", parent).transform;
            Housing(r, "filleter", new Vector3(0.78f, 0.6f, 0.7f));
            Prims.Part("filleterBlade", p =>
            {
                p.Rod(new Vector3(-0.008f, 0, 0), new Vector3(0.008f, 0, 0), 0.23f);
                const int teeth = 20;
                for (int i = 0; i < teeth; i++)
                {
                    var turn = Quaternion.Euler(i * 360f / teeth, 0, 0);
                    p.Box(turn * Vector3.up * 0.225f, new Vector3(0.012f, 0.045f, 0.045f), turn * Quaternion.Euler(35f, 0, 0), 0.002f);
                }
            }, r, new Vector3(0, 0.66f, 0), Palette.Mg3Blade, "Blade", Metal); // Drehpunkt in der Nabe
            Prims.Part("filleterTop", p =>
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    p.Box(new Vector3(side * 0.05f, 0.64f, 0), new Vector3(0.03f, 0.12f, 0.12f));
                    p.Box(new Vector3(side * 0.17f, 0.63f, 0), new Vector3(0.025f, 0.07f, 0.62f));
                }
                p.Rod(new Vector3(-0.09f, 0.66f, 0), new Vector3(0.09f, 0.66f, 0), 0.03f);
                p.Box(new Vector3(0, 0.62f, -0.315f), new Vector3(0.7f, 0.07f, 0.07f));
            }, r, Vector3.zero, Palette.Mg3MachineDark, "Front", Metal);
            Lamp(r, 0.85f);
            return r.gameObject;
        }

        /// <summary>Platz der fertigen Kiste auf dem Rollenauslauf und der Kiste auf dem Rücken einer Robo-Robbe.</summary>
        internal static readonly Vector3 PackedBox = new Vector3(-0.2f, 0.69f, -0.25f), SealTray = new Vector3(0, 0.535f, -0.09f);
        /// <summary>Abstand der Rippen auf dem Förderband (teilt ein Feld glatt: Das Muster läuft über die Felder durch).</summary>
        internal const float BeltPitch = 0.2f;

        /// <summary>Verpackungsmaschine: Blechgehäuse mit gewölbter Petrol-Haube, Rollenauslauf und fertiger Sushi-Kiste.</summary>
        public static GameObject Packer(Transform parent)
        {
            var r = Root("Packer", parent).transform;
            Housing(r, "packer", new Vector3(0.8f, 0.56f, 0.72f));
            Prims.Part("packerHood", p => p.Loft(new[]
            {
                Hood(-0.31f, 0.60f, 0.42f), Hood(-0.29f, 0.62f, 0.46f), Hood(0.29f, 0.62f, 0.46f), Hood(0.31f, 0.60f, 0.42f),
            }, 40f), r, Vector3.zero, Palette.Mg3PackTop, "Hood", Painted);
            Prims.Part("packerRollers", p =>
            {
                for (int i = 0; i < 4; i++) p.Rod(new Vector3(-0.36f, 0.592f, -0.33f + i * 0.055f), new Vector3(0f, 0.592f, -0.33f + i * 0.055f), 0.022f);
            }, r, Vector3.zero, Palette.Mg3BeltRoller, "Rollers", Metal);
            var box = SushiBox(r);
            box.transform.localPosition = PackedBox;
            Lamp(r, 0.85f);
            return r.gameObject;
        }

        /// <summary>Querschnitt der Haube bei x: hinten senkrecht, nach vorn gerundet.</summary>
        private static Vector3[] Hood(float x, float w, float depth)
        {
            var s = MeshParts.RoundRect(new Vector3(0, 0.62f, 0), depth, w * 0.32f, 0.09f, 0.01f);
            for (int i = 0; i < s.Length; i++) s[i] = new Vector3(x, s[i].y, 0.12f + s[i].x);
            return s;
        }

        /// <summary>Kühlregal: Rahmen aus Rohren, gerippte Rückwand, Verstrebung – hier stapeln sich die Kisten vor dem Filetieren.</summary>
        public static GameObject Regal(Transform parent)
        {
            var r = Root("Regal", parent).transform;
            Prims.Part("regalFrame", p =>
            {
                p.Box(new Vector3(0, 0.045f, 0), new Vector3(0.86f, 0.035f, 0.86f));
                for (int c = 0; c < 4; c++)
                {
                    float x = c < 2 ? -0.4f : 0.4f, z = c % 2 == 0 ? -0.38f : 0.38f;
                    p.Box(new Vector3(x, 0.56f, z), new Vector3(0.05f, 1.12f, 0.05f));
                    p.Box(new Vector3(x, 0.008f, z), new Vector3(0.09f, 0.016f, 0.09f), Quaternion.identity, 0.004f);
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    p.Box(new Vector3(side * 0.4f, 1.07f, 0), new Vector3(0.03f, 0.04f, 0.74f));
                    p.Box(new Vector3(side * 0.4f, 0.42f, 0), new Vector3(0.012f, 0.03f, 1.0f), Quaternion.Euler(42f, 0, 0), 0.003f);
                }
                p.Box(new Vector3(0, 1.07f, -0.38f), new Vector3(0.76f, 0.04f, 0.03f));
            }, r, Vector3.zero, Palette.Mg3RegalFrame, "Post", Metal);
            Prims.Part("regalPanels", p =>
            {
                p.Box(new Vector3(0, 0.55f, 0.385f), new Vector3(0.76f, 1.0f, 0.03f));
                for (int i = 0; i < 7; i++) p.Box(new Vector3(-0.33f + i * 0.11f, 0.55f, 0.37f), new Vector3(0.05f, 0.96f, 0.02f));
                p.Box(new Vector3(0, 1.125f, 0), new Vector3(0.88f, 0.045f, 0.88f));
            }, r, Vector3.zero, Palette.Mg3Regal, "Top", Painted);
            return r.gameObject;
        }

        /// <summary>Förderband: Gurt über Rollen, Seitenwangen, Beine mit Füßen.</summary>
        public static GameObject Belt(Transform parent)
        {
            var r = Root("Belt", parent).transform;
            Prims.Part("beltBand", p =>
            {
                var s = new Vector3[2][];
                for (int e = 0; e < 2; e++)
                {
                    s[e] = MeshParts.RoundRect(new Vector3(0, 0.185f, 0), 0.99f, 0.07f, 0.035f, 0.035f);
                    for (int i = 0; i < s[e].Length; i++) s[e][i].z = e == 0 ? -0.24f : 0.24f;
                }
                p.Loft(s);
            }, r, Vector3.zero, Palette.Mg3Belt, "Band");
            Prims.Part("beltRibs", p =>
            {
                for (int i = 0; i < 5; i++) p.Box(new Vector3(-0.48f + i * BeltPitch, 0.221f, 0), new Vector3(0.018f, 0.008f, 0.46f), Quaternion.identity, 0.002f);
            }, r, Vector3.zero, Palette.Mg3Belt, "Ribs");
            Prims.Part("beltFrame", p =>
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    p.Box(new Vector3(0, 0.185f, side * 0.275f), new Vector3(0.96f, 0.085f, 0.035f));
                    for (int i = 0; i < 3; i++)
                    {
                        float x = -0.32f + i * 0.32f;
                        p.Rod(new Vector3(x, 0.185f, side * 0.29f), new Vector3(x, 0.185f, side * 0.305f), 0.022f);
                        if (i != 1) p.Box(new Vector3(x, 0.075f, side * 0.275f), new Vector3(0.05f, 0.15f, 0.03f));
                    }
                }
            }, r, Vector3.zero, Palette.Mg3BeltRoller, "Leg", Metal);
            return r.gameObject;
        }

        /// <summary>Oberfläche des Robbenrumpfs: <paramref name="z"/> entlang der Fahrtrichtung, <paramref name="angle"/> = 0 oben, 90 rechts.</summary>
        private static Vector3 SealHide(float z, float angle, float lift = 0f)
        {
            float[] at = { -0.42f, -0.36f, -0.24f, -0.08f, 0.08f, 0.20f, 0.28f, 0.33f };
            float[] y = { 0.15f, 0.155f, 0.185f, 0.215f, 0.225f, 0.235f, 0.235f, 0.23f };
            float[] rx = { 0.03f, 0.065f, 0.135f, 0.19f, 0.195f, 0.165f, 0.115f, 0.03f };
            float[] ry = { 0.03f, 0.055f, 0.11f, 0.155f, 0.165f, 0.155f, 0.12f, 0.03f };
            int k = 1;
            while (k < at.Length - 1 && at[k] < z) k++;
            float t = Mathf.InverseLerp(at[k - 1], at[k], z), a = angle * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * (Mathf.Lerp(rx[k - 1], rx[k], t) + lift), Mathf.Lerp(y[k - 1], y[k], t) + Mathf.Cos(a) * (Mathf.Lerp(ry[k - 1], ry[k], t) + lift), z);
        }

        /// <summary>
        /// Robo-Robbe: liegende Robbe mit hoch erhobenem Kopf, Schnauzenpolstern, Tasthaaren, großen dunklen Augen,
        /// Vorder- und Schwanzflossen; Halsband, Brustlicht, Antenne und Rollen zeigen, dass sie eine Maschine ist.
        /// Kisten liegen auf der Ladefläche auf dem Rücken. Fährt nach +z.
        /// </summary>
        public static GameObject RoboSeal(Transform parent)
        {
            var r = Root("RoboSeal", parent).transform;
            var head = new Vector3(0, 0.555f, 0.315f);
            // Hals: Querschnitte, die sich vom Rücken nach oben aufrichten. t = 0 Brust … 1 Kopfansatz
            Vector3[] Neck(float t, float grow)
            {
                var c = Vector3.Lerp(Vector3.Lerp(new Vector3(0, 0.23f, 0.12f), new Vector3(0, 0.30f, 0.27f), t), Vector3.Lerp(new Vector3(0, 0.30f, 0.27f), new Vector3(0, 0.55f, 0.285f), t), t);
                var turn = Quaternion.Euler(Mathf.Lerp(-35f, -88f, t), 0, 0);
                var s = MeshParts.Ellipse(Vector3.zero, Mathf.Lerp(0.165f, 0.092f, t) * grow, Mathf.Lerp(0.14f, 0.092f, t) * grow, 20);
                for (int i = 0; i < s.Length; i++) s[i] = c + turn * s[i];
                return s;
            }
            Prims.Part("sealBody", p =>
            {
                var hull = new List<Vector3[]>();
                foreach (float z in new[] { -0.42f, -0.40f, -0.36f, -0.30f, -0.24f, -0.16f, -0.08f, 0f, 0.08f, 0.14f, 0.20f, 0.24f, 0.28f, 0.31f, 0.33f })
                {
                    var s = new Vector3[20];
                    for (int i = 0; i < s.Length; i++) s[i] = SealHide(z, 360f * i / s.Length);
                    hull.Add(s);
                }
                p.Loft(hull, 70f);
                var neck = new List<Vector3[]>();
                for (int i = 0; i <= 6; i++) neck.Add(Neck(i / 6f, 1f));
                p.Loft(neck, 70f);
                // Kopf: runder Schädel, der nach vorn in die Schnauze ausläuft
                float[] dz = { -0.125f, -0.115f, -0.085f, -0.04f, 0.01f, 0.055f, 0.09f, 0.12f, 0.145f, 0.155f };
                float[] w = { 0.02f, 0.052f, 0.092f, 0.120f, 0.126f, 0.113f, 0.090f, 0.070f, 0.045f, 0.01f };
                float[] drop = { 0f, 0f, 0f, 0f, 0f, -0.003f, -0.010f, -0.018f, -0.022f, -0.022f };
                var skull = new Vector3[dz.Length][];
                for (int i = 0; i < dz.Length; i++) skull[i] = MeshParts.Ellipse(head + new Vector3(0, drop[i], 0), w[i], w[i] * 0.93f, 20, dz[i]);
                p.Loft(skull, 70f);
                for (int side = -1; side <= 1; side += 2)
                {
                    // Vorderflosse: breites Paddel, das seitlich auf dem Boden aufliegt
                    p.Loft(Fin(new Vector3(side * 0.15f, 0.17f, 0.14f), new Vector3(side * 0.40f, 0.045f, 0.05f), 0.05f, 0.075f, 0.022f, Vector3.forward), 60f);
                    // Schwanzflosse: zwei aufgestellte Blätter
                    p.Loft(Fin(new Vector3(side * 0.012f, 0.15f, -0.38f), new Vector3(side * 0.155f, 0.235f, -0.475f), 0.022f, 0.060f, 0.012f, new Vector3(side * 0.4f, 0.75f, 0.2f)), 60f);
                }
            }, r, Vector3.zero, Palette.Mg3Robot, "Body", Painted);
            Prims.Part("sealBelly", p =>
            {
                // Heller Latz vom Kinn über die Brust bis zum Bauch
                p.Grid(8, 9, (u, v) =>
                {
                    float a = Mathf.Lerp(-52f, 52f, u) * Mathf.Deg2Rad;
                    // Rand sinkt in den Körper, damit der Latz wie eingelassen wirkt
                    float edge = Mathf.Clamp01(5f * Mathf.Min(u, 1f - u)) * Mathf.Clamp01(7f * v);
                    var n = Neck(Mathf.Lerp(0.12f, 0.97f, v), Mathf.Lerp(0.96f, 1.03f, edge));
                    // Unterseite des Halses (Winkel 180) zeigt nach vorn
                    float at = (Mathf.PI + a) / (2f * Mathf.PI) * n.Length;
                    int k = Mathf.FloorToInt(at);
                    return Vector3.Lerp(n[k % n.Length], n[(k + 1) % n.Length], at - k);
                }, Vector3.forward);
                p.Grid(12, 12, (u, v) => SealHide(Mathf.Lerp(-0.36f, 0.30f, v), Mathf.Lerp(112f, 248f, u), 0.006f - 0.012f * Mathf.Clamp01(1f - 6f * Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)))), Vector3.down);
                for (int side = -1; side <= 1; side += 2)   // Schnauzenpolster
                    p.Loft(new[]
                    {
                        MeshParts.Ellipse(head + new Vector3(side * 0.030f, -0.040f, 0), 0.018f, 0.016f, 12, 0.095f), MeshParts.Ellipse(head + new Vector3(side * 0.033f, -0.040f, 0), 0.040f, 0.034f, 12, 0.115f),
                        MeshParts.Ellipse(head + new Vector3(side * 0.033f, -0.040f, 0), 0.046f, 0.039f, 12, 0.140f), MeshParts.Ellipse(head + new Vector3(side * 0.031f, -0.040f, 0), 0.036f, 0.031f, 12, 0.163f),
                        MeshParts.Ellipse(head + new Vector3(side * 0.030f, -0.040f, 0), 0.008f, 0.008f, 12, 0.174f),
                    }, 70f);
                p.Ball(head + new Vector3(0, -0.075f, 0.120f), new Vector3(0.050f, 0.036f, 0.060f)); // Kinn
            }, r, Vector3.zero, Palette.Mg3RobotBelly, "Belly", Painted);
            // Flecken im Fell und Blechnähte
            Prims.Part("sealSpots", p =>
            {
                float[] z = { -0.29f, -0.20f, -0.13f, -0.03f, 0.05f, 0.12f, 0.20f, -0.24f, 0.00f }, a = { 48f, 78f, 55f, 82f, 62f, 88f, 60f, 100f, 103f }, size = { 0.022f, 0.030f, 0.020f, 0.032f, 0.022f, 0.026f, 0.020f, 0.017f, 0.018f };
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 0; i < z.Length; i++)
                    {
                        int k = i;
                        p.Grid(10, 1, (u, v) => SealHide(z[k] + 1.25f * size[k] * v * Mathf.Cos(2f * Mathf.PI * u), side * (a[k] + size[k] * v * Mathf.Sin(2f * Mathf.PI * u) * 330f), 0.004f),
                            new Vector3(side, 0.3f, 0));
                    }
                }
                foreach (float z0 in new[] { -0.30f, 0.17f })
                    p.Grid(20, 1, (u, v) => SealHide(z0 + 0.007f * v, Mathf.Lerp(-108f, 108f, u), 0.003f), Vector3.up);
            }, r, Vector3.zero, Palette.Mg3RobotSpot, "Spots", Painted);
            Prims.Part("sealCollar", p => p.Loft(new[] { Neck(0.66f, 1.00f), Neck(0.67f, 1.09f), Neck(0.75f, 1.09f), Neck(0.76f, 1.00f) }), r, Vector3.zero, Palette.Mg3RobotCollar, "Collar", Painted);
            Prims.Part("sealEyes", p =>
            {
                for (int side = -1; side <= 1; side += 2) p.Ball(SealEye(head, side), Vector3.one * 0.066f);
                p.Ball(head + new Vector3(0, -0.006f, 0.152f), new Vector3(0.048f, 0.034f, 0.036f)); // Nase
            }, r, Vector3.zero, Palette.EyePupil, "Eyes", ArtStyle.Surface.Glossy);
            Prims.Part("sealGlint", p =>
            {
                for (int side = -1; side <= 1; side += 2) p.Ball(SealEye(head, side) + new Vector3(side * 0.004f - 0.006f, 0.017f, 0.022f), Vector3.one * 0.016f);
            }, r, Vector3.zero, Palette.PenguinWhite, "Glint", ArtStyle.Surface.Glossy);
            Prims.Part("sealLight", p =>
            {
                p.Ball(new Vector3(0, 0.325f, 0.358f), new Vector3(0.052f, 0.052f, 0.030f));   // Brustlicht
                p.Ball(head + new Vector3(0.03f, 0.205f, -0.075f), Vector3.one * 0.030f);        // Antennenkugel
            }, r, Vector3.zero, Palette.Mg3RobotEye, "Light", ArtStyle.Surface.Glossy);
            Prims.Part("sealDark", p =>
            {
                p.Rod(head + new Vector3(0.03f, 0.09f, -0.06f), head + new Vector3(0.03f, 0.20f, -0.075f), 0.006f);
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 0; i < 3; i++)   // Tasthaare
                        p.Rod(head + new Vector3(side * 0.060f, -0.030f - 0.010f * i, 0.145f), head + new Vector3(side * 0.150f, -0.008f - 0.030f * i, 0.130f), 0.0026f, 0.0012f);
                    for (int i = 0; i < 2; i++)   // Rollen, zum größten Teil unter dem Bauch
                    {
                        float z = i == 0 ? -0.18f : 0.17f;
                        p.Rod(new Vector3(side * 0.085f, 0.045f, z), new Vector3(side * 0.125f, 0.045f, z), 0.045f);
                        p.Box(new Vector3(side * 0.105f, 0.09f, z), new Vector3(0.055f, 0.06f, 0.05f));
                    }
                    p.Box(new Vector3(side * 0.142f, 0.445f, -0.09f), new Vector3(0.014f, 0.034f, 0.30f), Quaternion.identity, 0.004f);
                    p.Box(new Vector3(0, 0.445f, -0.09f + side * 0.143f), new Vector3(0.27f, 0.034f, 0.014f), Quaternion.identity, 0.004f);
                }
                // Ladefläche mit niedrigem Rand auf einem Sattel
                p.Box(new Vector3(0, 0.425f, -0.09f), new Vector3(0.30f, 0.016f, 0.30f));
                p.Box(new Vector3(0, 0.385f, -0.09f), new Vector3(0.16f, 0.08f, 0.22f));
            }, r, Vector3.zero, Palette.Mg3RobotWheel, "Tray", Metal);
            return r.gameObject;
        }

        private static Vector3 SealEye(Vector3 head, int side) => head + new Vector3(side * 0.064f, 0.022f, 0.080f);

        /// <summary>Flosse von <paramref name="root"/> nach <paramref name="tip"/>, in der Mitte am breitesten, vorn abgerundet.</summary>
        private static List<Vector3[]> Fin(Vector3 root, Vector3 tip, float rootWidth, float width, float thick, Vector3 across)
        {
            var dir = (tip - root).normalized;
            var normal = Vector3.Cross(dir, across).normalized;
            across = Vector3.Cross(normal, dir);
            var s = new List<Vector3[]>();
            for (int i = 0; i <= 7; i++)
            {
                float t = i / 7f, round = Mathf.Sqrt(Mathf.Max(0.0004f, 1f - Mathf.Pow(Mathf.Max(0f, t - 0.55f) / 0.45f, 2f)));
                float w = Mathf.Lerp(rootWidth, width, Mathf.SmoothStep(0f, 1f, 1.6f * t)) * round, h = thick * Mathf.Lerp(1f, 0.4f, t) * round;
                var c = Vector3.Lerp(root, tip, t) + normal * (0.02f * Mathf.Sin(Mathf.PI * t));
                var ring = MeshParts.Ellipse(Vector3.zero, w, h, 10);
                for (int k = 0; k < ring.Length; k++) ring[k] = c + across * ring[k].x + normal * ring[k].y;
                s.Add(ring);
            }
            return s;
        }

        /// <summary>Hallenstütze: Rundstütze mit Fußplatte, Manschetten und Kopf.</summary>
        public static GameObject Pillar(Transform parent)
        {
            var r = Root("Pillar", parent).transform;
            Prims.Part("pillar", p => p
                .Box(new Vector3(0, 0.03f, 0), new Vector3(0.5f, 0.06f, 0.5f))
                .Rod(new Vector3(0, 0.05f, 0), new Vector3(0, 1.34f, 0), 0.17f)
                .Rod(new Vector3(0, 0.06f, 0), new Vector3(0, 0.12f, 0), 0.205f).Rod(new Vector3(0, 1.26f, 0), new Vector3(0, 1.32f, 0), 0.205f)
                .Box(new Vector3(0, 1.36f, 0), new Vector3(0.46f, 0.08f, 0.46f)), r, Vector3.zero, Palette.Mg3Pillar, "Column", Painted);
            return r.gameObject;
        }

        /// <summary>Anlegestelle: Steg aus Bohlen auf Querbalken, Poller mit Tau.</summary>
        public static GameObject Pier(Transform parent)
        {
            var r = Root("Pier", parent).transform;
            Prims.Part("pier", p =>
            {
                Props.Planks(p, new Vector3(0, 0.045f, 0), new Vector3(0.99f, 0.03f, 0.98f), 6, 0.014f);
                for (int side = -1; side <= 1; side += 2) p.Box(new Vector3(side * 0.36f, 0.012f, 0), new Vector3(0.1f, 0.036f, 0.98f));
            }, r, Vector3.zero, Palette.Mg3Pier, "Planks", Wood);
            Prims.Part("bollard", p => p.Revolve(Vector3.zero, Vector3.up, new Vector2(0.05f, 0f), new Vector2(0.05f, 0.075f), new Vector2(0.07f, 0.07f), new Vector2(0.09f, 0.045f),
                new Vector2(0.19f, 0.045f), new Vector2(0.21f, 0.075f), new Vector2(0.24f, 0.075f), new Vector2(0.255f, 0.05f), new Vector2(0.258f, 0f)),
                r, new Vector3(-0.38f, 0, 0.3f), Palette.Mg3MachineDark, "Bollard", Metal);
            Prims.Part("rope", p =>
            {
                for (int turn = 0; turn < 3; turn++)
                    for (int i = 0; i < 12; i++)
                    {
                        Vector3 On(int k) => new Vector3(Mathf.Sin(k * Mathf.PI / 6f) * 0.058f, 0.105f + turn * 0.024f, Mathf.Cos(k * Mathf.PI / 6f) * 0.058f);
                        p.Rod(On(i), On(i + 1), 0.013f);
                    }
            }, r, new Vector3(-0.38f, 0, 0.3f), Palette.Mg3Crate, "Rope", ArtStyle.Surface.Fabric);
            return r.gameObject;
        }

        /// <summary>Verladung: Bahnsteigkante mit Gleis auf Schwellen.</summary>
        public static GameObject Platform(Transform parent)
        {
            var r = Root("Platform", parent).transform;
            Prims.Part("platform", p =>
            {
                for (int i = 0; i < 2; i++) p.Box(new Vector3(-0.2f, 0.05f, -0.245f + i * 0.49f), new Vector3(0.58f, 0.1f, 0.484f));
                p.Box(new Vector3(0.075f, 0.103f, 0), new Vector3(0.05f, 0.012f, 0.98f), Quaternion.identity, 0.003f);
            }, r, Vector3.zero, Palette.Mg3Machine, "Edge", Painted);
            Prims.Part("platformRails", p =>
            {
                for (int side = -1; side <= 1; side += 2)
                    p.Box(new Vector3(0.3f + side * 0.11f, 0.03f, 0), new Vector3(0.035f, 0.05f, 0.99f)).Box(new Vector3(0.3f + side * 0.11f, 0.01f, 0), new Vector3(0.07f, 0.012f, 0.99f));
            }, r, Vector3.zero, Palette.Mg3Rail, "RailA", Metal);
            return r.gameObject;
        }

        /// <summary>Fischkiste (für Stapel), 0,26 hoch: Latten mit Petrol-Band. Ursprung in der Mitte.</summary>
        public static GameObject Crate(Transform parent)
        {
            var c = Props.Crate(parent, Vector3.zero, new Vector3(0.36f, 0.24f, 0.3f), Palette.Mg3Crate, 3);
            Prims.Part("crateBand", p =>
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    p.Box(new Vector3(0, 0, side * 0.150f), new Vector3(0.368f, 0.055f, 0.008f), Quaternion.identity, 0.002f);
                    p.Box(new Vector3(side * 0.180f, 0, 0), new Vector3(0.008f, 0.055f, 0.308f), Quaternion.identity, 0.002f);
                }
            }, c.transform, Vector3.zero, Palette.Mg3CrateBand, "Band", Painted);
            return c;
        }

        public static GameObject SushiBox(Transform parent)
        {
            var c = Prims.Part("sushi", p => p.Box(Vector3.zero, new Vector3(0.3f, 0.14f, 0.24f)), parent, Vector3.zero, Palette.Mg3Sushi, "Sushi", Painted);
            Prims.Part("sushiLid", p => p
                .Box(new Vector3(0, 0.075f, 0), new Vector3(0.31f, 0.025f, 0.25f)).Box(new Vector3(0, 0.03f, 0), new Vector3(0.045f, 0.095f, 0.248f), Quaternion.identity, 0.003f),
                c.transform, Vector3.zero, Palette.Mg3SushiLid, "Lid", Painted);
            return c;
        }

        /// <summary>
        /// Kutter: Rumpf mit Kiel, Sprung zum Bug und Bordwand, Holzdeck, Steuerhaus mit Fenstern, Mast mit Ladebaum.
        /// Bug nach +z.
        /// </summary>
        public static GameObject Boat(Transform parent)
        {
            var r = Root("Kutter", parent).transform;
            // Spanten: z, halbe Breite an Deck, Bordhöhe
            float[] z = { -0.98f, -0.9f, -0.5f, 0f, 0.45f, 0.8f, 1.08f, 1.28f, 1.36f };
            float[] w = { 0.36f, 0.40f, 0.45f, 0.46f, 0.43f, 0.34f, 0.20f, 0.07f, 0.015f };
            float[] top = { 0.33f, 0.33f, 0.30f, 0.30f, 0.33f, 0.38f, 0.44f, 0.49f, 0.51f };
            const float deck = 0.25f;
            Vector3[] Frame(int i, float y1, float shrink)
            {
                float b = w[i] * shrink, rake = 0.10f * Mathf.InverseLerp(0.6f, 1.36f, z[i]);   // Steven läuft unten zurück
                return new[]
                {
                    new Vector3(0, -0.08f, z[i] - rake), new Vector3(-b * 0.62f, -0.03f, z[i] - rake), new Vector3(-b * 0.93f, 0.10f, z[i] - rake * 0.5f), new Vector3(-b, y1, z[i]),
                    new Vector3(b, y1, z[i]), new Vector3(b * 0.93f, 0.10f, z[i] - rake * 0.5f), new Vector3(b * 0.62f, -0.03f, z[i] - rake),
                };
            }
            Prims.Part("boatHull", p =>
            {
                var hull = new Vector3[z.Length][];
                for (int i = 0; i < z.Length; i++) hull[i] = Frame(i, deck, 1f);
                p.Loft(hull, 45f);
                // Bordwand über dem Deck
                for (int i = 0; i + 1 < z.Length; i++)
                    for (int side = -1; side <= 1; side += 2)
                        p.Loft(new[] { Rib(i, side), Rib(i + 1, side) });
                p.Box(new Vector3(0, 0.27f, -0.965f), new Vector3(0.74f, 0.13f, 0.03f));
            }, r, Vector3.zero, Palette.Mg3BoatHull, "Hull", Painted);
            Vector3[] Rib(int i, int side) => new[]
            {
                new Vector3(side * w[i], deck - 0.03f, z[i]), new Vector3(side * w[i], top[i], z[i]),
                new Vector3(side * Mathf.Max(0f, w[i] - 0.03f), top[i], z[i]), new Vector3(side * Mathf.Max(0f, w[i] - 0.03f), deck - 0.03f, z[i]),
            };
            Prims.Part("boatDeck", p =>
            {
                for (int k = 0; k < 7; k++)
                {
                    float x = -0.315f + k * 0.105f, reach = Mathf.Lerp(1.12f, 0.70f, Mathf.Abs(x) / 0.315f);
                    p.Box(new Vector3(x, deck, (reach - 0.95f) / 2f), new Vector3(0.098f, 0.02f, reach + 0.95f), Quaternion.identity, 0.004f);
                }
            }, r, Vector3.zero, Palette.Mg3Pier, "Deck", Wood);
            Prims.Part("boatCabin", p =>
            {
                p.Box(new Vector3(0, 0.46f, -0.38f), new Vector3(0.52f, 0.42f, 0.54f), Quaternion.identity, 0.02f);
                p.Box(new Vector3(0, 0.69f, -0.36f), new Vector3(0.62f, 0.045f, 0.70f), Quaternion.identity, 0.02f);
                // Handlauf auf der Bordwand
                for (int i = 0; i + 1 < z.Length; i++)
                    for (int side = -1; side <= 1; side += 2)
                        p.Rod(new Vector3(side * (w[i] - 0.012f), top[i], z[i]), new Vector3(side * (w[i + 1] - 0.012f), top[i + 1], z[i + 1]), 0.02f);
            }, r, Vector3.zero, Palette.Mg3BoatCabin, "Cabin", Painted);
            Prims.Part("boatGlass", p =>
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    p.Box(new Vector3(side * 0.125f, 0.55f, -0.108f), new Vector3(0.2f, 0.14f, 0.016f));
                    for (int i = 0; i < 2; i++) p.Box(new Vector3(side * 0.258f, 0.55f, -0.25f - i * 0.24f), new Vector3(0.016f, 0.14f, 0.18f));
                }
            }, r, Vector3.zero, Palette.WindowGlass, "Glass", ArtStyle.Surface.Glossy);
            Prims.Part("boatRig", p =>
            {
                p.Rod(new Vector3(0, deck, 0.12f), new Vector3(0, 1.5f, 0.12f), 0.028f, 0.018f);
                p.Rod(new Vector3(0, 0.62f, 0.14f), new Vector3(0, 0.98f, 0.82f), 0.018f);        // Ladebaum
                p.Rod(new Vector3(0, 1.44f, 0.12f), new Vector3(0, 0.98f, 0.82f), 0.005f);        // Taue
                p.Rod(new Vector3(0, 1.44f, 0.12f), new Vector3(0, 0.51f, 1.33f), 0.005f);
                p.Rod(new Vector3(0, 1.44f, 0.12f), new Vector3(0, 0.71f, -0.68f), 0.005f);
                p.Rod(new Vector3(0.16f, 0.7f, -0.5f), new Vector3(0.16f, 0.88f, -0.5f), 0.035f); // Schornstein
            }, r, Vector3.zero, Palette.Mg3MachineDark, "Mast", Metal);
            for (int i = 0; i < 2; i++)
                Crate(r).transform.localPosition = new Vector3(-0.19f + i * 0.38f, 0.385f, 0.48f);
            return r.gameObject;
        }

        /// <summary>Polar-Express: Lok mit runder Nase und ein Wagen, längs der Gleise (z-Richtung), Fahrt nach −z.</summary>
        public static GameObject TrainSet(Transform parent)
        {
            var r = Root("PolarExpress", parent).transform;
            const float w = 0.62f, low = 0.12f;
            Vector3[] At(float z, float width, float top)
            {
                var s = MeshParts.RoundRect(new Vector3(0, (low + top) / 2f, 0), width, top - low, 0.15f, 0.04f);
                for (int i = 0; i < s.Length; i++) s[i].z = z;
                return s;
            }
            Prims.Part("trainBody", p => p
                .Loft(new[]
                {
                    At(-1.0f, 0.24f, 0.30f), At(-0.98f, 0.32f, 0.36f), At(-0.90f, 0.46f, 0.45f), At(-0.76f, 0.57f, 0.56f), At(-0.6f, w, 0.63f), At(-0.45f, w, 0.66f), At(0.66f, w, 0.66f), At(0.69f, w - 0.06f, 0.63f),
                }, 50f)
                .Loft(new[] { At(0.81f, w - 0.06f, 0.63f), At(0.84f, w, 0.66f), At(2.15f, w, 0.66f), At(2.18f, w - 0.06f, 0.63f) }, 50f), r, Vector3.zero, Palette.Mg3Train, "Engine", Painted);
            Prims.Part("trainGlass", p =>
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int i = 0; i < 4; i++) p.Box(new Vector3(side * 0.306f, 0.46f, -0.30f + i * 0.26f), new Vector3(0.014f, 0.15f, 0.19f));
                    for (int i = 0; i < 5; i++) p.Box(new Vector3(side * 0.306f, 0.46f, 0.98f + i * 0.26f), new Vector3(0.014f, 0.15f, 0.19f));
                }
                p.Box(new Vector3(0, 0.505f, -0.83f), new Vector3(0.40f, 0.02f, 0.17f), Quaternion.Euler(-37f, 0, 0));   // Frontscheibe
            }, r, Vector3.zero, Palette.Mg3TrainWindow, "Window", ArtStyle.Surface.Glossy);
            Prims.Part("trainUnder", p =>
            {
                foreach (float z in new[] { -0.45f, 0.42f, 1.08f, 1.9f }) Props.Bogie(p, new Vector3(0, -0.08f, z), false, 0.2f, 0.07f);
                p.Box(new Vector3(0, 0.36f, 0.75f), new Vector3(0.44f, 0.42f, 0.14f));                                    // Faltenbalg
                for (int i = 0; i < 2; i++) p.Box(new Vector3(0, 0.685f, 0.1f + i * 1.4f), new Vector3(0.3f, 0.05f, 0.4f)); // Dachaufbau
            }, r, Vector3.zero, Palette.Mg3MachineDark, "Bogie", Metal);
            return r.gameObject;
        }

        /// <summary>
        /// Möwe: stromlinienförmiger Körper mit Schwanz, Kopf, Hakenschnabel, geknickte Flügel mit dunklen Spitzen.
        /// „WingL“ und „WingR“ drehen sich an der Schulter (FishFactoryBoard lässt sie schlagen).
        /// </summary>
        public static GameObject Gull(Transform parent)
        {
            var r = Root("Gull", parent).transform;
            Prims.Part("gullBody", p =>
            {
                float[] z = { -0.27f, -0.2f, -0.12f, 0f, 0.09f, 0.15f, 0.20f, 0.245f, 0.26f }, y = { 0.02f, 0.015f, 0f, 0f, 0.025f, 0.06f, 0.075f, 0.07f, 0.068f };
                float[] rx = { 0.055f, 0.035f, 0.055f, 0.085f, 0.07f, 0.052f, 0.052f, 0.03f, 0.008f }, ry = { 0.005f, 0.02f, 0.05f, 0.075f, 0.065f, 0.05f, 0.05f, 0.03f, 0.008f };
                var s = new Vector3[z.Length][];
                for (int i = 0; i < z.Length; i++) s[i] = MeshParts.Ellipse(new Vector3(0, y[i], 0), rx[i], ry[i], 18, z[i]);
                p.Loft(s, 70f);
            }, r, Vector3.zero, Palette.Mg3Gull, "Body", ArtStyle.Surface.Default);
            Prims.Part("gullBeak", p => p.Loft(new[]
            {
                MeshParts.Ellipse(new Vector3(0, 0.066f, 0), 0.014f, 0.014f, 10, 0.245f), MeshParts.Ellipse(new Vector3(0, 0.063f, 0), 0.010f, 0.012f, 10, 0.29f),
                MeshParts.Ellipse(new Vector3(0, 0.052f, 0), 0.003f, 0.005f, 10, 0.315f),
            }, 60f), r, Vector3.zero, Palette.Beak, "Beak");
            for (int side = -1; side <= 1; side += 2)
            {
                int sign = side;
                var wing = Root(side < 0 ? "WingL" : "WingR", r).transform;
                wing.localPosition = new Vector3(side * 0.05f, 0.035f, 0.02f);
                // Spannweite, Höhe, Vorderkante, Tiefe: innen ansteigend, ab dem Handgelenk nach hinten und unten
                float[] x = { 0f, 0.10f, 0.19f, 0.28f, 0.36f, 0.41f }, h = { 0f, 0.035f, 0.05f, 0.04f, 0.02f, 0.005f };
                float[] lead = { 0.06f, 0.085f, 0.09f, 0.06f, 0.01f, -0.04f }, chord = { 0.15f, 0.15f, 0.13f, 0.10f, 0.06f, 0.015f };
                Vector3[] Rib(int i)
                {
                    var s = MeshParts.Ellipse(Vector3.zero, chord[i] / 2f, Mathf.Max(0.003f, 0.09f * chord[i]), 12);
                    for (int k = 0; k < s.Length; k++) s[k] = new Vector3(sign * x[i], h[i] + s[k].y, lead[i] - chord[i] / 2f + s[k].x);
                    return s;
                }
                Prims.Part("gullWing" + side, p => p.Loft(new[] { Rib(0), Rib(1), Rib(2), Rib(3) }, 60f), wing, Vector3.zero, Palette.Mg3GullWing, "Arm");
                Prims.Part("gullTip" + side, p => p.Loft(new[] { Rib(3), Rib(4), Rib(5) }, 60f), wing, Vector3.zero, Palette.Mg3MachineDark, "Hand");
            }
            return r.gameObject;
        }

        /// <summary>Flacher Pfeil am Boden von <paramref name="from"/> nach <paramref name="to"/> (Weltkoordinaten).</summary>
        public static GameObject Arrow(Transform parent, Vector3 from, Vector3 to, Color color)
        {
            var r = Root("Arrow", parent).transform;
            var dir = to - from;
            dir.y = 0;
            float len = Mathf.Max(0.2f, dir.magnitude - 0.5f);
            r.position = (from + to) / 2 + Vector3.up * 0.9f;
            r.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            Prims.Make(PrimitiveType.Cube, r, new Vector3(0, 0, -0.2f), new Vector3(0.16f, 0.08f, Mathf.Max(0.1f, len - 0.4f)), color, "Shaft");
            var head = Prims.Make(PrimitiveType.Cube, r, new Vector3(0, 0, len / 2 - 0.3f), new Vector3(0.4f, 0.08f, 0.4f), color, "Head");
            head.transform.localRotation = Quaternion.Euler(0, 45, 0);
            return r.gameObject;
        }
    }
}
