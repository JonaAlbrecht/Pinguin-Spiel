# 09 – Nutzer-Interviews und was daraus folgt

> Zweck: Rückmeldungen aus Interviews festhalten, mit dem Stand des Spiels abgleichen und in Maßnahmen übersetzen.
> Jede Maßnahme verweist auf das Dokument, in das sie eingearbeitet ist, und auf die Anforderung in der Spec.
> Neue Interviews bekommen einen eigenen Abschnitt nach demselben Muster: Learnings → Abgleich → Maßnahmen.

---

## Interview 1 – Stefan (Projekt Simulation for Everyone | ST@ND)

Eingearbeitet am 09.12.2026. Die Learnings unten sind die Zusammenfassung aus dem Interview, wörtlich übernommen in den Kernaussagen.

### 1. Learnings

| # | Learning | Kernaussage | Learning fürs Spiel |
|---|---|---|---|
| L1 | **Simulation ist mehr als Knöpfchendrücken** | Simulation braucht physikalisches und numerisches Verständnis. Anwender müssen Ergebnisse deuten und verstehen, warum eine Rechnung klappt oder scheitert. | Zeigen, dass Simulation nicht automatisch richtige Ergebnisse liefert. Modellannahmen, Parameter und Validierung sind entscheidend. |
| L2 | **Hoher Initialaufwand, großer langfristiger Nutzen** | Ein Modell zu erstellen, zu kalibrieren und zu validieren ist aufwendig. Danach sind weitere Varianten vergleichsweise günstig. Simulation liefert mehr als Ja/Nein: Optimierung und neue Erkenntnisse. | Den Unterschied zwischen dem Aufwand für das erste Modell und dem Nutzen wiederholter Simulationen erlebbar machen. |
| L3 | **Frontloading ist ein zentraler Mehrwert** | Simulation gehört möglichst früh in die Entwicklung. Je später eine Änderung, desto teurer, und desto weniger Spielraum bleibt. | Spielende erleben, wie frühe Simulationsentscheidungen spätere Kosten und Probleme vermeiden. |
| L4 | **Motivation durch sichtbaren Fortschritt** | Vorliebe für Aufbau- und Strategiespiele. Kleine, regelmäßige Erfolge und überschaubare Aufgaben motivieren; viele Aufgaben gleichzeitig und lange Phasen ohne sichtbaren Fortschritt demotivieren. | Aufbau- und Strategieelemente mit kurzen Rückmeldungen, klaren Zielen und langsam steigender Schwierigkeit verbinden. |
| L5 | **Learning by Doing statt Wissensvermittlung** | Bekannt sind vor allem interaktive Tutorials, kaum klassische Lernspiele. Selbst ausprobieren und nachvollziehbare Aufgaben sind ein guter Weg. Serien (Streaks) können zusätzlich motivieren. | Simulation über eigene Entscheidungen und Experimente vermitteln, nicht über Erklärtexte. |
| L6 | **Iterativ statt perfektionistisch** | Einfach anfangen, schrittweise weiterentwickeln, keine lange Konzeptphase, früh Rückmeldung holen. | Kleinen spielbaren Kern bauen, früh testen, dann erweitern. |

### 2. Abgleich mit dem Spiel (Stand 21.10.2026, ADR-31)

