"""Python-Referenz für „Modell abgleichen“ in MG1 (Spec 006 FB-03/FB-04, Interview Stefan L1).

Theo hat an den Iglus einer kleinen Siedlung gemessen. ZWILLI rechnet dieselbe Siedlung mit mehreren Windstärken
(stationäre Siedlungs-Bilanz aus ``settlement.run``, nur ``wind`` überschrieben). Der Spieler wählt die Windstärke,
bei der Rechnung und Messung zusammenpassen – das ist die Spielform von Kalibrieren und Validieren.

Die Messwerte stehen als Daten im Level-JSON (Block ``calibration``) und werden nicht aus dem Modell gerechnet;
sonst wäre der Abgleich zirkulär (Review v0.1: „genau voraus“).
"""
from __future__ import annotations

import json
from dataclasses import dataclass
from pathlib import Path

import numpy as np

from simref import settlement


@dataclass
class Calibration:
    tiles: list[str]
    winds: list[float]
    measured: list[float]
    tolerance: float


@dataclass
class Prediction:
    wind: float
    igloos: list[float]        # gerechnete Temperatur je Iglu (zeilenweise von Nordwest, wie ``measured``)
    mean_deviation: float      # mittlerer Abstand zur Messung
    max_deviation: float       # größter Abstand zur Messung
    fits: bool                 # jedes Iglu höchstens ``tolerance`` daneben


def load(level_path: Path) -> Calibration:
    d = json.loads(Path(level_path).read_text(encoding="utf-8"))
    c = d["calibration"]
    tiles = d["whatIf"][c["tilesFrom"]]["tiles"]
    return Calibration(tiles=tiles, winds=list(c["winds"]), measured=list(c["measured"]),
                       tolerance=float(c["tolerance"]))


def igloo_cells(tiles: list[str]) -> list[tuple[int, int]]:
    return [(x, y) for y, row in enumerate(tiles) for x, c in enumerate(row) if c == "I"]


def predict(cal: Calibration, level: settlement.Level, mats: settlement.MaterialSet) -> list[Prediction]:
    cells = igloo_cells(cal.tiles)
    if len(cells) != len(cal.measured):
        raise ValueError(f"{len(cells)} Iglus, aber {len(cal.measured)} Messwerte")
    out = []
    for wind in cal.winds:
        res = settlement.run(cal.tiles, settlement.with_overrides(level, {"wind": wind}), mats)
        temps = [float(res.temperatures[y, x]) for x, y in cells]
        dev = np.abs(np.array(temps) - np.array(cal.measured))
        out.append(Prediction(wind, temps, float(dev.mean()), float(dev.max()), bool(dev.max() <= cal.tolerance)))
    return out
