"""Validate the loose_foot_spritsail runtime contract without loading Blender."""

from tools.assets.validation import check_motion, layers, reef_channel, wind_centers


def validate(item):
    kind = item.kind
    require = item.require
    panels = item.cloth
    layers(item)
    # The binary reader parses the target as a SpritsailMount.
    for role, binding in item.bindings.items():
        if binding.target not in {
            "Sprit",
            "Yard",
            "Collar",
            "Rail",
            "Truck",
            "Lead",
            "Block",
            "Hoop",
            "TopHoop",
            "Corner",
            "Bundle",
        }:
            raise ValueError(f"binding.{role}: unknown mount {binding.target}")
    require("attachments", "ReefLineAttachment", "SheetLineAttachment")
    if kind.endswith("_struck"):
        if not item.rigging.spar:
            raise ValueError("Struck spritsail requires a spar")
        require("measurements", "SpritLength")
        require("collections", "fittings")
        require("bindings", "Stowed sprit", "Stowed rail")
        return
    reef_channel(item)
    require("sensors", *wind_centers(item))
    check_motion(item, "SpritRotation", "hinge")
    require("measurements", "MastRadius")
    require("objects", "sprit", "collar")
    require("hardware", "Sprit", "RotationPlate", "SnotterAssembly")
    require("patterns", "top", "brail")
    require(
        "bindings",
        "Sprit",
        "Heel",
        "Rails",
        "Truck",
        "Leads",
        "Throat purchase",
        "Throat",
        "Sprit lift",
        "Luff hoop {:02}",
        "corners",
    )
    if item.rigging.spar:
        if "topsail" not in panels:
            raise ValueError("A topsail spar requires a topsail")
        check_motion(item, "SparTransform", "rigid")
        require("bindings", "Yard")
    if "topsail" in panels:
        require("bindings", "Top sheet", "Topsail", "Topsail hoop {}")
        if (
            set(panels["topsail"].indices) != {"peak", "clew"}
            or panels.keys() != item.canvas.regions.keys()
        ):
            raise ValueError("Expected topsail indices and canvas regions")