| # | Was das Spiel schon tut | Lücke |
|---|---|---|
| L1 | Theo misst bei Kalle nach: „Fast so wie gerechnet – aber nicht ganz“ (Lernziel 5). Was-wäre-wenn zeigt, dass ZWILLI mit „fast ohne Wind“ falsch verspricht. MG2 Schritt 3: grobes Raster → ungenaues Bild. Frieda sagt offen „stark vereinfacht“. | Die Spielenden **stellen** nie selbst einen Wert ein und sehen, dass die Vorhersage dann nicht zur Messung passt. Validierung wird gezeigt, nicht gemacht. |
| L2 | ZWILLI flackert weniger, je weiter man kommt. In Schritt 5 kosten Varianten im Computer nichts (Klara: „Im Computer kostet es: nichts“). MG3: „Noch ein Tag“ und „10 Tage simulieren“ sind billige Wiederholungen. | Dass die Schritte 1–3 **das Modell bauen** und dieses Modell danach immer wieder genutzt wird, steht nirgends sichtbar. Man sieht weder „Modell fertig“ noch „schon n Varianten ausprobiert“. |
| L3 | Leitmotiv „Erst simulieren, dann bauen“, Kalles Versuch in echt in jedem Minigame, Klaras Kostenkommentare. | Der Zusammenhang **„je später, desto teurer“** fehlt. Kalles Fehler kostet im Spiel nichts Sichtbares, und es gibt keinen Moment, an dem eine späte Änderung mehr kostet als eine frühe. |
| L4 | Siedlung wächst nach jedem Minigame, Sterne, Ampeln, Notizbuch, Rundenvergleich ab Runde 2, Minigame ≤ 10 Min. | Innerhalb eines Minigames gibt es lange Dialogstrecken, und das Ziel der aktuellen Phase steht nicht dauerhaft im Bild. Kein Fortschrittsanzeiger über die sechs Schritte. |
| L5 | Schritt 3 „Wärmewelle“ zum Durchklicken, Rechentafel per Knopf, Bauen in 3 Runden, „Kurz nachgedacht“. | Viel Erklärung kommt **vor** der Handlung. In MG1 haben 10 von 41 Dialogknoten mehr als 3 Sprechblasen (`pair_intro` 7, `mg1_intro` 6, `kalle_after` 6); MG2 und MG3 sind kürzer (je 2 Knoten mit 4–5). Serien gibt es nicht. |
| L6 | Vertical Slice zuerst, Spieltest am 17.10.2026 hat viel gefunden. | MG2 und MG3 sind gebaut und eingehängt, aber noch **nicht mit der Zielgruppe gespielt** (`.agency/memory/context.md`). Seit dem letzten Spieltest wurde mehr gebaut als getestet. |

### 3. Maßnahmen

Priorität nach PRODUCT_OWNER: (Lernwert × Spaß) / Aufwand. **A** = als Nächstes, klein; **B** = danach; **C** = erst nach einem Spieltest entscheiden.
Anforderungen und Prüfschritte stehen in [Spec 006](../specs/006-v0.3-interview-feedback/spec.md).

