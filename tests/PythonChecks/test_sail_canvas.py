"""Check the sail PNGs with the UV origin used by the sail meshes."""

import json
from pathlib import Path
import shutil
import subprocess

import numpy as np
from PIL import Image
import pytest

from tools.assets.extraction.catalog import Catalog
from tools.assets.inspection import sections


@pytest.mark.parametrize("cut", ["A", "AR", "B", "BR", "C", "CR", "D", "DR"])
def test_gaff_canvas(cut):
    mesh = Catalog.resolve("gaff", cut).output
    config = mesh.parents[2] / "Configuration" / f"TopsailGaffMk{cut}.sail.json"
    texture = json.loads(config.read_text())["texture"]
    assert "Canvas" not in sections(mesh.read_bytes())[1]
    with Image.open(mesh.with_name(texture)) as image:
        assert image.format == "PNG" and image.mode == "RGB"
        assert image.size == (1024, 1024)
        pixels = np.asarray(image)[::-1]
    main = pixels[:512]
    top = pixels[512:, :512]
    ringtail = pixels[512:, 512:]
    for region in [main, top]:
        assert region.min() < 200 and region.max() == 255
    assert bool(ringtail.min() < 240) == cut.endswith("R")


@pytest.mark.parametrize("cut", list("ABCD"))
def test_spritsail_canvas(cut):
    mesh = Catalog.resolve("loose_foot_spritsail", cut).output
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
    assert pixels[:, :608].min() < 200
    assert pixels[:, 608:].min() < 200


@pytest.mark.parametrize(
    "kind,size",
    [
        ("gaff_struck", (1024, 32)),
        ("spencer_struck", (1024, 192)),
        ("staysail_struck", (1024, 128)),
        ("loose_foot_spritsail_struck", (64, 64)),
    ],
)
def test_family_struck_canvas(kind, size):
    item = Catalog.resolve(kind)
    config = item.output.parents[2] / "Configuration" / f"{item.family}.family.json"
    texture = json.loads(config.read_text())["struckTexture"]
    with Image.open(item.output.with_name(texture)) as image:
        assert image.format == "PNG" and image.mode == "RGB" and image.size == size
        pixels = np.asarray(image)
    if kind == "loose_foot_spritsail_struck":
        assert pixels.min() == 255
    else:
        assert pixels.min() < 200 and pixels.max() == 255


@pytest.mark.parametrize(
    "kind",
    [
        "staysail",
        "flying_sail",
        "gaff",
        "loose_foot_spritsail",
        "spencer",
        "gaff_struck",
        "loose_foot_spritsail_struck",
        "spencer_struck",
        "staysail_struck",
    ],
)
@pytest.mark.skipif(not shutil.which("blender"), reason="Requires Blender")
def test_base_color_shader_edit(tmp_path, kind):
    cut = Catalog.resolve(kind, "A")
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
        Image.open(
            cut.output.with_name(
                cut.asset.removesuffix("BakedAsset").removesuffix("BakedMesh") + ".png"
            )
        ) as reference,
    ):
        pixels = np.asarray(image)
        original = np.asarray(reference)
        np.testing.assert_array_equal(pixels[:, :, 1:], original[:, :, 1:])
        assert np.mean(pixels[:, :, 0] < original[:, :, 0]) > 0.09


@pytest.mark.parametrize(
    "kind,cut", [("staysail", c) for c in "ABC"] + [("flying_sail", "A")]
)
def test_fishermans_canvas(kind, cut):
    item = Catalog.resolve(kind, cut)
    mesh = item.output
    stem = item.asset.removesuffix("BakedMesh")
    family = mesh.parents[2]
    config = family / "Configuration" / f"{stem}.sail.json"
    record = json.loads(config.read_text())
    assert record["asset"] == item.asset
    with Image.open(mesh.with_name(record["texture"])) as image:
        assert (
            image.format == "PNG" and image.mode == "RGB" and image.size == (1024, 1024)
        )
        pixels = np.asarray(image)[::-1, :, 0]
    uv = np.frombuffer(sections(mesh.read_bytes())[1]["UV"][1], dtype="<f4").reshape(
        -1, 2
    )
    corners = uv[[0, 24, 800, 824]]
    x, y = (corners.T * 1024).astype(int)
    assert np.all(pixels[y, x] < 240)
    # Cross both hems and every seam between the highest foot and lowest head.
    row = pixels[(min(y[:2]) + max(y[2:])) // 2]
    runs = np.count_nonzero(np.diff((row < 245).astype(int)) > 0)
    assert runs == (30 if kind == "staysail" else 11)


def test_struck_staysail_ties():
    mesh = Catalog.resolve("staysail_struck").output
    _, fields = sections(mesh.read_bytes())
    vertices = np.frombuffer(fields["Vertices"][1], dtype="<f4").reshape(-1, 3)
    uv = np.frombuffer(fields["UV"][1], dtype="<f4").reshape(-1, 2)
    with Image.open(mesh.with_name("FishermansStaysailStruck.png")) as image:
        pixels = np.asarray(image)[::-1]
    x, y = (uv * [1024, 128]).astype(int).T
    ties = x >= 996
    stations = np.sort(vertices[ties, 2])
    assert np.count_nonzero(np.diff(stations) > 0.05) == 9
    assert pixels[y[ties], x[ties]].mean() < pixels[y[~ties], x[~ties]].mean() * 0.6
