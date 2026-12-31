"""Check the sail PNGs with the UV origin used by the sail meshes."""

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


@pytest.mark.parametrize("cut", list("ABCD"))
def test_spritsail_canvas(cut):
    mesh = resolve("loose_foot_spritsail", cut).output
    config = (
        mesh.parents[2] / "Configuration" / f"LooseFootedSpritsailMk{cut}.sail.json"
    )
    texture = json.loads(config.read_text())["texture"]
    fields = sections(mesh.read_bytes())[1]
    assert "CanvasUV" in fields and "Canvas" not in fields
    assert not any(name.startswith("Panel.") for name in fields)
    with Image.open(mesh.with_name(texture)) as image:
        assert image.format == "PNG" and image.mode == "RGB"
        assert image.size == (1024, 1024)
        pixels = np.asarray(image)[::-1]
    assert pixels[:32].min() == 255
    assert pixels[32:, :608].min() < 200
    assert pixels[32:, 608:].min() < 200


@pytest.mark.parametrize("kind", ["gaff", "loose_foot_spritsail", "spencer"])
@pytest.mark.skipif(not shutil.which("blender"), reason="Requires Blender")
def test_base_color_shader_edit(tmp_path, kind):
    cut = resolve(kind, "A")
    output = tmp_path / "tinted.png"
    script = Path(__file__).resolve().parents[1] / "BlenderChecks/check_sail_canvas.py"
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
            kind,
            str(output),
        ],
        check=True,
    )
    with (
        Image.open(output) as image,
        Image.open(cut.output.with_name(f"{cut.family}MkA.png")) as reference,
    ):
        pixels = np.asarray(image)
        original = np.asarray(reference)
        strip = 192 if kind == "spencer" else 32
        np.testing.assert_array_equal(pixels[-strip:], original[-strip:])
        np.testing.assert_array_equal(pixels[:, :, 1:], original[:, :, 1:])
        assert (
            np.count_nonzero(pixels[:-strip, :, 0] < original[:-strip, :, 0]) > 100000
        )
