"""Resolve family defaults, optional variants and individual cuts for Blender and Python."""

from collections.abc import Mapping
from dataclasses import dataclass
from functools import cache
import sys
import re
from pathlib import Path
from types import MappingProxyType

from tools.assets.animation import AnimationChannel, channel
from tools.assets.rendering import KINDS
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
class Attachment:
    object_name: str
    kind: str
    origin: str


@dataclass(frozen=True)
class Hardware:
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
    materials: Mapping[str, str]
    aliases: Mapping[str, str]
    base_node: str | None
    objects: Mapping[str, tuple[str, str]]
    origins: Mapping[str, str]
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


def named(data):
    return MappingProxyType({name(k): name(v) for k, v in data.items()})


def names(values):
    if not isinstance(values, list) or not values:
        raise ValueError("Expected a nonempty list of names")
    return tuple(map(name, values))


def numbered_pattern(pattern):
    # Only an integer placeholder is supported, e.g. Hank{:02}.anim.
    if not re.fullmatch(r"[^{}]*\{(?::0[1-9])?\}[^{}]*", pattern):
        raise ValueError(f"Invalid numbered pattern {pattern!r}")
    return pattern


def numbered(data):
    check_fields(data, ("pattern", "count", "start"))
    pattern = numbered_pattern(name(data["pattern"]))
    count = data["count"]
    start = data.get("start", 0)
    if type(start) is not int or type(count) is not int or count < 1:
        raise ValueError(f"Invalid numbered group {data}")
    return tuple(pattern.format(i) for i in range(start, start + count))


def optional(data, key):
    return name(data[key]) if key in data else None


def hardware(data):
    check_fields(
        data,
        (
            "origin",
            "objects",
            "series",
            "collection",
            "children",
            "prefix",
            "contains",
            "exclude",
            "excludePrefix",
            "append",
            "sort",
        ),
    )

    def group(key):
        return names(data[key]) if key in data else ()

    objects = group("objects")
    if "series" in data:
        objects += numbered(data["series"])
    if (
        not (
            objects
            or data.get("collection")
            or data.get("children")
            or data.get("prefix")
        )
        or ("children" in data and "collection" in data)
        or type(data.get("sort", False)) is not bool
    ):
        raise ValueError(f"Invalid hardware selection {data}")
    return Hardware(
        origin=name(data["origin"]),
        objects=objects,
        collection=optional(data, "collection"),
        children=optional(data, "children"),
        prefix=group("prefix"),
        contains=optional(data, "contains") or "",
        exclude=group("exclude"),
        exclude_prefix=group("excludePrefix"),
        append=group("append"),
        sort=data.get("sort", False),
    )


def object_spec(data):
    check_fields(data, ("object", "type"))
    if data["type"] not in ("MESH", "EMPTY", "CURVE"):
        raise ValueError(f"Invalid object type {data}")
    return name(data["object"]), data["type"]


def attachment(data):
    check_fields(data, ("object", "type", "origin"))
    obj, kind = object_spec({"object": data["object"], "type": data["type"]})
    return Attachment(object_name=obj, kind=kind, origin=name(data["origin"]))


def section(key, data, parse):
    result = {}
    for role, value in data.items():
        try:
            result[name(role)] = parse(value)
        except (ValueError, TypeError, AttributeError, KeyError) as error:
            raise ValueError(f"{key}.{role}: {value!r}: {error}") from error
    return MappingProxyType(result)


def panel(data):
    check_fields(
        data,
        (
            "object",
            "uv",
            "hideFrame",
            "rest",
            "layer",
            "layout",
            "material",
            "origin",
            "animationOrigin",
            "corners",
        ),
    )
    hide = data.get("hideFrame")
    uv = data.get("uv", "authored")
    if uv not in ("authored", "generated") or (
        hide is not None and (type(hide) is not int or hide < 1)
    ):
        raise ValueError("Invalid panel UV mode or hide frame")
    obj = name(data["object"])
    origin = name(data.get("origin", "world"))
    return ClothPanel(
        object_name=obj,
        rest=name(data.get("rest", obj)),
        origin=origin,
        animation_origin=name(data.get("animationOrigin", origin)),
        layer=optional(data, "layer"),
        layout=optional(data, "layout"),
        material=optional(data, "material"),
        corners=named(data.get("corners", {})),
        uv=uv,
        hide_frame=hide,
    )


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


