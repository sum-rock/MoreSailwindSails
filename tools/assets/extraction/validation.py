"""Common checks for the binary layouts shared by several families."""

from abc import ABC, abstractmethod


class DefinitionValidator(ABC):
    def __init__(self, definition):
        self.definition = definition

    @abstractmethod
    def validated(self):
        """Raise ValueError if this extraction recipe is incomplete."""

    def layers(self, *roles):
        item = self.definition
        for role in roles or item.cloth:
            if not item.cloth[role].layer:
                raise ValueError(
                    f"cloth.{role}: missing UV layer for {item.cloth[role].rest}"
                )

    def layout(self):
        item = self.definition
        if not item.cloth["main"].layout:
            raise ValueError(
                f"cloth.main: missing canvas layout for {item.cloth['main'].rest}"
            )

    def reef_channel(self):
        item = self.definition
        if set(item.animation) != {"reef"}:
            raise ValueError("Expected a single reef channel")
        return item.animation["reef"]

    def grid(self, *, sheet_count, reef_count=None):
        item = self.definition
        if item.cloth["main"].grid != (24, 32):
            raise ValueError("Fisherman readers require a 24 by 32 grid")
        item.require("objects", "WindCenter")
        self.layers()
        animation = item.animation
        if set(animation) != {"sheet", "reefIn", "reefOut"}:
            raise ValueError("Expected sheet, reefIn and reefOut channels")
        sheet = animation["sheet"]
        reef = animation["reefIn"]
        if (
            len(sheet.frames) != sheet_count
            or reef.fractions != animation["reefOut"].fractions
            or (reef_count is not None and len(reef.frames) != reef_count)
        ):
            raise ValueError("Invalid animation channel lengths or fractions")
        for key, c in animation.items():
            if reef_count is not None or key == "sheet":
                if not c.uniform:
                    raise ValueError(f"{key} requires evenly spaced fractions")

    def check_motion(self, role, mode, stage=None):
        item = self.definition
        item.require("motions", role)
        motion = item.motions[role]
        if motion.mode != mode or motion.stage != stage:
            raise ValueError(
                f"motion.{role}: expected {mode} motion with stage {stage}"
            )

    def wind_centers(self):
        item = self.definition
        if "ringtail" in item.cloth:
            return ("WindCenter", "WindCenterMainTop", "WindCenterMain")
        if "topsail" in item.cloth:
            return ("WindCenter", "WindCenterMain")
        return ("WindCenter",)
