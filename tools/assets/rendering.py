"""Render C# factories and their matching little-endian mesh resources."""

from hashlib import sha256
from pathlib import Path
from struct import Struct
from typing import NamedTuple

from jinja2 import Environment, FileSystemLoader, StrictUndefined


# The runtime reader uses these same strides and little-endian primitive types.
ARRAY_TYPES = {
    "Vector3": (Struct("<3f"), "Vectors"),
    "Vector2": (Struct("<2f"), "UVs"),
    "int": (Struct("<i"), "Indices"),
    "ushort": (Struct("<H"), "ShortIndices"),
    "float": (Struct("<f"), "Floats"),
}


class Bake(NamedTuple):
    source: str
    mesh: bytes


def render(*, template: Path, **data) -> Bake:
    environment = Environment(
        loader=FileSystemLoader(str(template.parent)),
        undefined=StrictUndefined,
        autoescape=False,
        trim_blocks=True,
        lstrip_blocks=True,
        keep_trailing_newline=True,
    )
    mesh = bytearray(b"MSS1")

    def array(kind, values, epsilon=0):
        # The factory records byte offsets so independent factories and shared
        # static parts can read just their own arrays, in any order.
        offset = len(mesh)
        if kind == "int" and all(0 <= index <= 65535 for index in values):
            kind = "ushort"
        row, method = ARRAY_TYPES[kind]

        def single(value):
            # Preserve signed-zero normalization and rounding from the old C# literals.
            if value == 0 or abs(value) < epsilon:
                return 0.0
            return float(format(value, ".9g"))

        for value in values:
            if kind in ("int", "ushort"):
                mesh.extend(row.pack(value))
            elif kind == "float":
                mesh.extend(row.pack(single(value)))
            else:
                mesh.extend(row.pack(*map(single, value)))
        return f"MeshData.{method}(offset: {offset}, count: {len(values)})"

    source = environment.get_template(template.name).render(array=array, **data)
    return Bake(
        source.replace("@MESH_HASH@", sha256(mesh).hexdigest().upper()), bytes(mesh)
    )


def write(*, result: Bake, output: Path, check: bool) -> None:
    resource = output.with_suffix(".mesh")
    if resource == output:
        raise ValueError("Choose a C# output path distinct from the .mesh resource")
    for path, payload in ((output, result.source.encode()), (resource, result.mesh)):
        if check:
            if not path.is_file() or path.read_bytes() != payload:
                raise ValueError(f"Stale baked asset: regenerate {path}")
            print(f"PASS: baked asset matches extracted data: {path}")
        else:
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(payload)
            print(f"Baked asset -> {path}")


def bake(*, asset, cut, data):
    from importlib import import_module

    return import_module(f"tools.assets.{asset}.bake").bake(data=data, cut=cut)
