# 03 – Minigames

> Zielgruppe: Siemens-Mitarbeitende **ohne technischen Hintergrund** (siehe [00_Zielgruppe_und_Siemens-Bezug.md](00_Zielgruppe_und_Siemens-Bezug.md)).
> Grundlage: die Minigame-Ideen der Kolleg:innen (Huddle, Schlitten/Fischfang, Fischfabrik).
> Jedes Minigame ist zweigeteilt:
> **„Für Spielende“** beschreibt, was man sieht und tut – ohne Formeln.
> **„Technik (nur Entwicklerteam)“** beschreibt das Modell im Hintergrund. Der Spieler sieht davon nichts, außer im optionalen Modus „Blick unter die Haube“.
> Die Minigames der Smart-City-Erweiterung stehen in [05_Erweiterung_Pingopolis_SmartCity.md](05_Erweiterung_Pingopolis_SmartCity.md), Teil C.
> Rechenschritte (kleinstes Beispiel zum Durchklicken) und Formeln für alle Minigames: [08_Rechenschritte_und_Formeln.md](08_Rechenschritte_und_Formeln.md) (Plan).

## Übersicht

| # | Minigame | Thema | Siemens-Bezug (Vorschlag*) | Kernbotschaft (1 Satz) | Paket |
|---|---|---|---|---|---|
| MG1 | **Huddle** – Die erste Siedlung | Wärme | Schaltschrank: SIMARIS therm, Simcenter 3D | Wer vorher simuliert, weiß, wo es zu warm wird – bevor etwas schmilzt oder kaputtgeht. | **VS** |
| MG2 | **Schlitten** – Der Polar-Express | Strömung | Siemens Mobility: Velaro Novo | Der Computer stellt einen Zug in den Wind, bevor er gebaut wird. | R1 – gebaut, Spec 004 |
| MG2-B | *Bonus:* **Fischfang** – Kühlluft im Schaltschrank | Strömung | Simcenter Flotherm | Der Computer zeigt, wohin die kühle Luft strömt. | optional |
| MG3 | **Fischfabrik** | Prozesse | Tecnomatix Plant Simulation | Eine Fabrik erst im Computer laufen lassen zeigt Staus, bevor sie gebaut ist. | R1 – gebaut, Spec 005 |

VS = Vertical Slice, R1 = Release 1 (Kernspiel).
\* Alle Produkt-Zuordnungen sind Vorschläge und **freigabepflichtig** (siehe Dokument 00, Abschnitt 3).

### Gemeinsames Phasen-Gerüst

| Phase im Spiel | Was der Spieler tut | Darstellung |
|---|---|---|
| **1 Was ist wichtig?** | Wählt aus Karten die Dinge, die das Problem beeinflussen (mit lustigen Ablenkern) | Kartenauswahl, Frieda kommentiert |
| **2 Welche Regel gilt?** | Legt Bild-Symbole auf eine **Waage**: was kommt rein, was geht raus | Waage kippt sichtbar, kein Text-Rechnen |
| **3 Alles hängt zusammen** | Verbindet Teile mit **Fäden** und sieht, wie eine Änderung durchs Netz läuft | Fäden leuchten, Wellen breiten sich aus |
| **4 Der Computer probiert's aus** | Drückt „Simulieren“ und schaut zu | Farben, Pfeile, Figuren bewegen sich |
| **5 Besser machen** | Ändert in 3 Runden mit Budget, vergleicht | Ampel-Bewertung, Sterne |
| **6 So macht's Siemens** | Sieht das echte Siemens-Beispiel und den Satz zum Mitnehmen | Split-Screen, optional Kolleg:innen-Clip |

Pro Minigame ist **eine** Phase der Schwerpunkt (ausführlich spielbar). Die anderen Phasen dauern je 30–60 Sekunden.

**Regeln für alle Minigames:** kein Zeitdruck, kein Scheitern ohne Ausweg (nach 2 Fehlversuchen gibt Frieda einen Tipp, nach 3 eine Lösungshilfe), nur Maus/Touch, Ergebnis immer als Ampel + Sterne statt Zahlenkolonnen.

