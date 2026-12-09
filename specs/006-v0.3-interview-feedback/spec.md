# Spec 006 – v0.3 „Kleiner Kern, früh getestet“ (Interview-Feedback)

> Status (09.12.2026): **Pakete A, B und C umgesetzt bis auf den Spieltest (FB-01) und FB-08** – auf Wunsch von Jona vor dem Spieltest gebaut („spielen kann ich es selbst“), damit der Spieltest die neue Fassung prüft. Nur kompiliert, nicht im Editor gespielt. FB-13 weicht begründet ab (Abschnitt 6).
> Umsetzungsstand je Anforderung: Abschnitt 6.
> Grundlage: Interview mit Stefan → [docs/09_Nutzer-Interviews.md](../../docs/09_Nutzer-Interviews.md) (Learnings L1–L6, Maßnahmen M1–M11).
> Baut auf Spec 002, 004 und 005 auf; was dort steht, gilt weiter.
> Prüfart: **auto** (pytest / dotnet test / Lint) oder **manuell** (Editor, Spieltest – mit Schritten).

## 1. Ziel

Das Spiel vermittelt drei Erfahrungen aus der Praxis, die bisher nur behauptet oder gar nicht vorkamen:
**Der Computer rechnet nur so gut wie seine Werte** (LZ5), **ein Modell einmal bauen und dann oft nutzen** (LZ4),
**früh simulieren spart** (LZ6, neu). Dazu wird jedes Minigame kleinschrittiger: ein Ziel zur Zeit, oft ein kleiner
Erfolg, erst tun, dann erklären. Umfang bewusst klein (L6): keine neuen Minigames, keine neuen Simulationskerne.

## 2. Umfang

| Paket A – als Nächstes | Paket B – nach dem Spieltest | Paket C – nur wenn der Spieltest es nahelegt |
|---|---|---|
| M1 Spieltest v0.2 + MG2 + MG3 | M7 MG3 „Planen vor dem Bauen“ | M10 Serien |
| M2 ZWILLIS Modell entsteht (MG1) | M8 Erkenntnis nach den Sternen | M11 grobes Raster täuscht (MG2) |
| M3 Modell abgleichen mit Theo (MG1) | M9 freies Ausprobieren nach ★ | |
| M4 Klaras Kostenbuch (alle MG, Hub) | | |
| M5 Phasenleiste + ein Ziel (alle MG) | | |
| M6 höchstens 3 Sprechblasen am Stück | | |

## 3. Anforderungen

