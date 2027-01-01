"""Round-trip Blender fixtures through JSON and the project's independent Python baker."""

from pathlib import Path
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[2]


def bake(*, asset, cut="A"):
    with tempfile.TemporaryDirectory(prefix="mss-json-check-") as directory:
        path = Path(directory) / "asset.json"
        from tools.assets.extraction.extract import write
        from tools.assets.extraction.catalog import Catalog
        from tools.assets.extraction.extractor_factory import ExtractorFactory

        definition = Catalog.resolve(asset, cut)
        write(asset=ExtractorFactory.create(definition).extract(), output=path)
        result = subprocess.run(
            [
                str(ROOT / ".venv/bin/python"),
                "-c",
                "import pathlib,sys; from tools.assets.asset_model import Asset; from tools.assets.serializer.serializer_factory import SerializerFactory; asset=Asset.from_json(pathlib.Path(sys.argv[2]).read_text()); sys.stdout.buffer.write(SerializerFactory.create(kind=sys.argv[1],asset=asset).serialize())",
                definition.kind,
                str(path),
            ],
            cwd=ROOT,
            capture_output=True,
        )
        if result.returncode:
            raise ValueError(result.stderr.decode())
        return result.stdout
