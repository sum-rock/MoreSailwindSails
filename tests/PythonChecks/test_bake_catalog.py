"""Check authored bake inputs against the shipped resources and runtime registrations."""

from dataclasses import replace

import pytest
from ruamel.yaml import YAML

from tools.assets.yaml_config import read_mapping
from tools.assets.extraction.catalog import Catalog
from tools.assets.serializer.writer.format import KINDS
from tools.settings import ROOT


def test_catalog_matches_assets_and_runtime():
    definitions = Catalog.all()
    items = [item for cuts in definitions.values() for item in cuts.values()]
    assert {item.kind for item in items} == set(KINDS)
    assert {item.source for item in items} == set((ROOT / "assets").glob("*/*.blend"))
    assert {item.output for item in items} == set((ROOT / "src").rglob("*.g.mesh"))
    sails = ROOT / "src/Sails"
    deployed = {
        (item.family, item.cut): item.asset
        for item in items
        if not item.kind.endswith("_struck")
    }
    registered = {}
    for path in sails.glob("*/Configuration/*.sail.yaml"):
        record = read_mapping(path)
        family = record["family"]
        name = path.name.removesuffix(".sail.yaml")
        cut = "A" if name == family else name.removeprefix(family + "Mk")
        assert (family, cut) not in registered
        registered[family, cut] = record["asset"]
    assert registered == deployed
    for path in sails.glob("*/Configuration/*.family.yaml"):
        config = read_mapping(path)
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
    for cuts in Catalog.all().values():
        for item in cuts.values():
            if item.kind.endswith("_struck"):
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
    spencer = Catalog.resolve("spencer")
    assert spencer.cloth["main"].object_name == "Sail.anim"
    assert spencer.animation["reef"].frames == (588, 636, 684)


def test_timing_and_holds():
    for cut, frame in (("C", 160), ("D", 150)):
        reef = Catalog.resolve("loose_foot_spritsail", cut).animation["reef"]
        index = reef.frames.index(frame)
        assert reef.frames[index + 1] == frame
        assert reef.fractions[index] < reef.fractions[index + 1]
    for cut in ("AR", "BR", "CR", "DR"):
        reef = Catalog.resolve("gaff", cut).animation["reef"]
        assert len(reef.stages[0].frames) == 26
        samples = dict(zip(reef.frames, reef.fractions, strict=True))
        assert [samples[f] for f in (70, 71, 120, 160, 220, 260, 360)] == pytest.approx(
            [1 / 30, 11 / 300, 0.2, 0.25, 0.45, 0.5, 1]
        )


def test_variant_and_cut_overrides(tmp_path):
    source = next(Catalog.resolve("gaff").source.parent.glob("*.bake.yaml"))
    data = YAML(typ="safe").load(source)
    stages = data["variants"]["ringtail"]["animation"]["reef"]["stages"]
    stages[0]["fractions"] = [0, 0.15]
    data["cuts"]["AR"]["animation"] = {
        "reef": {"stages": [dict(stages[0], frames=[60, 90, 120]), *stages[1:]]}
    }
    target = tmp_path / "gaff" / source.name
    target.parent.mkdir()
    YAML(typ="safe").dump(data, target)
    definitions = Catalog.load(tmp_path)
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
        ("gaff", "A", {"restFrame": -1}, "restFrame"),
        (
            "gaff",
            "A",
            {"canvas": {"regions": {"main": [0, 0, 1200, 500]}}},
            "canvas.regions.main",
        ),
        (
            "gaff",
            "A",
            {
                "resources": [
                    dict(kind="measurement", role="GaffLength", source="missing")
                ]
            },
            "unknown source",
        ),
        ("gaff", "A", {"cloth": {"main": {"indices": {"Peak": 0}}}}, "distinct"),
        ("staysail", "A", {"cloth": {"main": {"grid": [0, 1]}}}, "grid"),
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
    source = next(Catalog.resolve(kind).source.parent.glob("*.bake.yaml"))
    data = YAML(typ="safe").load(source)
    data["cuts"][cut].update(changes)
    target = tmp_path / kind / source.name
    target.parent.mkdir()
    YAML(typ="safe").dump(data, target)
    with pytest.raises(ValueError, match=reason):
        Catalog.load(tmp_path)