### Paket A
| ID | Anforderung | Prüfung |
|---|---|---|
| FB-01 | **Spieltest zuerst:** Vor Umsetzung von FB-02 bis FB-08 spielen 3–5 Personen ohne Technik-Hintergrund MG1 bis MG3 (Abschnitt 4). Ergebnisse stehen in `.agency/reviews/`. | manuell |
| FB-02 | MG1 Schritte 1–3: Eine Anzeige „Modell der Siedlung“ bekommt nach jedem Schritt ein Häkchen. Nach Schritt 3 sagt ZWILLI, dass das Modell fertig ist. In Schritt 5 zeigt sie „Varianten ausprobiert: n“ (jede Simulation zählt, auch die verworfenen). | auto – Zähler im Kern (`SettlementRounds`), Test „jede Simulation zählt“, Mutation „nur beste Runde zählt“ wird rot + manuell |
| FB-03 | MG1 nach Schritt 4 – **Modell abgleichen:** Die Was-wäre-wenn-Siedlung (Theo hat dort gemessen; bei Kalle ist alles geschmolzen) wird mit drei Windstärken gerechnet (Level-JSON `calibration`: Werte und Theos Messung je Iglu). Nur die passende Stärke liegt bei allen Iglus nah an der Messung; die anderen liegen sichtbar daneben. Begriff „Modell abgleichen“ im Notizbuch; Fachwörter nur unter der Haube. | auto – Python-Referenz `simref/settlement_calibration.py`, Golden `calibration_settlement`, pytest: genau eine Stärke liegt innerhalb der Toleranz; Mutation „Messung = Rechnung mit falschem Wind“ wird rot; Test, dass die Abgleich-Siedlung nicht die Beispiel-Lösung ist + manuell |
| FB-04 | Die Aussage „nur so gut wie die Werte“ ist am Modell geprüft: Theos Messung weicht von der Rechnung mit dem richtigen Wind um weniger als die Anzeige-Genauigkeit ab („fast“), von den anderen um mehr als 2 Grad je Iglu im Mittel. | auto – pytest (Retro-Learning 7: jede Erklärung bekommt einen Modell-Test) |
| FB-05 | **Kostenbuch:** Klara führt je Minigame zwei Zeilen: „im Computer geändert“ (Anzahl Simulationen, Kosten fast null) und „nach dem Bau umgebaut“ (Kalles Versuch, Kosten aus dem Level-JSON, z. B. `rebuildCostPerIgloo`). Der Hub zeigt die Summe über alle gespielten Minigames. Texte in `ui_de.json`, keine Zahlen mit Einheiten. | auto – Summen im Kern getestet + `text_lint` + manuell |
| FB-06 | **Phasenleiste:** In jedem Minigame stehen oben alle Schritte (erledigt / jetzt / später) und darunter genau ein Ziel-Satz aus `ui_*.json`. Ein erledigter Schritt gibt Häkchen und Ton. | auto – `test_content.py`: jede Phase hat genau einen Ziel-Satz + manuell |
| FB-07 | **Höchstens 3 Sprechblasen am Stück:** Kein Dialogknoten in `Dialogue/*.json` hat mehr als 3 Zeilen. Längere Knoten werden geteilt, mit einer Handlung des Spielers dazwischen, oder gekürzt. Heute betroffen: 10 Knoten in MG1, je 2 in MG2 und MG3. | auto – neuer Test in `test_content.py` (schlägt heute fehl, ist damit seine eigene Mutationsprobe) |
| FB-08 | Abnahme-Kriterien aus docs/00 §6 (neu: Sprechblasen, Fortschritt alle 2 Min., eine Interview-Botschaft je Minigame) sind für MG1 erfüllt. | manuell (Spieltest) |

### Paket B (vorgezogen, umgesetzt)
| ID | Anforderung | Prüfung |
|---|---|---|
| FB-09 | MG3 „Planen vor dem Bauen“: Vor „Halle bauen“ kostet Umstellen nichts; danach kostet jede Änderung Umbau-Budget und einen Tag Stillstand. Beides im Kostenbuch. | auto – Kern-Test (Kosten vor/nach dem Bau), Mutation „Umbau kostenlos“ wird rot + manuell |
| FB-10 | Nach den Sternen nennt ZWILLI eine Erkenntnis aus dem Modell (MG1: welche Maßnahme die meiste Wärme gebracht hat; MG3: welche Station am längsten wartet). Die Aussage wird aus der Rechnung abgeleitet, nicht fest getextet. | auto – Test prüft die Aussage am Modell + manuell |
| FB-11 | Nach ★ kann der Spieler ohne Rundenlimit weitere Varianten rechnen; die beste Runde bleibt (UX-21 gilt weiter). | auto – `SettlementRounds` + manuell |

### Paket C (vorgezogen, umgesetzt)
| ID | Anforderung | Prüfung |
|---|---|---|
| FB-12 | Serien als Bonus ohne Verlust: richtige „Kurz nachgedacht“-Antworten hintereinander, Sterne über die Minigames. Keine Tages-Serie (docs/01 §7, Entscheidung 4). | auto – Kern-Test (Bestwert bleibt, Wiederholung schließt Lücke), Mutation „schwächere Wiederholung überschreibt“ wird rot + manuell |
| FB-13 | MG2 Schritt 3: Bei „grob“ liegt der größte Wirbel sichtbar an einer anderen Stelle als bei „fein“. **Geändert (09.12.2026):** Das Modell gibt das nicht her (Abschnitt 6). Stattdessen gilt: Bei „grob“ sind Kalles Kiste und die runde Nase dieselbe Form und bremsen gleich; erst „mittel“/„fein“ zeigen den Unterschied. | auto – `test_grob_cannot_tell_kalles_box_from_the_rounded_nose` + manuell |

## 4. Spieltest (FB-01, ca. 45 Minuten je Person)

