"""Pack primitive sections into a deterministic MSS2 binary."""

from hashlib import sha256

from tools.assets.serializer.writer.format import ENTRY, HEADER, KINDS, ROWS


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
