# 00 – Zielgruppe & Siemens-Bezug

> Dieses Dokument ist die Leitplanke für alle anderen. Bei Zielkonflikten gilt: **Verständlichkeit für Nicht-Techniker und klarer Siemens-Bezug gehen vor technischer Tiefe.**

---

## 1. Zielgruppe

**Siemens-Mitarbeitende ohne technischen Hintergrund**, z. B. aus HR, Finance, Controlling, Einkauf, Vertrieb (Innendienst), Marketing & Kommunikation, Recht, Assistenz, Projektmanagement oder aus Shared Services.

| Merkmal | Annahme | Konsequenz fürs Design |
|---|---|---|
| Vorwissen Simulation | keines; „Simulation“ = Flugsimulator oder Videospiel | Begriffe immer erst im Alltag verankern, dann benennen |
| Vorwissen Mathe | Schulmathematik, oft ungeliebt | **keine Formeln im Standard-Spiel**, nur Bilder, Waagen, Pfeile, Farben |
| Kenntnis Siemens-Geschäft | kennt das eigene Umfeld, oft nicht „was Siemens eigentlich alles macht“ | Jedes Minigame = ein Siemens-Geschäftsfeld, sichtbar benannt |
| Spielerfahrung | sehr unterschiedlich, viele Gelegenheitsspieler | nur Maus/Touch, keine Reaktionstests, kein Zeitdruck, kein „Game Over“ |
| Zeit | Mittagspause, Lern-Event, Onboarding | ein Minigame ≤ 10 Min., jederzeit unterbrechbar |
| Motivation | Neugier, Teamevent, Lernpfad im Lernportal | Humor, schnelle Erfolgserlebnisse, sichtbarer Fortschritt |

**Sekundäre Zielgruppe:** Technische Kolleg:innen, die das Spiel nutzen, um ihre Arbeit Nicht-Technikern zu erklären. Für sie gibt es einen optionalen Modus „Blick unter die Haube“ – er ist Zusatz, nie Voraussetzung.

---

## 2. Lernziele

Nach dem Spiel können Spielende …

1. **in eigenen Worten erklären, was eine Simulation ist:** „Man baut die Wirklichkeit im Computer nach und probiert dort aus, bevor man echt baut.“
2. **erklären, was ein Digitaler Zwilling ist** und warum er für Siemens-Kunden wertvoll ist.
3. **mindestens drei Siemens-Geschäftsfelder nennen, in denen Simulation eingesetzt wird**, mit je einem Beispiel.
4. **den Nutzen in Business-Sprache benennen:** schneller entwickeln, weniger Prototypen, weniger Risiko, weniger Energie/CO₂, bessere Planung. Dazu gehört: **Ein Modell zu bauen kostet am Anfang Mühe – danach ist jede weitere Variante fast umsonst**, und die Simulation zeigt mehr als „geht / geht nicht“ (Interview Stefan, L2).
5. **die Grenzen kennen:** Ein Modell ist eine Vereinfachung; Ergebnisse muss man prüfen und interpretieren. **Der Computer rechnet nur so gut wie die Annahmen und Werte, die man ihm gibt** – darum vergleicht man die Rechnung mit einer Messung und gleicht das Modell ab (Interview Stefan, L1).
6. **erklären, warum man früh simuliert:** Je später im Projekt man etwas ändert, desto teurer wird es und desto weniger kann man noch ändern. Wer simuliert, bevor gebaut wird, spart sich teure Umbauten (Frontloading, Interview Stefan, L3).

Nicht-Ziel: selbst rechnen können oder Fachbegriffe wie „Steifigkeitsmatrix“ beherrschen.

**Messung:** 6 kurze Fragen (eine je Lernziel) vor und nach dem Spiel (anonym, optional), z. B. „Wofür braucht man einen Digitalen Zwilling?“

---

## 3. Siemens-Bezug: Jedes Minigame ist ein Siemens-Geschäft

Jedes Minigame steht für ein Siemens-Geschäft. Am Ende hat der Spieler eine **„Siemens-Landkarte“** im Notizbuch: Welcher Ort steht für welches Geschäft?

### Kernspiel – Die Kolonie (Ideen der Kolleg:innen)

