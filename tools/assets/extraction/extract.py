"""Collect validated Blender data and write a private JSON handoff to the host renderer."""

import argparse

from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[3]))

from tools.assets.extraction.catalog import Catalog
from tools.assets.extraction.extractor_factory import ExtractorFactory


def write(*, asset, output):
    from mathutils import Matrix, Vector, Quaternion

    def convert(value):
        if isinstance(value, Matrix):
            return [list(column) for column in value.col]
        if isinstance(value, (Vector, Quaternion)):
            return list(value)
        raise TypeError(f"Unsupported extracted value: {type(value).__name__}")

    # Serialize before writing, so invalid numeric data cannot leave a partial handoff.
    source = asset.to_json(default=convert)
    output.write_text(source, encoding="utf-8")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--asset",
        choices=tuple(Catalog.all()),
        required=True,
    )
    parser.add_argument("--cut")
    parser.add_argument("--output", type=Path, required=True)
    options = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])
    cut = options.cut or "A"
    definition = Catalog.resolve(options.asset, cut)
    asset = ExtractorFactory.create(definition).extract()
    write(asset=asset, output=options.output)
    data = asset.data
    path = options.output.with_suffix(".png")
    if "UV" in data and definition.cloth["main"].grid and definition.animation:
        from tools.assets.extraction.sail_grid import export_canvas

        export_canvas(definition=definition, uv=data["UV"], path=path)
    else:
        canvas = ExtractorFactory.canvas(definition.kind)
        if definition.animation:
            canvas.export(definition, data["CanvasUV"], path)
        else:
            canvas.export(definition, path)


if __name__ == "__main__":
    main()
