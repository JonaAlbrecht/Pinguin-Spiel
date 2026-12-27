# Stilregeln: Farben, Schattierung, Detailgrad, Proportionen

Alles im Spiel wird per Code aus Grundformen gebaut. Damit es aus einem Guss aussieht, liest jedes Asset seine
Gestaltung aus **zwei** Dateien unter `unity/PinguinKolonie/Assets/_Project/Scripts/Core/`:

- `Palette.cs` – alle Farben, abgeleitet aus dem Siemens-Farbschema
- `ArtStyle.cs` – Schattierung, Detailgrad, Proportionen

Wer dort einen Wert ändert, ändert alle Figuren, Bauten und Fenster zugleich. `python tools/style_lint.py` prüft,
dass keine Farbe an der Palette vorbeigeht.

## Ablauf bei einer Stiländerung

1. Wert in `Palette.cs` oder `ArtStyle.cs` ändern.
2. In Unity **Pinguin-Spiel → Stilprobe rendern** wählen. Ohne offenen Editor geht das auch im Batchmode:
   `Unity -batchmode -quit -projectPath unity/PinguinKolonie -executeMethod SFE.Game.EditorTools.StylePreview.Render`
   (nur die Hub-Bilder: `…StylePreview.RenderHub`; das Log nennt Objekte und Dreiecke der Landschaft)
3. Die Bilder in `unity/PinguinKolonie/Stilprobe/` ansehen (sie liegen nicht im Repository):

   | Bild | Zeigt |
   |---|---|
   | `figuren.png` | alle Figuren nebeneinander, inkl. ZWILLI |
   | `pinguin.png` | einen Pinguin von vorn, schräg, von der Seite und von hinten |
   | `siedlung.png` | Scholle im Meer mit Iglu, Laterne, Schneewall, Pfütze und Figuren – stimmen Größen und Farben zueinander? |
   | `spielansicht.png` | dieselbe Szene so groß wie im Hub (50°, 24 m) – was hier verschwindet, lohnt kein Detail |
   | `siedlung_sparsam.png` | die Siedlung in der Stufe „Sparsam“ – muss gleich aussehen, nur ohne Bloom, Umgebungsverdeckung und Laternen-Schatten |
   | `fabrikteile.png` | alle Bausteine der Fischfabrik aus der Nähe (ADR-33) |
   | `fahrzeuge.png` | Kalles Schlitten, Pips Zug, Kiste |
   | `kalle_siedlung.png` | Kalles Versuch draußen im Hub: dasselbe Raster, dieselben Bausteine und dieselbe Kamera wie in `HubWorld.PlayKalleAttempt` – stehen Laternen und Iglus einzeln? |
   | `hub.png` | der Hub aus der Spielkamera (50°, 24 m) über dem Huddle-Platz – Figuren, Labor, Gleis wie im Spiel (`HubWorld.BuildScenery`) |
   | `hub_rand.png` | Pip am Nordostrand der begehbaren Fläche, Blick Richtung Gleis – darf keine Kante ins Leere zeigen |
   | `hub_west.png` | Pip am Westrand vor Kalles Baustelle – Übergang vom Eis in die verschneite Ebene |
   | `hub_weit.png` | vom Pass zurück auf Hub, Schneeebene und die gestaffelten Berge |
   | `hub_pass.png` | aus Augenhöhe am Bahnsteig das Gleis entlang in den Pass – verschwindet es über dem Sattel in der Ferne, trifft der Himmel nur auf Berge? |
   | `wirkung_0_ohne.png` … `wirkung_7_….png` | derselbe Blick ohne die Bildwirkungen aus ADR-32 und ADR-35, dann kommt je Bild eine dazu – trägt jede etwas bei, stört keine? |
   | `laterne.png` | Laterne und Iglu nah von der Seite |
   | `laterne_brett.png` | dieselben Bausteine so wie auf dem Spielbrett in der Rechentafel (50°, 6,5 m, Feldabstand 1 m) – Laterne von oben erkennbar? |
   | `oberflaeche.png` | Titel, alle Knopfarten (`ButtonLook`), alle Symbole (`Icon`), Schalter, Schieberegler, Auswahl, Fenster, Sprechernamen, Ampeln, Wärmeskala, Siemens-Primärfarben – beschriftet mit den Namen in `Palette.cs` |
   | `bewegung.png` | sechs Augenblicke eines Schritts, drei Sprechhaltungen, Blinzeln (ADR-38) – Füße am Boden, Lider dicht? |
   | `betrieb.png` | Robo-Robben in sechs Abschnitten einer Fahrt, Maschinen und Band im Lauf (ADR-40) |
   | `effekte.png` | Dampf, Schneewölkchen und Bremsstaub in je drei Augenblicken (ADR-42) – zu sehen, aber kein Nebel? Am Boden keine harte Kante? |
   | `labor.png`, `halle.png`, `tundra.png` | die Hintergründe aus den Kameras des Spiels (ADR-39) – ist das Brett das Auffälligste, sieht man nirgends ins Leere? |
   | `portraets.png` | Gruppenbild des Titels und alle Porträts der Sprechblase – jedes Gesicht erkennbar, kein weißer Bauch ausgefressen? |

