"""Validate the spencer runtime contract without loading Blender."""

from tools.assets.validation import layers, layout, reef_channel

REFERENCE_PANELS = {"target"}


def validate(item):
    kind = item.kind
    require = item.require
    panels = item.cloth
    if kind == "spencer_struck" and "target" not in panels:
        raise ValueError("Struck Spencer requires a reef target")
    require("series", "hanks")
    if len(item.series["hanks"]) != 8:
        raise ValueError("series.hanks requires eight points")
    role = "main" if kind == "spencer" else "target"
    if item.cloth[role].grid != (16, 15):
        raise ValueError("Spencer reader requires a 16 by 15 grid")
    if set(item.cloth[role].corners) != {"throat", "peak", "tack", "clew"}:
        raise ValueError(f"cloth.{role}.corners requires throat, peak, tack and clew")
    if kind == "spencer":
        require(
            "objects",
            "gaff",
            "wind",
            "mast",
            "jackstay",
            "sheave",
            "peak",
            item.cloth["main"].animation_origin,
        )
        for i in range(2):
            require("objects", f"pin{i}", f"tail{i}", f"splice{i}", f"support{i}")
        require("properties", "reef")
        require("collections", "animation")
        require("attachments", "reef", "reefEye", "peakEye")
        require(
            "hardware",
            "Deck",
            "Gaff",
            "Standing",
            "Block",
            "Splice",
            "ClewRing",
            "TackRing",
            "Jackstay",
            "Collars",
            "Bracket",
            "PeakCollar",
            "Hank",
        )
        require(
            "measurements", "pivot", "deckDrop", "sheaveRadius", "lineFoot", "radius"
        )
        layers(item)
        reef = reef_channel(item)
        if reef.fractions != (0, 0.5, 1) or len(set(reef.frames)) != 3:
            raise ValueError("Spencer requires set, half-reefed and struck samples")
    else:
        layout(item)
        require("hardware", "ties")
