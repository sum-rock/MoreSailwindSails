"""Pin MSS2 layout, float rounding, validation and standalone review output."""

from hashlib import sha256
from struct import pack, pack_into
from pathlib import Path
import sys

from click.testing import CliRunner
import pytest

from tools.assets.inspection import sections
from tools.assets.serializer.writer.writer import Writer
from tools.cli import main


def test_mesh_layout():
    writer = Writer("staysail")
    # This midpoint rounds differently if passed directly to a float32 packer.
    writer.array("points", "3f", [[1 + 2**-24, -0.0, 2]])
    writer.array("indices", "i", [0, 1, 2])
    writer.array("large", "i", [0, 65535, 65536])
    result = writer.finish()
    assert result == writer.finish()
    assert result[:36] == b"MSS2" + sha256(result[36:]).digest()
    kind, fields = sections(result)
    assert kind == "staysail"
    assert fields["points"] == ("3f", pack("<3f", 1 + 2**-23, 0, 2))
    assert fields["indices"] == ("H", pack("<3H", 0, 1, 2))
    assert fields["large"] == ("i", pack("<3i", 0, 65535, 65536))


def test_inspect_embedded_assets():
    assets = list((Path(__file__).resolve().parents[2] / "src").rglob("*.g.mesh"))
    assert len(assets) >= 19
    for asset in assets:
        result = CliRunner().invoke(main, ["assets", "inspect", str(asset)])
        assert result.exit_code == 0, result.output
        assert "MSS2 (version 2)" in result.output and "SHA-256: OK" in result.output
        assert "Parts:" in result.output and "Animation samples:" in result.output
        if asset.name == "TopsailGaffMkARBakedAsset.g.mesh":
            for field in (
                "Kind: gaff ",
                "Parts: 12",
                "Animation samples: 36",
                "Sail.RestTransform",
                "Sail.Submesh.0.Material: Cloth",
                "HalyardTie",
                "ForwardHalyard",
                "WindCenter.Position",
            ):
                assert field in result.output
    assert "bpy" not in sys.modules


@pytest.mark.parametrize(
    "offset,error",
    [
        (3, "version"),
        (36, "kind"),
        (40, "length"),
        (44, "section count"),
        (50, "offset"),
        (58, "count"),
        (4, "integrity"),
    ],
)
def test_inspect_invalid(tmp_path, offset, error):
    writer = Writer("staysail")
    writer.array("points", "3f", [[1, 2, 3]])
    data = bytearray(writer.finish())
    pack_into("<I", data, offset, 0xFFFFFFFF)
    path = tmp_path / "broken.mesh"
    path.write_bytes(data)
    result = CliRunner().invoke(main, ["assets", "inspect", str(path)])
    assert result.exit_code != 0
    assert str(path) in result.output and error in result.output