## 1. Farben (`Palette.cs`)

Quelle: Siemens-Farbschema *sie-colors-overview* V1.4.4 (Stand 2025-02-17), Bildschirmwerte. Die Datei liegt
im Hauptordner des Repos. Alle Werte stehen exakt in `Palette.Siemens`.

| Regel | Warum |
|---|---|
| **Wo es geht Primärfarben**: Petrol, Light Petrol, Bold/Soft Green, Bold/Soft Blue, Deep Blue, Light Sand | Das Spiel soll als Siemens-Produkt erkennbar sein. |
| **Sonst Sekundär- und Zusatzfarben** (Sand-, Gelb-, Rot-, Orange-, Lila-Töne, Deep-Blue-Abstufungen), **nie eine Farbe außerhalb des Schemas** | Ein Pinguinschnabel braucht Orange, Warnungen brauchen Rot. |
| **Aufhellen nur mit Light Sand** (`Palette.Tint`), **Abdunkeln nur mit Deep Blue** (`Palette.Shade`) | Große Flächen wie Himmel und Eis würden in voller Sättigung erschlagen. So bleiben auch Mischfarben in der Siemens-Familie. *Offen: mit Brand-Verantwortlichen abstimmen.* |
| **Jede Spielfarbe ist ein Name in `Palette.cs`** (`Ice`, `Button`, `KalleHelmet` …), der auf eine Siemens-Farbe zeigt | Eine Änderung an einer Stelle wirkt überall; der Stil-Lint verbietet `new Color(…)` im übrigen Code. |
| **Schrift auf hellem Grund nur in dunklen oder kräftigen Tönen** | Gelb oder Bold Green auf Light Sand ist nicht lesbar. Darum haben die Sprecher eigene Farben: Grete Dark Purple, Frieda Blue, Pip Red, Kalle Dark Orange, ZWILLI Petrol, Theo Dark Blue, Klara Dark Green, Flocke Deep Blue 60 %. |

Wichtige Zuordnungen:

| Bereich | Siemens-Farbe |
|---|---|
| Hauptknopf, Labordach, ZWILLIs Name | Petrol |
| Titelbild, dunkle Fenster, Schrift | Deep Blue |
| helle Fenster, Bauch, Schnee, Iglu | Light Sand |
| Pinguin-Rücken | Deep Blue 85 % (reines Deep Blue zeigt keine Form mehr) |
| Eis, Himmel | Soft Blue bzw. Blue, mit Light Sand aufgehellt |
| Meer, kalt im Wärmebild | Dark Blue |
| ZWILLI (digitaler Zwilling) | Bold Blue + Bold Green – die Verlaufsfarben *Bold Dynamic Petrol* |
| Wärmeskala | Dark Blue → Soft Blue · Soft Yellow → Dark Yellow · Dark Orange → Red (abgedunkelt) |
| Ampeln | Green / Dark Yellow / Red |