1. Personen: 3–5 Kolleg:innen ohne Technik-Hintergrund (HR, Finanzen, Einkauf …), dazu Stefan als Beobachter.
2. Vorher: die 6 Fragen aus docs/00 §2 (eine je Lernziel), ohne Hilfe.
3. Spielen: MG1, MG2, MG3 ohne Hilfe. Beobachter notieren: Wo wird gezögert? Wo wird Text übersprungen? Wo fehlt das Ziel? Wie lange ohne sichtbaren Fortschritt?
4. Nachher: dieselben 6 Fragen, dazu: „Was hat dir Spaß gemacht? Wo war es langweilig? Was hast du über Simulation gelernt, was du vorher nicht wusstest?“
5. Auswertung in `.agency/reviews/<Datum>_spieltest_v0.2.md`: Befunde mit Priorität; danach entscheidet PRODUCT_OWNER über Paket B und C.

## 5. Bekannte Grenzen / offen

- Die neuen Elemente (Abgleich, Modell-Anzeige, Kostenbuch, Ziel-Satz) sind **nur kompiliert, nicht gespielt**: Layout, Überlappungen mit dem Hinweis-Balken und Lesbarkeit der Schilder über den Iglus prüft erst der Spieltest.
- Hub-Dialoge können jetzt gerechnete Werte einsetzen (`HubWorld.SetIdleNode` mit Werten, `Hud.Say(node, args)`); bisher nutzen das Klaras Kostenbuch und ZWILLIS Erkenntnis in MG1.
- FB-09: Umbauten nach „Halle bauen“ kosten Muscheln und Stillstand, verändern aber nicht die Sterne und nicht das Budget für die Aufstellung – sonst könnte ein Umbau das Minigame unlösbar machen (Serien und Kosten nur als Bonus/Hinweis, nie als Strafe).

- MG2 und MG3 sind über `GameRoot` in den Spielablauf eingehängt, laut `.agency/memory/context.md` aber noch nicht mit der Zielgruppe gespielt – der Spieltest ist zugleich ihr erster Praxistest.
- Kosten im Kostenbuch sind Spielwerte, keine Siemens-Zahlen (MG1: 3 Tage je geschmolzenem Iglu, MG2: 5 Tage, MG3: 2 Tage – Block `costBook` in den Level-JSON). Ein echtes Frontloading-Beispiel im Transfer-Screen braucht eine freigegebene Quelle (docs/00 §3, Frage an Stefan in docs/09 §5).

## 6. Umsetzungsstand (09.12.2026)

