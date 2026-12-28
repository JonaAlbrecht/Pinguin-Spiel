using System.Collections;
using System.Collections.Generic;
using SFE.SimCore.Data;
using UnityEngine;
using UnityEngine.UI;

namespace SFE.Game
{
    /// <summary>
    /// Gemeinsame Bildschirm-Elemente: Sprechblasen, Hinweise („Toast“), Phasenleiste, Bildschirm-Blende.
    /// </summary>
    public sealed class Hud
    {
        private readonly GameData _data;
        private readonly MonoBehaviour _host;
        public readonly Canvas Canvas;
        public readonly RectTransform Root;

        private readonly Image _dialogBox;
        private readonly Text _speaker;
        private readonly Text _line;
        private readonly Text _lineCount;
        private readonly Image _speakerStripe, _portraitRing, _portrait;
        private readonly Image _continueChip;
        private bool _advance;

        private readonly Image _toastBox;
        private readonly Text _toastText;
        private float _toastUntil;

        private readonly Image _phaseBar;
        private readonly List<UIKit.Step> _steps = new List<UIKit.Step>();
        private readonly Image _fade;

        private readonly Button _notebookButton;
        private GameObject _notebook;
        private GameObject _popup;
        private readonly List<CanvasGroup> _locked = new List<CanvasGroup>();
        private readonly List<(GameObject go, System.Action onHidden)> _techOnly = new List<(GameObject, System.Action)>();
        private GameState _state;

        public bool DialogOpen => _dialogBox.gameObject.activeSelf;
        public bool NotebookOpen => _notebook != null;
        public bool PopupOpen => _popup != null;
        /// <summary>Solange ein Dialog, das Notizbuch oder ein Pop-up offen ist, ruht das Spiel (Eingabe, Wind, Zeitbalken).</summary>
        public bool Blocking => DialogOpen || NotebookOpen || PopupOpen;
        /// <summary>Wie sehr ZWILLI gerade stottert (0…1); setzt das Minigame je Schritt.</summary>
        public float ZwilliGlitch = 0.6f;

        public Hud(GameData data, MonoBehaviour host)
        {
            _data = data;
            _host = host;
            Canvas = UIKit.CreateCanvas("HUD", 10);
            Root = (RectTransform)Canvas.transform;

            // Phasenleiste oben
            _phaseBar = UIKit.Board(Root, Palette.PanelSoft, "PhaseBar");
            UIKit.Place(_phaseBar.rectTransform, 0.05f, 1, 0.95f, 1, 0, -80, 0, 6);
            SetPhaseTitles(data.Mg1Content.Arr("phases"));
            _phaseBar.gameObject.SetActive(false);

            // Sprechblase unten
            _dialogBox = UIKit.Window(Root, "Dialog");
            UIKit.Place(_dialogBox.rectTransform, 0.09f, 0, 0.91f, 0, 0, 30, 0, -250); // Text so breit wie vor den Porträts: höchstens zwei Zeilen (docs/02)
            _speakerStripe = _dialogBox.transform.Find("Stripe").GetComponent<Image>();
            var btn = _dialogBox.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => _advance = true);
            // Wer spricht: Porträt im Ring, Name und Streifen in der Farbe der Figur
            _portraitRing = UIKit.Picture(_dialogBox.transform, UiShapes.Circle(), "PortraitRing");
            UIKit.PlaceFixed(_portraitRing.rectTransform, new Vector2(0, 0.5f), new Vector2(118, -3), new Vector2(180, 180));
            _portrait = UIKit.Picture(_portraitRing.transform, null, "Portrait");
            UIKit.Place(_portrait.rectTransform, 0, 0, 1, 1, 6, 6, 6, 6);
            _speaker = UIKit.Label(_dialogBox.transform, "", 30, Palette.Text, TextAnchor.UpperLeft, FontStyle.Bold);
            UIKit.Place(_speaker.rectTransform, 0, 0, 1, 1, 236, 0, 32, 20);
            _line = UIKit.Label(_dialogBox.transform, "", 34, Palette.Text, TextAnchor.UpperLeft);
            UIKit.Place(_line.rectTransform, 0, 0, 1, 1, 236, 14, 250, 64);
            // „Weiter »“ als sichtbarer Knopf: Solange jemand spricht, geht es nur hier weiter (Spieltest 17.10.:
            // der blasse Hinweis unten rechts ging neben „Nächster Zeitschritt“ unter). Der Klick zählt für die
            // ganze Sprechblase, der Knopf fängt ihn nicht selbst ab.
            _continueChip = UIKit.Round(UIKit.Panel(_dialogBox.transform, Palette.ButtonColors(ButtonLook.Primary).Fill, "Continue"), ArtStyle.Ui.ButtonRadius);
            _continueChip.raycastTarget = false;
            UIKit.PlaceFixed(_continueChip.rectTransform, new Vector2(1, 0), new Vector2(-130, 42), new Vector2(200, 56));
            var hint = UIKit.Label(_continueChip.transform, data.Ui("continueHint"), 26, Palette.TextLight, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Place(hint.rectTransform, 0, 0, 1, 1, 0, 0, 30, 0);
            var arrow = UIKit.Symbol(_continueChip.transform, Icon.Next, Palette.TextLight);
            UIKit.PlaceFixed(arrow.rectTransform, new Vector2(1, 0.5f), new Vector2(-40, 0), new Vector2(30, 30));
            _lineCount = UIKit.Label(_dialogBox.transform, "", 22, Palette.TextMuted);
            UIKit.PlaceFixed(_lineCount.rectTransform, new Vector2(1, 0), new Vector2(-130, 92), new Vector2(200, 30));
            _dialogBox.gameObject.SetActive(false);

            // Hinweis-Leiste
            _toastBox = UIKit.Board(Root, Palette.Panel, "Toast");
            UIKit.PlaceFixed(_toastBox.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -140), new Vector2(1100, 70));
            var info = UIKit.Symbol(_toastBox.transform, Icon.Info, Palette.PhaseDone);
            UIKit.PlaceFixed(info.rectTransform, new Vector2(0, 0.5f), new Vector2(42, 0), new Vector2(38, 38));
            _toastText = UIKit.Label(_toastBox.transform, "", 28, Palette.TextLight, TextAnchor.MiddleLeft);
            UIKit.Place(_toastText.rectTransform, 0, 0, 1, 1, 74, 4, 24, 4);
            _toastBox.raycastTarget = false;
            _toastBox.gameObject.SetActive(false);

