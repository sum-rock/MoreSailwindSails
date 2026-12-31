"""Check the authored Spencer poses against the shipped binary."""

import shutil
import subprocess
from pathlib import Path

from click.testing import CliRunner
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
    for i in range(3):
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
        "Ties",
    ):
        assert fields[f"{part}.Vertices"][1]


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
