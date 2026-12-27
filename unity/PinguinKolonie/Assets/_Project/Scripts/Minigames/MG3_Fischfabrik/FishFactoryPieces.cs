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
                p.Rod(new Vector3(-0.008f, 0.66f, 0), new Vector3(0.008f, 0.66f, 0), 0.23f);
                const int teeth = 20;
                for (int i = 0; i < teeth; i++)
                {
                    var turn = Quaternion.Euler(i * 360f / teeth, 0, 0);
                    p.Box(new Vector3(0, 0.66f, 0) + turn * Vector3.up * 0.225f, new Vector3(0.012f, 0.045f, 0.045f), turn * Quaternion.Euler(35f, 0, 0), 0.002f);
                }
            }, r, Vector3.zero, Palette.Mg3Blade, "Blade", Metal);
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
            box.transform.localPosition = new Vector3(-0.2f, 0.69f, -0.25f);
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
                for (int i = 0; i < 6; i++) p.Box(new Vector3(-0.41f + i * 0.164f, 0.221f, 0), new Vector3(0.018f, 0.008f, 0.46f), Quaternion.identity, 0.002f);
            }, r, Vector3.zero, Palette.Mg3Belt, "Band");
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

        /// <summary>
        /// Robo-Robbe: Robbenkörper aus Blech – spindelförmig, mit angehobenem Kopf, Schnauze, Vorder- und Schwanzflossen –
        /// auf Rädern, Ladefläche auf dem Rücken. Fährt nach +z.
        /// </summary>
        public static GameObject RoboSeal(Transform parent)
        {
            var r = Root("RoboSeal", parent).transform;
            Prims.Part("sealBody", p =>
            {
                float[] z = { -0.36f, -0.32f, -0.22f, -0.06f, 0.08f, 0.18f, 0.26f, 0.33f, 0.38f, 0.40f };
                float[] y = { 0.19f, 0.19f, 0.21f, 0.235f, 0.25f, 0.29f, 0.35f, 0.37f, 0.36f, 0.355f };
                float[] rx = { 0.02f, 0.05f, 0.12f, 0.175f, 0.17f, 0.135f, 0.115f, 0.10f, 0.055f, 0.01f };
                var s = new Vector3[z.Length][];
                for (int i = 0; i < z.Length; i++) s[i] = MeshParts.Ellipse(new Vector3(0, y[i], 0), rx[i], rx[i] * 0.92f, 24, z[i]);
                p.Loft(s, 70f);
                // Schwanzflosse: zwei flache Blätter
                for (int side = -1; side <= 1; side += 2)
                    p.Loft(new[]
                    {
                        MeshParts.Ellipse(new Vector3(side * 0.02f, 0.19f, 0), 0.02f, 0.016f, 12, -0.33f),
                        MeshParts.Ellipse(new Vector3(side * 0.07f, 0.195f, 0), 0.055f, 0.010f, 12, -0.42f),
                        MeshParts.Ellipse(new Vector3(side * 0.10f, 0.20f, 0), 0.035f, 0.005f, 12, -0.47f),
                    }, 60f);
            }, r, Vector3.zero, Palette.Mg3Robot, "Body", Painted);
            Prims.Part("sealBelly", p =>
            {
                p.Loft(new[]
                {
                    MeshParts.Ellipse(new Vector3(0, 0.15f, 0), 0.04f, 0.03f, 20, -0.26f), MeshParts.Ellipse(new Vector3(0, 0.155f, 0), 0.14f, 0.09f, 20, -0.12f),
                    MeshParts.Ellipse(new Vector3(0, 0.165f, 0), 0.145f, 0.10f, 20, 0.08f), MeshParts.Ellipse(new Vector3(0, 0.20f, 0), 0.05f, 0.05f, 20, 0.22f),
                }, 70f);
                for (int side = -1; side <= 1; side += 2)
                {
                    p.Loft(new[]   // Schnauzenpolster und Vorderflossen
                    {
                        MeshParts.Ellipse(new Vector3(side * 0.028f, 0.335f, 0), 0.025f, 0.022f, 12, 0.36f),
                        MeshParts.Ellipse(new Vector3(side * 0.026f, 0.335f, 0), 0.032f, 0.028f, 12, 0.39f),
                        MeshParts.Ellipse(new Vector3(side * 0.024f, 0.335f, 0), 0.012f, 0.012f, 12, 0.415f),
                    }, 70f);
                    p.Box(new Vector3(side * 0.20f, 0.17f, 0.10f), new Vector3(0.13f, 0.018f, 0.08f), Quaternion.Euler(0, side * 25f, side * -22f));
                }
            }, r, Vector3.zero, Palette.Mg3RobotBelly, "Belly", Painted);
            for (int side = -1; side <= 1; side += 2)
                Prims.SetSurface(Prims.Make(PrimitiveType.Sphere, r, new Vector3(side * 0.062f, 0.405f, 0.35f), Vector3.one * 0.05f, Palette.Mg3RobotEye,
                    side < 0 ? "EyeL" : "EyeR"), ArtStyle.Surface.Glossy);
            Prims.Part("sealDark", p =>
            {
                p.Rod(new Vector3(0, 0.352f, 0.405f), new Vector3(0, 0.352f, 0.425f), 0.016f);   // Nase
                for (int i = 0; i < 4; i++)
                {
                    float x = i < 2 ? -0.155f : 0.155f, z = i % 2 == 0 ? -0.16f : 0.14f;
                    p.Rod(new Vector3(x - 0.02f, 0.06f, z), new Vector3(x + 0.02f, 0.06f, z), 0.06f);
                    p.Box(new Vector3(x * 0.8f, 0.10f, z), new Vector3(0.02f, 0.10f, 0.03f));
                }
                // Ladefläche mit niedrigem Rand
                p.Box(new Vector3(0, 0.415f, -0.08f), new Vector3(0.28f, 0.02f, 0.28f));
                for (int side = -1; side <= 1; side += 2)
                {
                    p.Box(new Vector3(side * 0.135f, 0.435f, -0.08f), new Vector3(0.012f, 0.03f, 0.28f), Quaternion.identity, 0.003f);
                    p.Box(new Vector3(0, 0.435f, -0.08f + side * 0.135f), new Vector3(0.28f, 0.03f, 0.012f), Quaternion.identity, 0.003f);
                }
            }, r, Vector3.zero, Palette.Mg3RobotWheel, "Tray", Metal);
            return r.gameObject;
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
