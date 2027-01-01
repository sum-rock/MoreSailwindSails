"""Validate the gaff runtime contract without loading Blender."""

from tools.assets.extraction.validation import DefinitionValidator


GAFF_ROUTES = (
    "throatHalyard",
    "peakHalyard",
    "topsailHalyard",
    "topsailSheet",
    "topsailDownhaul",
)


class Validator(DefinitionValidator):
    def validated(self):
        item = self.definition

        kind = item.kind
        require = item.require
        panels = item.cloth
        require("measurements", "GaffLength")
        if kind == "gaff":
            require("measurements", "BoomLength", "ReferenceMastRadius")
            if (
                set(panels["main"].indices) != {"Tack", "Throat", "Clew", "Peak"}
                or panels.keys() != item.canvas.regions.keys()
            ):
                raise ValueError("Expected four gaff corners and a region per panel")
        routes = item.rigging.routes
        if set(routes) != set(GAFF_ROUTES):
            raise ValueError("Missing or unknown gaff routes")
        for route in routes.values():
            if set(route.anchors) - {"Mast", "Gaff", "Pinrail", "Cloth"} or (
                "Cloth" in route.anchors
                and (route.corner is None or kind == "gaff_struck")
            ):
                raise ValueError(f"Invalid gaff anchors for {route.object_name}")
        require("objects", "assembly", "mast", "gaff")
        require("attachments", "HalyardRoute")
        if kind == "gaff":
            require("objects", "boom", "gaffJaw", "sheet", "pin")
            require("series", "mainHoops", "topHoops")
            require("collections", "reef")
            require(
                "properties",
                "reefUV",
                "modifier",
                "profile",
                "anchor",
                "offset",
                "weight",
            )
            require("attachments", "SheetLineAttachment", "HalyardTie")
            require(
                "hardware",
                "Boom",
                "BoomFittings",
                "GaffSpar",
                "TopBlock",
                "BoomJaws",
                "GaffJaws",
                "SheetBlock",
            )
            if "ringtail" in item.cloth:
                require("objects", "club", "extension", "halyard", "clewTie")
                require(
                    "hardware",
                    "RingtailBoom",
                    "RingtailClub",
                    "RingtailClubTies",
                    "RingtailBoomLashings",
                )
        if kind == "gaff_struck":
            require("objects", "roll", "hoop")
            require(
                "hardware",
                "Roll",
                "Shaft",
                "Jaws",
                "Heel",
                "Tip",
                "PinRails",
                "Hoop",
                "StowedHoops",
                "Fittings",
            )
            for role in ("Throat", "Peak", "Topsail"):
                require("objects", role, role + "Band")
                require("hardware", role + "Block")
            self.layout()
        else:
            require("sensors", *self.wind_centers())
            self.check_motion("spar", "rigid")
            if "ringtail" in panels:
                self.layers("ringtail")
                for role in ("ClubTransform", "BoomTransform"):
                    self.check_motion(role, "rigid", "ringtail")
            reef = self.reef_channel()
            order = (
                ["ringtail", "topsail", "main"]
                if "ringtail" in panels
                else ["topsail", "main"]
            )
            if (
                set(panels) != set(order)
                or [s.name for s in reef.stages] != order
                or len(set(reef.frames)) != len(reef.frames)
            ):
                raise ValueError(
                    "Gaff stages must match the cloth in strike order with unique frames"
                )
