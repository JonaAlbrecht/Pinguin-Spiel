# Spec 006 – v0.3 „Kleiner Kern, früh getestet“ (Interview-Feedback)

> Status: **Entwurf, nicht umgesetzt.** Reihenfolge: erst Spieltest (Abschnitt 4), dann Paket A, dann über B und C entscheiden.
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
| FB-03 | MG1 nach Schritt 4 – **Modell abgleichen:** Kalles Siedlung wird mit drei Windstärken gerechnet (Level-JSON `calibration`: Werte und Theos Messung je Iglu). Nur die passende Stärke liegt bei allen Iglus nah an der Messung; die anderen liegen sichtbar daneben. Begriff „Modell abgleichen“ im Notizbuch; Fachwörter nur unter der Haube. | auto – Python-Referenz `simref/calibration.py`, Golden `calibration_*`, pytest: genau eine Stärke liegt innerhalb der Toleranz; Mutation „Messung = Rechnung mit falschem Wind“ wird rot; Test, dass die Abgleich-Siedlung nicht die Beispiel-Lösung ist + manuell |
| FB-04 | Die Aussage „nur so gut wie die Werte“ ist am Modell geprüft: Theos Messung weicht von der Rechnung mit dem richtigen Wind um weniger als die Anzeige-Genauigkeit ab („fast“), von den anderen um mehr als 2 Grad je Iglu im Mittel. | auto – pytest (Retro-Learning 7: jede Erklärung bekommt einen Modell-Test) |
| FB-05 | **Kostenbuch:** Klara führt je Minigame zwei Zeilen: „im Computer geändert“ (Anzahl Simulationen, Kosten fast null) und „nach dem Bau umgebaut“ (Kalles Versuch, Kosten aus dem Level-JSON, z. B. `rebuildCostPerIgloo`). Der Hub zeigt die Summe über alle gespielten Minigames. Texte in `ui_de.json`, keine Zahlen mit Einheiten. | auto – Summen im Kern getestet + `text_lint` + manuell |
| FB-06 | **Phasenleiste:** In jedem Minigame stehen oben alle Schritte (erledigt / jetzt / später) und darunter genau ein Ziel-Satz aus `ui_*.json`. Ein erledigter Schritt gibt Häkchen und Ton. | auto – `test_content.py`: jede Phase hat genau einen Ziel-Satz + manuell |
| FB-07 | **Höchstens 3 Sprechblasen am Stück:** Kein Dialogknoten in `Dialogue/*.json` hat mehr als 3 Zeilen. Längere Knoten werden geteilt, mit einer Handlung des Spielers dazwischen, oder gekürzt. Heute betroffen: 10 Knoten in MG1, je 2 in MG2 und MG3. | auto – neuer Test in `test_content.py` (schlägt heute fehl, ist damit seine eigene Mutationsprobe) |
| FB-08 | Abnahme-Kriterien aus docs/00 §6 (neu: Sprechblasen, Fortschritt alle 2 Min., eine Interview-Botschaft je Minigame) sind für MG1 erfüllt. | manuell (Spieltest) |

### Paket B (Entscheidung nach dem Spieltest)
| ID | Anforderung | Prüfung |
|---|---|---|
| FB-09 | MG3 „Planen vor dem Bauen“: Vor „Halle bauen“ kostet Umstellen nichts; danach kostet jede Änderung Umbau-Budget und einen Tag Stillstand. Beides im Kostenbuch. | auto – Kern-Test (Kosten vor/nach dem Bau), Mutation „Umbau kostenlos“ wird rot + manuell |
| FB-10 | Nach den Sternen nennt ZWILLI eine Erkenntnis aus dem Modell (MG1: welche Maßnahme die meiste Wärme gebracht hat; MG3: welche Station am längsten wartet). Die Aussage wird aus der Rechnung abgeleitet, nicht fest getextet. | auto – Test prüft die Aussage am Modell + manuell |
| FB-11 | Nach ★ kann der Spieler ohne Rundenlimit weitere Varianten rechnen; die beste Runde bleibt (UX-21 gilt weiter). | auto – `SettlementRounds` + manuell |

### Paket C (offen)
| ID | Anforderung | Prüfung |
|---|---|---|
| FB-12 | Serien als Bonus ohne Verlust: richtige „Kurz nachgedacht“-Antworten hintereinander, Sterne über die Minigames. Keine Tages-Serie (docs/01 §7, Entscheidung 4). | offen |
| FB-13 | MG2 Schritt 3: Bei „grob“ liegt der größte Wirbel sichtbar an einer anderen Stelle als bei „fein“. | auto – LBM-Golden + manuell |

## 4. Spieltest (FB-01, ca. 45 Minuten je Person)

1. Personen: 3–5 Kolleg:innen ohne Technik-Hintergrund (HR, Finanzen, Einkauf …), dazu Stefan als Beobachter.
2. Vorher: die 6 Fragen aus docs/00 §2 (eine je Lernziel), ohne Hilfe.
3. Spielen: MG1, MG2, MG3 ohne Hilfe. Beobachter notieren: Wo wird gezögert? Wo wird Text übersprungen? Wo fehlt das Ziel? Wie lange ohne sichtbaren Fortschritt?
4. Nachher: dieselben 6 Fragen, dazu: „Was hat dir Spaß gemacht? Wo war es langweilig? Was hast du über Simulation gelernt, was du vorher nicht wusstest?“
5. Auswertung in `.agency/reviews/<Datum>_spieltest_v0.2.md`: Befunde mit Priorität; danach entscheidet PRODUCT_OWNER über Paket B und C.

## 5. Bekannte Grenzen / offen

- MG2 und MG3 sind über `GameRoot` in den Spielablauf eingehängt, laut `.agency/memory/context.md` aber noch nicht mit der Zielgruppe gespielt – der Spieltest ist zugleich ihr erster Praxistest.
- Kosten im Kostenbuch sind Spielwerte, keine Siemens-Zahlen. Ein echtes Frontloading-Beispiel im Transfer-Screen braucht eine freigegebene Quelle (docs/00 §3, Frage an Stefan in docs/09 §5).
