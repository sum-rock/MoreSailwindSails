"""Pack the staysail grid, foot measurements and animation channels."""

from tools.assets.rendering import Writer


def bake(*, data, definition):
    reef = definition.animation["reefIn"]
    w = Writer("staysail")
    w.grid(
        data,
        definition.grid_channels,
        epsilon=1e-10,
    )
    w.array("Vertices", "3f", data["Vertices"])
    w.array("FootFore", "f", [data["Vertices"][800][0]])
    w.array("FootAft", "f", [data["Vertices"][824][0]])
    w.array("CornerIndices", "i", [0, 24, 800, 824])
    w.array(
        "ReefFractions",
        "f",
        reef.fractions,
    )
    return w.finish()
