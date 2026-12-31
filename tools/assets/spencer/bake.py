"""Pack Spencer hardware and corresponding reef poses in one MSS2 resource."""

from tools.assets.rendering import Writer


def bake(*, data, definition):
    writer = Writer("spencer")
    writer.palette(data)
    writer.fields(
        data["Panel"],
        prefix="Panel.",
        floats=("seam", "doubler", "cringle"),
        vectors=("darkening",),
    )
    writer.array("Canvas", "2f", data["Canvas"])
    for name, part in data["parts"].items():
        writer.part(name, part)
    writer.fields(
        data,
        floats=(
            "radius",
            "pivot",
            "supportHeight",
            "deckDrop",
            "lineFoot",
            "sheaveRadius",
            "spliceLength",
        ),
        vectors=("reef", "block", "peakEye"),
    )
    writer.array("SupportWidths", "f", data["widths"])
    for name in ("wind", "supports"):
        writer.array(name, "3f", data[name])
    for prefix, pose in writer.records("ReefPoses", data["poses"]):
        for key in ("vertices", "hanks"):
            writer.array(prefix + key.capitalize(), "3f", pose[key])
    return writer.finish()
