"""Pack the staysail grid, foot measurements and animation channels."""

from tools.assets.rendering import Writer
from tools.assets.staysail.authoring import SHEET_FRAMES, REEF_FRAMES, EASED_FRAMES


def bake(*, data, cut="A"):
    w = Writer("staysail")
    w.grid(
        data,
        (("Sheet", SHEET_FRAMES), ("ReefIn", REEF_FRAMES), ("ReefOut", EASED_FRAMES)),
        epsilon=1e-10,
    )
    w.array("Vertices", "3f", data["Vertices"])
    w.array("FootFore", "f", [data["Vertices"][800][0]])
    w.array("FootAft", "f", [data["Vertices"][824][0]])
    w.array("CornerIndices", "i", [0, 24, 800, 824])
    w.array("ReefFractions", "f", [(frame - 200) / 220 for frame in REEF_FRAMES])
    return w.finish()