## 2. Schattierung, Oberflächen, Licht (`ArtStyle.Shading`, `Surfaces`, `Atmosphere`)

Seit 19.10.2026 **realistisch** (ADR-27, Wunsch von Jona: „ultra realistisch“). Render-Pipeline ist URP
(`Assets/_Project/Settings/URP`, angelegt über „Pinguin-Spiel → Render-Pipeline einrichten (URP)“).
Vorher: matte Facetten im Diorama-Look (ADR-16) – zurück mit `Flat = true` und alten Detailwerten.

| Regel | Wert | Warum |
|---|---|---|
| **Weiche Rundungen** | `Flat = false` | Realistische Formen; Segmentzahlen (Abschnitt 4) hoch genug, dass man keine Kanten sieht. |
| **Physikalische Oberflächen** | `Surfaces`: Schnee, Eis, Wasser, Gefieder, Metall, Glanz, Licht, Gelände | Glanz, Metall, Struktur (prozedurale Normal-Map aus `SurfaceTextures`) und Leuchten je Oberfläche. Eis, Meer, Wasser und Laternenlicht erkennt `Prims` an der Farbe; Schnee, Metall und Augen setzt der Bau mit `Prims.SetSurface`. |
| **Gemalte Farbgrenzen** | Pinguinkörper als Farbbild (`PenguinFigure.TorsoTexture`) | Bauch, Kopf und Maske mit weicher Kante statt Stufen aus Dreiecken („Verpixelung“). |
| **Tiefe Polarsonne** | `SunIntensity = 2.1`, `SunAngles` 32°, `ShadowStrength = 1` | Lange Schatten, Streiflicht auf Schnee; Verhältnisse wie draußen (linearer Farbraum, HDR). Schatten hellt nur das Himmelslicht auf. |
| **Himmelslicht dreifarbig** | `Palette.AmbientSky/Horizon/Ground` | Bläulich von oben, hell vom Schnee zurückgeworfen – ab dem ersten Bild, ohne Hintergrundrechnung. |
| **Himmel und Spiegelungen** | prozeduraler Himmel (`Resources/Materials/Sky.mat`), Cubemap per `RenderToCubemap` | Wasser, Eis und Augen spiegeln den Himmel. |
| **Nachbearbeitung** | `Atmosphere`: ACES-Tonemapping, Bloom, Farbkorrektur, Vignette, SSAO | Filmischer Look; Umgebungsverdeckung dunkelt Fugen und Kontaktflächen ab. |
| **Belichtung** | `PostExposure = -0.35` | Sonnenschnee (≈ 1,5 im HDR-Puffer) behält Zeichnung, statt zu weißen Scheiben auszufressen (ADR-28). |
| **Nur Lichtquellen blühen** | `BloomThreshold = 2.6`, Laternenglas `Emission = 10` | Schwelle über Sonnenschnee, unter Laternenglas. Bei 1,05 blühte jede besonnte Schneefläche (ADR-28). |
| **Dunst nach Kameraabstand** | `FogAtFocus = 0.15` (Dichte = Wert / Abstand zum Blickpunkt) | Am Blickpunkt immer ≈ 2 % Dunst, am Horizont deutlich mehr – auch über dem Spielbrett aus 70 m kein Schleier (ADR-28). |
| **Bewegtes Wasser** | `Surfaces.Water.Flow = 0.35` m/s, zweite Wellenlage `DetailTiling = 2.3` | Zwei gegeneinander laufende Wellenmuster; `RenderLook.Tick` verschiebt sie jedes Bild. |
| **Laternenlicht am Tag** | `Shading.LanternIntensity = 0.6` (× Größe²), `LanternRange = 2.2` m (× Größe) | Nur ein warmer Schein. Bei 2,2 war der Schnee unter der Laterne heller als in der Sonne, Iglus daneben fraßen gelb-weiß aus (ADR-29). |
| **Kein Licht-Symbol im Editor** | `Editor/LightIcons.cs` blendet Unitys Glühbirnen-Gizmo für Lichtquellen aus | Mit „Gizmos“ in der Game-Ansicht verdeckte es jede Laterne. Im fertigen Spiel gab es das Symbol nie (ADR-29). |
| **Laternen-Schatten** | `Shading.LanternShadows = 2` | Nur die zwei Laternen am Blickpunkt werfen Schatten (je sechs Schattenbilder pro Bild); „Sparsam“: keine. |
| **Kantenglättung** | 4× MSAA + SMAA (hoch), 2× MSAA + FXAA + 0,8–0,9 Auflösung (sparsam) | `RenderQuality` ändert eine Laufzeitkopie des Pipeline-Assets. Die Nachbearbeitung bleibt in beiden Stufen an – ohne Tonemapping frisst Schnee aus. |
| **Neue Shader-Schalter** | Varianten-Materialien in `Resources/Materials/Varianten` | Wer in `Surfaces.ApplyTo` einen neuen Schalter (Keyword) setzt, führt danach „Render-Pipeline einrichten (URP)“ aus – sonst fehlt die Variante im Build (ADR-28). |

