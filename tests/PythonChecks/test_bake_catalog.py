"""Check authored bake inputs against the shipped resources and runtime registrations."""

from dataclasses import replace
import json

import pytest
from ruamel.yaml import YAML

from tools.assets.catalog import catalog, load_catalog, resolve
from tools.assets.rendering import KINDS
from tools.settings import ROOT


def test_catalog_matches_assets_and_runtime():
    definitions = catalog()
    assert set(definitions) == set(KINDS)
    items = [item for cuts in definitions.values() for item in cuts.values()]
    assert {item.source for item in items} == set((ROOT / "assets").glob("*/*.blend"))
    assert {item.output for item in items} == set((ROOT / "src").rglob("*.g.mesh"))
    sails = ROOT / "src/Sails"
    deployed = {
        (item.family, item.cut): item.asset
        for item in items
        if not item.kind.endswith("_struck")
    }
    registered = {}
    for path in sails.glob("*/Configuration/*.sail.json"):
        record = json.loads(path.read_text())
        family = record["family"]
        name = path.name.removesuffix(".sail.json")
        cut = "A" if name == family else name.removeprefix(family + "Mk")
        assert (family, cut) not in registered
        registered[family, cut] = record["asset"]
    assert registered == deployed
    for path in sails.glob("*/Configuration/*.family.json"):
        config = json.loads(path.read_text())
        family = config["family"]
        assert [
            item.asset
            for item in items
            if item.family == family and item.kind.endswith("_struck")
        ] == [config["struckAsset"]]
        assert (
            config["struckTexture"]
            == config["struckAsset"].removesuffix("BakedAsset") + ".png"
        )


def test_all_deployed_sails_declare_animation():
    for kind, cuts in catalog().items():
        for item in cuts.values():
            if kind.endswith("_struck"):
                assert not item.animation
                continue
            assert "main" in item.cloth
            assert (
                "reef" in item.animation
                or {"reefIn", "reefOut"} <= item.animation.keys()
            )
            for c in item.animation.values():
                assert len(c.frames) == len(c.fractions)
                assert c.fractions[0] == 0 and c.fractions[-1] == 1
    spencer = resolve("spencer")
    assert spencer.cloth["main"].object_name == "Sail.anim"
    assert spencer.animation["reef"].frames == (588, 636, 684)


def test_timing_and_holds():
    for cut, frame in (("C", 160), ("D", 150)):
        reef = resolve("loose_foot_spritsail", cut).animation["reef"]
        index = reef.frames.index(frame)
        assert reef.frames[index + 1] == frame
        assert reef.fractions[index] < reef.fractions[index + 1]
    for cut in ("AR", "BR", "CR", "DR"):
        reef = resolve("gaff", cut).animation["reef"]
        assert len(reef.stages[0].frames) == 26
        samples = dict(zip(reef.frames, reef.fractions, strict=True))
        assert [samples[f] for f in (70, 71, 120, 160, 220, 260, 360)] == pytest.approx(
            [1 / 30, 11 / 300, 0.2, 0.25, 0.45, 0.5, 1]
        )


def test_variant_and_cut_overrides(tmp_path):
    source = next(resolve("gaff").source.parent.glob("*.bake.yaml"))
    data = YAML(typ="safe").load(source)
    stages = data["variants"]["ringtail"]["animation"]["reef"]["stages"]
    stages[0]["fractions"] = [0, 0.15]
    data["cuts"]["AR"]["animation"] = {
        "reef": {"stages": [dict(stages[0], frames=[60, 90, 120]), *stages[1:]]}
    }
    target = tmp_path / "gaff" / source.name
    target.parent.mkdir()
    YAML(typ="safe").dump(data, target)
    definitions = load_catalog(tmp_path)
    cuts = definitions["gaff"]
    assert cuts["AR"].animation["reef"].fractions[:3] == pytest.approx([0, 0.075, 0.15])
    assert len(cuts["BR"].animation["reef"].stages[0].frames) == 26
    assert cuts["A"].animation["reef"].stages[0].fractions[-1] == 0.2
    deployed = cuts["AR"].rigging.routes["topsailSheet"]
    struck = definitions["gaff_struck"]["A"].rigging.routes["topsailSheet"]
    assert deployed.object_name == struck.object_name
    assert deployed.anchors[0] == "Cloth" and struck.anchors[0] == "Gaff"


@pytest.mark.parametrize(
    "kind,cut,changes,reason",
    [
        ("gaff", "A", {"animation": {"reef": {"stages": []}}}, "frames or stages"),
        (
            "gaff",
            "A",
            {
                "animation": {
                    "reef": {
                        "stages": [
                            {"name": "main", "frames": [1, 2], "fractions": [0, 1]}
                        ]
                    }
                }
            },
            "strike order",
        ),
        ("gaff", "A", {"variant": "missing"}, "missing"),
        ("gaff", "A", {"ringTail": True}, "Unknown"),
        ("gaff", "AR", {"asset": "TopsailGaffMkABakedAsset"}, "Duplicate"),
        ("spencer", "A", {"source": "../other.blend"}, "Invalid source"),
        ("spencer", "A", {"animation": {"reef": {"frames": [1, 2]}}}, "half-reefed"),
        (
            "flying_sail",
            "A",
            {"animation": {"sheet": {"frames": [1, 2]}}},
            "channel lengths",
        ),
        ("staysail", "B", {"animation": {"reefIn": {"frames": [10, 9]}}}, "ordered"),
        (
            "loose_foot_spritsail",
            "C",
            {
                "animation": {
                    "reef": {"frames": [1, 2, 3, 4], "fractions": [0, 0.6, 0.5, 1]}
                }
            },
            "fractions",
        ),
        ("loose_foot_spritsail", "D", {"cloth": {"main": {"uv": "bad"}}}, "UV"),
    ],
)
def test_invalid_cut(tmp_path, kind, cut, changes, reason):
    source = next(resolve(kind).source.parent.glob("*.bake.yaml"))
    data = YAML(typ="safe").load(source)
    data["cuts"][cut].update(changes)
    target = tmp_path / kind / source.name
    target.parent.mkdir()
    YAML(typ="safe").dump(data, target)
    with pytest.raises(ValueError, match=reason):
        load_catalog(tmp_path)


