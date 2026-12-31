"""Extract assets with Blender, then pack binary resources in the project's Python environment."""

from pathlib import Path
import shutil
import subprocess
import tempfile
import json

from tools.assets import rendering
from tools.assets.catalog import resolve


def paths(*, asset, cut):
    item = resolve(asset, cut)
    return item.source, item.output


def run(
    *, blender: str, asset: str, cut: str, output: Path | None, check: bool
) -> None:
    definition = resolve(asset, cut)
    data = extract(
        blender=blender,
        source=definition.source,
        asset=definition.kind,
        cut=definition.cut,
    )
    mesh = output if output is not None else definition.output
    result = rendering.bake(definition=definition, data=data)
    if "CanvasPNG" in data:
        stem = (
            mesh.name.removesuffix(".g.mesh")
            if mesh.name.endswith(".g.mesh")
            else mesh.stem
        )
        texture = mesh.with_name(
            stem.removesuffix("BakedAsset").removesuffix("BakedMesh") + ".png"
        )
        if texture == mesh:
            raise ValueError("Mesh and PNG outputs must be distinct")
        rendering.write(result=data["CanvasPNG"], output=texture, check=check)
    rendering.write(result=result, output=mesh, check=check)


def extract(*, blender: str, source: Path, asset: str, cut: str) -> dict:
    executable = shutil.which(blender)
    if executable is None:
        raise ValueError(
            f"Blender executable not found: {blender}; use assets --blender PATH."
        )
    with tempfile.TemporaryDirectory(prefix="mss-extracted-") as directory:
        intermediate = Path(directory) / "asset.json"
        subprocess.run(
            [
                executable,
                "--background",
                "--factory-startup",
                "--disable-autoexec",
                str(source),
                "--python-exit-code",
                "1",
                "--python",
                str(Path(__file__).with_name("extract.py")),
                "--",
                "--asset",
                asset,
                "--cut",
                cut,
                "--output",
                str(intermediate),
            ],
            check=True,
        )

        def reject_constant(value):
            raise ValueError(f"Non-finite extracted value: {value}")

        data = json.loads(
            intermediate.read_text(encoding="utf-8"), parse_constant=reject_constant
        )
        if asset != "stay":
            data["CanvasPNG"] = intermediate.with_suffix(".png").read_bytes()
        return data