| ID | Stand | Wo |
|---|---|---|
| FB-01 | offen – Spieltest nach Abschnitt 4 | – |
| FB-02 | umgesetzt: Anzeige „ZWILLIS Modell: n von 3 Teilen fertig“ oben links in MG1, nach Schritt 3 Dialog `model_ready` (ZWILLI, Klara), danach „Varianten gerechnet: n“ | Kern `ModelProgress` + `LearningAidsTests`; `SettlementMinigame.ModelPartDone` |
| FB-03 | umgesetzt: neuer Abschnitt am Ende von Schritt 4 nach „Was wäre, wenn“. Drei Kärtchen (Wind schwach/mittel/stark), Schilder „Theo / ZWILLI“ über den vier Iglus, Banner mit mittlerem Abstand; erst der passende Wind beendet den Abschnitt. Begriff „Modell abgleichen“ im Notizbuch | Level-JSON `calibration`; `simref/settlement_calibration.py`; Golden `calibration_settlement`; C# `SettlementCalibration`; `SettlementMinigame.PhaseCalibrate`; Dialoge `calib_*` |
| FB-04 | umgesetzt | pytest `test_settlement_calibration.py`, NUnit `SettlementCalibrationTests`; Mutationen „Messung mit falschem Wind“ und „Wind ignoriert“ werden rot |
| FB-05 | umgesetzt: Kalles Umbau wird je Minigame einmal gebucht (Hinweis „Klara schreibt ins Kostenbuch …“), jede Simulation zählt (MG1 Runden und Abgleich, MG2 Runden, MG3 „Noch ein Tag“, „10 Tage“, Runden); Notizbuch zeigt je Minigame und die Summe | Kern `CostBook` + `LearningAidsTests`; `GameRoot.BookKalleRebuild`; `Hud` (Notizbuch) |
| FB-06 | umgesetzt: Ziel-Satz unter der Phasenleiste für alle drei Minigames, Ding beim Weiterrücken. Häkchen-Zeichen gibt es in der eingebauten Schrift nicht; erledigte Schritte bleiben über die Farbe erkennbar | `phases[].goal` in `mg*_content_de.json`; `Hud.ShowPhases`; Test `test_every_phase_has_one_short_goal` |
| FB-07 | umgesetzt: 14 Dialoge gekürzt | Test `test_no_dialogue_has_more_than_three_bubbles_in_a_row` |
| FB-08 | offen – im Spieltest prüfen | – |
| FB-09 | umgesetzt: In Schritt 6 erscheint nach dem ersten Stern „Halle bauen“ (Dialog `mg3_hall_ready`). Vorher ist jede Änderung kostenlos; danach ist jede gerechnete Änderung ein Umbau: Muscheln je geändertem Feld und ein Tag Stillstand (Level-JSON `costBook.rebuildCostPerTile`, `standstillDaysPerRebuild`), Klara bucht ihn (`mg3_rebuild`, danach Hinweis), Notizbuch-Zeile „deine Umbauten nach dem Bau“ | Kern `HallPlan`, `CostBook.RecordOwnRebuild` + `HallPlanTests`; Mutationen „vor dem Bau schon gebaut“ und „Umbau kostenlos“ werden rot; `FishFactoryMinigame.BuildHall` |
| FB-10 | umgesetzt: MG1 – nach jedem Ergebnis mit Stern rechnet ZWILLI die Siedlung ohne Schneewälle und ohne je eine Laterne (Gleichgewicht ohne Schmelzen) und sagt, wie viel Grad die Wälle und eine Laterne bringen (erstes Mal Dialog `insight_*`, danach Hinweis). MG3 – nach Stern: welche Station die meiste Zeit arbeitet und welche am meisten wartet (aus der Auslastung) | Python `simref/settlement_insight.py`, Golden `insight_*`, C# `SettlementInsight` + `SettlementInsightTests`, Mutation „mit Schmelzen gerechnet“ wird rot; C# `FactoryInsight` + `FactoryInsightTests`, Mutation „ruhigste = vollste“ wird rot |
| FB-11 | umgesetzt (Weiterrechnen ohne Limit gab es schon): einmaliger Hinweis `freePlayHint` nach dem ersten Stern in MG1, MG2, MG3 | `*Minigame.cs` |
| FB-12 | umgesetzt: „Kurz nachgedacht“ zählt richtige Antworten beim ersten Versuch hintereinander (ab 2 als Zusatz unter der Rückmeldung), nach jedem Minigame Sterne-Serie im Hub ab 2, Notizbuch-Zeile „Serien“. Bestwerte bleiben, eine schwächere Wiederholung nimmt nichts weg | Kern `Streaks` + `StreaksTests`; `TransferScreen.Recall`, `GameRoot.AfterMinigame`, `Hud` |
| FB-13 | geprüft, **anders umgesetzt**: Gemessen mit der Python-Referenz (Rückströmung = rote Felder) liegt der größte Wirbel bei grob, mittel und fein hinter dem Zug bei x ≈ 130–131; die kleinen Wirbel an den Wagenübergängen sind schwach (unter 1 % der Fahrtluft) und im Bild nicht zu sehen. Ein Wirbel „an anderer Stelle“ müsste erfunden werden. Was grob sichtbar verfälscht: Kalles Kiste und die runde Nase werden dieselbe Form (Widerstand je 4,61), fein 4,48 gegen 4,34 – diese Lektion zeigt Schritt 3 schon (`mg2ResSame`) | pytest `test_grob_cannot_tell_kalles_box_from_the_rounded_nose` |
| Klara im Hub | umgesetzt: nach jedem Minigame erzählt Klara die Summen aus dem Kostenbuch (`hub_klara_costbook`) | `GameRoot.AfterMinigame`, `HubWorld.SetIdleNode` |
