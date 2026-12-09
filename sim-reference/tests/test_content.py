"""Inhaltsdaten, die das Spiel zur Laufzeit ungeprüft liest – ein Fehler hier fällt sonst erst im Editor auf."""
import json
import re
from pathlib import Path

import pytest

ROOT = Path(__file__).resolve().parents[2]
DATA = ROOT / "unity/PinguinKolonie/Assets/_Project/Resources/Data"
SCRIPTS = ROOT / "unity/PinguinKolonie/Assets/_Project/Scripts"


def load(rel):
    return json.loads((DATA / rel).read_text(encoding="utf-8"))


@pytest.fixture(scope="module")
def dialogue():
    """Alle Dialogdateien zusammen, wie GameData.Load sie lädt (dialogue_de.json plus je Minigame eine eigene)."""
    merged = {"speakers": [], "nodes": []}
    for file in sorted((DATA / "Dialogue").glob("*.json")):
        doc = json.loads(file.read_text(encoding="utf-8"))
        merged["speakers"] += doc.get("speakers", [])
        merged["nodes"] += doc["nodes"]
    return merged


def test_every_line_has_a_known_speaker(dialogue):
    speakers = {s["id"] for s in dialogue["speakers"]}
    unknown = {l["speaker"] for n in dialogue["nodes"] for l in n["lines"]} - speakers
    assert not unknown


def test_dialogue_ids_are_unique(dialogue):
    ids = [n["id"] for n in dialogue["nodes"]]
    assert len(ids) == len(set(ids))


def test_speaker_colours_are_valid_hex(dialogue):
    for s in dialogue["speakers"]:
        assert re.fullmatch(r"#[0-9A-Fa-f]{6}", s["color"]), s


def test_new_characters_each_have_a_hub_line(dialogue):
    """Theo, Klara und Flocke sind im Hub ansprechbar (Spec 002 UX-25)."""
    ids = {n["id"] for n in dialogue["nodes"]}
    assert {"hub_theo", "hub_klara", "hub_flocke"} <= ids


MAX_BUBBLES_IN_A_ROW = 3


def test_no_dialogue_has_more_than_three_bubbles_in_a_row(dialogue):
    """Erst tun, dann erklären (Interview Stefan L5, docs/00 Regel 8, Spec 006 FB-07): Nach höchstens drei
    Sprechblasen handelt der Spieler wieder. Längere Knoten werden gekürzt oder mit einer Handlung geteilt."""
    too_long = {n["id"]: len(n["lines"]) for n in dialogue["nodes"] if len(n["lines"]) > MAX_BUBBLES_IN_A_ROW}
    assert not too_long, too_long


def test_no_line_claims_the_computer_is_exact(dialogue):
    """Review zu PR #2: „genau voraus“ widersprach Lernziel 5 – ein Modell ist eine Vereinfachung."""
    for n in dialogue["nodes"]:
        for l in n["lines"]:
            assert "genau voraus" not in l["text"], n["id"]


CARDS = sorted((DATA / "Transfer").glob("*.json"))


@pytest.fixture(scope="module")
def recall():
    """Alle „Kurz nachgedacht“-Fragen aller Transfer-Karten (Schaltschrank, Akku, …)."""
    return [q for f in CARDS for q in json.loads(f.read_text(encoding="utf-8")).get("retrieval", [])]


def test_each_recall_question_has_exactly_one_right_answer(recall):
    for q in recall:
        assert sum(o["correct"] for o in q["options"]) == 1, q["question"]
        assert all(o["feedback"]["de"] for o in q["options"])


def test_right_answer_is_not_always_in_the_same_place(recall):
    """QA-Befund: Stand die richtige Antwort immer oben, lernte man „oben ist richtig“."""
    positions = {[o["correct"] for o in q["options"]].index(True) for q in recall}
    assert len(positions) > 1


@pytest.mark.parametrize("card", CARDS, ids=lambda f: f.stem)
def test_every_transfer_card_is_a_draft_until_approved(card):
    """Siemens-Inhalte sind Vorschläge: ohne vollständige Freigabe zeigt das Spiel „ENTWURF“ (UX-11)."""
    d = json.loads(card.read_text(encoding="utf-8"))
    for key in ("headline", "body", "takeaway", "translation", "approval", "product", "siemensBusiness"):
        assert key in d, key
    assert not all(d["approval"].values()), "Freigabe eingetragen – bitte bewusst prüfen und diesen Test anpassen"


def test_transfer_screen_follows_the_settlement():
    """Nach MG1 der Schaltschrank. Der Akku-Transfer nach dem Prolog entfiel mit dem Prolog (18.10.2026)."""
    code = (SCRIPTS / "Core/GameRoot.cs").read_text(encoding="utf-8")
    assert "PrologueHuddle" not in code and "PlayBattery" not in code
    assert code.index("SettlementMinigame.Create") < code.index("TransferScreen.Play(this)")


