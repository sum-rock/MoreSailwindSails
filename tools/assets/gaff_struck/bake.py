"""Pack the shared struck gaff assembly."""

from tools.assets.gaff.bake import assembly
from tools.assets.rendering import Writer


def bake(*, data, definition):
    w = Writer("gaff_struck")
    assembly(w, data)
    w.array("Canvas", "s", data["Canvas"])
    for name in (
        "Roll",
        "Shaft",
        "Jaws",
        "Heel",
        "Tip",
        "ThroatBlock",
        "PeakBlock",
        "TopsailBlock",
        "PinRails",
        "Hoop",
        "StowedHoops",
        "Fittings",
    ):
        w.part(name, data[name])
    return w.finish()