def test_duplicate_yaml_cut(tmp_path):
    folder = tmp_path / "test"
    folder.mkdir()
    (folder / "duplicate.bake.yaml").write_text("cuts:\n  A: {}\n  A: {}\n")
    with pytest.raises(ValueError, match='duplicate key "A"'):
        load_catalog(tmp_path)


def test_brail_anchors_follow_the_number_of_blender_hooks():
    route = resolve("loose_foot_spritsail", "A").rigging.routes["brail1"]
    for count in (34, 36):
        assert route.expand(count) == ("Luff hoop 02",) + ("Hooks",) * (count - 3) + (
            "Luff hoop 02",
            "Rails",
        )
    with pytest.raises(ValueError, match="missing hooked points"):
        route.expand(3)


def test_new_cut_overrides_scene_roles(tmp_path):
    source = next(resolve("spencer").source.parent.glob("*.bake.yaml"))
    data = YAML(typ="safe").load(source)
    data["cuts"]["Z"] = dict(
        source="other.blend",
        asset="Other",
        objects={"swivel": {"object": "Pivot"}},
        cloth={"main": {"rest": "Panel", "layer": "Layout"}},
        series={"hanks": {"pattern": "Hook{:02}"}},
    )
    target = tmp_path / "spencer" / source.name
    target.parent.mkdir()
    YAML(typ="safe").dump(data, target)
    cuts = load_catalog(tmp_path)["spencer"]
    assert cuts["Z"].objects["swivel"] == ("Pivot", "EMPTY")
    assert cuts["Z"].cloth["main"].animation_origin == "swivel"
    assert cuts["Z"].cloth["main"].rest == "Panel"
    assert cuts["Z"].cloth["main"].layer == "Layout"
    assert cuts["Z"].series["hanks"][-1] == "Hook08"
    assert cuts["A"].series["hanks"][-1] == "Hank08.anim"
    assert cuts["Z"].hardware["Splice"].objects[-1] == "Span seizing 00 5"


@pytest.mark.parametrize(
    "section,role,override",
    [
        ("objects", "swivel", {"type": "UNKNOWN"}),
        ("hardware", "Block", {"collection": "absent"}),
        ("attachments", "reef", {"origin": "absent"}),
        ("cloth", "main", {"material": "absent"}),
        ("series", "hanks", {"pattern": "Hank"}),
    ],
)
def test_invalid_resource_reports_asset_and_role(tmp_path, section, role, override):
    source = next(resolve("spencer").source.parent.glob("*.bake.yaml"))
    data = YAML(typ="safe").load(source)
    data["cuts"]["A"][section] = {role: override}
    target = tmp_path / "spencer" / source.name
    target.parent.mkdir()
    YAML(typ="safe").dump(data, target)
    with pytest.raises(ValueError, match=rf"SpencerMkABakedAsset.*{section}\.{role}"):
        load_catalog(tmp_path)


def test_blank_template_can_describe_the_flying_sail(tmp_path):
    template = ROOT / "assets/example.bake.yaml"
    data = YAML(typ="safe").load(template)
    data.update(family="FishermansFlyingSail", kind="flying_sail")
    defaults = data["defaults"]
    defaults["cloth"]["main"].update(object="Fishermans Flying Sail", layer="ClothUV")
    defaults["materials"]["names"]["canvas"] = "Fisherman's flax canvas"
    defaults["materials"]["baseNode"] = "Flax canvas"
    defaults["objects"]["WindCenter"]["object"] = "WindCenter"
    for key, start in (("sheet", 100), ("reefIn", 500), ("reefOut", 250)):
        defaults["animation"][key]["frames"] = list(range(start, start + 101, 20))
    item = resolve("flying_sail")
    data["cuts"]["A"].update(source=item.source.name, asset=item.asset)
    target = tmp_path / "family" / "Filled.bake.yaml"
    target.parent.mkdir()
    YAML(typ="safe").dump(data, target)
    assert load_catalog(tmp_path)["flying_sail"]["A"] == replace(
        item, source=target.parent / item.source.name
    )


@pytest.mark.parametrize("invalid", ["cuts: [", "[]", "!!python/object:unknown {}"])
def test_invalid_yaml_reports_path(tmp_path, invalid):
    path = tmp_path / "family" / "Bad.bake.yaml"
    path.parent.mkdir()
    path.write_text(invalid)
    with pytest.raises(ValueError, match="Bad.bake.yaml"):
        load_catalog(tmp_path)