            // Notizbuch und Ton oben rechts (docs/00 Berührungspunkt 4: Notizbuch jederzeit erreichbar)
            _notebookButton = UIKit.Button(Root, data.Ui("notebookButton"), ToggleNotebook, ButtonLook.Side, 24, Icon.Book);
            // Unter der Phasenleiste (y −6…−80), sonst verdeckt der Knopf „6 So macht's Siemens“.
            UIKit.PlaceFixed((RectTransform)_notebookButton.transform, new Vector2(1, 1), new Vector2(-120, -112), new Vector2(210, 50));
            _notebookButton.gameObject.SetActive(false);
            // Einstellungen (Ton, Lautstärke, Tempo, Bild …) statt eines einzelnen Ton-Knopfs – jederzeit erreichbar
            var settings = UIKit.Button(Root, data.Ui("settingsButton"), OpenSettings, ButtonLook.Secondary, 22, Icon.Sliders);
            UIKit.PlaceFixed((RectTransform)settings.transform, new Vector2(1, 1), new Vector2(-120, -170), new Vector2(210, 48));
            Settings.Changed += ApplyTechVisibility;

            // Blende
            _fade = UIKit.Panel(Root, Palette.Fade, "Fade");
            UIKit.Fill(_fade.rectTransform);
            _fade.raycastTarget = false;
        }

        public void Tick()
        {
            Sfx.Tick();
            if (_toastBox.gameObject.activeSelf && Time.time > _toastUntil) _toastBox.gameObject.SetActive(false);
            if (DialogOpen) _continueChip.color = Color.Lerp(Palette.ButtonColors(ButtonLook.Primary).Fill, Palette.ButtonColors(ButtonLook.Primary).Hover,
                0.5f + 0.5f * Mathf.Sin(Time.time * 4f));
            // Gesperrte Bedienelemente: ausgegraut und nicht klickbar, solange ein Dialog oder Fenster offen ist
            bool blocked = Blocking;
            _locked.RemoveAll(g => g == null);
            foreach (var g in _locked)
            {
                g.interactable = !blocked;
                g.alpha = blocked ? 0.45f : 1f;
            }
        }