**Nach dem Interview mit Stefan (Dez. 2026, [09_Nutzer-Interviews.md](09_Nutzer-Interviews.md), Spec 006 – geplant):**
- **Phasenleiste + ein Ziel:** Oben die sechs Schritte (erledigt ✓ / jetzt / später), darunter genau ein Ziel in einem Satz. Jeder erledigte Schritt: Häkchen + Ton (M5).
- **Erst tun, dann erklären:** höchstens 3 Sprechblasen am Stück; Erklärung nach der Handlung (M6, docs/00 Regel 8).
- **Klaras Kostenbuch:** je Minigame eine Zeile „im Computer geändert“ ↔ „nach dem Bau umgebaut“ (Kalles Versuch). Im Hub die Summe über alle Minigames (M4).
- **Erkenntnis nach den Sternen:** ZWILLI nennt eine Sache, nach der der Spieler nicht gefragt hat – Simulation ist mehr als Ja/Nein (M8).
- **Freies Ausprobieren nach ★:** weitere Varianten ohne Rundenlimit, Bestwert bleibt (M9).

---

## MG1 – Huddle (Wärme) — *Vertical Slice*

**Storyline:** Früher rückten die Pinguine bei jedem Sturm im Huddle zusammen. Jetzt hat Frieda ein Stromnetz mit Laternen gebaut – und die Kolonie gründet ihre erste Siedlung.
**Siemens-Bezug:** Schaltschrank des Stromnetzes: thermische Simulation der Komponenten, damit keine Schäden durch Überhitzung entstehen (SIMARIS therm, Simcenter 3D – Vorschlag).
**Auftrag (Frieda):** „Die Laternen geben Licht und Wärme. Bau mit ihnen eine Siedlung, in der es gemütlich ist – aber nichts schmilzt!“
**Kalles Versuch:** Laternen direkt zwischen alle Iglus → die Iglus zerlaufen zu Schmelzwasser. Das passiert **draußen auf der Scholle, in echt** (kein Raster, kein ZWILLI, Kamera auf Augenhöhe), bevor es ins Labor geht. Im Labor ist das Brett erkennbar ZWILLIS Bildschirm (dunkler Rahmen, Leuchtkante, Beschriftung „ZWILLI – die Siedlung im Computer“). In Schritt 4 steht das Foto von draußen neben der Rechnung.

### Für Spielende

**Die erste Siedlung:**
Die Siedlung ist ein Raster aus Feldern auf dem Eis. Bausteine: **Iglu**, **Industrie-Laterne** (Licht + Abwärme), **Schneewall** (Windschutz), **Eisfläche**, **Weg**.

1. **Was ist wichtig?** Karten: Laternen-Wärme ✔, Abstand ✔, Wind ✔, Schneewall ✔ – *Farbe der Iglus* ✘, *Musik im Dorf* ✘.
2. **Welche Regel gilt?** Ein Iglu als Waage. Rein: Wärme von Laternen und warmen Nachbarn. Raus: Wind und Kälte. Kippt die Waage zu weit nach „warm“, tropft das Iglu.
   **Danach – „Zwei Felder: Laterne und Iglu“ (Rechenschritt):** Die Waage bekommt Zahlen. Auf dem Brett liegen nur zwei Felder, eine Laterne und ein Iglu, beide so kalt wie die Luft. Die Laterne geht an. Eine Rechentafel zeigt je Feld *vorher + selbst + vom Nachbarn − an den Wind = neu*. Der Spieler klickt „Nächster Zeitschritt“, die Zeilen füllen sich von links nach rechts, das Iglu färbt sich von blau nach grün.
   - Nach dem ersten Schritt: Was das Iglu bekommt, gibt die Laterne ab – beim Weitergeben geht keine Wärme verloren, nur an den Wind.
   - Nach 6 Schritten: Jeder Schritt bringt weniger. **Aha:** Irgendwann ändert sich fast nichts mehr – das ist der **Gleichgewichtspunkt**. Den sucht der Computer gleich für die ganze Siedlung (fast 600 Felder auf einmal) – Brücke zu Schritt 3 und Schritt 5.
   - Notizbuch: „Zeitschritt“. Bis 18.10.2026 stand diese Tafel als Zwei-Pinguine-Beispiel im Prolog „Der letzte Huddle“; Prolog und Akku-Transfer sind entfallen.