| Ort / Minigame | Siemens-Geschäft | Siemens-Angebot im Transfer (Vorschlag*) | Kundennutzen in einem Satz |
|---|---|---|---|
| Huddle-Platz – **MG1 Huddle** (Wärme) | Smart Infrastructure (Schaltanlagen) + Digital Industries Software | SIMARIS therm, Simcenter 3D | Schaltschränke werden so geplant, dass kein Bauteil überhitzt – vorher simuliert statt nachher repariert. |
| Gleis über das Packeis – **MG2 Polar-Express** (Strömung) | Siemens Mobility | Velaro Novo (aerodynamische Auslegung) | Züge werden im Computer windschnittig gemacht – schneller und mit weniger Energie. |
| *Bonus:* **MG2-B Kühlluft im Schaltschrank** (Strömung) | Digital Industries Software | Simcenter Flotherm | Die Lüftung von Geräten wird geplant, bevor es heiß wird. |
| Küste – **MG3 Fischfabrik** (Prozesse) | Digital Industries (Fabrikautomatisierung & Software) | Tecnomatix Plant Simulation | Fabriken werden erst virtuell geplant – Engpässe fallen auf, bevor die Halle steht. |

### Erweiterung – Pingopolis Smart City (siehe [05_Erweiterung_Pingopolis_SmartCity.md](05_Erweiterung_Pingopolis_SmartCity.md))

| Viertel / Minigame | Siemens-Geschäft | Siemens-Angebot im Transfer (Vorschlag*) | Kundennutzen in einem Satz |
|---|---|---|---|
| Frostgarten – **Hitzeinsel** | Smart Infrastructure (Gebäude) + Digital Industries Software | Building X / Desigo CC, Simcenter FLOEFD | Gebäude bleiben angenehm und verbrauchen weniger Energie, weil vorher simuliert wurde. |
| Windkante – **Windschneise** | Digital Industries Software | Simcenter STAR-CCM+ | Autos, Flugzeuge und Gebäude werden im Computer „in den Wind gestellt“ statt im teuren Windkanal. |
| Kanalbogen – **Hochbahn-Brücke** | Digital Industries Software, Mobility | Simcenter 3D / Simcenter Nastran | Bauteile werden virtuell belastet, bevor auch nur ein Stück Stahl geschnitten wird. |
| Fischhafen – **Smart Harbor** | Digital Industries (Fabrikautomatisierung & Software) | Tecnomatix Plant Simulation, Digital Twin der Fabrik | Fabriken werden erst virtuell geplant – Engpässe fallen auf, bevor die Halle steht. |
| Express-Ring – **Pinguin-Express** | Siemens Mobility | Zugbeeinflussung (z. B. Trainguard MT/CBTC), Railigent X | Mehr Züge auf derselben Strecke, pünktlicher und mit weniger Energie. |
| Voltkai – **Netz-Balance** | Smart Infrastructure (Elektrifizierung & Netze) | PSS®SINCAL, Gridscale X | Netzbetreiber sehen Engpässe im Stromnetz voraus und bauen Solar & E-Mobilität schneller an. |
| Zwillingsturm – **Hitzewelle** | Siemens Xcelerator (übergreifend) | Digital Twin, Simcenter Amesim | Viele Modelle zusammen ergeben einen Digitalen Zwilling: erst virtuell entscheiden, dann real handeln. |

\* **Alle Produkt- und Projektbeispiele sind Vorschläge und müssen vor Verwendung von den jeweiligen Fachbereichen bestätigt und freigegeben werden** (Inhalt, Bilder, Kundennamen, Zahlen). Konkrete Zahlen („x % weniger Energie“) nur mit belegter, freigegebener Quelle.

### Rahmen-Botschaft (zieht sich durch das ganze Spiel)
> **„Siemens hilft Kunden, die echte Welt erst im Computer auszuprobieren – damit Fabriken, Gebäude, Netze und Züge besser, schneller und nachhaltiger werden.“**

Das entspricht der Siemens-Erzählung von der Verbindung realer und digitaler Welt (Digital Twin / Siemens Xcelerator).

---

## 4. Wie der Siemens-Bezug im Spiel sichtbar wird

Siemens ist präsent, aber das Spiel ist kein Werbefilm. Fünf Berührungspunkte, klar dosiert:

| # | Berührungspunkt | Wann | Form |
|---|---|---|---|
| 1 | **Orts-Schild** | beim Betreten eines Ortes (in der Erweiterung: eines Viertels) | Kleines Schild: „Dieser Ort zeigt: *Siemens Mobility*“ |
| 2 | **Transfer-Screen „So macht's Siemens“** | nach jedem Minigame | Split-Screen: Spieler-Ergebnis ↔ echtes Siemens-Beispiel, 3 Sätze, 1 Bild/Video |
| 3 | **Siemens-Stimme** (optional) | im Transfer-Screen | 30–45-s-Clip einer echten Kollegin / eines echten Kollegen: „Ich mache das bei Siemens jeden Tag, und zwar so …“ |
| 4 | **Notizbuch: Siemens-Landkarte & Glossar** | jederzeit | Sammelkarten pro Geschäftsfeld, Begriffe in Alltagssprache |
| 5 | **„Das kannst du jetzt erzählen“** | Ende jedes Minigames | Ein Satz zum Mitnehmen, den man Kunden, Kolleg:innen oder der Familie sagen kann |