def test_duplicate_yaml_cut(tmp_path):
    folder = tmp_path / "test"
    folder.mkdir()
    (folder / "duplicate.bake.yaml").write_text("cuts:\n  A: {}\n  A: {}\n")
    with pytest.raises(ValueError, match='duplicate key "A"'):
        Catalog.load(tmp_path)


def test_brail_anchors_follow_the_number_of_blender_hooks():
    route = Catalog.resolve("loose_foot_spritsail", "A").rigging.routes["brail1"]
    for count in (34, 36):
        assert route.expand(count) == ("Luff hoop 02",) + ("Hooks",) * (count - 3) + (
            "Luff hoop 02",
            "Rails",
        )
    with pytest.raises(ValueError, match="missing hooked points"):
        route.expand(3)


def test_new_cut_overrides_scene_roles(tmp_path):
    source = next(Catalog.resolve("spencer").source.parent.glob("*.bake.yaml"))
    data = YAML(typ="safe").load(source)
    data["cuts"]["Z"] = dict(
        source="other.blend",
        asset="Other",
        resources=[
            {"kind": "object", "role": "swivel", "name": "Pivot"},
            {"kind": "series", "role": "hanks", "pattern": "Hook{:02}"},
        ],
        cloth={"main": {"rest": "Panel", "layer": "Layout"}},
    )
    target = tmp_path / "spencer" / source.name
    target.parent.mkdir()
    YAML(typ="safe").dump(data, target)
    cuts = Catalog.load(tmp_path)["spencer"]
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
        ("object", "swivel", {"type": "UNKNOWN"}),
        ("hardware", "Block", {"collection": "absent"}),
        ("attachment", "reef", {"origin": "absent"}),
        ("cloth", "main", {"material": "absent"}),
        ("series", "hanks", {"pattern": "Hank"}),
    ],
)
def test_invalid_resource_reports_asset_and_role(tmp_path, section, role, override):
    source = next(Catalog.resolve("spencer").source.parent.glob("*.bake.yaml"))
    data = YAML(typ="safe").load(source)
    if section == "cloth":
        data["cuts"]["A"]["cloth"] = {role: override}
    else:
        data["cuts"]["A"]["resources"] = [dict(kind=section, role=role, **override)]
    target = tmp_path / "spencer" / source.name
    target.parent.mkdir()
    YAML(typ="safe").dump(data, target)
    with pytest.raises(ValueError, match=rf"SpencerMkABakedAsset.*{section}\.{role}"):
        Catalog.load(tmp_path)


def test_blank_template_can_describe_the_flying_sail(tmp_path):
    template = ROOT / "assets/example.bake.yaml"
    data = YAML(typ="safe").load(template)
    data.update(family="FishermansFlyingSail", kind="flying_sail")
    defaults = data["defaults"]
    defaults["cloth"]["main"].update(object="Fishermans Flying Sail", layer="ClothUV")
    defaults["materials"]["names"]["canvas"] = "Fisherman's flax canvas"
    defaults["materials"]["baseNode"] = "Flax canvas"
    defaults["resources"][0]["name"] = "WindCenter"
    for key, start in (("sheet", 100), ("reefIn", 500), ("reefOut", 250)):
        defaults["animation"][key]["frames"] = list(range(start, start + 101, 20))
    item = Catalog.resolve("flying_sail")
    data["cuts"]["A"].update(source=item.source.name, asset=item.asset)
    target = tmp_path / "family" / "Filled.bake.yaml"
    target.parent.mkdir()
    YAML(typ="safe").dump(data, target)
    assert Catalog.load(tmp_path)["flying_sail"]["A"] == replace(
        item, source=target.parent / item.source.name
    )


@pytest.mark.parametrize("invalid", ["cuts: [", "[]", "!!python/object:unknown {}"])
def test_invalid_yaml_reports_path(tmp_path, invalid):
    path = tmp_path / "family" / "Bad.bake.yaml"
    path.parent.mkdir()
    path.write_text(invalid)
    with pytest.raises(ValueError, match="Bad.bake.yaml"):
        Catalog.load(tmp_path)


