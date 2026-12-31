"""Resolve family defaults, optional variants and individual cuts for Blender and Python."""

from collections.abc import Mapping
from dataclasses import dataclass
from functools import cache
import json
from pathlib import Path
from types import MappingProxyType

from tools.assets.animation import AnimationChannel, channel
from tools.assets.rendering import KINDS
from tools.settings import ROOT


@dataclass(frozen=True)
class ClothPanel:
    object_name: str
    uv: str = "authored"
    hide_frame: int | None = None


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
class BakeDefinition:
    family: str
    kind: str
    cut: str
    source: Path
    asset: str
    cloth: Mapping[str, ClothPanel]
    animation: Mapping[str, AnimationChannel]
    rigging: Rigging
    palette: tuple[str, ...]

    @property
    def output(self):
        directory = ROOT / "src"
        if self.kind != "stay":
            directory /= "Sails"
        directory = directory / self.family / "Internal"
        if self.kind not in ("stay", "flying_sail"):
            directory /= "Bakes"
        return directory / (self.asset + ".g.mesh")

    @property
    def frames(self):
        return {frame for c in self.animation.values() for frame in c.frames}

    @property
    def grid_channels(self):
        return tuple(
            (name, self.animation[key].frames)
            for name, key in (
                ("Sheet", "sheet"),
                ("ReefIn", "reefIn"),
                ("ReefOut", "reefOut"),
            )
        )

    @property
    def wind_centers(self):
        if "ringtail" in self.cloth:
            return ("WindCenter", "WindCenterMainTop", "WindCenterMain")
        if "topsail" in self.cloth:
            return ("WindCenter", "WindCenterMain")
        return ("WindCenter",)


def merge(base, override):
    """Merge named sections. Lists such as frames and stages replace the inherited list."""
    result = base.copy()
    for key, value in override.items():
        if isinstance(value, dict) and isinstance(result.get(key), dict):
            value = merge(result[key], value)
        result[key] = value
    return result


def check_fields(data, allowed):
    unknown = set(data) - set(allowed)
    if unknown:
        raise ValueError(f"Unknown fields: {', '.join(sorted(unknown))}")


def name(value):
    if not isinstance(value, str) or not value.strip():
        raise ValueError(f"Expected a nonempty name, got {value!r}")
    return value


def panel(data):
    check_fields(data, ("object", "uv", "hideFrame"))
    hide = data.get("hideFrame")
    uv = data.get("uv", "authored")
    if uv not in ("authored", "generated") or (
        hide is not None and (type(hide) is not int or hide < 1)
    ):
        raise ValueError("Invalid panel UV mode or hide frame")
    return ClothPanel(object_name=name(data["object"]), uv=uv, hide_frame=hide)


def route(data):
    check_fields(data, ("object", "anchors", "corner"))
    anchors = data["anchors"]
    corner = data.get("corner")
    if (
        not isinstance(anchors, list)
        or not anchors
        or anchors.count("Hooks") > 1
        or (corner is not None and (type(corner) is not int or corner < 0))
    ):
        raise ValueError("Invalid route anchors or corner")
    return RopeRoute(
        object_name=name(data["object"]),
        anchors=tuple(map(name, anchors)),
        corner=corner,
    )


GAFF_ROUTES = (
    "throatHalyard",
    "peakHalyard",
    "topsailHalyard",
    "topsailSheet",
    "topsailDownhaul",
)


def validate(item):
    """Enforce the channel and panel layouts understood by the existing runtime readers."""
    animation = item.animation
    panels = item.cloth
    kind = item.kind
    if kind in ("gaff", "gaff_struck"):
        routes = item.rigging.routes
        if set(routes) != set(GAFF_ROUTES):
            raise ValueError("Missing or unknown gaff routes")
        for route in routes.values():
            if set(route.anchors) - {"Mast", "Gaff", "Pinrail", "Cloth"} or (
                "Cloth" in route.anchors
                and (route.corner is None or kind == "gaff_struck")
            ):
                raise ValueError(f"Invalid gaff anchors for {route.object_name}")
    if kind == "stay" and set(item.rigging.fittings) != {"rope", "collar", "aftCollar"}:
        raise ValueError("Stay requires rope and both collars")
    if kind == "loose_foot_spritsail_struck" and not item.rigging.spar:
        raise ValueError("Struck spritsail requires a spar")
    if kind == "spencer_struck" and "target" not in panels:
        raise ValueError("Struck Spencer requires a reef target")
    if kind != "stay" and "main" not in panels:
        raise ValueError("Missing main cloth")
    if kind in ("staysail", "flying_sail"):
        if set(animation) != {"sheet", "reefIn", "reefOut"}:
            raise ValueError("Expected sheet, reefIn and reefOut channels")
        sheet = animation["sheet"]
        reef = animation["reefIn"]
        if (
            len(sheet.frames) != (3 if kind == "staysail" else 6)
            or reef.fractions != animation["reefOut"].fractions
            or (kind == "flying_sail" and len(reef.frames) != 6)
        ):
            raise ValueError("Invalid animation channel lengths or fractions")
        for key, c in animation.items():
            if kind == "flying_sail" or key == "sheet":
                if not c.uniform:
                    raise ValueError(f"{key} requires evenly spaced fractions")
        return
    if kind in ("gaff", "spencer", "loose_foot_spritsail"):
        if set(animation) != {"reef"}:
            raise ValueError("Expected a single reef channel")
        reef = animation["reef"]
        if kind == "gaff":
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
        if kind == "spencer" and (
            reef.fractions != (0, 0.5, 1) or len(set(reef.frames)) != 3
        ):
            raise ValueError("Spencer requires set, half-reefed and struck samples")
        if (
            kind == "loose_foot_spritsail"
            and item.rigging.spar
            and "topsail" not in panels
        ):
            raise ValueError("A topsail spar requires a topsail")
    elif animation:
        raise ValueError("Static assets cannot have animation")


