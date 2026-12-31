"""Check the actual gaff PNGs with the UV origin used by the sail meshes."""

import json
from pathlib import Path
import shutil
import subprocess

import numpy as np
from PIL import Image
import pytest

from tools.assets.catalog import resolve
from tools.assets.inspection import sections


@pytest.mark.parametrize("cut", ["A", "AR", "B", "BR", "C", "CR", "D", "DR"])
def test_gaff_canvas(cut):
    mesh = resolve("gaff", cut).output
    config = mesh.parents[2] / "Configuration" / f"TopsailGaffMk{cut}.sail.json"
    texture = json.loads(config.read_text())["texture"]
    assert "Canvas" not in sections(mesh.read_bytes())[1]
    with Image.open(mesh.with_name(texture)) as image:
        assert image.format == "PNG" and image.mode == "RGB"
        assert image.size == (1024, 1024)
        pixels = np.asarray(image)[::-1]
    roll = pixels[:32]
    main = pixels[32:544]
    top = pixels[544:, :512]
    ringtail = pixels[544:, 512:]
    for region in [roll, main, top]:
        assert region.min() < 200 and region.max() == 255
    assert bool(ringtail.min() < 240) == cut.endswith("R")


@pytest.mark.skipif(not shutil.which("blender"), reason="Requires Blender")
def test_base_color_shader_edit(tmp_path):
    cut = resolve("gaff", "A")
    output = tmp_path / "tinted.png"
    script = Path(__file__).resolve().parents[1] / "BlenderChecks/check_gaff_canvas.py"
    subprocess.run(
        [
            "blender",
            "--background",
            "--factory-startup",
            "--disable-autoexec",
            str(cut.source),
            "--python-exit-code",
            "1",
            "--python",
            str(script),
            "--",
            str(output),
        ],
        check=True,
    )
    with (
        Image.open(output) as image,
        Image.open(cut.output.with_name("TopsailGaffMkA.png")) as reference,
    ):
        pixels = np.asarray(image)
        original = np.asarray(reference)
        np.testing.assert_array_equal(pixels[-32:], original[-32:])
        np.testing.assert_array_equal(pixels[:, :, 1:], original[:, :, 1:])
        assert np.count_nonzero(pixels[:-32, :, 0] < original[:-32, :, 0]) > 100000
