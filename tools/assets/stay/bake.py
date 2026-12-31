"""Pack the stay hardware and measured dimensions."""

from tools.assets.rendering import Writer


def bake(*, data, definition):
    w = Writer("stay", epsilon=1e-9)
    for name in ("Rope", "Collar"):
        mesh = data[name]
        w.fields(mesh["dimensions"], floats=mesh["dimensions"])
        for key, kind in (
            ("Vertices", "3f"),
            ("Normals", "3f"),
            ("UV", "2f"),
            ("Triangles", "i"),
        ):
            w.array(name + "." + key, kind, mesh[key])
    return w.finish()
