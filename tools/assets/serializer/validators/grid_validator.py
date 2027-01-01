"""Enforce the Fisherman readers' fixed grid and playback layout."""

from tools.assets.serializer.validators.base_validator import BaseValidator


class GridValidator(BaseValidator):
    sheet_count = 3

    def validated(self):
        channels = self.asset.channels
        if set(channels) != {"sheet", "reefIn", "reefOut"}:
            raise ValueError("Missing grid channels")
        if self.asset.corners != (0, 24, 800, 824) or len(self.data["Vertices"]) != 825:
            raise ValueError("Expected a 24 by 32 quad grid")
        if (
            len(channels["sheet"].frames) != self.sheet_count
            or not channels["sheet"].uniform
            or channels["reefIn"].fractions != channels["reefOut"].fractions
        ):
            raise ValueError("Invalid grid channels")
        poses = dict(self.data["Poses"])
        for channel in channels.values():
            if any(len(poses[frame]) != 825 for frame in channel.frames):
                raise ValueError("Grid pose changes vertex count")


class FlyingGridValidator(GridValidator):
    sheet_count = 6

    def validated(self):
        super().validated()
        if any(
            len(c.frames) != 6 or not c.uniform for c in self.asset.channels.values()
        ):
            raise ValueError("Flying sail requires six uniform samples per channel")