def test_kalle_builds_outside_before_the_lab():
    """Kalles Versuch ist echt und läuft draußen im Hub – im Labor gibt es nur ZWILLIS Rechnung (18.10.2026)."""
    root = (SCRIPTS / "Core/GameRoot.cs").read_text(encoding="utf-8")
    assert root.index("_hub.PlayKalleAttempt(") < root.index("SettlementMinigame.Create")
    lab = (SCRIPTS / "Minigames/MG1_Huddle/SettlementMinigame.cs").read_text(encoding="utf-8")
    assert 'Say("kalle_intro")' not in lab and 'Say("kalle_after")' not in lab
    hub = (SCRIPTS / "Hub/HubWorld.cs").read_text(encoding="utf-8")
    assert 'Say("kalle_intro")' in hub and 'Say("kalle_after")' in hub


def test_pair_lesson_follows_the_scale_in_step_2():
    """Die Rechentafel (Laterne und Iglu) steht direkt nach der Waage und meldet den Zeitschritt fürs Notizbuch."""
    code = (SCRIPTS / "Minigames/MG1_Huddle/SettlementMinigame.cs").read_text(encoding="utf-8")
    scale = code.index("private IEnumerator PhaseScale()")
    wave = code.index("private IEnumerator PhaseWave()")
    lesson = code.index("PairLessonView.Play(")
    assert scale < code.index('Hud.Say("phase2_done")', scale) < lesson < code.index('AddGlossary("timestep")') < wave


def test_level_grids_are_complete():
    lv = load("Levels/MG1_Huddle_Settlement.json")
    w, h = lv["grid"]["width"], lv["grid"]["height"]
    grids = {"initialTiles": lv["initialTiles"], "kalleTiles": lv["kalleTiles"], "hintTiles": lv["hintTiles"]}
    grids.update({f"whatIf.{k}": v["tiles"] for k, v in lv["whatIf"].items()})
    for name, rows in grids.items():
        assert len(rows) == h, name
        assert all(len(r) == w for r in rows), name
        assert set("".join(rows)) <= set(".ILW=~"), name


def test_every_glossary_phase_is_triggered_by_the_game():
    """Ein Begriff, dessen Phase der Code nie meldet, landet nie im Notizbuch."""
    phases = {g["phase"] for g in load("Content/mg1_content_de.json")["glossary"]}
    code = "".join(p.read_text(encoding="utf-8") for p in SCRIPTS.rglob("*.cs"))
    triggered = set(re.findall(r'AddGlossary\("(\w+)"\)', code))
    # „transfer“ (Schaltschrank) ist seit v0.1 nur auf der Transfer-Karte erklärt – bewusst nicht im Notizbuch.
    assert phases - triggered == {"transfer"}


def test_ui_placeholders_are_numbered_from_zero():
    """string.Format wirft zur Laufzeit, wenn {1} ohne {0} steht oder Klammern nicht passen."""
    ui = load("Content/ui_de.json")
    def walk(d):
        for k, v in d.items():
            if isinstance(v, dict):
                yield from walk(v)
            elif isinstance(v, str) and k != "note":
                yield k, v
    for key, text in walk(ui):
        nums = sorted({int(n) for n in re.findall(r"\{(\d+)(?::[^}]*)?\}", text)})
        assert nums == list(range(len(nums))), key
        assert text.count("{") == text.count("}"), key


def test_flow_runs_all_three_minigames_in_story_order():
    """Siedlung → Tilda und Polar-Express → Olaf und Fischfabrik, je mit „So macht's Siemens“ (19.10.2026)."""
    code = (SCRIPTS / "Core/GameRoot.cs").read_text(encoding="utf-8")
    flow = code[code.index("private IEnumerator Flow()"):code.index("private IEnumerator PlaySettlement()")]
    assert flow.index("PlaySettlement()") < flow.index('WaitForTalk("tilda")') < flow.index("PlayPolarExpress()") \
        < flow.index('WaitForTalk("olaf")') < flow.index("PlayFishFactory()") < flow.index("EndScreen(")
    for call in ("TransferScreen.Play(this)", "PolarExpressTransfer.Play(this)", "FishFactoryTransfer.Play(this)"):
        assert call in code


def test_every_phase_has_one_short_goal():
    """Ein Ziel zur Zeit (Spec 006 FB-06, docs/00 Regel 9): Jeder Schritt jedes Minigames hat genau einen Ziel-Satz,
    der unter die Phasenleiste passt."""
    for file in sorted((DATA / "Content").glob("mg*_content_de.json")):
        for phase in json.loads(file.read_text(encoding="utf-8"))["phases"]:
            goal = phase.get("goal", "")
            assert goal, f"{file.name}: Schritt {phase['id']} ohne Ziel"
            assert len(goal) <= 80, f"{file.name}: Ziel zu lang: {goal}"
            assert goal.count(".") + goal.count("!") + goal.count("?") == 1, f"{file.name}: genau ein Satz: {goal}"