| # | Maßnahme | Learning | Prio | Eingearbeitet in |
|---|---|---|---|---|
| M1 | **Spieltest vor neuen Features:** v0.2 + MG2 + MG3 mit 3–5 Personen ohne Technik-Hintergrund spielen lassen, Stefan dazu einladen. Erst danach B- und C-Maßnahmen bauen. | L6 | A | docs/01 §6, Spec 006 §4 |
| M2 | **ZWILLI baut das Modell sichtbar auf:** In MG1 füllt sich über die Schritte 1–3 eine Anzeige „Modell der Siedlung“ (Was ist wichtig ✓ · Regel ✓ · Zusammenhänge ✓). Danach sagt ZWILLI: „Modell fertig – jetzt kann ich jede Siedlung in Sekunden durchrechnen.“ In Schritt 5 zählt die Anzeige „Varianten ausprobiert: n“. | L2, L4 | A | docs/03 MG1, docs/00 LZ4 |
| M3 | **Modell abgleichen (Kalibrieren) mit Theo:** Theo misst an den Iglus der Was-wäre-wenn-Siedlung; der Spieler wählt die Windstärke für ZWILLI aus drei Kärtchen (schwach, mittel, stark). Nur bei der passenden Stärke liegen Rechnung und Messung beieinander. Aha: „Der Computer rechnet nur so gut, wie die Werte, die man ihm gibt.“ | L1 | A | docs/03 MG1, docs/00 LZ5 |
| M4 | **„Je später, desto teurer“ – Klaras Kostenbuch:** Klara führt für jedes Minigame eine einfache Gegenüberstellung: Änderung **im Computer** (fast nichts) ↔ Änderung **nach dem Bau** (Kalles Umbau, z. B. drei Tage Bauzeit pro Iglu). Im Hub zeigt sie die Summe über alle Minigames. | L3 | A | docs/03 alle MG, docs/02 Klara |
| M5 | **Phasenleiste und ein Ziel zur Zeit:** Oben im Minigame eine Leiste mit den sechs Schritten (erledigt / jetzt / später) und darunter genau **ein** Ziel in einem Satz. Jeder erledigte Schritt gibt ein kurzes Erfolgssignal (Ton + Häkchen). | L4 | A | docs/00 §5, docs/03 |
| M6 | **Erst tun, dann erklären:** Höchstens drei Sprechblasen hintereinander, bevor der Spieler wieder etwas tut. Erklärungen kommen nach der Handlung („Was ist da passiert?“), nicht davor. Betrifft heute 14 Dialogknoten (10 in MG1). Automatische Prüfung über die Dialogdaten. | L5 | A | docs/00 §5 Regel 8 |
| M7 | **Planen vor dem Bauen (MG3):** Solange die Halle nur im Computer steht, kostet Umstellen nichts. Mit „Halle bauen“ werden Stationen fest; jede spätere Änderung kostet Umbau-Budget und eine Schicht Stillstand. Wer erst nach dem Bau simuliert, hat weniger Spielraum. | L3 | B | docs/03 MG3 |
| M8 | **Simulation liefert mehr als Ja/Nein:** Nach den Sternen zeigt ZWILLI eine Erkenntnis, die der Spieler nicht gesucht hat (z. B. MG1: „Der Schneewall im Norden bringt mehr als eine zusätzliche Laterne“; MG3: „Die Filetier-Station wartet 40 % der Zeit“). | L2 | B | docs/03 |
| M9 | **Freies Ausprobieren nach dem Ziel:** Hat der Spieler ★ erreicht, kann er ohne Rundenlimit weitere Varianten rechnen (Bestwert bleibt). Zeigt: Das Modell steht, jede Variante ist billig. | L2, L5 | B | docs/01 §5 |
| M10 | **Serien ohne Druck:** „Kurz nachgedacht“-Serie (richtige Antworten hintereinander) und Sterne-Serie über die Minigames. Keine Tages-Serie, solange das Spiel keine Speicherstände über Tage hat und docs/00 „kein Zeitdruck“ gilt. | L5 | C | docs/01 §7 |
| M11 | **Rechengenauigkeit erleben (MG2):** In Schritt 3 zeigt ein zu grobes Raster einen Wirbel an der falschen Stelle; der Spieler sieht, dass die Rechnung „klappt“, aber nicht stimmt. Ergänzt M3 um die numerische Seite von L1. **Stand 09.12.2026:** Das Modell zeigt den größten Wirbel bei grob und fein an derselben Stelle; umgesetzt ist darum die ehrliche Variante – bei grob werden Kalles Kiste und die runde Nase gleich (Spec 006 FB-13). | L1 | C | docs/03 MG2 |

### 4. Was wir bewusst nicht übernehmen

- **Tages-Serien mit Verlust bei Pause:** widerspricht „kein Zeitdruck, jederzeit unterbrechbar“ (docs/00 §1). Serien nur als Bonus, nie als Strafe (M10).
- **Echte Fachbegriffe wie „Kalibrierung“ oder „Validierung“ im Standardspiel:** Im Spiel heißt es „Modell abgleichen“ und „nachmessen“. Die Fachwörter stehen im Glossar und im „Blick unter die Haube“ (docs/00 §5 Regel 1 und 6).
- **Mehr Minigames:** L6 spricht für Testen vor Erweitern. Offene Entscheidung 2 in docs/01 (weiteres Minigame) bleibt bis nach dem Spieltest (M1) zurückgestellt.

### 5. Offene Fragen an Stefan

1. Welche Erfahrung zum Frontloading lässt sich als Beispiel im Transfer-Screen erzählen (freigabepflichtig, docs/00 §3)?
2. Ist „Windstärke abgleichen, bis Rechnung und Messung passen“ eine ehrliche Vereinfachung von Kalibrierung?
3. Bereitschaft, beim Spieltest (M1) mitzuspielen oder zuzuschauen?
