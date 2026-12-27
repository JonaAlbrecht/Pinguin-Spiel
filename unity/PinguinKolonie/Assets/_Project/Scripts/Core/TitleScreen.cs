using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SFE.Game
{
    /// <summary>Titelbild: links Name des Spiels und Start, rechts ein Foto der Kolonie (<see cref="Portraits.Group"/>).</summary>
    public static class TitleScreen
    {
        public static IEnumerator Play(GameRoot root)
        {
            var data = root.Data;
            var layer = new GameObject("Title");
            var rt = UIKit.Rect(layer, root.Hud.Root);
            UIKit.Fill(rt);
            var bg = UIKit.Panel(rt, Palette.TitleBackground, "Background");
            UIKit.Fill(bg.rectTransform);

            var photo = Portraits.Group(1320, 1170);
            var frame = UIKit.Picture(rt, photo, "Photo");
            UIKit.PlaceFixed(frame.rectTransform, new Vector2(1, 0.5f), new Vector2(-540, 60), new Vector2(880, 780));

            // Linke Spalte, 100 vom Rand, 800 breit
            var mark = UIKit.Panel(rt, Palette.WindowStripe, "Mark");
            UIKit.PlaceFixed(mark.rectTransform, new Vector2(0, 0.5f), new Vector2(160, 330), new Vector2(120, 8));
            var title = UIKit.Label(rt, data.Ui("titleMain"), 88, Palette.TextLight, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.PlaceFixed(title.rectTransform, new Vector2(0, 0.5f), new Vector2(500, 190), new Vector2(800, 220));
            var sub = UIKit.Label(rt, data.Ui("titleSub"), 34, Palette.TitleSub, TextAnchor.UpperLeft);
            UIKit.PlaceFixed(sub.rectTransform, new Vector2(0, 0.5f), new Vector2(490, 10), new Vector2(780, 100));
            bool go = false;
            var start = UIKit.Button(rt, data.Ui("startGame"), () => go = true, ButtonLook.Primary, 40, Icon.Play);
            UIKit.PlaceFixed((RectTransform)start.transform, new Vector2(0, 0.5f), new Vector2(310, -125), new Vector2(420, 110));
            var note = UIKit.Label(rt, data.Ui("titleNote"), 24, Palette.TitleNote, TextAnchor.LowerLeft);
            UIKit.Place(note.rectTransform, 0, 0, 1, 0, 100, 50, 100, -140);

            while (!go) yield return null;
            Sfx.Play(Sfx.Sound.Click);
            yield return root.Hud.FadeOut(0.3f);
            Object.Destroy(layer);
            if (photo != null)
            {
                Object.Destroy(photo.texture);
                Object.Destroy(photo);
            }
        }
    }
}
