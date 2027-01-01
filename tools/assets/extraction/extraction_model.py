"""Immutable instructions for resolving and evaluating one Blender scene."""

from collections.abc import Mapping
from dataclasses import dataclass
from pathlib import Path

from tools.assets.extraction.animation import AnimationChannel
from tools.settings import ROOT


@dataclass(frozen=True)
class ClothPanel:
    object_name: str
    rest: str
    origin: str
    animation_origin: str
    layer: str | None
    layout: str | None
    material: str | None
    corners: Mapping[str, str]
    grid: tuple[int, int] | None
    indices: Mapping[str, int]

    uv: str = "authored"
    hide_frame: int | None = None

    @property
    def grid_corners(self):
        cols, rows = self.grid
        foot = (cols + 1) * rows
        return 0, cols, foot, foot + cols


@dataclass(frozen=True)
class RopeRoute:
    object_name: str
    anchors: tuple[str, ...]
    corner: int | None = None

    def expand(self, count):
        """A single Hooks span follows the Blender curve between fixed anchors."""
        anchors = self.anchors
        if "Hooks" in anchors:
            index = anchors.index("Hooks")
            size = count - len(anchors) + 1
            if size < 1:
                raise ValueError(f"{self.object_name}: missing hooked points")
            return anchors[:index] + ("Hooks",) * size + anchors[index + 1 :]
        if len(anchors) != count:
            raise ValueError(
                f"{self.object_name}: expected {len(anchors)} route points"
            )
        return anchors


@dataclass(frozen=True)
class Rigging:
    routes: Mapping[str, RopeRoute]
    fittings: Mapping[str, str]
    spar: str | None


@dataclass(frozen=True)
class Attachment:
    object_name: str
    kind: str
    origin: str


@dataclass(frozen=True)
class Hardware:
    relative_to: str | None
    origin: str
    objects: tuple[str, ...]
    collection: str | None
    children: str | None
    prefix: tuple[str, ...]
    contains: str
    exclude: tuple[str, ...]
    exclude_prefix: tuple[str, ...]
    append: tuple[str, ...]
    sort: bool


@dataclass(frozen=True)
class Origin:
    mode: str
    source: str | None
    vector: tuple[float, ...] | None


@dataclass(frozen=True)
class Measurement:
    source: str
    attribute: str
    axis: str
    factor: float


@dataclass(frozen=True)
class Canvas:
    width: int
    height: int
    regions: Mapping[str, tuple[int, ...]]

    def bounds(self, role):
        return self.regions.get(role, (0, 0, self.width, self.height))


@dataclass(frozen=True)
class Motion:
    source: str
    mode: str
    stage: str | None


@dataclass(frozen=True)
class Binding:
    order: int
    target: str
    mode: str
    source: str | None
    pattern: str | None
    exclude: str | None
    collection: str | None
    extra: str | None
    start: int
    offset: int
    top: bool


@dataclass(frozen=True)
class BakeDefinition:
    motions: Mapping[str, Motion]
    sensors: Mapping[str, str]
    bindings: Mapping[str, Binding]
    rest_frame: int
    canvas: Canvas
    measurements: Mapping[str, Measurement]
    family: str
    kind: str
    cut: str
    source: Path
    asset: str
    cloth: Mapping[str, ClothPanel]
    animation: Mapping[str, AnimationChannel]
    rigging: Rigging
    palette: tuple[str, ...]
    materials: Mapping[str, str]
    aliases: Mapping[str, str]
    base_node: str | None
    objects: Mapping[str, tuple[str, str]]
    origins: Mapping[str, Origin]
    attachments: Mapping[str, Attachment]
    hardware: Mapping[str, Hardware]
    collections: Mapping[str, str]
    series: Mapping[str, tuple[str, ...]]
    patterns: Mapping[str, tuple[str, ...]]
    properties: Mapping[str, str]

    @property
    def output(self):
        directory = ROOT / "src/Sails" / self.family / "Internal/Bakes"
        return directory / (self.asset + ".g.mesh")

    @property
    def frames(self):
        return {frame for c in self.animation.values() for frame in c.frames}

    def require(self, section, *roles):
        for role in roles:
            if role not in getattr(self, section):
                raise ValueError(f"Missing {section}.{role}")