3. **Alles hängt zusammen (Schwerpunkt) – „Die Wärmewelle“:** Auf dem Brett eine Laterne, zwei Iglus nah dran (2 Felder), zwei weiter weg (4 Felder). Der Spieler klickt dreimal „Nächster Schritt“: Das Wärmebild breitet sich von der Laterne aus, über jedem Iglu steht die Temperatur. Das nahe Iglu wird sofort wärmer, beim fernen tut sich erst später etwas – und weniger. **Aha:** Jedes Feld tauscht Wärme nur mit seinen direkten Nachbarn, trotzdem hängt alles zusammen; auf jedem Feld geht ein Teil an den Wind, darum zählt der Abstand. Dann „Bis zum Gleichgewicht“: ZWILLI rechnet weiter, bis sich nichts mehr ändert, für alle 576 Felder auf einmal (über 1.100 Nachbarschaften je Schritt). Bis 19.10.2026 zog man hier Wärmefäden von Hand – ohne sichtbare Wirkung, darum ersetzt.
   Im Bauen (Schritt 5) gibt es neben dem Radierer das Werkzeug **„Verschieben“** (antippen, absetzen oder ziehen); im ganzen Minigame lässt sich **zoomen** (Mausrad, Touchpad, zwei Finger, + und −).
4. **Der Computer probiert's aus:** Ein Wärmebild legt sich über die Siedlung. Blau = zu kalt, grün = gemütlich, rot = schmilzt. Zu warme Iglus sacken sichtbar zusammen – mit Pfütze.
5. **Besser machen (Schwerpunkt) – „Der Gleichgewichtspunkt“:** 3 Runden. Strom-Budget für Laternen. Iglus, Laternen und Schneewälle verschieben, neu simulieren. Ziel: **möglichst viele Iglus**, die gemütlich sind und nicht schmelzen.
6. **So macht's Siemens:** Wärmebild der Siedlung neben dem Wärmebild eines echten Schaltschranks.

**Nach dem Interview mit Stefan (Spec 006, Paket A umgesetzt am 09.12.2026, noch nicht im Editor gespielt):**
- **ZWILLIS Modell entsteht (M2):** Eine kleine Anzeige „Modell der Siedlung“ füllt sich in Schritt 1–3 (Was ist wichtig ✓ · Regel ✓ · Zusammenhänge ✓); ZWILLI flackert dabei weniger. Danach: „Modell fertig – das Lernen war Arbeit, jetzt rechne ich jede Siedlung in Sekunden.“ In Schritt 5 zählt die Anzeige „Varianten ausprobiert: n“, Klara: „Die erste Rechnung war teuer. Jede weitere kostet fast nichts.“
- **Modell abgleichen mit Theo (M3), am Ende von Schritt 4 nach „Was wäre, wenn“:** Theo hat an den vier Iglus der Was-wäre-wenn-Siedlung gemessen (bei Kalle ist alles geschmolzen, dort gibt es nichts zu messen). ZWILLI rechnet die Siedlung mit drei Windstärken (Kärtchen: schwach, mittel, stark). Der Spieler wählt; über jedem Iglu stehen Theos Messung und ZWILLIS Rechnung. Nur „stark“ passt (jedes Iglu höchstens 1 Grad daneben), „mittel“ liegt im Schnitt gut 3 Grad, „schwach“ über 11 Grad daneben. Aha: „Der Computer rechnet nur so gut, wie die Werte, die man ihm gibt. Darum vergleicht man mit einer Messung.“ Notizbuch: „Modell abgleichen“ (unter der Haube: Kalibrierung, Validierung). Die Abgleich-Siedlung ist nicht die Lösung aus Schritt 5 (Learning 5 der Retro). Theos Messwerte stehen als Daten im Level-JSON (`calibration`), nicht aus dem Modell gerechnet.
- **Kostenbuch (M4):** Kalles geschmolzene Iglus stehen als Umbau im Kostenbuch („drei Tage Bauzeit je Iglu“), jede Runde in Schritt 5 als „im Computer geändert: fast nichts“.

