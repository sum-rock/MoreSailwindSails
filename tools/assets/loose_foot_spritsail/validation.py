"""Validate the loose_foot_spritsail runtime contract without loading Blender."""

from tools.assets.catalog import numbered_pattern
from tools.assets.validation import layers, reef_channel, wind_centers


def validate(item):
    kind = item.kind
    require = item.require
    panels = item.cloth
    if kind == "loose_foot_spritsail_struck" and not item.rigging.spar:
        raise ValueError("Struck spritsail requires a spar")
    if kind.endswith("_struck"):
        require("measurements", "SpritLength")
    if "topsail" in panels and (
        set(panels["topsail"].indices) != {"peak", "clew"}
        or panels.keys() != item.canvas.regions.keys()
    ):
        raise ValueError("Expected topsail indices and canvas regions")
    layers(item)
    if not kind.endswith("_struck"):
        require("objects", *wind_centers(item))
        reef_channel(item)
        if item.rigging.spar and "topsail" not in panels:
            raise ValueError("A topsail spar requires a topsail")
    require("objects", "rail")
    require("attachments", "ReefLineAttachment", "SheetLineAttachment")
    if kind.endswith("_struck"):
        require("patterns", "gasket", "rail")
        require("collections", "fittings")
    else:
        require(
            "objects",
            "mast",
            "sprit",
            "collar",
            "truck",
            "lead",
            "purchase",
            "liftBlock",
            "throatBlock",
        )
        require("hardware", "Sprit", "RotationPlate", "SnotterAssembly")
        require("series", "hoops")
        require("collections", "mast")
        require(
            "patterns",
            "heel",
            "truck",
            "lead",
            "purchase",
            "top",
            "brail",
            "hoop",
            "fairlead",
            "throatBlock",
            "liftBlock",
        )
        if "topsail" in item.cloth:
            require("objects", "topBlock")
            require("series", "topHoops")
            require("patterns", "topHoop", "topBlock")
        for role in ("hoop", "fairlead", "topHoop"):
            for pattern in item.patterns.get(role, ()):
                numbered_pattern(pattern)
