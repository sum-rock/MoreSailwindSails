"""Pack the Flying Sail grid with the first sheet pose as the rest surface."""

from tools.assets.rendering import Writer


def bake(*, data, definition):
    w = Writer("flying_sail")
    w.grid(data, definition.settings.channels)
    w.array("Corners", "3f", [data["Vertices"][i] for i in (0, 24, 800, 824)])
    return w.finish()
