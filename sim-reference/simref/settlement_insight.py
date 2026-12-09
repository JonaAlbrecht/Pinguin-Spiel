"""Python-Referenz für ZWILLIS Erkenntnis nach den Sternen in MG1 (Spec 006 FB-10, Interview Stefan L2).

Simulation liefert mehr als „geschafft / nicht geschafft“: ZWILLI rechnet die Siedlung des Spielers zusätzlich ohne
ihre Schneewälle und je einmal ohne jede einzelne Laterne und sagt, was die Wälle und was eine Laterne im Mittel an
Wärme für die Iglus bringen. Gerechnet wird der Gleichgewichtszustand ohne Schmelzen (``settlement.solve``),
denn die Frage ist „was bringt dieser Baustein“, nicht „was schmilzt danach“.
"""
from __future__ import annotations

from dataclasses import dataclass

import numpy as np

from simref import settlement


@dataclass
class Insight:
    igloos: int
    walls: int
    lanterns: int
    wall_gain: float           # so viel Grad wärmer sind die Iglus im Mittel durch alle Schneewälle zusammen
    lantern_gain: float        # so viel Grad bringt eine Laterne den Iglus im Mittel (Mittel über alle Laternen)
    lanterns_like_walls: float  # so viele Laternen bringen zusammen so viel wie alle Wälle


def _mean_igloo(tiles: list[str], t: np.ndarray, cells: list[tuple[int, int]]) -> float:
    return float(np.mean([t[y, x] for x, y in cells]))


def _without(tiles: list[str], cells: list[tuple[int, int]]) -> list[str]:
    rows = [list(r) for r in tiles]
    for x, y in cells:
        rows[y][x] = "."
    return ["".join(r) for r in rows]


def compute(tiles: list[str], level: settlement.Level, mats: settlement.MaterialSet) -> Insight:
    tiles = [str(r) for r in tiles]
    igloos = [(x, y) for y, r in enumerate(tiles) for x, c in enumerate(r) if c == "I"]
    walls = [(x, y) for y, r in enumerate(tiles) for x, c in enumerate(r) if c == "W"]
    lanterns = [(x, y) for y, r in enumerate(tiles) for x, c in enumerate(r) if c == "L"]
    if not igloos:
        return Insight(0, len(walls), len(lanterns), 0.0, 0.0, 0.0)
    base = _mean_igloo(tiles, settlement.solve(tiles, level, mats), igloos)
    wall_gain = base - _mean_igloo(tiles, settlement.solve(_without(tiles, walls), level, mats), igloos) if walls else 0.0
    gains = [base - _mean_igloo(tiles, settlement.solve(_without(tiles, [c]), level, mats), igloos) for c in lanterns]
    lantern_gain = float(np.mean(gains)) if gains else 0.0
    like = wall_gain / lantern_gain if lantern_gain > 0 else 0.0
    return Insight(len(igloos), len(walls), len(lanterns), float(wall_gain), lantern_gain, float(like))