**Optional, später – zweite Simulationsrunde mit Hügeln (Wunsch von Jona, 18.10.2026):** Die Schneewälle bleiben wie sie sind. In einer zusätzlichen, freiwilligen Runde liegen feste Hügel/Berge im Gelände, die man nicht bebauen und nicht verschieben kann. Wer plant, nutzt ihren Windschatten. Modellidee: Windschatten wächst mit der Höhe (kleiner Hügel ≈ 3 Felder, Berg ≈ 6), Rechnung bleibt linear. Bezug zum Schaltschrank: Gehäuse und Lüftung sind vorgegeben, man ordnet die Bauteile geschickt an. Noch nicht umgesetzt.

**Die Übersetzung im Transfer-Screen:**

| In der Siedlung | Im Schaltschrank |
|---|---|
| Laterne gibt Abwärme ab | Elektrische Bauteile werden im Betrieb warm |
| Iglu schmilzt ab 0 °C | Bauteile nehmen ab einer Höchsttemperatur Schaden |
| Abstand, Schneewälle, Anordnung | Anordnung der Bauteile, Lüftung, Abstände |
| Möglichst viele Iglus auf der Fläche | Möglichst viele Bauteile auf engem Raum – ohne Überhitzung |

Ehrlich vereinfacht: Im Schaltschrank zählt vor allem die Obergrenze („nicht zu heiß“). Die Untergrenze („gemütlich warm“) ist eine Spiel-Zutat.

- **Bewertung:** Ampeln für „Iglus gemütlich“ und „Nichts schmilzt“. ★ Ziel-Anzahl Iglus erreicht, ★★ dabei kein Iglu geschmolzen, ★★★ zusätzlich unter 80 % Strom-Budget („sparsam geplant“).
- **Das kannst du jetzt erzählen:** „Bevor ein Schaltschrank gebaut wird, simuliert man, wie warm die Bauteile werden. So geht nichts durch Überhitzung kaputt – und man spart teure Tests.“

### Technik (nur Entwicklerteam)
- **Zwei-Felder-Tafel (Schritt 2):** dieselbe Zellbilanz wie die Siedlung, mit Speicherglied: `C·dT_i/dt = q_i + k (T_j − T_i) − h (T_i − T_luft)`, zwei Zellen, implizites Euler (Zeitdiskretisierung). Eigene, lesbare Werte im Level-JSON (`pairLesson`: q_Laterne 11, k 1, h 0,2, C 10, Δt 40, 6 Schritte): Iglu −30 → −5,8 °C, Gleichgewicht −5 °C. Der Endzustand ist genau die stationäre Bilanz unten für diese zwei Zellen (getestet). Referenz `simref/settlement_pair.py`, C# `SettlementPairLesson`, Golden `pair_settlement`.
- **Wärmewelle (Schritt 3):** Siedlungsmatrix `A, b` mit Speicherglied: `(C/Δt·I + A) T' = C/Δt·T + b`, implizites Euler auf dem ganzen Raster (Level-JSON `wave`: C 4, Δt 10, 3 Schritte von Hand, 20 insgesamt, echter Wind). Endzustand = stationäre Lösung (getestet). Referenz `simref/settlement_wave.py`, C# `SettlementWave`, Golden `wave_settlement`.
- **Siedlung:** 2D-Finite-Volumen-Gitter 24 × 24 (2 m), stationäre Bilanz je Zelle:
  `0 = q_i − h_i (T_i − T_luft) + Σ_N k_ij (T_j − T_i)` → `A·T = b`, A dünnbesetzt, SPD (5-Punkt-Stern) → Conjugate Gradient.
  - `q_i` > 0 nur in Laternen-Zellen; `h_i` klein hinter Schneewällen (Windschutz), groß auf freier Fläche.
  - Lufttemperatur −30 °C. Iglu „gemütlich“ bei −8 °C ≤ T < 0 °C, „schmilzt“ bei T ≥ 0 °C.
  - **Schmelz-Kaskade:** Nach dem Solve werden Iglu-Zellen mit T ≥ 0 °C zu Wasser-Zellen (andere `k`, `h`), dann neuer Solve – bis nichts mehr schmilzt (max. 5 Durchläufe). Bleibt linear, sieht aber dramatisch aus.
