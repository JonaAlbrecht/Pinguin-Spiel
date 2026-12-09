# Projektstand

**Stand 2026-10-16:** v0.2 auf `feature/v0.2-lernen-und-leben`, Spec `specs/002-v0.2-lernen-und-leben/spec.md`.

| Teil | Stand |
|---|---|
| Python-Referenz | 50 Tests grün (Modell, Waage, 8 Windrichtungen, Kaskade, Budget, Was-wäre-wenn, Lint, Inhaltsdaten) |
| C#-Kern | 52 Tests grün; Mutationen Kaskade / Windtabelle / Budget / beste Runde / Klaras Lob werden rot |
| Unity-Schicht | kompiliert gegen Unity 6000.4.10f1 (alt + neu Input, Editor); **nie im Editor gespielt** |
| Texte | alle in JSON, Lint inkl. C#-Literale und Schlüssel-Verweise |
| Grafik (19.10.) | URP, realistischer Look (ADR-27), abgestimmt mit ADR-28; nur per Stilprobe im Batchmode geprüft, kein WebGL-Build, keine Messung |
| Hub-Landschaft (21.10.) | Inland: Eis, Schneeebene, Berge ringsum, Gleis durch einen Pass in die Ferne (ADR-31); Stilprobe `hub*.png`; Play-Modus, WebGL und Bildrate ungeprüft |

| Interview Stefan (09.12.) | Learnings in docs/00–03 und docs/09 eingearbeitet (ADR-32); Spec 006 Pakete A–C umgesetzt (Abgleich mit Theo, Modell-Anzeige, Kostenbuch, Ziel-Satz, kürzere Dialoge; MG3 „Halle bauen“, ZWILLIS Erkenntnis, Hinweis freies Ausprobieren, Serien, Klara im Hub; FB-13 begründet anders, ADR-33) – kompiliert, **nicht im Editor gespielt** |

Nächste Schritte: **Spieltest mit der Zielgruppe nach Spec 006 Abschnitt 4** (vor allen neuen Features) · danach entscheiden, was von Paket B/C bleibt · Spieltest nach Spec 002 Abschnitt 4 · `.meta`-Dateien nach dem ersten Import committen ·
offene Fragen (45 s vs. 60 s, Igluwärme) mit dem Team klären · Freigabe der Siemens-Inhalte.
