"""„Modell abgleichen“ in MG1 (Spec 006 FB-03/FB-04): Die Aussagen, die das Spiel dazu macht, am Modell geprüft
(Retro-Learning 7: jede Erklärung bekommt einen Test am Modell, nicht nur am Code)."""
from pathlib import Path

import pytest

from simref import settlement, settlement_calibration as calib

DATA = Path(__file__).resolve().parents[2] / "unity/PinguinKolonie/Assets/_Project/Resources/Data"
LEVEL = DATA / "Levels/MG1_Huddle_Settlement.json"


@pytest.fixture(scope="module")
def setup():
    level = settlement.load_level(LEVEL)
    mats = settlement.load_materials(DATA / "Materials/materials_settlement_v1.json")
    cal = calib.load(LEVEL)
    return level, cal, calib.predict(cal, level, mats)


def test_exactly_the_real_wind_fits_the_measurement(setup):
    """„Nur bei der passenden Windstärke liegen Rechnung und Messung beieinander.“"""
    level, _, preds = setup
    assert [p.wind for p in preds if p.fits] == [level.wind]


def test_wrong_winds_are_clearly_off(setup):
    """Die falschen Kärtchen liegen sichtbar daneben: im Mittel mehr als 2 Grad je Iglu."""
    level, _, preds = setup
    for p in preds:
        if p.wind != level.wind:
            assert p.mean_deviation > 2.0, p


def test_measurement_is_close_but_not_identical(setup):
    """Theo sagt „fast“, nicht „genau“: Die Messung ist kein Abdruck der Rechnung (Lernziel 5, Review v0.1)."""
    level, cal, preds = setup
    real = next(p for p in preds if p.wind == level.wind)
    assert 0.1 < real.max_deviation <= cal.tolerance


def test_every_igloo_has_one_measurement(setup):
    _, cal, _ = setup
    assert len(calib.igloo_cells(cal.tiles)) == len(cal.measured)


def test_calibration_does_not_show_the_example_solution(setup):
    """Retro-Learning 5: Der Abgleich verrät die Lösung aus Schritt 5 nicht."""
    level, cal, _ = setup
    assert cal.tiles != level.hint_tiles