- Gleicher CG-Solver wie MG2-B und die Erweiterungs-Minigames Hitzeinsel und Netz-Balance.

---

## MG2 – Schlitten: Der Polar-Express (Strömung)

**Storyline:** Fahrt zum Meer. Tausende Kilometer zu Fuß durch Blizzards? Nicht mehr. Der schnellste Weg vom Iglu-Dorf zum offenen Eismeer führt über Schienen – doch ein normaler Zug kapituliert vor den brutalen Gegenwinden der Tundra.
**Siemens-Bezug:** Siemens Mobility – Züge wie der Velaro Novo werden aerodynamisch optimiert, bevor sie gebaut werden (Beispiel durch Fachbereich zu bestätigen).
**Auftrag (Tilda):** „Mein Schlitten-Zug kommt gegen den Wind nicht an. Mach ihn windschnittig!“
**Kalles Versuch:** Ein riesiger Schlitten mit Motor und flacher Front → er bleibt im Gegenwind fast stehen.

### Für Spielende
Mission: Werde Chefingenieur:in des Polar-Express. Forme Frontpartie und Konturen des Zuges, minimiere Verwirbelungen und bring die gefiederten Passagiere in Rekordzeit an die Küste.

1. **Was ist wichtig?** Karten: Form der Zugnase ✔, Gegenwind ✔, Übergänge zwischen den Wagen ✔ – *Farbe der Lok* ✘, *Anzahl der Fenster* ✘.
2. **Welche Regel gilt?** Bild: „Halt die Hand aus dem Autofenster: flach gegen den Wind drückt es stark, schräg gleitet sie durch.“ Luft verschwindet nicht – sie muss um den Zug herum.
3. **Alles hängt zusammen – „Genau hinschauen kostet Zeit“:** Der Computer teilt die Luft in Kästchen. Spieler wählt grob / mittel / fein. Zwei Anzeigen: „Wie genau?“ und „Wie lange rechnet's?“. Lernmoment: An der Zugnase lohnt sich Genauigkeit.
4. **Der Computer probiert's aus:** Strömungslinien fließen um den Zug. Glatte Linien = gut. Wirbel hinter kantigen Stellen drehen sich sichtbar (rot markiert).
5. **Besser machen (Schwerpunkt):** Spieler formt die Zugnase mit Ziehpunkten und glättet die Wagen-Übergänge. Zielkonflikt: Eine lange, spitze Nase ist windschnittiger, nimmt aber Platz für Passagiere weg. 3 Runden, danach fährt der Zug: Fahrzeit zur Küste und Anzahl Passagiere werden angezeigt (Ampel + Sterne).
6. **So macht's Siemens:** Strömungsbild des Polar-Express neben dem Strömungsbild eines echten Hochgeschwindigkeitszugs.

