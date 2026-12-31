"""Check authored bake inputs against the shipped resources and runtime registrations."""

import json

import pytest

from tools.assets.catalog import catalog, load_catalog, resolve
from tools.assets.rendering import KINDS
from tools.settings import ROOT


def test_catalog_matches_assets_and_runtime():
    definitions = catalog()
    assert set(definitions) == set(KINDS)
    items = [item for cuts in definitions.values() for item in cuts.values()]
    assert {item.source for item in items} == set((ROOT / "assets").glob("*/*.blend"))
    assert {item.output for item in items} == set((ROOT / "src").rglob("*.g.mesh"))
    for path in (ROOT / "src/Sails").glob("*/Configuration/*.family.json"):
        config = json.loads(path.read_text())
        family = config["family"]
        deployed = {
            item.cut: item.asset
            for item in items
            if item.family == family and not item.kind.endswith("_struck")
        }
        assert deployed == {
            sail.name.removeprefix(family + "Mk").removesuffix(
                ".sail.json"
            ): json.loads(sail.read_text())["asset"]
            for sail in path.parent.glob("*.sail.json")
        }
        assert [
            item.asset
            for item in items
            if item.family == family and item.kind.endswith("_struck")
        ] == [config["struckAsset"]]


def test_timing_and_holds():
    for cut, frame in (("C", 160), ("D", 150)):
        settings = resolve("loose_foot_spritsail", cut).settings
        index = settings.reef_frames.index(frame)
        assert settings.reef_frames[index + 1] == frame
        assert settings.reef_fractions[index] < settings.reef_fractions[index + 1]
    timing = resolve("gaff", "AR").settings
    samples = dict(timing.reef_samples())
    assert list(samples)[:61] == list(range(60, 121))
    assert [samples[f] for f in (120, 160, 220, 260, 360)] == [0.2, 0.25, 0.45, 0.5, 1]


@pytest.mark.parametrize(
    "kind,cut,changes,reason",
    [
        ("gaff", "A", {"sampleInterval": 17}, "sampling"),
        ("gaff", "A", {"ringtail": "false"}, "boolean"),
        ("gaff", "A", {"ringTail": True}, "Unknown"),
        ("gaff", "AR", {"asset": "TopsailGaffMkABakedAsset"}, "Duplicate"),
        ("spencer", "A", {"source": "../other.blend"}, "Invalid source"),
        ("flying_sail", "A", {"sheet": [1, 2]}, "channel lengths"),
        ("staysail", "B", {"reefIn": [10, 9]}, "out of order"),
        ("loose_foot_spritsail", "C", {"reefFractions": [0, 1]}, "reef fractions"),
    ],
)
def test_invalid_cut(tmp_path, kind, cut, changes, reason):
    source = next(resolve(kind).source.parent.glob("*.bake.json"))
    data = json.loads(source.read_text())
    data["cuts"][cut].update(changes)
    target = tmp_path / kind / source.name
    target.parent.mkdir()
    target.write_text(json.dumps(data))
    with pytest.raises(ValueError, match=reason):
        load_catalog(tmp_path)


def test_duplicate_json_cut(tmp_path):
    folder = tmp_path / "test"
    folder.mkdir()
    (folder / "duplicate.bake.json").write_text('{"cuts":{"A":{},"A":{}}}')
    with pytest.raises(ValueError, match="Duplicate field or cut A"):
        load_catalog(tmp_path)
