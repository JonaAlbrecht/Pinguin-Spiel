using System;
using System.Collections.Generic;
using UnityEngine;

namespace SFE.Game
{
    /// <summary>
    /// Fotostudio (ADR-37): baut Figuren weit über der Welt auf, fotografiert sie mit eigener Kamera und räumt sofort wieder ab.
    /// So zeigen Sprechblase und Titelbild dieselben Pinguine wie das Spiel, ohne Bilddateien.
    /// </summary>
    public static class Portraits
    {
        private const int Size = 320;
        private static readonly Vector3 Studio = new Vector3(0f, 400f, 0f);
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        /// <summary>Rundes Porträt einer Sprecherin oder eines Sprechers (Kennung aus der Dialogdatei); null, wenn es keine Figur gibt.</summary>
        public static Sprite Of(string speakerId, Color color)
        {
            if (Cache.TryGetValue(speakerId, out var known) && known != null) return known;
            Sprite made = null;
            Shoot(root =>
            {
                var figure = BuildFigure(root, speakerId);
                if (figure == null) return false;
                figure.transform.localRotation = Quaternion.Euler(0f, 180f + ArtStyle.Portrait.Turn, 0f);
                return true;
            }, (root, cam) =>
            {
                // Ausschnitt vom Scheitel (samt Hut) abwärts, passend zur Größe der Figur
                float top = float.MinValue, scale = root.GetChild(0).localScale.y;
                foreach (var r in root.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y);
                float height = ArtStyle.Portrait.CropHeight * scale;
                Aim(cam, new Vector3(Studio.x, top + ArtStyle.Portrait.Headroom * scale - height / 2f, Studio.z), ArtStyle.Portrait.Pitch, height);
                cam.backgroundColor = Palette.Tint(color, 0.28f);
                made = ToSprite(Photo(cam, Size, Size), Size / 2f);
            });
            Cache[speakerId] = made;
            return made;
        }

        /// <summary>Gruppenbild für den Titel: die Kolonie vor einem Iglu. Der Aufrufer gibt Sprite und Textur wieder frei.</summary>
        public static Sprite Group(int width, int height)
        {
            Sprite made = null;
            Shoot(root =>
            {
                Prims.Make(PrimitiveType.Cylinder, root, new Vector3(0, -0.05f, 0), new Vector3(60f, 0.05f, 60f), Palette.Snow, "Ground");
                Prims.Igloo(root, 2.9f).transform.localPosition = new Vector3(0.05f, 0f, 3.2f);
                Prims.Lantern(root, 1.1f, withLight: false).transform.localPosition = new Vector3(-1.12f, 0f, 1.7f);
                void Stand(Prims.Look look, float x, float z, float yaw)
                {
                    var t = Prims.Penguin(root, look.ToString(), look).transform;
                    t.localPosition = new Vector3(x, 0f, z);
                    t.localRotation = Quaternion.Euler(0f, 180f + yaw, 0f);
                    t.Find("Ring").gameObject.SetActive(false); // Auswahlring gehört ins Spiel, nicht aufs Foto
                }
                Stand(Prims.Look.Kalle, 0.62f, 0.45f, 12f);
                Stand(Prims.Look.Grete, -0.72f, 0.42f, -14f);
                Stand(Prims.Look.Frieda, -0.30f, -0.05f, -8f);
                Stand(Prims.Look.Pip, 0.22f, -0.18f, 4f);
                Stand(Prims.Look.Flocke, 0.70f, -0.42f, 10f);
                return true;
            }, (root, cam) =>
            {
                Aim(cam, Studio + new Vector3(0f, 0.62f, 0f), 4f, 1.72f);
                cam.backgroundColor = Palette.Sky;
                made = ToSprite(Photo(cam, width, height), ArtStyle.Ui.WindowRadius * (width / 880f));
            });
            return made;
        }

        private static GameObject BuildFigure(Transform root, string id)
        {
            if (id == "zwilli") return Hologram.Create(root);
            return Enum.TryParse(id, true, out Prims.Look look) ? Prims.Penguin(root, id, look) : null;
        }

        private static void Shoot(Func<Transform, bool> build, Action<Transform, Camera> take)
        {
            var root = new GameObject("PhotoStudio").transform;
            root.position = Studio;
            // Wolkenschatten gehören in die Landschaft, nicht auf ein Porträt
            var sun = RenderSettings.sun;
            var clouds = sun != null ? sun.cookie : null;
            if (sun != null) sun.cookie = null;
            try
            {
                if (!build(root)) return;
                var cam = new GameObject("PhotoCamera").AddComponent<Camera>();
                cam.transform.SetParent(root, false);
                cam.enabled = false; // zeichnet nur auf Abruf
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.fieldOfView = ArtStyle.Portrait.FieldOfView;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 60f;
                RenderLook.SetupCamera(cam); // gleiche Nachbearbeitung wie im Spiel, sonst frisst der weiße Bauch aus
                take(root, cam);
            }
            finally
            {
                if (sun != null) sun.cookie = clouds;
                root.gameObject.SetActive(false); // Destroy wirkt erst am Ende des Bildes
                Prims.Kill(root.gameObject);
            }
        }

        /// <summary>Kamera so weit weg, dass am Blickpunkt genau <paramref name="height"/> Meter ins Bild passen.</summary>
        private static void Aim(Camera cam, Vector3 target, float pitch, float height)
        {
            cam.transform.rotation = Quaternion.Euler(pitch, 0f, 0f);
            float distance = height / 2f / Mathf.Tan(cam.fieldOfView / 2f * Mathf.Deg2Rad);
            cam.transform.position = target - cam.transform.forward * distance;
        }

        private static Texture2D Photo(Camera cam, int w, int h)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.Default, RenderTextureReadWrite.Default, 4);
            var before = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render(); // Aufwärmen: Schatten und Nachbearbeitung stehen erst ab dem zweiten Bild
            cam.Render();
            cam.targetTexture = null;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Photo", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(rt);
            return tex;
        }

        /// <summary>Rundet die Ecken über die Deckkraft; Radius = halbe Kante ergibt einen Kreis.</summary>
        private static Sprite ToSprite(Texture2D tex, float radius)
        {
            int w = tex.width, h = tex.height;
            var px = tex.GetPixels32();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - w / 2f) - w / 2f + radius);
                    float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - h / 2f) - h / 2f + radius);
                    px[y * w + x].a = (byte)(255f * Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f));
                }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }
    }
}