- **Geplant (Spec 006, M11, erst nach Spieltest):** In Schritt 3 zeigt „grob“ einen Wirbel an der falschen Stelle. Die Rechnung läuft durch, das Bild sieht plausibel aus – und stimmt trotzdem nicht. Ergänzt den Abgleich aus MG1 um die rechnerische Seite („Rechnen ist nicht dasselbe wie richtig rechnen“).
- **Bewertung:** ★ Küste erreicht in Ziel-Fahrzeit, ★★ dabei genug Plätze für alle Passagiere, ★★★ Bestzeit-Bereich („windschnittig geplant“).
- **Das kannst du jetzt erzählen:** „Bevor ein Zug gebaut wird, lässt man im Computer Luft um ihn strömen. So wird er windschnittig, schneller und braucht weniger Energie – ohne teure Tests im Windkanal.“

### Technik (nur Entwicklerteam)
- **2D-Lattice-Boltzmann (D2Q9, BGK)** im Längsschnitt des Zuges, Kanal 160 × 64 (fein) / 80 × 32 (grob), niedrige Reynolds-Zahl (im Spiel ehrlich als Vereinfachung benannt).
  - Warum nicht Potentialströmung (wie im alten Entwurf)? Sie liefert keinen Luftwiderstand und keine Wirbel – genau die braucht dieses Minigame.
- Geometrie: Zugnase als Bézier-Kurve mit 4 Ziehpunkten → Hindernis-Maske, Bounce-Back-Ränder.
- Luftwiderstand per Momentum-Exchange; Fahrzeit aus 1D-Modell `F_Zug = F_Widerstand(v)` → Endgeschwindigkeit → Fahrzeit = Strecke / v.
- Steppable: mehrere LBM-Schritte pro Frame, ganzer Lauf als Zeitraffer ≤ 10 s; Ziel ≤ 4 ms pro Frame in WebGL.
- Python-Referenz (numpy-LBM) erzeugt Golden Files für Widerstand typischer Formen; Toleranz 1e-4 relativ.

---

## MG2-B – Fischfang: Kühlluft im Schaltschrank (Bonus, optional)

Die zweite Option von der Loop-Seite für „Schlitten oder Fischfang“. Setzt MG1 fort: Frieda baut einen Schaltschrank für die Kühlhalle der Fischer – die Bauteile darin werden warm, und Lüfter sollen sie kühlen.
**Siemens-Bezug:** Strömungs- und Wärmesimulation von Elektronik und Schaltschränken (Simcenter Flotherm – Vorschlag).

### Für Spielende
Spieler platziert Lüfter, Lüftungsschlitze und Bauteile im Schrank. Die Simulation zeigt, wohin die kühle Luft strömt und wo sich warme Luft staut. Ziel: Alle Bauteile bleiben unter ihrer Höchsttemperatur.
- **Das kannst du jetzt erzählen:** „Mit Simulation sieht man, wohin die Kühlluft in einem Gerät strömt – so plant man die Lüftung, bevor es heiß wird.“

### Technik (nur Entwicklerteam)
Gleicher LBM-Kern wie MG2, ergänzt um Temperatur als mitgeführte Größe (Advektion-Diffusion, zweite Verteilungsfunktion). Wird erst nach Release 1 entschieden (siehe Dokument 01, offene Entscheidung 1).

---

## MG3 – Fischfabrik (Prozesse)

**Storyline:** Eine Fischfabrik bauen. Der Polar-Express bringt Fischerpinguine an die Küste, die Kutter liefern Fisch – jetzt muss er verarbeitet werden.
**Siemens-Bezug:** Digital Industries – Fabrikplanung mit Digitalem Zwilling (Tecnomatix Plant Simulation).
**Auftrag (Olaf):** „Die Kutter liefern, der Zug bringt Nachschub, aber die Kisten stapeln sich – und das Sushi für die Siedlung kommt zu spät!“
**Kalles Versuch:** Doppelt so viele Robo-Robben → sie stehen sich gegenseitig im Weg.

