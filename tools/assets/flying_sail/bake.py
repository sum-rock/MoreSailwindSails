"""Pack the Flying Sail grid with the first sheet pose as the rest surface."""

from tools.assets.validation import grid_channels
from tools.assets.rendering import Writer


def bake(*, data, definition):
    w = Writer("flying_sail")
    w.grid(data, grid_channels(definition))
    w.array(
        "Corners",
        "3f",
        [data["Vertices"][i] for i in definition.cloth["main"].grid_corners],
    )
    return w.finish()