        /// <summary>Spielt einen Dialogknoten aus dialogue_de.json ab; jede Zeile wartet auf Klick.</summary>
        public IEnumerator Say(string nodeId)
        {
            if (!_data.Dialogue.TryGetValue(nodeId, out var lines))
            {
                Debug.LogWarning("Dialogknoten fehlt: " + nodeId);
                yield break;
            }
            // Immer nur ein Dialog: Startet ein zweiter (z. B. Figur im Hub angeklickt, während der Ablauf spricht),
            // wartet er. Zwei gleichzeitige Dialoge teilten sich _advance – einer blieb dann hängen (QA-Befund).
            while (DialogOpen) yield return null;
            if (NotebookOpen) ToggleNotebook();
            ClosePopup();
            _dialogBox.gameObject.SetActive(true);
            _dialogBox.transform.SetAsLastSibling();
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                ShowSpeaker(line.Speaker);
                _line.text = line.Text;
                PenguinMotion.Speak(line.Speaker, line.Text);
                _lineCount.text = lines.Count > 1 ? _data.Ui("dialogCount", i + 1, lines.Count) : "";
                if (line.Speaker == "zwilli") Sfx.Speak(ZwilliGlitch);
                else Sfx.Play(Sfx.Sound.Click, 0.4f);
                _advance = false;
                yield return null; // die Taste, die den Dialog gestartet hat, blättert nicht gleich weiter
                while (!_advance)
                {
                    if (InputHelper.ConfirmPressed && !PopupOpen) _advance = true;
                    yield return null;
                }
            }
            PenguinMotion.Hush();
            _dialogBox.gameObject.SetActive(false);
            _fade.transform.SetAsLastSibling();
            _closedFrame = Time.frameCount;
        }

        private void ShowSpeaker(string id)
        {
            bool known = _data.Speakers.TryGetValue(id, out var sp);
            var color = known ? sp.Color : Palette.WindowStripe;
            _speaker.text = known ? sp.Name : id;
            _speaker.color = _speakerStripe.color = _portraitRing.color = color;
            _portrait.sprite = Portraits.Of(id, color);
            _portrait.enabled = _portraitRing.enabled = _portrait.sprite != null;
        }

        private int _closedFrame = -10;

        /// <summary>
        /// Gerade eben (diesen oder letzten Frame) ging ein Dialog zu. Dann startet E/Leertaste kein neues Gespräch –
        /// sonst öffnete der Tastendruck, der die letzte Zeile wegklickt, sofort das nächste.
        /// </summary>
        public bool JustClosed => Time.frameCount - _closedFrame <= 1;

        /// <summary>Ab jetzt ist das Notizbuch oben rechts erreichbar.</summary>
        public void EnableNotebook(GameState state)
        {
            _state = state;
            _notebookButton.gameObject.SetActive(true);
        }

        private void ToggleNotebook()
        {
            if (_notebook != null) { Object.Destroy(_notebook); _notebook = null; return; }
            if (_state == null) return;
            Sfx.Play(Sfx.Sound.Click);
            _notebook = new GameObject("Notebook");
            var rt = UIKit.Rect(_notebook, Root);
            UIKit.Fill(rt);
            var shade = UIKit.Panel(rt, Palette.Dim, "Shade");
            UIKit.Fill(shade.rectTransform);
            var page = UIKit.Window(rt, "Page");
            UIKit.PlaceFixed(page.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1100, 800));
            var title = UIKit.Label(page.transform, _data.Ui("notebookTitle"), 40, Palette.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Place(title.rectTransform, 0, 1, 1, 1, 20, -80, 20, 15);

            var sb = new System.Text.StringBuilder();
            sb.AppendLine(_data.Ui("notebookTerms"));
            if (_state.Glossary.Count == 0) sb.Append("–  ").AppendLine(_data.Ui("notebookEmpty"));
            foreach (var g in _state.Glossary) sb.Append("–  ").AppendLine(g);
            sb.AppendLine().AppendLine(_data.Ui("notebookMap", _state.MapCards, GameState.MapCardsTotal));
            if (_state.Takeaway != null)
                sb.AppendLine().AppendLine(_data.Ui("notebookSentence")).Append('„').Append(_state.Takeaway).AppendLine("“");
            sb.AppendLine().Append(_data.Ui("notebookPuddles", _state.Puddles));
            var body = UIKit.Label(page.transform, sb.ToString(), 26, Palette.Text, TextAnchor.UpperLeft);
            UIKit.Place(body.rectTransform, 0, 0, 1, 1, 60, 120, 60, 100);

            var close = UIKit.Button(page.transform, _data.Ui("close"), ToggleNotebook, ButtonLook.Primary, 28);
            UIKit.CloseCross(page.transform, ToggleNotebook);
            UIKit.PlaceFixed((RectTransform)close.transform, new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(280, 80));
            _notebook.transform.SetAsLastSibling();
        }

        /// <summary>
        /// Eigenes Fenster über allem (z. B. „Blick unter die Haube“): abgedunkelter Hintergrund, Titel oben,
        /// „Schließen“ unten. Gibt die Seite zurück; Inhalt mit Anker oben links (0, 1) und negativem y daraufsetzen.
        /// </summary>
        public RectTransform OpenPopup(string title, Vector2 size)
        {
            ClosePopup();
            if (NotebookOpen) ToggleNotebook();
            Sfx.Play(Sfx.Sound.Click);
            _popup = new GameObject("Popup");
            var rt = UIKit.Rect(_popup, Root);
            UIKit.Fill(rt);
            var shade = UIKit.Panel(rt, Palette.Dim, "Shade");
            UIKit.Fill(shade.rectTransform);
            shade.gameObject.AddComponent<Button>().onClick.AddListener(ClosePopup); // Klick daneben schließt
            var page = UIKit.Window(rt, "Page");
            UIKit.PlaceFixed(page.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            var head = UIKit.Label(page.transform, title, 36, Palette.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Place(head.rectTransform, 0, 1, 1, 1, 60, -80, 60, 20);
            var close = UIKit.Button(page.transform, _data.Ui("close"), ClosePopup, ButtonLook.Primary, 26);
            UIKit.CloseCross(page.transform, ClosePopup);
            UIKit.PlaceFixed((RectTransform)close.transform, new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(260, 64));
            _popup.transform.SetAsLastSibling();
            _fade.transform.SetAsLastSibling();
            return page.rectTransform;
        }

        public void ClosePopup()
        {
            if (_popup == null) return;
            Object.Destroy(_popup);
            _popup = null;
        }

        /// <summary>
        /// Das Element (Knopf oder Leiste) ist ausgegraut und nicht klickbar, solange <see cref="Blocking"/> gilt –
        /// so sieht man, dass es gerade nur in der Sprechblase weitergeht. Eigene interactable-Werte bleiben unberührt.
        /// </summary>
        public void LockWhileBlocking(Component element)
        {
            var g = element.GetComponent<CanvasGroup>();
            if (g == null) g = element.gameObject.AddComponent<CanvasGroup>();
            _locked.Add(g);
        }

        /// <summary>
        /// Gehört zum Modus „Blick unter die Haube“ und verschwindet, wenn er in den Einstellungen ausgeblendet wird.
        /// <paramref name="onHidden"/> räumt dazu Offenes weg (z. B. das Technik-Feld der Siedlung).
        /// </summary>
        public void TechOnly(GameObject go, System.Action onHidden = null)
        {
            _techOnly.Add((go, onHidden));
            go.SetActive(Settings.TechButtons);
        }

        private void ApplyTechVisibility()
        {
            _techOnly.RemoveAll(t => t.go == null);
            foreach (var (go, onHidden) in _techOnly)
            {
                go.SetActive(Settings.TechButtons);
                if (!Settings.TechButtons) onHidden?.Invoke();
            }
        }

        private void OpenSettings()
        {
            // Ein Element je Art von Einstellung: an/aus als Schalter, Lautstärke als Schieberegler, Bildqualität als Auswahl.
            var rows = new List<(string label, System.Action<RectTransform, float> build)>
            {
                ("settingSound", (p, y) => SwitchRow(p, y, () => !Settings.Muted, on => Settings.Muted = !on)),
                ("settingVolume", VolumeRow),
                ("settingQuality", (p, y) => AtRow(UIKit.Choice(p, new[] { _data.Ui("settingQualityHigh"), _data.Ui("settingQualityLow") }, 150,
                    () => Settings.HighQuality ? 0 : 1, i => { Settings.ChooseQuality(i == 0); Sfx.Play(Sfx.Sound.Click); }), y)),
                ("settingTech", (p, y) => SwitchRow(p, y, () => Settings.TechButtons, on => Settings.TechButtons = on)),
            };
            if (Settings.FullscreenAvailable)
            {
                // Der Browser schaltet erst nach dem Klick um; bis dahin zeigt der Schalter, was gewählt wurde.
                bool full = Settings.Fullscreen;
                rows.Add(("settingFullscreen", (p, y) => SwitchRow(p, y, () => full, on => Settings.Fullscreen = full = on)));
            }

            const float rowH = 78;
            var page = OpenPopup(_data.Ui("settingsTitle"), new Vector2(1000, 260 + rows.Count * rowH));
            for (int r = 0; r < rows.Count; r++)
            {
                float y = -135 - r * rowH;
                var label = UIKit.Label(page, _data.Ui(rows[r].label), 28, Palette.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.PlaceFixed(label.rectTransform, new Vector2(0, 1), new Vector2(60 + 210, y), new Vector2(420, 60));
                rows[r].build(page, y);
            }
            var note = UIKit.Label(page, _data.Ui("settingsNote"), 22, Palette.TextMuted, TextAnchor.MiddleCenter, FontStyle.Italic);
            UIKit.Place(note.rectTransform, 0, 0, 1, 0, 60, 95, 60, -135);
        }

        private const float SettingsColumn = 520;

        /// <summary>Setzt ein Bedienelement linksbündig in die rechte Spalte der Einstellungen.</summary>
        private static void AtRow(RectTransform control, float y, float x = SettingsColumn)
        {
            control.anchorMin = control.anchorMax = new Vector2(0, 1);
            control.pivot = new Vector2(0, 0.5f);
            control.anchoredPosition = new Vector2(x, y);
        }

        private Text RowText(RectTransform page, string text, float x, float y, float width)
        {
            var t = UIKit.Label(page, text, 24, Palette.Text, TextAnchor.MiddleLeft);
            t.rectTransform.sizeDelta = new Vector2(width, 40);
            AtRow(t.rectTransform, y, x);
            return t;
        }

        private void SwitchRow(RectTransform page, float y, System.Func<bool> get, System.Action<bool> set)
        {
            string Word() => _data.Ui(get() ? "settingOn" : "settingOff");
            var word = RowText(page, Word(), SettingsColumn + 108, y, 100);
            AtRow(UIKit.Switch(page, get, on => { set(on); word.text = Word(); Sfx.Play(Sfx.Sound.Click); }), y);
        }

        private void VolumeRow(RectTransform page, float y)
        {
            RowText(page, _data.Ui("settingQuiet"), SettingsColumn, y, 70);
            var slider = (RectTransform)UIKit.Slider(page, Settings.Volume, Settings.VolumeSteps,
                v => { Settings.Volume = v; Sfx.Play(Sfx.Sound.Click); }).transform; // der Klick ist zugleich die Hörprobe
            slider.sizeDelta = new Vector2(270, 44);
            AtRow(slider, y, SettingsColumn + 72);
            RowText(page, _data.Ui("settingLoud"), SettingsColumn + 356, y, 70);
        }

        public void Toast(string text, float seconds = 3.5f)
        {
            _toastText.text = text;
            // So breit wie der Text; ab 1300 bricht er in eine zweite Zeile um
            _toastBox.rectTransform.sizeDelta = new Vector2(Mathf.Min(1300f, Mathf.Ceil(_toastText.preferredWidth) + 120f), 76f);
            _toastBox.gameObject.SetActive(true);
            _toastBox.transform.SetAsLastSibling();
            _toastUntil = Time.time + seconds;
        }

        /// <summary>Titel der Phasenleiste – jedes Minigame setzt beim Start seine eigenen (<c>phases</c> im Inhalt).</summary>
        public void SetPhaseTitles(List<object> phases)
        {
            foreach (Transform old in _phaseBar.transform) Object.Destroy(old.gameObject);
            _steps.Clear();
            for (int i = 0; i < phases.Count; i++)
                _steps.Add(new UIKit.Step(_phaseBar.transform, i, phases.Count, ((Dictionary<string, object>)phases[i]).Str("title")));
        }

        public void ShowPhases(int activeIndex)
        {
            _phaseBar.gameObject.SetActive(activeIndex >= 0);
            for (int i = 0; i < _steps.Count; i++) _steps[i].Show(activeIndex, i);
        }

        /// <summary>Bildschirm wird gerade dunkel, ist dunkel oder wird wieder hell.</summary>
        public bool Fading => _fade.color.a > 0.001f;

        public IEnumerator FadeOut(float seconds = 0.35f) => FadeTo(1f, seconds);
        public IEnumerator FadeIn(float seconds = 0.35f) => FadeTo(0f, seconds);

        private IEnumerator FadeTo(float target, float seconds)
        {
            _fade.transform.SetAsLastSibling();
            float start = _fade.color.a;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                SetFade(Mathf.Lerp(start, target, t / seconds));
                yield return null;
            }
            SetFade(target);
        }

        private void SetFade(float a)
        {
            var c = _fade.color;
            c.a = a;
            _fade.color = c;
            _fade.raycastTarget = a > 0.5f;
        }

        public Coroutine Run(IEnumerator routine) => _host.StartCoroutine(routine);
    }
}