### Für Spielende
1. **Was ist wichtig? (Schwerpunkt):** Spieler baut die Fabrik aus Bausteinen: Anlegestelle, Kühlregal, Sortier-, Filetier- und Verpackungsstation, Förderband, Robo-Robben, Verladung zum Polar-Express. Wie ein kleines Aufbauspiel.
2. **Welche Regel gilt?** Bild: „Je länger etwas wartet, desto voller wird das Lager.“ (Supermarkt-Kassen-Vergleich)
3. **Alles hängt zusammen:** Pfeile zeigen den Weg des Fischs von Station zu Station.
4. **Der Computer probiert's aus:** Eine Schicht läuft im Zeitraffer (60 s). Wo es sich staut, wachsen Kistenstapel, die Station blinkt.
5. **Zufall (Schwerpunkt) – „Die Möwen-Frage“:** Die Kutter kommen nicht pünktlich, Maschinen machen mal Pause, Möwen klauen Fisch. Knopf „Noch ein Tag“ → gleicher Plan, anderes Ergebnis. Knopf „10 Tage simulieren“ zeigt gute und schlechte Tage als Balken. Lernmoment: Ein einziger Testlauf reicht nicht.
6. **Besser machen:** Mit Budget den Engpass finden und beheben.
7. **So macht's Siemens:** Die Fabrik des Spielers neben dem Digitalen Zwilling einer echten Fertigungslinie.

- **Geplant (Spec 006, M7, erst nach Spieltest) – „Planen vor dem Bauen“:** Solange die Fabrik nur auf ZWILLIS Bildschirm steht, kostet Umstellen nichts. Mit dem Knopf „Halle bauen“ werden die Stationen fest; jede spätere Änderung kostet Umbau-Budget und einen Tag Stillstand, und Wände lassen sich nicht mehr verschieben. Klara trägt beides ins Kostenbuch ein. Kalles Wendepunkt: „Hätte ich nur vorher gerechnet – jetzt steht die Halle schon.“
- **Bewertung:** ★ Sushi im Schnitt pünktlich, ★★ kaum verdorbener Fisch, ★★★ **auch an schlechten Tagen** pünktlich („robust geplant“).
- **Das kannst du jetzt erzählen:** „Bevor eine Fabrik gebaut oder umgebaut wird, lässt man sie im Computer laufen. So findet man Engpässe früh und spart teure Umbauten.“

### Technik (nur Entwicklerteam)
Ereignisdiskrete Simulation (Event-Heap). Quellen: Kutter mit Exponential-Ankünften, Polar-Express im festen Takt (Takt optional aus dem MG2-Ergebnis abgeleitet). Stationen: Dreiecks-/Normalverteilung, Störungen MTBF/MTTR; Puffer mit Kapazität; Robo-Robben mit Wegreservierung; Möwen als zufälliger Verlust. PCG32-Seeds, 10 Replikationen, intern Mittelwert + 90 %-Konfidenzintervall (★★★ = Untergrenze ≥ Ziel). KPIs: Durchsatz, Durchlaufzeit, Auslastung, Verderb.
Derselbe Kern wird in der Erweiterung für MG04 Smart Harbor wiederverwendet.

---

## Transfer-Karte „So macht's Siemens“ (Inhaltsvorgabe)

| Feld | Vorgabe |
|---|---|
| Überschrift | Alltagssprache, z. B. „Was du gemacht hast, macht Siemens für Fabriken auf der ganzen Welt“ |
| Siemens-Geschäft | z. B. „Siemens Digital Industries“ |
| Bild/Video | freigegebenes Material, Quellenangabe |
| Text | max. 60 Wörter, keine Abkürzungen ohne Erklärung |
| Kundennutzen | 1–3 Stichpunkte in Business-Sprache (Zeit, Kosten, Risiko, Energie/CO₂) |
| Produktname | dezent, als Zusatzinfo („Software: Tecnomatix Plant Simulation“) |
| Siemens-Stimme | optionaler 30–45-s-Clip einer Kollegin / eines Kollegen |
| „Das kannst du jetzt erzählen“ | genau ein Satz |
| Mehr erfahren | optionaler Intranet-Link |
| Freigabe | Fachbereich, Kommunikation, Datum (Pflichtfeld, sonst wird die Karte nicht gebaut) |
