"""Check the authored Spencer poses against the shipped binary."""

import shutil
import struct
import subprocess
from pathlib import Path

from click.testing import CliRunner
from PIL import Image
import pytest

from tools.assets import runner
from tools.assets.inspection import sections
from tools.cli import main


@pytest.mark.skipif(not shutil.which("blender"), reason="Requires Blender")
def test_spencer_bake(tmp_path):
    source, baked = runner.paths(asset="spencer", cut="A")
    assert source.name == "spencer-mkA.blend"
    assert baked.name == "SpencerMkABakedAsset.g.mesh"
    output = tmp_path / baked.name
    result = CliRunner().invoke(main, ["bake", "spencer", "--output", str(output)])
    assert result.exit_code == 0, result.output
    assert output.read_bytes() == baked.read_bytes()
    kind, fields = sections(output.read_bytes())
    assert kind == "spencer"
    assert "Canvas" not in fields and not any(k.startswith("Panel.") for k in fields)
    png = tmp_path / "SpencerMkA.png"
    assert png.read_bytes() == baked.with_name(png.name).read_bytes()
    with Image.open(png) as image:
        assert image.format == "PNG" and image.mode == "RGB"
        assert image.size == (1024, 1024)
        # The roll occupies the bottom 192 rows. All four deployed corners
        # should sample reinforced cloth above that strip.
        roll = image.crop((0, 832, 1024, 1024))
        assert roll.getextrema()[0][0] < 200 and roll.getextrema()[0][1] == 255
        uv = list(struct.iter_unpack("<2f", fields["CanvasUV"][1]))
        for index in (0, 16, 255, 271):
            u, v = uv[index]
            assert image.getpixel((int(u * 1024), 1023 - int(v * 1024)))[0] < 200
    assert "ReefPoses.2.Vertices" not in fields
    assert "Ties.Vertices" not in fields
    for i in range(2):
        assert len(fields[f"ReefPoses.{i}.Vertices"][1]) == 272 * 12
        assert len(fields[f"ReefPoses.{i}.Hanks"][1]) == 8 * 12
    for part in (
        "Sail",
        "Gaff",
        "Standing",
        "Block",
        "Splice",
        "ClewRing",
        "TackRing",
        "Deck",
        "Jackstay",
        "Collars",
        "PeakCollar",
        "Hank",
    ):
        assert fields[f"{part}.Vertices"][1]


@pytest.mark.skipif(not shutil.which("blender"), reason="Requires Blender")
def test_spencer_struck_bake(tmp_path):
    source, baked = runner.paths(asset="spencer_struck", cut="A")
    assert source.name == "spencer-struck.blend"
    assert baked.name == "SpencerStruckBakedAsset.g.mesh"
    output = tmp_path / baked.name
    result = CliRunner().invoke(
        main, ["bake", "spencer_struck", "--output", str(output)]
    )
    assert result.exit_code == 0, result.output
    assert output.read_bytes() == baked.read_bytes()
    kind, fields = sections(output.read_bytes())
    assert kind == "spencer_struck"
    assert len(fields["ReefTarget"][1]) == 272 * 12
    assert len(fields["Sail.Vertices"][1]) > 272 * 12
    assert len(fields["Sail.UV"][1]) // 8 == len(fields["Sail.Vertices"][1]) // 12
    assert len(fields["Hanks"][1]) == 8 * 12
    # The six double lashings are separated by open lengths of canvas.
    stations = sorted(
        z for _, _, z in struct.iter_unpack("<3f", fields["Ties.Vertices"][1])
    )
    assert sum(b - a > 0.5 for a, b in zip(stations, stations[1:])) == 5


@pytest.mark.skipif(not shutil.which("blender"), reason="Requires Blender")
def test_spencer_animation():
    source, _ = runner.paths(asset="spencer", cut="A")
    check = Path(__file__).parents[1] / "BlenderChecks" / "check_spencer_animation.py"
    subprocess.run(
        [
            "blender",
            "--background",
            str(source),
            "--threads",
            "2",
            "--python-exit-code",
            "1",
            "--python",
            str(check),
        ],
        check=True,
    )