### Zwölf Techniken für ein realistisches Bild (ADR-32)

Vorlage ist ein Reel, das eine flache Schneeszene Schritt für Schritt realistisch macht (holcdenis, „Twelve words“). „Mach es
realistisch“ sagt nicht, was fehlt – die Liste schon. Stand bei uns:

| Technik | Stand | Wo |
|---|---|---|
| Prozedurales Rauschen | neu: Schneefahnen und Risse auf dem Eis; Gelände seit ADR-31 | `ArcticLandscape.IceAt`, Schalter `IceField` |
| Normal-Maps | seit ADR-27; neu auch Tundra und Schneehaufen in MG2 | `SurfaceTextures` |
| Rauheitskarte | neu: blankes Eis glänzt, Schnee daneben nicht | Oberfläche `IceField`, Schalter `IceField` |
| Umgebungsverdeckung | seit ADR-27 | `Atmosphere.AmbientOcclusion` |
| Himmel als Lichtquelle | seit ADR-27, prozedural statt Foto | `RenderLook.Sky`, Himmels-Cubemap |
| Weiche Schatten | seit ADR-27 | `RenderQuality` |
| Licht im Schnee (Subsurface Scattering) | neu, angenähert: weiche Lichtgrenze als Leuchtbild im Gelände | `ArtStyle.SnowGlow`, Schalter `SnowGlow` |
| Partikel | neu: Flocken, aufgewirbelter Schnee unter Pips Füßen; ersetzt die Würfel-Flocken in MG2 | `SnowParticles`, Schalter `SnowDrift` |
| Volumetrisches Licht | neu, angenähert: Lichtschein um Laternen, nur draußen | `Atmosphere.HazeSize/-Opacity`, Schalter `LanternHaze` |
| Bewegungsunschärfe | nur für Flocken (Striche in Flugrichtung) | `SnowDrift.Exposure` |
| Farbstimmung | ACES seit ADR-27; neu: kühle Schatten, warme Lichter, nur draußen | `Palette.GradeShadows/-Highlights`, Schalter `ColorGrade` |
| Ebene Spiegelung | **bewusst nicht** | siehe ADR-32 |

- Jede neue Wirkung ist ein Schalter: `RenderLook.SetEffect(LookEffect.…, false)`.
- **Spielbretter bleiben unverändert.** Farben sind dort Daten (Wärmebild). Szenen im Freien melden sich mit
  `RenderLook.AddOutdoor` an; nur dort wirken Lichtschein und Farbstimmung.
- Das Schneeleuchten ist für die feste Sonne vorausberechnet. Wer die Sonne bewegt, muss es neu rechnen.

