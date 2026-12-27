"""Gezielt gebaute Prüf-Siedlungen, die Tests und Golden Files gemeinsam nutzen.

Jede deckt eine Regel ab, die die übrigen Golden Files nicht treffen (Review zu PR #2:
mit nur einem Schmelz-Durchlauf je Fall blieb die Kaskade ungeprüft).
"""
from __future__ import annotations


def _grid(rows: dict[int, str]) -> list[str]:
    return [rows.get(y, "." * 18) for y in range(18)]


# Zwei Iglus schmelzen, dann eines mehr: Wasser leitet besser als Iglu und reicht die Laternenwärme weiter.
MELT_TWO_PASSES = _grid({
    5: "............I.....",
    6: ".........I........",
    7: ".....L..I.........",
    8: ".......IL.........",
    9: "......L.L.........",
    10: ".......LLL.L......",
    11: "........L..L......",
    12: "......L...........",
})

# Ein einzelner Schneewall in der Mitte – für den Windschatten in allen acht Richtungen.
SINGLE_WALL = _grid({9: ".........W........"})
