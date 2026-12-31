"""Round-trip Blender fixtures through JSON and the project's independent Python baker."""

from pathlib import Path
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[2]


def bake(*, asset, cut="A"):
    with tempfile.TemporaryDirectory(prefix="mss-json-check-") as directory:
        path = Path(directory) / "asset.json"
        from tools.assets.extract import collect, write

        write(data=collect(asset=asset, cut=cut), output=path)
        result = subprocess.run(
            [
                str(ROOT / ".venv/bin/python"),
                "-c",
                "import json, pathlib, sys; from tools.assets.rendering import bake; from tools.assets.catalog import resolve; result=bake(definition=resolve(sys.argv[1],sys.argv[3]), data=json.loads(pathlib.Path(sys.argv[2]).read_text())); sys.stdout.buffer.write(result)",
                asset,
                str(path),
                cut,
            ],
            cwd=ROOT,
            capture_output=True,
        )
        if result.returncode:
            raise ValueError(result.stderr.decode())
        return result.stdout
