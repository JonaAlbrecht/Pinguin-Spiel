using System;
using UnityEngine;
using UnityEngine.UI;

namespace SFE.Game
{
    /// <summary>Bedienelemente und Fenster (ADR-36, Richtung „sachlich“). Maße in <see cref="ArtStyle.Ui"/>, Farben in <see cref="Palette"/>.</summary>
    public static partial class UIKit
    {
        /// <summary>Knopf in einer festen Rolle, auf Wunsch mit Symbol (<paramref name="above"/>: über der Schrift, für Werkzeuge).</summary>
        public static Button Button(Transform parent, string label, Action onClick, ButtonLook look = ButtonLook.Primary, int fontSize = 30,
            Icon icon = Icon.None, bool above = false)
        {
            var fill = Round(Panel(parent, Color.white, "Button"), ArtStyle.Ui.ButtonRadius);
            var b = fill.gameObject.AddComponent<UiButton>();
            var edge = Decor(fill.transform, UiShapes.Outline(ArtStyle.Ui.ButtonRadius), Color.white, "Edge");
            Fill(edge.rectTransform);
            var symbol = Decor(fill.transform, null, Color.white, "Icon");
            symbol.type = Image.Type.Simple;
            var t = Label(fill.transform, label, fontSize, Palette.TextLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            b.Setup(fill, edge, symbol, t, look, icon, above);
            if (onClick != null) b.onClick.AddListener(() => onClick());
            return b;
        }

        public static void SetButtonLabel(Button b, string label) => ((UiButton)b).SetLabel(label);
        public static void SetButtonLook(Button b, ButtonLook look) => ((UiButton)b).SetLook(look);
        public static void SetButtonIcon(Button b, Icon icon) => ((UiButton)b).SetIcon(icon);

        /// <summary>Karte zum Ankreuzen: gewählt heißt andere Farbe und Haken.</summary>
        public static void SetChecked(Button b, bool on)
        {
            ((UiButton)b).Mark(on ? Icon.Check : Icon.None);
            SetButtonLook(b, on ? ButtonLook.Selected : ButtonLook.Secondary);
        }

        /// <summary>Gibt einer vorhandenen Fläche runde Ecken.</summary>
        public static Image Round(Image img, int radius = ArtStyle.Ui.SmallRadius)
        {
            img.sprite = UiShapes.Rounded(radius);
            img.type = Image.Type.Sliced;
            return img;
        }

        /// <summary>Helles Fenster mit Schatten; <paramref name="stripe"/> = Streifen in Petrol an der Oberkante (Fenster mit Titel).</summary>
        public static Image Window(Transform parent, string name, bool stripe = true)
        {
            var img = Raise(Panel(parent, Palette.PanelLight, name));
            if (stripe) Fill(Decor(img.transform, UiShapes.TopStripe(ArtStyle.Ui.WindowRadius, ArtStyle.Ui.Stripe), Palette.WindowStripe, "Stripe").rectTransform);
            return img;
        }

        /// <summary>Dunkle Tafel mit runden Ecken (Karten, Hinweise, Legende).</summary>
        public static Image Board(Transform parent, Color color, string name) => Round(Panel(parent, color, name), ArtStyle.Ui.WindowRadius);

        private static Image Raise(Image img)
        {
            img.sprite = UiShapes.Raised(ArtStyle.Ui.WindowRadius);
            img.type = Image.Type.Sliced;
            img.gameObject.AddComponent<UiShadow>();
            return img;
        }

        /// <summary>„Schließen“ als Kreuz oben rechts – zusätzlich zum beschrifteten Knopf unten.</summary>
        public static Button CloseCross(Transform window, Action onClick)
        {
            var b = Button(window, "", onClick, ButtonLook.Option, 24, Icon.Cross);
            PlaceFixed((RectTransform)b.transform, new Vector2(1, 1), new Vector2(-42, -44), new Vector2(52, 52));
            return b;
        }

        /// <summary>Bild ohne Klickfläche.</summary>
        private static Image Decor(Transform parent, Sprite sprite, Color color, string name)
        {
            var img = Panel(parent, color, name);
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Einzelnes Symbol zur Zierde, ohne Klickfläche.</summary>
        public static Image Symbol(Transform parent, Icon icon, Color color) => Picture(parent, UiShapes.Symbol(icon), icon.ToString(), color);

        /// <summary>Bild ohne Klickfläche; ohne Sprite bleibt es unsichtbar.</summary>
        public static Image Picture(Transform parent, Sprite sprite, string name, Color? tint = null)
        {
            var img = Decor(parent, sprite, tint ?? Color.white, name);
            img.type = Image.Type.Simple;
            img.enabled = sprite != null;
            return img;
        }

        // ---------------------------------------------------------------- Ampel, Sterne

        /// <summary>Ampel mit Farbe UND Zeichen, damit sie nicht nur über Farbe lesbar ist. 2 = gut, 1 = knapp, 0 = nicht geschafft.</summary>
        public static Image Lamp(Transform parent, int level, float size)
        {
            var lamp = Decor(parent, UiShapes.Circle(), Color.white, "Lamp");
            lamp.type = Image.Type.Simple;
            var sign = Decor(lamp.transform, null, Color.white, "Sign");
            sign.type = Image.Type.Simple;
            PlaceFixed(sign.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size) * 0.68f);
            lamp.rectTransform.sizeDelta = new Vector2(size, size);
            SetLamp(lamp, level);
            return lamp;
        }

        public static void SetLamp(Image lamp, int level)
        {
            lamp.color = level == 2 ? Palette.Good : level == 1 ? Palette.Warn : Palette.Bad;
            var sign = lamp.transform.GetChild(0).GetComponent<Image>();
            sign.sprite = UiShapes.Symbol(level == 2 ? Icon.Check : level == 1 ? Icon.Bang : Icon.Cross);
            sign.color = level == 0 ? Palette.TextLight : Palette.Text;
        }

        /// <summary>Drei Sterne nebeneinander, <paramref name="bottom"/> Einheiten über der Unterkante des Fensters.</summary>
        public static void Stars(Transform parent, int count, float bottom, float size = 62f)
        {
            for (int i = 0; i < 3; i++)
            {
                var star = Decor(parent, UiShapes.Symbol(Icon.Star), i < count ? Palette.Selected : Palette.StarOff, "Star");
                star.type = Image.Type.Simple;
                PlaceFixed(star.rectTransform, new Vector2(0.5f, 0), new Vector2((i - 1) * size * 1.35f, bottom), new Vector2(size, size));
            }
        }

        // ---------------------------------------------------------------- Schalter, Schieberegler, Auswahl

        /// <summary>Schalter für an und aus, 92 × 48. Der Rückgabewert ist zum Platzieren.</summary>
        public static RectTransform Switch(Transform parent, Func<bool> get, Action<bool> set)
        {
            var track = Round(Panel(parent, Color.white, "Switch"), 24);
            track.rectTransform.sizeDelta = new Vector2(92, 48);
            var knob = Decor(track.transform, UiShapes.Circle(), Palette.ControlKnob, "Knob");
            knob.type = Image.Type.Simple;
            void Show()
            {
                bool on = get();
                track.color = on ? Palette.ControlOn : Palette.ControlOff;
                PlaceFixed(knob.rectTransform, new Vector2(on ? 1 : 0, 0.5f), new Vector2(on ? -24 : 24, 0), new Vector2(38, 38));
            }
            var b = track.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { set(!get()); Show(); });
            Show();
            return track.rectTransform;
        }

