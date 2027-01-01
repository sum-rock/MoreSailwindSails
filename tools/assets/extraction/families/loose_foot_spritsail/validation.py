"""Validate the loose_foot_spritsail runtime contract without loading Blender."""

from tools.assets.extraction.validation import DefinitionValidator


class Validator(DefinitionValidator):
    def validated(self):
        item = self.definition

        kind = item.kind
        require = item.require
        panels = item.cloth
        self.layers()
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
        self.reef_channel()
        require("sensors", *self.wind_centers())
        self.check_motion("SpritRotation", "hinge")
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
            self.check_motion("SparTransform", "rigid")
            require("bindings", "Yard")
        if "topsail" in panels:
            require("bindings", "Top sheet", "Topsail", "Topsail hoop {}")
            if (
                set(panels["topsail"].indices) != {"peak", "clew"}
                or panels.keys() != item.canvas.regions.keys()
            ):
                raise ValueError("Expected topsail indices and canvas regions")
