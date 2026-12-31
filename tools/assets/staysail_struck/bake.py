"""Pack the gathered cloth and ties as one textured mesh."""

from tools.assets.rendering import Writer


def bake(*, data, definition):
    writer = Writer(definition.kind)
    for key, kind in [
        ("Vertices", "3f"),
        ("Normals", "3f"),
        ("UV", "2f"),
        ("Triangles", "i"),
    ]:
        writer.array(key, kind, data[key])
    return writer.finish()