## 3. Landschaft um den Hub (`ArtStyle.Landscape`, `ArcticLandscape`)

Seit 21.10.2026 (ADR-31, Spieltest: „Rand und Hintergrund müssen besser aussehen“). Vorher: runde Scholle in einem
flachen Meer-Zylinder – aus der Spielkamera sah man die harte Kreiskante und dahinter nur Wasser. **Kein Meer:** Die
Kolonie liegt weit im Inland (docs/02, Entscheidung Jona); das Gleis zur Küste läuft durch einen Pass in die Ferne.

| Regel | Wert | Warum |
|---|---|---|
| **Keine Kante am Weg** | Eis eben bis `FlatRadius` 15 m, Pip läuft bis 13 m (`HubWorld.FloeRadius − 1`) | Das Eis geht über den Bildrand hinaus weiter; die Grenze von Pips Weg sieht man nicht. |
| **Eis mit angewehtem Schnee** | Schneefahnen längs des Windes, höchstens `IceSnowCover` 0,7 deckend; Risse zwischen Platten von ≈ `CrackSpacing` 6 m | Eine einfarbige Fläche wirkt wie Papier. Nie ganz weiß, damit sich Iglus abheben (ADR-29, ADR-32). |
| **Schnee steigt aus dem Eis** | Rand bei `SnowEdge` 19,5 m ± `SnowEdgeJag`, weicher Wulst `SnowBank` | Ein unregelmäßiger Rand statt eines zweiten Kreises; der Schnee liegt im Gelände knapp unter dem Eis und steigt heraus. |
| **Wind formt den Schnee** | Dünen quer zum Nordwestwind (`DuneSpacing` 6 m), Windgangeln längs | Unter der Südostsonne fangen die Kämme Licht und Schatten; nur längs liegende Verwehungen wirkten flach. |
| **Berge ringsum** | Vorberge 36 m / 7 m hoch, Kette 70 m / 22 m, Hauptkamm 108 m / 48 m | Vorne runde Kuppen, hinten scharfe Grate; der Dunst hellt die hinteren Ketten auf. |
| **Gleis durch den Pass** | Damm `EmbankmentHeight` 0,6 m, Talsohle steigt ab `PassFrom` 30 m bis zum Sattel bei `SaddleAt` 105 m um `PassHeight` 10 m | Das Gleis verschwindet über dem Sattel in der Ferne – man versteht: zur Küste ist es weit. Es endet in der Senke dahinter (`TrackEndRadius`), nie im Blick. |
| **Pass geschlossen** | Hinter dem Sattel stehen die Berge nach `PassClose` 20 m wieder ganz | Durch den Pass trifft der Himmel auf Berge bzw. den Sattel, nie auf das Ende der Landschaft. |
| **Fels nach Hangneigung** | ab `RockSlope` 38° ± `RockBlend`, erst ab den Felsbuckeln (`KnollRadius` 23 m) | Gemaltes Farbbild (Oberfläche `Terrain`) statt Dreiecksstufen: Fels geht weich in Schnee über. Farbe `Palette.Rock`. |
| **Presseis** | Rücken bei `RidgeRadius` 17,5 m im Norden | Inlandeis, das sich unter Druck aufgeworfen hat; teils vom Schnee verschluckt. |
| **Grenze für die Minigames** | nichts weiter als `OuterRadius` 130 m | MG1/MG2 bauen bei x = 200 (Tundra ab x = 140), MG3 bei x = 400. Der Hub ist während der Minigames ohnehin ausgeschaltet. |
| **Leistung** | Landschaft 4 Objekte, ≈ 44 800 Dreiecke; Gleis 3 Objekte, ≈ 2 800 Dreiecke; nur Nahbereich (bis `NearRadius` 44 m), Presseis und Gleis werfen Schatten | Wenige große Meshes im Cache von `Shapes`; das Gleis wird mit `Prims.Merge` zusammengefasst. |