        /// <summary>Schieberegler von 0 bis 1 in <paramref name="steps"/> Stufen, 44 hoch; die Breite bestimmt der Aufrufer.</summary>
        public static Slider Slider(Transform parent, float value, int steps, Action<float> set)
        {
            const float knob = 36f, bar = 8f;
            var root = Panel(parent, Color.clear, "Slider"); // unsichtbar, aber ganz klickbar
            root.rectTransform.sizeDelta = new Vector2(300, 44);
            var track = Decor(root.transform, UiShapes.Rounded(4), Palette.ControlOff, "Track");
            Place(track.rectTransform, 0, 0.5f, 1, 0.5f, 0, -bar / 2, 0, -bar / 2);
            var fillArea = Rect(new GameObject("FillArea"), root.transform);
            Place(fillArea, 0, 0.5f, 1, 0.5f, knob / 2, -bar / 2, knob / 2, -bar / 2);
            var fill = Decor(fillArea, UiShapes.Rounded(4), Palette.ControlOn, "Fill");
            Place(fill.rectTransform, 0, 0, 1, 1, -knob / 2);
            var knobArea = Rect(new GameObject("KnobArea"), root.transform);
            Place(knobArea, 0, 0.5f, 1, 0.5f, knob / 2, -knob / 2, knob / 2, -knob / 2);
            var handle = Decor(knobArea, UiShapes.Circle(), Palette.ControlOn, "Knob");
            handle.type = Image.Type.Simple;
            handle.rectTransform.sizeDelta = new Vector2(knob, 0);
            var inner = Decor(handle.transform, UiShapes.Circle(), Palette.ControlKnob, "Inner");
            inner.type = Image.Type.Simple;
            Place(inner.rectTransform, 0, 0, 1, 1, 5, 5, 5, 5);

            var s = root.gameObject.AddComponent<Slider>();
            s.transition = Selectable.Transition.None;
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.minValue = 0;
            s.maxValue = steps;
            s.wholeNumbers = true;
            s.value = Mathf.Round(value * steps);
            s.onValueChanged.AddListener(v => set(v / steps));
            return s;
        }