def test_resources_merge_by_kind_and_role_in_declaration_order(tmp_path):
    source = next(Catalog.resolve("spencer").source.parent.glob("*.bake.yaml"))
    data = YAML(typ="safe").load(source)
    data["variants"] = {
        "tall": {
            "resources": [
                dict(kind="object", role="gaff", name="Variant frame"),
                dict(kind="collection", role="gaff", name="Variant hardware"),
                dict(kind="object", role="extra", name="Extra", type="EMPTY"),
            ]
        }
    }
    data["cuts"]["B"] = dict(
        source="tall.blend",
        asset="Tall",
        variant="tall",
        resources=[
            dict(kind="object", role="gaff", name="Cut frame"),
            dict(kind="object", role="last", name="Last", type="MESH"),
            dict(kind="hardware", role="Gaff", append=["New band"]),
        ],
    )
    path = tmp_path / "spencer" / source.name
    path.parent.mkdir()
    YAML(typ="safe").dump(data, path)
    cuts = Catalog.load(tmp_path)["spencer"]
    base, cut = cuts["A"], cuts["B"]
    assert base.objects["gaff"] == ("GaffAssembly", "EMPTY")
    assert cut.objects["gaff"] == ("Cut frame", "EMPTY")
    assert cut.collections["gaff"] == "Variant hardware"
    assert cut.origins["gaff"].mode == "translation"
    assert list(cut.objects) == [*base.objects, "extra", "last"]
    assert cut.hardware["Gaff"].append == ("New band",)
    assert cut.hardware["Gaff"].collection == "gaff"


@pytest.mark.parametrize(
    "entries,reason",
    [
        ([dict(kind="object", role="gaff")] * 2, "Duplicate resource object.gaff"),
        ([dict(kind="unknown", role="mast")], "unknown.mast"),
        (
            [dict(kind="object", role="mast", location="x")],
            "object.mast.*Unknown fields",
        ),
        ([dict(kind="collection", role="extra")], "collection.extra.*name"),
        ([dict(kind="object")], "invalid kind or role"),
        ([dict(role="mast")], "invalid kind or role"),
        ({}, "resources must be a list"),
    ],
)
def test_invalid_resource_list(tmp_path, entries, reason):
    source = next(Catalog.resolve("spencer").source.parent.glob("*.bake.yaml"))
    data = YAML(typ="safe").load(source)
    data["cuts"]["A"]["resources"] = entries
    path = tmp_path / "spencer" / source.name
    path.parent.mkdir()
    YAML(typ="safe").dump(data, path)
    with pytest.raises(ValueError, match=rf"SpencerMkABakedAsset.*{reason}"):
        Catalog.load(tmp_path)


def test_spritsail_resources_preserve_roles_across_variants_and_struck():
    base = Catalog.resolve("loose_foot_spritsail")
    top = Catalog.resolve("loose_foot_spritsail", "D")
    struck = Catalog.resolve("loose_foot_spritsail_struck")
    assert len(base.series["hoops"]) == 5
    assert top.series["hoops"] == (*base.series["hoops"], "Luff hoop 05")
    assert top.patterns["topHoop"] == ("Topsail hoop {}", "Topsail lashing {}")
    assert top.rigging.spar == "Spar"
    assert struck.rigging.spar == "Sprit.struck"
    assert list(struck.rigging.fittings.values()) == [
        "Tie.01",
        "Tie.02",
        "Tie.03",
        "Tie.04",
    ]
    assert not struck.rigging.routes
    spencer = Catalog.resolve("spencer")
    assert spencer.properties["reef"] == "Reef"
    assert spencer.attachments["reef"].object_name == "ReefLineAttachment"


def test_geometry_resolves_per_cut(tmp_path):
    source = next(Catalog.resolve("gaff").source.parent.glob("*.bake.yaml"))
    data = YAML(typ="safe").load(source)
    data["cuts"]["A"].update(
        restFrame=4,
        resources=[dict(kind="measurement", role="GaffLength", axis="x")],
        canvas={"regions": {"main": [0, 0, 1000, 500]}},
    )
    target = tmp_path / "family" / source.name
    target.parent.mkdir()
    YAML(typ="safe").dump(data, target)
    cuts = Catalog.load(tmp_path)["gaff"]
    assert cuts["A"].rest_frame == 4
    assert cuts["A"].measurements["GaffLength"].source == "gaff"
    assert cuts["A"].measurements["GaffLength"].axis == "x"
    assert cuts["AR"].measurements["GaffLength"].axis == "y"
    assert cuts["A"].canvas.bounds("main") == (0, 0, 1000, 500)
    assert cuts["AR"].canvas.bounds("ringtail") == (512, 512, 1024, 1024)
    assert Catalog.resolve("staysail").cloth["main"].grid_corners == (0, 24, 800, 824)
    assert Catalog.resolve("spencer_struck").cloth["target"].grid_corners == (
        0,
        16,
        255,
        271,
    )