- Die Spielkamera (50°, Sichtfeld 30°) sieht nie den Horizont: Sie reicht etwa 11 m über Pip hinaus. Berge und Pass
  zeigen nur die Stilprobe und flachere Kameras; im Spiel sieht man Eis, Schneerand, Dünen, Presseis und den Bahndamm.
- Eine Kamera, die höher steht als die Kämme bzw. der Sattel, sähe dahinter das Ende der Landschaft.
- Neue Werte nur in `ArtStyle.Landscape`; `ArcticLandscape.Build` baut für Spiel und Stilprobe dasselbe, Gleishöhe und
  -länge kommen aus `ArcticLandscape.TrackHeight` / `TrackLength`.

## 4. Detailgrad (`ArtStyle.Detail`)

Regel: **Rundungen sollen auf dem Bildschirm glatt wirken.**

| Für | Wert | Wie |
|---|---|---|
| Bauten und Gegenstände (`Prims.Make`) | `FacetLength = 0.08` m | Die Segmentzahl ergibt sich aus dem Umfang in der Welt (`SegmentsFor`), zwischen `MinSegments` 20 und `MaxSegments` 128. |
| Figurenkörper und eng anliegende Kleidung | `FigureSegments` / `FigureRings` = 48 / 40 | feste Stufe, damit Kleidung und Körper zusammenpassen |
| mittlere Teile der Figuren (Flossen, Brille) | `Segments` = 32 | |
| Kleinteile unter einer Handbreit (Augen, Schnabel, Schopf) | `SmallSegments` = 20 | |

- `FacetLength = 0` schaltet die Bauten zurück auf Unitys glatte Standardformen (zum Vergleich).
- Ein Detail muss in `spielansicht.png` noch erkennbar sein, sonst lieber weglassen oder vergrößern.
  Figuren unterscheiden sich vor allem über **Silhouette und eine Signalfarbe** (Helm, Schal, Kappe), nicht über Kleinkram.
- Neue runde Formen immer über `Prims.Make` oder `Shapes` bauen; keine eigenen Segmentzahlen oder Glanzwerte in den Code schreiben.
- **Helles auf Hellem braucht Form, nicht Farbe.** Iglu (Light Sand) auf Eis: Fugen zwischen den Schneeblöcken in
  `Palette.IglooJoint` und ein dunkler Eingang nach Süden (zur Kamera, weg vom Nordwestwind) – die Kuppelfarbe bleibt
  frei für die Zustände in MG1 (kalt, gemütlich, schmilzt). Laterne: gusseiserner Mast und Dach als Drehprofil
  (`Shapes.Revolve`), leuchtender Glaskasten, das Dach kaum breiter als das Glas, damit man das Licht auch von oben sieht.

### Realistische Requisiten (ADR-33)

Was ein Modell künstlich wirken lässt, ist selten die fehlende Textur, sondern die Form. Reihenfolge, in der man nachbessert:

1. **Keine messerscharfe Kante.** Jeder Quader hat eine Fase (`Detail.Bevel` = 1,2 cm) mit flächengewichteten Normalen: Die
   Fläche bleibt eben, die Kante fängt Licht. Kommt bei `Prims.Make(Cube)` und `MeshParts.Box` von selbst.
2. **Zeigen, woraus es gebaut ist.** Kiste = Latten und Eckleisten, Wand = Paneele mit Sockel, Boot = Spanten und Decksplanken.
   Fugen sind Geometrie; dunkel werden sie durch die Umgebungsverdeckung, nicht durch aufgemalte Streifen.
3. **Nichts schwebt, nichts durchdringt sich.** Tische haben Beine, Geländer Pfosten, Kleidung einen geschlossenen Rand.
4. **Leicht ungleich.** Blöcke sind 1–2 % verdreht, Schneehaufen haben fünf Formen, Schneehauben sind ungleich hoch. Der Zufall hat einen festen Startwert.
5. **Material passt zur Sache.** Neu in `ArtStyle.Surfaces`: `Wood` (Maserung längs des Bretts), `Painted` (lackiertes Blech), `Fabric` (Strick);
   `Metal` ist gebürstet, Gefieder hat eine Federstruktur.