Beispiel Fischfabrik:
> **Das kannst du jetzt erzählen:** „Bevor eine neue Fabrik gebaut wird, lässt Siemens sie im Computer laufen – so sieht man, wo es sich staut, und spart sich teure Umbauten.“

---

## 5. Sprach- und Didaktik-Regeln für Nicht-Techniker

1. **Alltag zuerst, Begriff danach.** Erst „Jede Zelle tauscht Wärme mit ihren Nachbarn aus“, dann „Das nennt man …“. Höchstens **ein** neuer Fachbegriff pro Minigame-Phase.
2. **Keine Formeln, keine Matrizen, keine Einheiten** im Standard-Spiel. Stattdessen: Waage (Bilanz), Fäden (Kopplung), Farben (Ergebnis), Ampeln (Bewertung).
3. **Business-Nutzen statt Methode:** „spart Prototypen“ ist wichtiger als „löst ein lineares Gleichungssystem“.
4. **Kurz:** max. 2 Zeilen pro Sprechblase, max. 60 Wörter pro Transfer-Karte.
5. **Du-Ansprache**, freundlich, nie belehrend. Fehler sind lustig, nie peinlich.
6. **Keine Abkürzungen ohne Erklärung** (auch nicht CFD, FEM, DES, CBTC) – im Standardmodus werden sie gar nicht gezeigt.
7. **Ehrlich vereinfachen:** Frieda sagt offen „Das ist stark vereinfacht – echte Simulationen bei Siemens sind viel genauer.“
8. **Erst tun, dann erklären.** Höchstens **3 Sprechblasen** hintereinander, dann handelt der Spieler wieder. Erklärungen kommen nach der Handlung („Was ist da gerade passiert?“), nicht als Vortrag davor (Interview Stefan, L5).
9. **Ein Ziel zur Zeit, kleine Erfolge oft.** Im Bild steht immer genau ein aktuelles Ziel in einem Satz; jeder erledigte Schritt gibt ein sichtbares Erfolgssignal. Keine langen Strecken ohne Fortschritt (Interview Stefan, L4).

### Didaktische Schritte in Alltagssprache
| Fachlicher Schritt (intern) | Name im Spiel | Leitfrage für Spielende |
|---|---|---|
| Modellierung | **Was ist wichtig?** | Was muss ich nachbauen, was kann ich weglassen? |
| Physikalische Gleichung | **Welche Regel gilt?** | Was geht rein, was geht raus? |
| Diskretisierung / Systemaufbau | **Alles hängt zusammen** | Wie beeinflussen sich die Teile gegenseitig? |
| Lösung | **Der Computer probiert's aus** | Was passiert? Was sehe ich? |
| Optimierung | **Besser machen** | Wie wird es günstiger, schneller, grüner? |
| Transfer | **So macht's Siemens** | Wo passiert das in echt? |

---

## 6. Abnahme-Kriterien (gelten für jedes Minigame)

- [ ] Eine Person ohne technischen Hintergrund schafft das Minigame ohne Hilfe in ≤ 10 Min.
- [ ] Sie kann danach den „Das kannst du jetzt erzählen“-Satz sinngemäß wiedergeben.
- [ ] Sie kann das zugehörige Siemens-Geschäftsfeld benennen.
- [ ] Kein Text im Standardmodus enthält Formeln oder unerklärte Abkürzungen.
- [ ] Kein Dialog hat mehr als 3 Sprechblasen am Stück; spätestens alle 2 Minuten sieht der Spieler einen Fortschritt (Häkchen, Stern, wachsende Siedlung).
- [ ] Das Minigame zeigt mindestens eine der drei Interview-Botschaften im eigenen Tun: Modell prüfen (LZ5), Modell einmal bauen und oft nutzen (LZ4), früh simulieren (LZ6) – siehe [09_Nutzer-Interviews.md](09_Nutzer-Interviews.md).
- [ ] Siemens-Inhalte (Produkte, Bilder, Zahlen, Kunden) sind fachlich bestätigt und freigegeben.
