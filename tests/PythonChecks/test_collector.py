"""Exercise shared scene validation and mesh collection with two different rigs."""

import json
import shutil
import subprocess

import pytest

from tools.assets.catalog import resolve
from tools.assets.rendering import bake
from tools.settings import ROOT


@pytest.mark.skipif(not shutil.which("blender"), reason="Requires Blender")
@pytest.mark.parametrize("kind", ["spencer_struck", "staysail_struck"])
def test_renamed_scene_resources(kind, tmp_path):
    item = resolve(kind)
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
        bake(definition=item, data=json.loads(path.read_text()))
        == item.output.read_bytes()
    )