- **Ein Material = ein Mesh:** Teile eines Gegenstands mit `Prims.Part(schlüssel, p => p.Box(…).Rod(…), …)` zusammenbauen
  (`MeshParts`). So kostet mehr Detail keine zusätzlichen Zeichenaufrufe. Der Schlüssel muss alle Maße enthalten, die die Form ändern.
- Requisiten für mehrere Szenen stehen in `Props`, die der Fischfabrik in `FishFactoryPieces`.
- Teile, die das Spiel über ihren Namen sucht, behalten ihn: `Dome`, `Door`, `Lamp`, `Chimney`, `WingL`, `WingR`, `Body`.

### Pinguine aus der Nähe (ADR-34)

- **Gefieder** (`Plumage`): Jede Feder wird einzeln gemalt und ist einfarbig; Farbbild und Struktur stammen aus derselben Rechnung.
  Runde, ausgefranste Spitzen – spitze Bögen sehen nach Fischschuppen aus. Dunkle Federn haben einen hellen Saum, sonst liest man sie nicht.
  Das Gefieder ist nur **angedeutet** (`ArtStyle.Feathers`): aus Spielentfernung wirkt der Pinguin glatt, erst aus der Nähe sieht man Federn.
- **Flügel**: breites Paddel mit Schwungfedern am Hinterrand, um `WingTurn` nach vorn gedreht, damit man von vorn die Fläche sieht. Wer
  etwas hält, greift mit dem Flügel danach (`Held`).
- **Gesicht**: Wangen, Augenhöhlen und Brauenbogen sind Relief (`Relief`), Lider und Brauen je Figur einstellbar (`MoodOf`).
  Hüte und Schirme sitzen über den Brauen: Die Kamera schaut von oben, eine tiefe Krempe verdeckt die Augen.

### Gescannte Oberflächen (ADR-34)

Schnee, Holz, Metall und Lack nutzen Scans aus `Resources/Surfaces` – nur Struktur, Helligkeit und Glanz, nie die Farbe. Vergleich mit den
gerechneten Oberflächen: `ArtStyle.Surfaces.Scans = false`. Schnee bleibt hell (dunkle Flecken wirken schmutzig), Maschinen bleiben sauber.

### Wolkenschatten und Rauch (ADR-35)

`ArtStyle.Clouds` und `ArtStyle.Smoke`, Schalter `LookEffect.CloudShadows` und `LookEffect.Smoke`. Wolkenschatten nur in Szenen im Freien.

### Bedienelemente (ADR-36)

Alle Knöpfe, Fenster, Schalter, Regler, Ampeln und Sterne kommen aus `UIKit` (`UIKit.Controls.cs`), Formen und Symbole rechnet
`UiShapes`, Maße stehen in `ArtStyle.Ui`, Farben je Knopfart in `Palette.ButtonColors`. Keine Bilddateien, keine zusätzliche Schrift.

| Knopfart (`ButtonLook`) | Wofür |
|---|---|
| `Primary` | der eine Hauptschritt auf dem Bildschirm (Simulieren, Weiter, Fertig) |
| `Secondary` | alles andere auf Fenstern und Tafeln |
| `Side` | Nebenwege am Bildrand (Notizbuch, Beispiel laden) |
| `Tool` / `Selected` | Werkzeugleiste, das aktive Werkzeug |
| `Option` | Feld in einer Auswahl |
| `Right` / `Wrong` | Auflösung nach einer Antwort |

- Bedeutung nie nur über Farbe: Haken, Ausrufezeichen und Kreuz stehen immer dabei.
- Gesperrt heißt blass mit grauer Schrift, nicht nur halb durchsichtig.
- Porträts und Titelfoto macht `Portraits` aus den Figuren des Spiels (ADR-37), Ausschnitt in `ArtStyle.Portrait`. Neue Sprecher brauchen
  nur eine Figur in `Prims.Look` mit derselben Kennung wie in der Dialogdatei; ohne Figur bleibt das Porträt weg.
