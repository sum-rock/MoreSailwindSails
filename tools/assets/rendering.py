"""MSS2: SHA-256 of header, named section directory and packed little-endian data."""

from hashlib import sha256
from importlib import import_module
from pathlib import Path
from struct import Struct

# MSS2 IDs are stable across bakes. ID 6 is retired.
KINDS = {
    "gaff": 0,
    "gaff_struck": 1,
    "loose_foot_spritsail": 2,
    "loose_foot_spritsail_struck": 3,
    "staysail": 4,
    "flying_sail": 5,
    "spencer": 7,
    "spencer_struck": 8,
    "staysail_struck": 9,
}
HEADER = Struct("<III")  # kind, file length, section count
ENTRY = Struct(
    "<BBIII"
)  # UTF-8 name length, type, payload-relative offset, length, count
ROWS = {key: Struct("<" + key) for key in ("s", "i", "H", "f", "2f", "3f", "4f", "16f")}


class Writer:
    def __init__(self, kind, epsilon=0):
        self.kind = kind
        self.epsilon = epsilon
        self.sections = {}

    def array(self, name, kind, values, *, epsilon=None):
        if name in self.sections:
            raise ValueError(f"Duplicate section {name}")
        if kind == "i" and all(0 <= i <= 65535 for i in values):
            kind = "H"
        row = ROWS[kind]
        threshold = self.epsilon if epsilon is None else epsilon

        def single(n):
            # Preserve rounding and zero normalization of the original C# literals.
            return 0.0 if n == 0 or abs(n) < threshold else float(format(n, ".9g"))

        if kind == "s":
            payload = values.encode()
        elif kind in ("i", "H"):
            payload = b"".join(row.pack(i) for i in values)
        elif kind == "f":
            payload = b"".join(row.pack(single(n)) for n in values)
        else:
            payload = b"".join(row.pack(*map(single, v)) for v in values)
        self.sections[name] = (kind, payload)

    def fields(
        self, data, *, prefix="", floats=(), integers=(), vectors=(), strings=()
    ):
        for key in floats:
            self.array(prefix + key, "f", [data[key]])
        for key in integers:
            self.array(prefix + key, "i", [data[key]])
        for key in vectors:
            self.array(prefix + key, "3f", [data[key]])
        for key in strings:
            self.array(prefix + key, "s", data[key])

    def records(self, name, items):
        self.array(name + ".count", "i", [len(items)])
        for index, item in enumerate(items):
            yield f"{name}.{index}.", item

    def matrix(self, name, columns):
        self.array(name, "16f", [[n for column in columns for n in column]])

    def part(self, name, part, *, uv=True):
        p = name + "."
        self.matrix(p + "RestTransform", part["RestTransform"])
        self.fields(part, prefix=p, vectors=("BoundsMin", "BoundsMax"))
        for field in ("Vertices", "Normals"):
            self.array(p + field, "3f", part[field])
        if uv:
            self.array(p + "UV", "2f", part["UV"])
        for group, (material, indices) in self.records(
            p + "Submesh",
            list(zip(part["Materials"], part["SubmeshTriangles"], strict=True)),
        ):
            self.array(group + "Material", "s", material)
            self.array(group + "Triangles", "i", indices)

    def palette(self, data):
        for p, finish in self.records("Palette", data["Palette"]):
            self.fields(
                finish,
                prefix=p,
                strings=("name",),
                vectors=("color",),
                floats=("metallic", "smoothness"),
            )

    def wind(self, data, names):
        for name in names:
            self.array(name + ".Position", "3f", [data[name]["Position"]])
            self.array(name + ".Rotation", "4f", [data[name]["Rotation"]])

    def grid(self, data, channels, *, epsilon=0):
        self.array("UV", "2f", data["UV"])
        self.array("Triangles", "i", data["Triangles"])
        self.array("Center", "3f", [data["Center"]])
        self.array("WindRotation", "4f", [data["WindRotation"]])
        poses = dict(data["Poses"])
        for name, frames in channels:
            for p, frame in self.records(name, frames):
                self.array(p + "Vertices", "3f", poses[frame], epsilon=epsilon)

    def finish(self):
        directory = bytearray()
        payload = bytearray()
        for name, (kind, block) in sorted(self.sections.items()):
            key = name.encode()
            directory.extend(
                ENTRY.pack(
                    len(key),
                    list(ROWS).index(kind),
                    len(payload),
                    len(block),
                    len(block) // ROWS[kind].size,
                )
            )
            directory.extend(key)
            payload.extend(block)
        length = 36 + HEADER.size + len(directory) + len(payload)
        body = (
            HEADER.pack(KINDS[self.kind], length, len(self.sections))
            + directory
            + payload
        )
        return b"MSS2" + sha256(body).digest() + body


def write(*, result: bytes, output: Path, check: bool) -> None:
    if check:
        if not output.is_file() or output.read_bytes() != result:
            raise ValueError(f"Stale baked asset: regenerate {output}")
        print(f"PASS: baked asset matches extracted data: {output}")
    else:
        output.parent.mkdir(parents=True, exist_ok=True)
        output.write_bytes(result)
        print(f"Baked asset -> {output}")


def bake(*, definition, data):
    module = import_module(f"tools.assets.{definition.kind}.bake")
    return module.bake(definition=definition, data=data)
