"""Collect validated Blender data and write a private JSON handoff to the host renderer."""

import argparse
import importlib
import json
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))

from tools.assets.catalog import catalog, resolve


def collect(*, asset, cut):
    item = resolve(asset, cut)
    module = importlib.import_module(f"tools.assets.{item.kind}.collect")
    return module.collect(definition=item)


def write(*, data, output):
    from mathutils import Matrix, Vector, Quaternion

    def convert(value):
        if isinstance(value, Matrix):
            return [list(column) for column in value.col]
        if isinstance(value, (Vector, Quaternion)):
            return list(value)
        raise TypeError(f"Unsupported extracted value: {type(value).__name__}")

    # Serialize before writing, so invalid numeric data cannot leave a partial handoff.
    source = json.dumps(data, default=convert, allow_nan=False)
    output.write_text(source, encoding="utf-8")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--asset",
        choices=tuple(catalog()),
        required=True,
    )
    parser.add_argument("--cut")
    parser.add_argument("--output", type=Path, required=True)
    options = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])
    cut = options.cut or "A"
    data = collect(asset=options.asset, cut=cut)
    write(data=data, output=options.output)
    if options.asset in ("staysail", "flying_sail"):
        from tools.assets.sail_grid import export_canvas

        export_canvas(
            definition=resolve(options.asset, cut),
            uv=data["UV"],
            path=options.output.with_suffix(".png"),
        )
    elif "CanvasUV" in data or options.asset.endswith("_struck"):
        canvas = importlib.import_module(f"tools.assets.{options.asset}.canvas")
        definition = resolve(options.asset, cut)
        path = options.output.with_suffix(".png")
        if options.asset.endswith("_struck"):
            canvas.export(definition, path)
        else:
            canvas.export(definition, data["CanvasUV"], path)


if __name__ == "__main__":
    main()
