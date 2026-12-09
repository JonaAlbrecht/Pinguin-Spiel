"""ZWILLIS Erkenntnis nach den Sternen (Spec 006 FB-10): Was das Spiel sagt, ist am Modell geprüft."""
from pathlib import Path

import pytest

from simref import settlement, settlement_insight as si
from simref.cases import SINGLE_WALL

DATA = Path(__file__).resolve().parents[2] / "unity/PinguinKolonie/Assets/_Project/Resources/Data"


@pytest.fixture(scope="module")
def model():
    level = settlement.load_level(DATA / "Levels/MG1_Huddle_Settlement.json")
    return level, settlement.load_materials(DATA / "Materials/materials_settlement_v1.json")


def _with_walls(tiles):
    g = [list(r) for r in tiles]
    for i in range(6, 14):
        g[5][i] = "W"
    return ["".join(r) for r in g]


def test_lanterns_warm_the_igloos(model):
    level, mats = model
    assert si.compute(level.hint_tiles, level, mats).lantern_gain > 0


def test_walls_upwind_warm_the_igloos(model):
    """Wälle im Nordwesten (Wind von oben links) halten den Wind ab: Die Iglus dahinter werden wärmer."""
    level, mats = model
    assert si.compute(_with_walls(level.hint_tiles), level, mats).wall_gain > 0


def test_no_walls_no_wall_gain(model):
    level, mats = model
    ins = si.compute(level.hint_tiles, level, mats)
    assert ins.walls == 0 and ins.wall_gain == 0.0 and ins.lanterns_like_walls == 0.0


def test_wall_gain_matches_two_solves(model):
    """Die Aussage „ohne Wälle wären die Iglus im Schnitt x Grad kälter“ ist genau der Unterschied zweier Rechnungen."""
    level, mats = model
    tiles = _with_walls(level.hint_tiles)
    igloos = [(x, y) for y, r in enumerate(tiles) for x, c in enumerate(r) if c == "I"]
    with_w = settlement.solve(tiles, level, mats)
    without = settlement.solve([r.replace("W", ".") for r in tiles], level, mats)
    expected = sum(with_w[y, x] - without[y, x] for x, y in igloos) / len(igloos)
    assert si.compute(tiles, level, mats).wall_gain == pytest.approx(expected, rel=1e-9)


def test_no_igloos_no_insight(model):
    level, mats = model
    assert si.compute(SINGLE_WALL, level, mats).igloos == 0
