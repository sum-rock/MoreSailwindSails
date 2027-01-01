"""Check sample timing independently of its Blender source."""

import math

from tools.assets.serializer.validators.base_validator import BaseValidator


class AnimationValidator(BaseValidator):
    def validated(self):
        if not self.asset.channels:
            raise ValueError("Missing animation channels")
        for name, c in self.asset.channels.items():
            if (
                len(c.frames) < 2
                or len(c.frames) != len(c.fractions)
                or c.fractions[0] != 0
                or c.fractions[-1] != 1
                or not all(math.isfinite(f) for f in c.fractions)
                or any(a >= b for a, b in zip(c.fractions, c.fractions[1:]))
            ):
                raise ValueError(f"{name}: invalid sample fractions")


class ReefPoseValidator(BaseValidator):
    def validated(self):
        poses = self.data["ReefPoses"]
        if len(poses) != len(self.asset.channels["reef"].frames):
            raise ValueError("Reef pose count disagrees with timing")
        count = len(self.asset.meshes["Sail"]["Vertices"])
        if len(self.data["CanvasUV"]) != count:
            raise ValueError("Canvas coordinates disagree with sail")
        for i, pose in enumerate(poses):
            points = pose["points"] if isinstance(pose, dict) else pose[0]
            if len(points) != count:
                raise ValueError(f"Reef pose {i} changes vertex count")
