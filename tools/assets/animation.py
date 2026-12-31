"""Resolve explicit Blender samples and staged reef travel into ordered channels."""

from dataclasses import dataclass


@dataclass(frozen=True)
class AnimationStage:
    name: str
    frames: tuple[int, ...]
    fractions: tuple[float, ...]


@dataclass(frozen=True)
class AnimationChannel:
    frames: tuple[int, ...]
    fractions: tuple[float, ...]
    stages: tuple[AnimationStage, ...] = ()

    @property
    def uniform(self):
        return all(
            abs(f - i / (len(self.frames) - 1)) <= 1e-7
            for i, f in enumerate(self.fractions)
        )


def samples(data, *, staged):
    frames = data["frames"]
    if (
        not isinstance(frames, list)
        or len(frames) < 2
        or any(type(f) is not int or f < 1 for f in frames)
        or any(a > b for a, b in zip(frames, frames[1:]))
    ):
        raise ValueError("Expected at least two ordered positive frames")
    fractions = data.get("fractions", [0, 1])
    if (
        not isinstance(fractions, list)
        or len(fractions) not in (2, len(frames))
        or any(type(f) not in (float, int) or not 0 <= f <= 1 for f in fractions)
        or any(a >= b for a, b in zip(fractions, fractions[1:]))
    ):
        raise ValueError("Expected increasing fractions matching the frames")
    if len(fractions) == 2:
        # Preserve the exact boundaries, including both sides of a reefing hold.
        start, end = fractions
        if frames[0] == frames[-1] and len(frames) > 2:
            raise ValueError("Repeated frames require explicit fractions")
        fractions = [
            start,
            *[
                start + (end - start) * (f - frames[0]) / (frames[-1] - frames[0])
                for f in frames[1:-1]
            ],
            end,
        ]
    if staged and ("fractions" not in data or not data["name"]):
        raise ValueError("A stage needs a name and fraction range")
    return AnimationStage(
        name=data.get("name", ""), frames=tuple(frames), fractions=tuple(fractions)
    )


def channel(data):
    if "stages" in data:
        if set(data) != {"stages"} or not data["stages"]:
            raise ValueError("Use either frames or stages")
        for stage in data["stages"]:
            if set(stage) - {"name", "frames", "fractions"}:
                raise ValueError("Unknown animation stage field")
        stages = tuple(samples(stage, staged=True) for stage in data["stages"])
        frames = tuple(f for s in stages for f in s.frames)
        fractions = tuple(f for s in stages for f in s.fractions)
    else:
        if set(data) - {"frames", "fractions"}:
            raise ValueError("Unknown animation channel field")
        sample = samples(data, staged=False)
        stages = ()
        frames, fractions = sample.frames, sample.fractions
    if (
        fractions[0] != 0
        or fractions[-1] != 1
        or any(a >= b for a, b in zip(fractions, fractions[1:]))
        or any(a > b for a, b in zip(frames, frames[1:]))
    ):
        raise ValueError("Animation must progress from 0 to 1 in frame order")
    return AnimationChannel(frames=frames, fractions=fractions, stages=stages)