def unique_fields(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f"Duplicate field or cut {key}")
        result[key] = value
    return result


def definition(path, family, kind, cut, options):
    if kind not in KINDS or not cut.isalnum() or cut != cut.upper():
        raise ValueError(f"Invalid bake kind or cut {kind}/{cut}")
    source = options.pop("source")
    asset = options.pop("asset")
    if (
        Path(source).name != source
        or not source.endswith(".blend")
        or not asset.isidentifier()
    ):
        raise ValueError(f"Invalid source or resource {source}, {asset}")
    cloth = options.pop("cloth", {})
    animation = options.pop("animation", {})
    rig = options.pop("rigging", {})
    materials = options.pop("materials", {})
    check_fields(options, ())
    check_fields(rig, ("routes", "fittings", "spar"))
    check_fields(materials, ("palette",))
    if not isinstance(materials.get("palette", []), list):
        raise ValueError("Expected a list of palette materials")
    item = BakeDefinition(
        family=family,
        kind=kind,
        cut=cut,
        source=path.parent / source,
        asset=asset,
        cloth=MappingProxyType({key: panel(value) for key, value in cloth.items()}),
        animation=MappingProxyType(
            {key: channel(value) for key, value in animation.items()}
        ),
        rigging=Rigging(
            routes=MappingProxyType(
                {key: route(value) for key, value in rig.get("routes", {}).items()}
            ),
            fittings=MappingProxyType(
                {key: name(value) for key, value in rig.get("fittings", {}).items()}
            ),
            spar=name(rig["spar"]) if "spar" in rig else None,
        ),
        palette=tuple(map(name, materials.get("palette", []))),
    )
    validate(item)
    return item


def load_family(path):
    data = json.loads(path.read_text(encoding="utf-8"), object_pairs_hook=unique_fields)
    family = data.pop("family")
    kind = data.pop("kind")
    version = data.pop("version")
    if (
        type(version) is not int
        or version != 2
        or not family.isidentifier()
        or kind.endswith("_struck")
    ):
        raise ValueError("Invalid bake version, family or kind")
    defaults = data.pop("defaults", {})
    variants = data.pop("variants", {})
    cuts = data.pop("cuts")
    if "A" not in cuts:
        raise ValueError("Missing default cut A")
    for cut, entry in cuts.items():
        try:
            variant = variants[entry.pop("variant")] if "variant" in entry else {}
            yield definition(
                path, family, kind, cut, merge(merge(defaults, variant), entry)
            )
        except (AttributeError, KeyError, TypeError, ValueError) as error:
            raise ValueError(f"Cut {cut}: {error}") from error
    if "struck" in data:
        struck = data.pop("struck")
        # A shared roll has its own cloth but can override the deployed route anchors.
        if "routes" in struck.get("rigging", {}):
            struck = merge(
                {"rigging": {"routes": defaults["rigging"]["routes"]}}, struck
            )
        yield definition(path, family, kind + "_struck", "A", struck)
    if data:
        raise ValueError(f"Unknown family fields: {', '.join(data)}")


def load_catalog(directory):
    catalog = {}
    resources = set()
    for path in sorted(directory.glob("*/*.bake.json")):
        try:
            for item in load_family(path):
                cuts = catalog.setdefault(item.kind, {})
                if item.cut in cuts or item.asset in resources:
                    raise ValueError(
                        f"Duplicate bake {item.kind}/{item.cut} or resource {item.asset}"
                    )
                cuts[item.cut] = item
                resources.add(item.asset)
        except (AttributeError, KeyError, TypeError, ValueError) as error:
            raise ValueError(f"{path}: {error}") from error
    return catalog


@cache
def catalog():
    return load_catalog(ROOT / "assets")


def resolve(kind, cut="A"):
    try:
        return catalog()[kind][cut.upper()]
    except KeyError:
        raise ValueError(f"Unsupported bake {kind} cut {cut}") from None
