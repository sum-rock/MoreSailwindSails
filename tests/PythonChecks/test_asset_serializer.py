"""Exercise the extracted asset contract and validator pipeline without Blender."""

import subprocess
import sys
from unittest.mock import Mock

import pytest

from tools.assets.asset_model import Asset, Channel
from tools.assets.serializer.base_serializer import BaseSerializer
from tools.assets.serializer.serializer_factory import SerializerFactory
from tools.assets.serializer.validators.base_validator import BaseValidator
from tools.assets.serializer.writer.format import KINDS


def test_factory_covers_all_runtime_layouts_and_isolates_registrations():
    assert SerializerFactory.serializers.keys() == KINDS.keys()
    for kind in KINDS:
        a = SerializerFactory.create(kind=kind, asset=Asset({}))
        b = SerializerFactory.create(kind=kind, asset=Asset({}))
        assert isinstance(a, BaseSerializer) and a.kind == kind
        assert a.validators and all(
            isinstance(v, BaseValidator) and v.asset is a.asset for v in a.validators
        )
        assert not set(a.validators).intersection(b.validators)
        with pytest.raises(ValueError, match="different asset"):
            a.register(b.validators[0])
    with pytest.raises(ValueError, match="Unknown serializer"):
        SerializerFactory.create(kind="unknown", asset=Asset({}))


def test_registered_validators_run_in_order_before_encoding(monkeypatch):
    events = []

    class First(BaseValidator):
        def validated(self):
            events.append("first")

    class Second(BaseValidator):
        def validated(self):
            events.append("second")
            raise ValueError("invalid component")

    class Example(BaseSerializer):
        kind = "example"
        validator_types = (First,)

        def encode(self, writer):
            pytest.fail("Encoded invalid data")

    writer = Mock()
    monkeypatch.setattr(
        "tools.assets.serializer.base_serializer.ComponentWriter", writer
    )
    asset = Asset({})
    serializer = Example(asset)
    serializer.register(Second(asset))
    serializer.register(First(asset))
    with pytest.raises(ValueError, match="example: invalid component"):
        serializer.serialize()
    assert events == ["first", "second"]
    writer.assert_not_called()


def test_serialization_requires_no_extractor_manifest_or_blender():
    subprocess.run(
        [
            sys.executable,
            "-c",
            """
import sys
from tools.assets.asset_model import Asset
from tools.assets.serializer.serializer_factory import SerializerFactory
asset=Asset({"Vertices":[[0,0,0],[1,0,0],[0,1,0]], "Normals":[[0,0,1]]*3,
             "UV":[[0,0],[1,0],[0,1]],"Triangles":[0,1,2]})
binary=SerializerFactory.create(kind="staysail_struck",asset=asset).serialize()
assert binary.startswith(b"MSS2")
assert not any(key.startswith(("tools.assets.extraction","bpy","ruamel.yaml")) for key in sys.modules)
""",
        ],
        check=True,
    )


def test_handoff_preserves_samples_and_rejects_invalid_geometry():
    asset = Asset(
        data={"Vertices": [[0, 0, 0]], "UV": [[0, 0]], "Triangles": [0, 1, 2]},
        panels=("main", "topsail"),
        sensors=("WindCenter",),
        corners=(0, 1, 2, 3),
        channels={"reef": Channel((10, 10, 20), (0, 0.5, 1), {"topsail": 0.5})},
    )
    assert Asset.from_json(asset.to_json()) == asset
    with pytest.raises(ValueError, match="invalid triangles"):
        SerializerFactory.create(kind="gaff", asset=asset).serialize()


def test_gaff_serializer_registers_conditional_ringtail_validation():
    part = dict(
        Vertices=[[0, 0, 0], [1, 0, 0], [0, 1, 0]],
        UV=[[0, 0], [1, 0], [0, 1]],
        Normals=[[0, 0, 1]] * 3,
        Materials=["Cloth"],
        SubmeshTriangles=[[0, 1, 2]],
    )
    data = dict.fromkeys(
        (
            "Sail",
            "Boom",
            "BoomFittings",
            "TopBlock",
            "SheetBlock",
            "GaffSpar",
            "BoomJaws",
            "GaffJaws",
        ),
        part,
    )
    asset = Asset(
        data={},
        meshes=data,
        panels=("main", "topsail", "ringtail"),
        channels={
            "reef": Channel(
                (1, 2, 3, 4), (0, 0.1, 0.5, 1), {"topsail": 0.5, "ringtail": 0.1}
            )
        },
    )
    with pytest.raises(ValueError, match="Missing ringtail component RingtailBoom"):
        SerializerFactory.create(kind="gaff", asset=asset).serialize()