def test_component_variants_keep_fitting_order_and_parent_frames():
    main = Catalog.resolve("loose_foot_spritsail")
    top = Catalog.resolve("loose_foot_spritsail", "D")
    assert main.motions["SpritRotation"].mode == "hinge"
    assert "SparTransform" not in main.motions
    assert top.motions["SparTransform"].source == "spar"
    assert top.sensors["WindCenterMain"] == "main"
    assert sorted(top.bindings, key=lambda role: top.bindings[role].order)[:4] == [
        "Sprit",
        "Top sheet",
        "Yard",
        "Heel",
    ]
    hoops = top.bindings["Luff hoop {:02}"]
    assert (hoops.extra, hoops.start, hoops.offset) == ("fairlead", 2, -1)
    assert top.bindings["corners"].mode == "vertex"
    assert Catalog.resolve("gaff", "AR").motions["ClubTransform"].stage == "ringtail"
    struck = Catalog.resolve("gaff_struck")
    assert struck.hardware["Shaft"].relative_to == "roll"
    assert struck.hardware["ThroatBlock"].relative_to == "mast"


@pytest.mark.parametrize(
    "resource,reason",
    [
        (dict(kind="motion", role="SpritRotation", source="absent"), "unknown source"),
        (dict(kind="motion", role="SpritRotation", mode="rigid"), "expected hinge"),
        (dict(kind="sensor", role="WindCenter", origin="absent"), "unknown origin"),
        (dict(kind="binding", role="Heel", target="invalid"), "unknown mount"),
        (dict(kind="binding", role="Rails", order=1), "duplicate fitting order"),
        (dict(kind="binding", role="Heel", source="absent"), "unknown source"),
        (
            dict(kind="binding", role="Luff hoop {:02}", extra="absent"),
            "patterns.absent",
        ),
        (
            dict(kind="binding", role="Luff hoop {:02}", pattern="heel"),
            "numbered pattern",
        ),
        (dict(kind="hardware", role="Sprit", relativeTo="absent"), "unknown origin"),
    ],
)
def test_invalid_component_references(tmp_path, resource, reason):
    source = next(
        Catalog.resolve("loose_foot_spritsail").source.parent.glob("*.bake.yaml")
    )
    data = YAML(typ="safe").load(source)
    data["cuts"]["A"]["resources"] = [resource]
    target = tmp_path / "family" / source.name
    target.parent.mkdir()
    YAML(typ="safe").dump(data, target)
    with pytest.raises(ValueError, match=reason):
        Catalog.load(tmp_path)


def test_another_family_can_reuse_a_collector(tmp_path, monkeypatch):
    from tools.assets import runner
    from tools.assets.asset_model import Asset
    from unittest.mock import Mock

    source = next(Catalog.resolve("staysail").source.parent.glob("*.bake.yaml"))
    for folder in ("first", "second"):
        target = tmp_path / folder / source.name
        target.parent.mkdir()
        data = YAML(typ="safe").load(source)
        if folder == "second":
            data.update(family="AnotherStay", command="another_stay")
            for entry in [*data["cuts"].values(), data["struck"]]:
                entry["asset"] = "Another" + entry["asset"]
        YAML(typ="safe").dump(data, target)
    definitions = Catalog.load(tmp_path)
    monkeypatch.setattr(Catalog, "all", lambda: definitions)
    for suffix in ("", "_struck"):
        key = "another_stay" + suffix
        item = Catalog.resolve(key)
        assert item.kind == "staysail" + suffix
        assert item.source.parent == tmp_path / "second"
        assert item.output.parent == ROOT / "src/Sails/AnotherStay/Internal/Bakes"
        assert Catalog.resolve(item.kind).source.parent == tmp_path / "first"
        calls = []

        def extract(**kwargs):
            calls.append(kwargs)
            return Asset({}), None

        monkeypatch.setattr(runner, "extract", extract)
        monkeypatch.setattr(
            runner.SerializerFactory,
            "create",
            lambda **kwargs: Mock(serialize=lambda: b"mesh"),
        )
        runner.run(
            blender="blender",
            asset=key,
            cut="A",
            output=tmp_path / "temporary.mesh",
            check=False,
        )
        assert calls == [
            dict(asset=key, cut="A", source=item.source, blender="blender")
        ]
