"""Extract assets with Blender, then pack binary resources in the project's Python environment."""

import shutil
import subprocess
import tempfile
from pathlib import Path

from tools.assets.asset_model import Asset
from tools.assets.extraction.catalog import Catalog
from tools.assets.serializer.serializer_factory import SerializerFactory


def paths(*, asset, cut):
    item = Catalog.resolve(asset, cut)
    return item.source, item.output


def run(
    *, blender: str, asset: str, cut: str, output: Path | None, check: bool
) -> None:
    definition = Catalog.resolve(asset, cut)
    extracted, canvas = extract(
        blender=blender,
        source=definition.source,
        asset=asset,
        cut=definition.cut,
    )
    mesh = output if output is not None else definition.output
    result = SerializerFactory.create(kind=definition.kind, asset=extracted).serialize()
    if canvas is not None:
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
        write(result=canvas, output=texture, check=check)
    write(result=result, output=mesh, check=check)


def extract(*, blender: str, source: Path, asset: str, cut: str) -> tuple[Asset, bytes]:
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
                str(Path(__file__).parent / "extraction" / "extract.py"),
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

        return Asset.from_json(
            intermediate.read_text(encoding="utf-8")
        ), intermediate.with_suffix(".png").read_bytes()


def write(*, result: bytes, output: Path, check: bool) -> None:
    if check:
        if not output.is_file() or output.read_bytes() != result:
            raise ValueError(f"Stale baked asset: regenerate {output}")
        print(f"PASS: baked asset matches extracted data: {output}")
    else:
        output.parent.mkdir(parents=True, exist_ok=True)
        output.write_bytes(result)
        print(f"Baked asset -> {output}")
