"""Portable values shared by Blender extraction and standalone serialization."""

import json
from collections.abc import Sequence
from dataclasses import dataclass, field
from typing import Any, TypedDict


class MeshPart(TypedDict):
    """One indexed mesh in its fitting frame. Matrices are stored by column."""

    RestTransform: Sequence[Sequence[float]]
    Vertices: Sequence[Sequence[float]]
    Normals: Sequence[Sequence[float]]
    UV: Sequence[Sequence[float]]
    BoundsMin: Sequence[float]
    BoundsMax: Sequence[float]
    Materials: Sequence[str]
    SubmeshTriangles: Sequence[Sequence[int]]


@dataclass(frozen=True)
class Channel:
    frames: tuple[int, ...]
    fractions: tuple[float, ...]
    strikes: dict[str, float] = field(default_factory=dict)

    @property
    def uniform(self):
        return all(
            abs(f - i / (len(self.frames) - 1)) <= 1e-7
            for i, f in enumerate(self.fractions)
        )


@dataclass(frozen=True)
class Asset:
    """Geometry and sampled components, with their ordering and playback metadata."""

    data: dict[str, Any]
    meshes: dict[str, MeshPart] = field(default_factory=dict)
    channels: dict[str, Channel] = field(default_factory=dict)
    panels: tuple[str, ...] = ()
    sensors: tuple[str, ...] = ()
    corners: tuple[int, ...] = ()

    def to_json(self, *, default=None):
        return json.dumps(
            dict(
                data=self.data,
                meshes=self.meshes,
                channels={k: vars(c) for k, c in self.channels.items()},
                panels=self.panels,
                sensors=self.sensors,
                corners=self.corners,
            ),
            default=default,
            allow_nan=False,
        )

    @classmethod
    def from_json(cls, source):
        def reject(value):
            raise ValueError(f"Non-finite extracted value: {value}")

        raw = json.loads(source, parse_constant=reject)
        try:
            return cls(
                data=raw["data"],
                meshes=raw["meshes"],
                panels=tuple(raw["panels"]),
                sensors=tuple(raw["sensors"]),
                corners=tuple(raw["corners"]),
                channels={
                    k: Channel(
                        frames=tuple(v["frames"]),
                        fractions=tuple(v["fractions"]),
                        strikes=v["strikes"],
                    )
                    for k, v in raw["channels"].items()
                },
            )
        except (KeyError, TypeError, AttributeError) as error:
            raise ValueError(f"Invalid extracted asset: {error}") from error
