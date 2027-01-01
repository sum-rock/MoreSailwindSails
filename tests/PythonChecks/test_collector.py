"""Exercise shared scene validation and mesh collection with two different rigs."""

from tools.assets.asset_model import Asset
import shutil
import subprocess

import pytest

from tools.assets.extraction.catalog import Catalog
from tools.assets.serializer.serializer_factory import SerializerFactory
from tools.settings import ROOT


@pytest.mark.skipif(not shutil.which("blender"), reason="Requires Blender")
@pytest.mark.parametrize("kind", ["spencer_struck", "staysail_struck"])
def test_renamed_scene_resources(kind, tmp_path):
    item = Catalog.resolve(kind)
    path = tmp_path / "renamed.json"
    subprocess.run(
        [
            "blender",
            "--background",
            "--factory-startup",
            "--disable-autoexec",
            str(item.source),
            "--python-exit-code",
            "1",
            "--python",
            str(ROOT / "tests/BlenderChecks/check_collector.py"),
            "--",
            kind,
            str(path),
        ],
        check=True,
    )
    assert (
        SerializerFactory.create(
            kind=item.kind, asset=Asset.from_json(path.read_text())
        ).serialize()
        == item.output.read_bytes()
    )
