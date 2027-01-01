"""Pack the staysail grid, foot measurements and animation channels."""

from tools.assets.validation import grid_channels
from tools.assets.rendering import Writer


def bake(*, data, definition):
    corners = definition.cloth["main"].grid_corners
    reef = definition.animation["reefIn"]
    w = Writer("staysail")
    w.grid(
        data,
        grid_channels(definition),
        epsilon=1e-10,
    )
    w.array("Vertices", "3f", data["Vertices"])
    w.array("FootFore", "f", [data["Vertices"][corners[2]][0]])
    w.array("FootAft", "f", [data["Vertices"][corners[3]][0]])
    w.array("CornerIndices", "i", corners)
    w.array(
        "ReefFractions",
        "f",
        reef.fractions,
    )
    return w.finish()
