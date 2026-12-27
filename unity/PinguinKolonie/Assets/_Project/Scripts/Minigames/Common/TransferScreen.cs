using System.Collections;
using System.Collections.Generic;
using SFE.SimCore.Data;
using UnityEngine;
using UnityEngine.UI;

namespace SFE.Game
{
    /// <summary>
    /// Schritt 6 „So macht's Siemens“ (docs/04 Abschnitt 5.7).
    /// Ohne vollständige Freigabe (approval) wird die Karte deutlich als ENTWURF gezeigt (Frage G-05:
    /// im Prototyp erlaubt). Bis ein freigegebenes Bild da ist (G-02), zeigt die rechte Seite ein
    /// erzeugtes Symbolbild eines Schaltschranks.
    /// </summary>
    public static class TransferScreen
    {
        /// <summary>„So macht's Siemens“ nach MG1: Siedlung neben Schaltschrank.</summary>
        public static IEnumerator Play(GameRoot root) =>
            Play(root, root.Data.TransferCard, root.State.Mg1Snapshot, "transferImageSettlement",
                SwitchgearPlaceholder(), "transferImageSwitchgear", "transfer_after");

        /// <summary>
        /// „So macht's Siemens“ für jedes Minigame: links das Bild des Spielers, rechts das Siemens-Beispiel,
        /// Inhalt aus der Transfer-Karte (<c>Data/Transfer/*.json</c>), danach der Dialog <paramref name="afterNode"/>.
        /// </summary>
        /// <param name="placeholder">Erzeugtes Symbolbild rechts; wird am Ende freigegeben.</param>
        public static IEnumerator Play(GameRoot root, Dictionary<string, object> card, Texture leftImage, string leftCaption,
            Texture2D placeholder, string rightCaption, string afterNode)
        {
            var layer = new GameObject("Transfer");
            var rt = UIKit.Rect(layer, root.Hud.Root);
            UIKit.Fill(rt);
            rt.SetSiblingIndex(0);
            var bg = UIKit.Panel(rt, Palette.Page, "Background");
            UIKit.Fill(bg.rectTransform);

            var ui = root.Data;
            // Bänder von oben (Referenz 1920 × 1080), Ränder 80: Kopf 88–250 · Bilder und Tabelle 268–688 · Text und Nutzen 706–930 ·
            // Erzählsatz und „Weiter“ ab 946. Rechts oben bleibt Platz für Notizbuch und Einstellungen.
            var chip = UIKit.Round(UIKit.Panel(rt, Palette.WindowStripe, "Chip"));
            UIKit.PlaceFixed(chip.rectTransform, new Vector2(0, 1), new Vector2(230, -112), new Vector2(300, 44));
            UIKit.Fill(UIKit.Label(chip.transform, ui.Ui("transferHead"), 26, Palette.TextLight, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform);
            var business = UIKit.Label(rt, card.Str("siemensBusiness"), 24, Palette.TextMuted, TextAnchor.MiddleLeft);
            UIKit.Place(business.rectTransform, 0, 1, 1, 1, 400, -134, 660, 90);
            var headline = UIKit.Label(rt, GameData.Loc(card["headline"]), 40, Palette.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Place(headline.rectTransform, 0, 1, 1, 1, 80, -250, 260, 146);

            if (!IsApproved(card))
            {
                var draft = UIKit.Round(UIKit.Panel(rt, Palette.Draft, "Draft"));
                UIKit.PlaceFixed(draft.rectTransform, new Vector2(1, 1), new Vector2(-452, -112), new Vector2(390, 44));
                var bang = UIKit.Symbol(draft.transform, Icon.Bang, Palette.TextLight);
                UIKit.PlaceFixed(bang.rectTransform, new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(30, 30));
                var dt = UIKit.Label(draft.transform, ui.Ui("transferDraft"), 21, Palette.TextLight, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Place(dt.rectTransform, 0, 0, 1, 1, 40, 0, 8, 0);
            }

            ImageBox(rt, 0f, leftImage, ui.Ui(leftCaption));
            ImageBox(rt, 1f, placeholder, ui.Ui(rightCaption));
            TranslationTable(rt, card, ui);

            var text = UIKit.Window(rt, "Text", stripe: false);
            UIKit.Place(text.rectTransform, 0, 0, 0.5f, 0, 80, 150, 10, -374);
            var body = UIKit.Label(text.transform, GameData.Loc(card["body"]), 24, Palette.Text, TextAnchor.MiddleLeft);
            UIKit.Place(body.rectTransform, 0, 0, 1, 1, 28, 10, 28, 10);

            var gain = UIKit.Window(rt, "Benefits", stripe: false);
            UIKit.Place(gain.rectTransform, 0.5f, 0, 1, 0, 10, 150, 80, -374);
            var gainTitle = UIKit.Label(gain.transform, ui.Ui("transferBenefits"), 24, Palette.TextAccentDark, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Place(gainTitle.rectTransform, 0, 1, 1, 1, 28, -46, 28, 10);
            var benefits = card.Arr("customerBenefits");
            for (int i = 0; i < benefits.Count; i++)
            {
                float y = -64 - i * 34;
                var check = UIKit.Symbol(gain.transform, Icon.Check, Palette.TextAccent);
                UIKit.PlaceFixed(check.rectTransform, new Vector2(0, 1), new Vector2(42, y), new Vector2(28, 28));
                var bn = UIKit.Label(gain.transform, GameData.Loc(benefits[i]), 24, Palette.Text, TextAnchor.MiddleLeft);
                UIKit.Place(bn.rectTransform, 0, 1, 1, 1, 66, y - 17, 28, -y - 17);
            }
            var honesty = UIKit.Label(gain.transform, GameData.Loc(card["honesty"]) + "\n" + ui.Ui("transferSoftware", card.Str("product")), 18,
                Palette.TextMuted, TextAnchor.LowerLeft, FontStyle.Italic);
            UIKit.Place(honesty.rectTransform, 0, 0, 1, 0, 28, 10, 28, -76);

            var take = UIKit.Round(UIKit.Panel(rt, Palette.Card, "Takeaway"), ArtStyle.Ui.WindowRadius);
            UIKit.Place(take.rectTransform, 0, 0, 1, 0, 80, 26, 400, -134);
            var speech = UIKit.Symbol(take.transform, Icon.Speech, Palette.TextAccentDark);
            UIKit.PlaceFixed(speech.rectTransform, new Vector2(0, 0.5f), new Vector2(52, 0), new Vector2(52, 52));
            var takeText = UIKit.Label(take.transform, ui.Ui("transferTakeaway", GameData.Loc(card["takeaway"])), 25,
                Palette.TextAccentDark, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Place(takeText.rectTransform, 0, 0, 1, 1, 96, 6, 20, 6);

            bool done = false;
            var next = UIKit.Button(rt, ui.Ui("next"), () => done = true, ButtonLook.Primary, 32);
            UIKit.PlaceFixed((RectTransform)next.transform, new Vector2(1, 0), new Vector2(-230, 80), new Vector2(300, 90));

            yield return root.Hud.FadeIn();
            while (!done) yield return null;
            Sfx.Play(Sfx.Sound.Click);
            if (card.Has("retrieval")) yield return Recall(root, rt, card.Arr("retrieval"));
            yield return root.Hud.Say(afterNode);
            yield return root.Hud.FadeOut();
            Object.Destroy(layer);
            Object.Destroy(placeholder);
        }

        /// <summary>
        /// „Kurz nachgedacht“: Satz und Geschäftsfeld selbst wiederfinden statt nur lesen (Abnahme-Kriterien docs/00).
        /// Keine Punkte, kein Scheitern: Eine falsche Antwort wird erklärt, dann darf man neu wählen.
        /// </summary>
        private static IEnumerator Recall(GameRoot root, RectTransform parent, List<object> questions)
        {
            var ui = root.Data;
            foreach (var q in questions)
            {
                var question = (Dictionary<string, object>)q;
                var layer = UIKit.Panel(parent, Palette.Dim, "Recall");
                UIKit.Fill(layer.rectTransform);
                var page = UIKit.Window(layer.transform, "Page");
                UIKit.PlaceFixed(page.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100, 700));
                var title = UIKit.Label(page.transform, ui.Ui("recallTitle"), 30, Palette.TextAccent, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Place(title.rectTransform, 0, 1, 1, 1, 20, -70, 20, 15);
                var qText = UIKit.Label(page.transform, GameData.Loc(question["question"]), 36, Palette.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Place(qText.rectTransform, 0, 1, 1, 1, 40, -170, 40, 80);
                var feedback = UIKit.Label(page.transform, ui.Ui("recallHint"), 24, Palette.TextMuted, TextAnchor.MiddleCenter, FontStyle.Italic);
                UIKit.Place(feedback.rectTransform, 0, 0, 1, 0, 40, 30, 40, -110);

                bool right = false;
                var options = question.Arr("options");
                var buttons = new List<Button>();
                for (int i = 0; i < options.Count; i++)
                {
                    var o = (Dictionary<string, object>)options[i];
                    Button b = null;
                    b = UIKit.Button(page.transform, GameData.Loc(o["text"]), () =>
                    {
                        if (right) return; // nach der richtigen Antwort überschreibt kein Klick mehr das „Genau!“
                        feedback.text = GameData.Loc(o["feedback"]);
                        if ((bool)o["correct"])
                        {
                            foreach (var other in buttons) other.interactable = false;
                            UIKit.SetButtonLook(b, ButtonLook.Right);
                            Sfx.Play(Sfx.Sound.Success, 0.5f);
                            right = true;
                        }
                        else
                        {
                            UIKit.SetButtonLook(b, ButtonLook.Wrong);
                            b.interactable = false;
                            Sfx.Play(Sfx.Sound.Wrong, 0.5f);
                        }
                    }, ButtonLook.Secondary, 26);
                    UIKit.PlaceFixed((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(0, -260 - i * 105), new Vector2(900, 90));
                    buttons.Add(b);
                }
                while (!right) yield return null;
                yield return new WaitForSeconds(1.6f);
                Object.Destroy(layer.gameObject);
            }
        }

        private static bool IsApproved(Dictionary<string, object> card)
        {
            if (!card.Has("approval")) return false;
            var a = card.Obj("approval");
            return a.Has("department") && a.Has("communications") && a.Has("date");
        }

        /// <summary>Bild mit Unterschrift, bündig am linken (0) oder rechten (1) Rand.</summary>
        private static void ImageBox(RectTransform parent, float side, Texture tex, string caption)
        {
            var frame = UIKit.Window(parent, "Frame", stripe: false);
            UIKit.PlaceFixed(frame.rectTransform, new Vector2(side, 1), new Vector2(side < 0.5f ? 280 : -280, -478), new Vector2(400, 420));
            var img = new GameObject("Image").AddComponent<RawImage>();
            UIKit.Rect(img.gameObject, frame.transform);
            UIKit.Place(img.rectTransform, 0, 0, 1, 1, 14, 62, 14, 14);
            img.texture = tex;
            img.color = tex != null ? Color.white : Palette.Placeholder;
            var cap = UIKit.Label(frame.transform, caption, 21, Palette.Text, TextAnchor.MiddleCenter);
            UIKit.Place(cap.rectTransform, 0, 0, 1, 0, 10, 4, 10, -58);
        }

        /// <summary>Was im Spiel vorkam (links) und was es bei Siemens bedeutet (rechts), Zeile für Zeile mit Pfeil.</summary>
        private static void TranslationTable(RectTransform parent, Dictionary<string, object> card, GameData ui)
        {
            const float width = 920, height = 420, headHeight = 58, pad = 24, arrow = 60;
            var panel = UIKit.Window(parent, "Translation");
            UIKit.PlaceFixed(panel.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -478), new Vector2(width, height));
            var rows = card.Arr("translation");
            float rowHeight = (height - headHeight - 6) / Mathf.Max(1, rows.Count);
            void Row(string left, string right, float top, float h, int size, FontStyle style)
            {
                var a = UIKit.Label(panel.transform, left, size, Palette.Text, TextAnchor.MiddleLeft, style);
                UIKit.Place(a.rectTransform, 0, 1, 0.5f, 1, pad, -top - h, arrow / 2, top);
                var b = UIKit.Label(panel.transform, right, size, Palette.Text, TextAnchor.MiddleLeft, style);
                UIKit.Place(b.rectTransform, 0.5f, 1, 1, 1, arrow / 2, -top - h, pad, top);
            }
            var band = UIKit.Panel(panel.transform, Palette.TableHead, "Head");
            UIKit.Place(band.rectTransform, 0, 1, 1, 1, 0, -headHeight, 0, ArtStyle.Ui.Stripe);
            Row(TableHead(card, "tableGame", ui.Ui("transferTableGame")), TableHead(card, "tableReal", ui.Ui("transferTableReal")),
                ArtStyle.Ui.Stripe, headHeight - ArtStyle.Ui.Stripe, 25, FontStyle.Bold);
            for (int i = 0; i < rows.Count; i++)
            {
                var row = (Dictionary<string, object>)rows[i];
                float top = headHeight + i * rowHeight;
                if (i > 0)
                {
                    var line = UIKit.Panel(panel.transform, Palette.Placeholder, "Line");
                    UIKit.Place(line.rectTransform, 0, 1, 1, 1, pad, -top - 1, pad, top - 1);
                }
                Row(GameData.Loc(row["game"]), GameData.Loc(row["real"]), top, rowHeight, 23, FontStyle.Normal);
                var to = UIKit.Symbol(panel.transform, Icon.Arrow, Palette.TextAccent);
                UIKit.PlaceFixed(to.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -top - rowHeight / 2), new Vector2(32, 32));
            }
        }

        /// <summary>Spaltenkopf der Übersetzungstabelle aus der Karte („Im Akku“), sonst der allgemeine Text.</summary>
        private static string TableHead(Dictionary<string, object> card, string key, string fallback) =>
            card.Has(key) ? GameData.Loc(card[key]) : fallback;

        /// <summary>Kantenlänge der erzeugten Symbolbilder (v0.1: 96 – auf dem Bildschirm sichtbar verwaschen).</summary>
        private const int Res = 288;

        /// <summary>Platzhalter: Schaltschrank mit warmen Bauteilen in der Farbskala des Spiels.</summary>
        private static Texture2D SwitchgearPlaceholder()
        {
            const int w = 96, h = 96;
            var tex = new Texture2D(Res, Res, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var hot = new[] { new Vector3(30, 70, 9), new Vector3(66, 72, 7), new Vector3(48, 44, 11), new Vector3(28, 20, 6), new Vector3(70, 22, 8) };
            for (int py = 0; py < Res; py++)
            {
                for (int px = 0; px < Res; px++)
                {
                    float x = px * (float)w / Res, y = py * (float)h / Res;
                    double t = -30;
                    foreach (var s in hot)
                    {
                        float d2 = (x - s.x) * (x - s.x) + (y - s.y) * (y - s.y);
                        t += 3.2 * s.z * Mathf.Exp(-d2 / (2f * s.z * s.z));
                    }
                    var c = HeatColors.For(t, -30, -8, 0);
                    bool frameEdge = x < 4 || y < 4 || x >= w - 4 || y >= h - 4;
                    bool shelf = y % 32f < 2f;
                    bool component = false;
                    foreach (var s in hot) if (Mathf.Abs(x - s.x) < s.z * 0.6f && Mathf.Abs(y - s.y) < s.z * 0.9f) component = true;
                    if (frameEdge || shelf) c = Palette.PixelFrame;
                    else if (component) c = Color.Lerp(c, Palette.PixelComponent, 0.45f);
                    tex.SetPixel(px, py, c);
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