- Fenster (`UIKit.Window`) sind hell mit Petrol-Streifen und Schatten, Tafeln (`UIKit.Board`) dunkel.

### Bewegung (ADR-38, ADR-40)
- Alles in `ArtStyle.Motion`. Figuren bewegt `PenguinMotion`: atmen, blinzeln, umsehen, watscheln, sprechen. Kein anderes Skript dreht den „Body“;
  wer eine Figur bewegt, verschiebt nur ihre Wurzel – das Laufen erkennt sie selbst.
- Ein Flügel, der etwas hält (Tablet, Buch), bleibt still. Porträts und Stilprobe zeigen die Ruhehaltung.
- Maschinen und Robo-Robben (`FishFactoryMotion`) fahren weich an und bremsen, nichts springt. Sie zeigen die Simulation, sie ändern sie nie.
- Wackeln, Blinken und Pulsieren bleiben Zeichen für ein Problem (Gedränge, Stau) – nie als Schmuck.

### Wölkchen (ADR-42)
`Puffs` zeigt, wo gerade etwas passiert: Dampf über schmelzenden Iglus, Schnee beim Aufstellen eines Bausteins, Schneestaub beim
Bremsen der Robo-Robben. Nur bei Handlungen, nicht beim Laden eines Bretts. Je Szene ein Zeichenaufruf und nur, solange etwas zu
sehen ist; Werte in `ArtStyle.Puff`. Neue Anlässe rufen `Puffs.In(szene)` – kein Partikelsystem, kein eigenes Mesh.

### Hintergründe (ADR-39)
- `Backdrops` baut Labor und Halle, `ArcticLandscape.BuildTundra` die Berge hinter dem Polar-Express.
- Hell und kontrastarm neben dem Brett; nichts Hohes südlich davon (die Kamera schaut von dort). Kräftige Farben gehören dem Brett.
- Jeder Raum reicht über den Bildrand hinaus und wird mit `Prims.Merge` zu wenigen Objekten.

## 5. Proportionen (`ArtStyle.Proportion`)

- **Der Pinguin ist das Maß der Welt.** `PenguinHeight` (0,76 m bei Größe 1) ist die Bezugsgröße; Türen, Laternen
  und Iglus richten sich danach. *Offen:* docs/04 nennt 0,6 m; die bestehenden Szenen sind auf 0,76 m eingerichtet.
- **Alle Figurenmaße sind Anteile der Körperhöhe** (`PenguinShape`). Größe ändern → alles skaliert mit.
- **Silhouette eines Pinguins:** unten breit, oben schmal, *kein abgesetzter Hals*. Der Umriss steht als Stützpunkte
  in `Profile` (Höhe, Radius, Versatz nach vorn) und wird weich interpoliert.
- **Erkennungszeichen** (alle im Bauplan): heller Bauch bis zur Kehle, dunkler Kopf, spitzer Schnabel,
  Flossen am Körper, Füße mit drei Zehen, gelbe Ohrflecken am Hals (Kaiserpinguin).
- **Küken** (`Chick`): rund, großer Kopf, kurze Flossen, graue Daunen, dunkle Kappe mit heller Maske.
- **Zubehör sitzt auf dem Körper, nicht an festen Koordinaten.** Kleidung ist ein vergrößertes Stück Körperoberfläche
  (`Shell` in `PenguinFigure.cs`). Augen und Gegenstände werden über Höhe und Winkel auf dem Umriss platziert.
  Ändert sich der Umriss, wandert alles mit.

## Für Blender-Assets später (docs/04 Abschnitt 6)

Dieselben Regeln gelten für importierte Modelle: *Shade Smooth*, Oberflächen nach `ArtStyle.Surfaces`, Maße relativ
zur Pinguinhöhe, Farben nur aus `Palette.Siemens` (Palette-Atlas).