def validate_resources(item):
    """Require the roles consumed by each family, independently of Blender spelling."""

    def require(section, *roles):
        for role in roles:
            if role not in getattr(item, section):
                raise ValueError(f"Missing {section}.{role}")

    kind = item.kind
    if kind in ("staysail", "flying_sail", "gaff", "loose_foot_spritsail"):
        require("objects", *item.wind_centers)
    if kind in ("spencer", "spencer_struck"):
        require("series", "hanks")
        if len(item.series["hanks"]) != 8:
            raise ValueError("series.hanks requires eight points")
        role = "main" if kind == "spencer" else "target"
        if set(item.cloth[role].corners) != {"throat", "peak", "tack", "clew"}:
            raise ValueError(
                f"cloth.{role}.corners requires throat, peak, tack and clew"
            )
    if kind == "spencer":
        require(
            "objects",
            "gaff",
            "wind",
            "mast",
            "jackstay",
            "sheave",
            "peak",
            item.cloth["main"].animation_origin,
        )
        for i in range(2):
            require("objects", f"pin{i}", f"tail{i}", f"splice{i}", f"support{i}")
        require("properties", "reef")
        require("collections", "animation")
        require("attachments", "reef", "reefEye", "peakEye")
        require(
            "hardware",
            "Deck",
            "Gaff",
            "Standing",
            "Block",
            "Splice",
            "ClewRing",
            "TackRing",
            "Jackstay",
            "Collars",
            "Bracket",
            "PeakCollar",
            "Hank",
        )
    if kind in ("staysail_struck", "spencer_struck"):
        require("hardware", "ties")
    if kind == "staysail_struck":
        require("materials", "ties")
    if kind in ("gaff", "gaff_struck"):
        require("objects", "assembly", "mast", "gaff")
        require("attachments", "HalyardRoute")
    if kind == "gaff":
        require("objects", "boom", "gaffJaw", "sheet", "pin")
        require("series", "mainHoops", "topHoops")
        require("collections", "reef")
        require(
            "properties", "reefUV", "modifier", "profile", "anchor", "offset", "weight"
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
    if kind.startswith("loose_foot_spritsail"):
        require("objects", "rail")
        require("attachments", "ReefLineAttachment", "SheetLineAttachment")
        if kind.endswith("_struck"):
            require("patterns", "gasket", "rail")
            require("collections", "fittings")
        else:
            require(
                "objects",
                "mast",
                "sprit",
                "collar",
                "truck",
                "lead",
                "purchase",
                "liftBlock",
                "throatBlock",
            )
            require("hardware", "Sprit", "RotationPlate", "SnotterAssembly")
            require("series", "hoops")
            require("collections", "mast")
            require(
                "patterns",
                "heel",
                "truck",
                "lead",
                "purchase",
                "top",
                "brail",
                "hoop",
                "fairlead",
                "throatBlock",
                "liftBlock",
            )
            if "topsail" in item.cloth:
                require("objects", "topBlock")
                require("series", "topHoops")
                require("patterns", "topHoop", "topBlock")
            for role in ("hoop", "fairlead", "topHoop"):
                for pattern in item.patterns.get(role, ()):
                    numbered_pattern(pattern)

    for role, p in item.cloth.items():
        if (
            kind
            in (
                "staysail",
                "staysail_struck",
                "flying_sail",
                "spencer",
                "loose_foot_spritsail",
                "loose_foot_spritsail_struck",
            )
            or role == "ringtail"
        ) and not p.layer:
            raise ValueError(f"cloth.{role}: missing UV layer for {p.rest}")
        if (
            kind in ("gaff_struck", "spencer_struck")
            and role == "main"
            and not p.layout
        ):
            raise ValueError(f"cloth.{role}: missing canvas layout for {p.rest}")


def validate(item):
    """Enforce the channel and panel layouts understood by the existing runtime readers."""
    if (
        item.objects.keys() & item.cloth.keys()
        or item.hardware.keys() & item.attachments.keys()
    ):
        raise ValueError("Duplicate scene or output role")
    roles = set(item.objects) | set(item.cloth)
    if item.rigging.spar:
        roles.add("spar")
    for role, mode in item.origins.items():
        if mode not in ("custom", "translation", "deck") or (
            mode != "custom" and role not in roles
        ):
            raise ValueError(f"Invalid origin {role}: {mode}")

    def origin(key, role):
        if role != "world" and role not in roles and role not in item.origins:
            raise ValueError(f"{key}: unknown origin {role}")

    for role, p in item.cloth.items():
        origin(f"cloth.{role}", p.origin)
        origin(f"cloth.{role}", p.animation_origin)
        if role != "target" and p.material not in item.materials:
            raise ValueError(f"cloth.{role}: unknown material {p.material}")
    for role, point in item.attachments.items():
        origin(f"attachments.{role} ({point.object_name})", point.origin)
    for role, h in item.hardware.items():
        origin(f"hardware.{role}", h.origin)
        if (
            h.collection
            and h.collection not in item.collections
            or h.children
            and h.children not in roles
        ):
            raise ValueError(
                f"hardware.{role}: unknown collection or parent {h.collection or h.children}"
            )
    if (set(item.aliases.values()) | set(item.palette)) - item.materials.keys() or len(
        set(item.materials.values())
    ) != len(item.materials):
        raise ValueError(f"Invalid material mapping {item.materials}")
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
    if kind == "loose_foot_spritsail_struck" and not item.rigging.spar:
        raise ValueError("Struck spritsail requires a spar")
    if kind == "spencer_struck" and "target" not in panels:
        raise ValueError("Struck Spencer requires a reef target")
    if "main" not in panels:
        raise ValueError("Missing main cloth")
    validate_resources(item)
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


@cache
def yaml_parser():
    try:
        from ruamel.yaml import YAML, YAMLError
    except ModuleNotFoundError:
        if "bpy" not in sys.modules:
            raise
        return blender_yaml()
    return YAML, YAMLError


def blender_yaml():
    # Blender runs a separate interpreter. Expose the project's pure Python YAML
    # package only during import, leaving Blender's own libraries in place.
    packages = next(
        (ROOT / ".venv").glob("lib/python*/site-packages/ruamel/yaml"), None
    )
    if packages is None:
        raise ValueError("Run uv sync --locked to install the bake tools")
    sys.path.insert(0, str(packages.parents[1]))
    try:
        from ruamel.yaml import YAML, YAMLError
    finally:
        sys.path.pop(0)
    return YAML, YAMLError


def read_manifest(path):
    YAML, YAMLError = yaml_parser()
    try:
        data = YAML(typ="safe").load(path)
    except YAMLError as error:
        raise ValueError(str(error)) from error
    if not isinstance(data, dict):
        raise ValueError("Expected a YAML mapping for the bake manifest")
    return data


def definition(path, family, kind, cut, options):
    try:
        return parse_definition(path, family, kind, cut, options.copy())
    except (AttributeError, KeyError, TypeError, ValueError) as error:
        raise ValueError(f"{options.get('asset', kind)}: {error}") from error


def parse_definition(path, family, kind, cut, options):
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
    check_fields(
        options,
        (
            "objects",
            "origins",
            "attachments",
            "hardware",
            "collections",
            "series",
            "patterns",
            "properties",
        ),
    )
    check_fields(rig, ("routes", "fittings", "spar"))
    check_fields(materials, ("palette", "names", "baseNode", "aliases"))
    if not isinstance(materials.get("palette", []), list):
        raise ValueError("Expected a list of palette materials")
    item = BakeDefinition(
        family=family,
        kind=kind,
        cut=cut,
        source=path.parent / source,
        asset=asset,
        cloth=section("cloth", cloth, panel),
        materials=named(materials["names"]),
        aliases=named(materials.get("aliases", {})),
        base_node=optional(materials, "baseNode"),
        objects=section("objects", options.get("objects", {}), object_spec),
        origins=named(options.get("origins", {})),
        attachments=section("attachments", options.get("attachments", {}), attachment),
        hardware=section("hardware", options.get("hardware", {}), hardware),
        collections=named(options.get("collections", {})),
        series=section("series", options.get("series", {}), numbered),
        patterns=section("patterns", options.get("patterns", {}), names),
        properties=named(options.get("properties", {})),
        animation=section("animation", animation, channel),
        rigging=Rigging(
            routes=section("rigging.routes", rig.get("routes", {}), route),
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
    data = read_manifest(path)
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
            entry = entry.copy()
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
    for path in sorted(directory.glob("*/*.bake.yaml")):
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