        /// <summary>Auswahl aus wenigen Möglichkeiten in einem gemeinsamen Rahmen, 56 hoch.</summary>
        public static RectTransform Choice(Transform parent, string[] options, float optionWidth, Func<int> get, Action<int> set)
        {
            const float pad = 4f;
            var frame = Round(Panel(parent, Palette.ButtonColors(ButtonLook.Secondary).Fill, "Choice"), ArtStyle.Ui.ButtonRadius + 2);
            frame.rectTransform.sizeDelta = new Vector2(options.Length * optionWidth + 2 * pad, 56);
            var buttons = new Button[options.Length];
            void Mark()
            {
                int on = get();
                for (int i = 0; i < buttons.Length; i++) SetButtonLook(buttons[i], i == on ? ButtonLook.Primary : ButtonLook.Option);
            }
            for (int i = 0; i < options.Length; i++)
            {
                int choice = i;
                buttons[i] = Button(frame.transform, options[i], () => { set(choice); Mark(); }, ButtonLook.Option, 24);
                PlaceFixed((RectTransform)buttons[i].transform, new Vector2(0, 0.5f), new Vector2(pad + (i + 0.5f) * optionWidth, 0), new Vector2(optionWidth, 56 - 2 * pad));
            }
            var edge = Decor(frame.transform, UiShapes.Outline(ArtStyle.Ui.ButtonRadius + 2), Palette.ButtonColors(ButtonLook.Secondary).Edge, "Edge");
            Fill(edge.rectTransform);
            Mark();
            return frame.rectTransform;
        }

        // ---------------------------------------------------------------- Fortschrittsleiste

        /// <summary>Ein Schritt der Leiste oben: Kreis mit Zahl oder Haken, darunter der Titel, dazwischen Linien.</summary>
        public sealed class Step
        {
            private readonly Image _dot, _check, _line;
            private readonly Text _number, _title;

            public Step(Transform parent, int index, int count, string title)
            {
                float width = 1f / count, middle = (index + 0.5f) * width;
                if (index > 0)
                {
                    _line = Decor(parent, null, Color.white, "Line");
                    _line.type = Image.Type.Simple;
                    Place(_line.rectTransform, middle - width, 1, middle, 1, 24, -25, 24, 22);
                }
                _dot = Decor(parent, UiShapes.Circle(), Color.white, "Dot");
                _dot.type = Image.Type.Simple;
                PlaceFixed(_dot.rectTransform, new Vector2(middle, 1), new Vector2(0, -23), new Vector2(32, 32));
                _number = Label(_dot.transform, (index + 1).ToString(), 19, Palette.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
                Fill(_number.rectTransform);
                _check = Decor(_dot.transform, UiShapes.Symbol(Icon.Check), Palette.Text, "Check");
                _check.type = Image.Type.Simple;
                Place(_check.rectTransform, 0, 0, 1, 1, 5, 5, 5, 5);
                _title = Label(parent, title, count > 6 ? 18 : 21, Palette.PhaseTodo);
                _title.horizontalOverflow = HorizontalWrapMode.Overflow; // nie umbrechen, die Leiste hat nur eine Zeile
                Place(_title.rectTransform, index * width, 0, (index + 1) * width, 0, 2, 3, 2, -33);
                Show(-1, index);
            }

            public void Show(int active, int index)
            {
                bool done = index < active, now = index == active;
                _dot.color = now ? Palette.Selected : done ? Palette.PhaseDone : Palette.PhaseDot;
                _number.enabled = !done;
                _number.color = now ? Palette.Text : Palette.TextLight;
                _check.enabled = done;
                _title.color = now ? Palette.Selected : done ? Palette.PhaseDone : Palette.PhaseTodo;
                _title.fontStyle = now ? FontStyle.Bold : FontStyle.Normal;
                if (_line != null) _line.color = index <= active ? Palette.PhaseDone : Palette.PhaseDot;
            }
        }
    }
}
