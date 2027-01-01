"""Validate an MSS2 directory and show authored metadata without loading Blender."""

from hashlib import sha256

from tools.assets.serializer.writer.format import ENTRY, HEADER, KINDS, ROWS


def sections(data):
    if len(data) < 36 + HEADER.size:
        raise ValueError("truncated header")
    if data[:4] != b"MSS2":
        raise ValueError("unsupported version or magic (expected MSS2)")
    kind, length, count = HEADER.unpack_from(data, 36)
    names = {value: name for name, value in KINDS.items()}
    if kind not in names:
        raise ValueError(f"unknown asset kind {kind}")
    if length != len(data):
        raise ValueError("invalid file length or truncated resource")
    cursor = 36 + HEADER.size
    if not 0 < count <= (length - cursor) // (ENTRY.size + 1):
        raise ValueError("invalid section count")
    directory = {}
    end = 0
    for _ in range(count):
        if cursor + ENTRY.size > length:
            raise ValueError("truncated section directory")
        size, code, offset, size_bytes, items = ENTRY.unpack_from(data, cursor)
        cursor += ENTRY.size
        if not size or cursor + size > length:
            raise ValueError("invalid section name length")
        key = data[cursor : cursor + size].decode()
        cursor += size
        if key in directory or code >= len(ROWS):
            raise ValueError(f"{key}: duplicate section or unknown type")
        row = list(ROWS)[code]
        if offset != end or items * ROWS[row].size != size_bytes:
            raise ValueError(f"{key}: invalid offset, length or count")
        end += size_bytes
        directory[key] = (row, offset, end)
    if cursor + end != length:
        raise ValueError("invalid payload length")
    if sha256(data[36:]).digest() != data[4:36]:
        raise ValueError("SHA-256 integrity failure")
    payload = memoryview(data)[cursor:]
    return names[kind], {
        key: (row, payload[a:b]) for key, (row, a, b) in directory.items()
    }


def describe(data):
    kind, fields = sections(data)
    channels = ("ReefPoses", "Sheet", "ReefIn", "ReefOut")

    def samples(name):
        key = name + ".count"
        if key not in fields:
            return 0
        row, block = fields[key]
        if row not in ("i", "H") or len(block) != ROWS[row].size:
            raise ValueError(f"{key}: invalid count")
        count = ROWS[row].unpack(block)[0]
        if not 0 < count <= len(fields) or any(
            f"{name}.{i}.Vertices" not in fields for i in range(count)
        ):
            raise ValueError(f"{key}: invalid animation samples")
        return count

    parts = sum(key.endswith(".RestTransform") for key in fields)
    if kind in ("staysail", "flying_sail"):
        parts = 1
    yield f"Format: MSS2 (version 2)   Kind: {kind}   SHA-256: OK"
    yield f"Parts: {parts}   Animation samples: {sum(map(samples, channels))}"
    for key, (row, block) in fields.items():
        if key.startswith("ReefPoses.") and key != "ReefPoses.count":
            continue
        count = len(block) // ROWS[row].size
        if row == "s":
            value = (
                block.tobytes().decode()
                if key != "Canvas"
                else f"{count} encoded bytes"
            )
        elif count > 16 or key.endswith(
            ("Vertices", "Triangles", "Normals", "UV", ".samples")
        ):
            value = f"{count} entries"
        else:
            value = " ".join(
                "(" + ", ".join(format(n, ".9g") for n in values) + ")"
                for values in ROWS[row].iter_unpack(block)
            )
        yield f"{key}: {value}"
