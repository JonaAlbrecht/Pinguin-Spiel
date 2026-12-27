using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SFE.Game
{
    /// <summary>Rolle eines Knopfs. Die Farben dazu stehen in <see cref="Palette.ButtonColors"/>.</summary>
    public enum ButtonLook
    {
        /// <summary>Der eine Knopf, mit dem es weitergeht.</summary>
        Primary,
        /// <summary>Alles andere: hell mit Rahmen.</summary>
        Secondary,
        /// <summary>Notizbuch, Beispiele: Hilfen neben dem Spiel.</summary>
        Side,
        /// <summary>Werkzeug auf einer dunklen Leiste.</summary>
        Tool,
        /// <summary>Gerade gewählt (Karte, Werkzeug, Einstellung).</summary>
        Selected,
        /// <summary>Nicht gewählte Hälfte einer Auswahl, ohne eigenen Rahmen.</summary>
        Option,
        /// <summary>Richtige Antwort, mit Haken.</summary>
        Right,
        /// <summary>Falsche Antwort, mit Kreuz.</summary>
        Wrong,
    }

    /// <summary>
    /// Knopf mit runden Ecken, Rahmen und Symbol. Zeigen, Drücken und Sperren ändern Fläche und Schrift zusammen,
    /// darum bleibt die Schrift in jedem Zustand lesbar. Erzeugt von <see cref="UIKit.Button"/>.
    /// </summary>
    public sealed class UiButton : Button
    {
        private const float PadX = 12f, PadY = 6f, Gap = 10f;

        private Image _fill, _edge, _icon;
        private Text _label;
        private Palette.ButtonStyle _style;
        private bool _fixed, _above, _marked;
        private float _iconSize;

        public void Setup(Image fill, Image edge, Image icon, Text label, ButtonLook look, Icon symbol, bool above)
        {
            transition = Transition.None;
            targetGraphic = fill;
            _fill = fill;
            _edge = edge;
            _icon = icon;
            _label = label;
            _above = above;
            _iconSize = above ? ArtStyle.Ui.ToolIcon : Mathf.Max(24f, label.fontSize * 1.1f);
            SetIcon(symbol);
            SetLook(look);
        }

        public void SetLook(ButtonLook look)
        {
            // Antworten sollen ihre Farbe behalten, wenn danach alle Knöpfe gesperrt werden.
            _fixed = look == ButtonLook.Right || look == ButtonLook.Wrong;
            if (_fixed) Mark(look == ButtonLook.Right ? Icon.Check : Icon.Cross);
            _style = Palette.ButtonColors(look);
            Paint(currentSelectionState);
        }

        /// <summary>Eigene Farbe mit Bedeutung (Kärtchen auf der Waage: warm oder kalt).</summary>
        public void SetColors(Color fill, Color ink)
        {
            _fixed = true;
            _style = new Palette.ButtonStyle(fill, fill, ink, fill, fill);
            Paint(currentSelectionState);
        }

        public void SetIcon(Icon symbol)
        {
            _icon.enabled = symbol != Icon.None;
            if (symbol != Icon.None) _icon.sprite = UiShapes.Symbol(symbol);
            Arrange();
        }

        /// <summary>Haken oder Kreuz am linken Rand. Die Schrift bleibt dabei stehen, sonst springt sie bei jedem Klick.</summary>
        public void Mark(Icon symbol)
        {
            _marked = true;
            SetIcon(symbol);
        }

        public void SetLabel(string text)
        {
            _label.text = text;
            Arrange();
        }

        protected override void DoStateTransition(SelectionState state, bool instant) => Paint(state);

        private void Paint(SelectionState state)
        {
            if (_fill == null) return; // Unity ruft das schon beim Anlegen auf, vor Setup
            // Nur der eigene Sperrzustand wird grau. Sperrt ein Dialog die ganze Leiste, blendet die CanvasGroup sie ab.
            bool off = !interactable && !_fixed;
            var s = off ? Palette.ButtonBlocked : _style;
            _fill.color = off || !IsInteractable() ? s.Fill
                : state == SelectionState.Pressed ? s.Press
                : state == SelectionState.Highlighted ? s.Hover : s.Fill;
            _edge.color = s.Edge;
            _label.color = _icon.color = s.Ink;
        }

        /// <summary>
        /// Nach einem Klick bleibt der Knopf für Unity „ausgewählt“ und meldete Zeigen und Drücken nicht mehr.
        /// Ohne Mauszeiger darüber soll er aussehen wie vorher.
        /// </summary>
        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
                EventSystem.current.SetSelectedGameObject(null);
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            Arrange();
        }

        /// <summary>Symbol und Schrift als eine Gruppe in die Mitte; bei Werkzeugen steht das Symbol über der Schrift.</summary>
        public void Arrange()
        {
            if (_label == null || _icon == null) return;
            var size = ((RectTransform)transform).rect.size;
            var text = _label.rectTransform;
            var icon = _icon.rectTransform;
            if (!_icon.enabled)
            {
                UIKit.Place(text, 0, 0, 1, 1, PadX, PadY, PadX, PadY);
                return;
            }
            var middle = new Vector2(0.5f, 0.5f);
            var square = new Vector2(_iconSize, _iconSize);
            float edge = 14f + _iconSize / 2f;
            if (_label.text.Length == 0)
            {
                UIKit.PlaceFixed(icon, middle, Vector2.zero, square);
            }
            else if (_marked)
            {
                UIKit.Place(text, 0, 0, 1, 1, PadX, PadY, PadX, PadY);
                bool card = size.y >= 120f; // hohe Karte: in die Ecke, flacher Knopf: links in die Mitte
                UIKit.PlaceFixed(icon, new Vector2(0, card ? 1f : 0.5f), new Vector2(edge, card ? -edge : 0f), square);
            }
            else if (_above)
            {
                UIKit.PlaceFixed(icon, new Vector2(0.5f, 1), new Vector2(0, -8f - _iconSize / 2f), square);
                UIKit.Place(text, 0, 0, 1, 1, 4f, 5f, 4f, 10f + _iconSize);
            }
            else
            {
                float room = Mathf.Max(0f, size.x - 2f * PadX - _iconSize - Gap);
                float width = Mathf.Min(Mathf.Ceil(_label.preferredWidth) + 2f, room);
                UIKit.PlaceFixed(icon, middle, new Vector2(-(width + Gap) / 2f, 0), square);
                UIKit.PlaceFixed(text, middle, new Vector2((_iconSize + Gap) / 2f, 0), new Vector2(width, Mathf.Max(0f, size.y - 2f * PadY)));
            }
        }
    }

    /// <summary>Zieht ein Bild aus <see cref="UiShapes.Raised"/> nach außen, damit der Schatten neben der Fläche liegt.</summary>
    public sealed class UiShadow : BaseMeshEffect
    {
        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            var c = graphic.rectTransform.rect.center;
            const float pad = ArtStyle.Ui.ShadowSpread;
            var v = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                v.position += new Vector3(v.position.x < c.x ? -pad : pad, v.position.y < c.y ? -pad : pad, 0);
                vh.SetUIVertex(v, i);
            }
        }
    }
}
