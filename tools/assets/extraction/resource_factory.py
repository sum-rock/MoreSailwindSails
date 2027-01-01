"""Build typed Blender resources from layered YAML declarations."""

import math
import re
from types import MappingProxyType

from tools.assets.extraction.extraction_model import (
    Attachment,
    Binding,
    Canvas,
    ClothPanel,
    Hardware,
    Measurement,
    Motion,
    Origin,
    RopeRoute,
)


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
            "relativeTo",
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
        relative_to=optional(data, "relativeTo"),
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
    check_fields(data, ("name", "type"))
    if data["type"] not in ("MESH", "EMPTY", "CURVE"):
        raise ValueError(f"Invalid object type {data}")
    return name(data["name"]), data["type"]


def attachment(data):
    check_fields(data, ("name", "type", "origin"))
    obj, kind = object_spec({"name": data["name"], "type": data["type"]})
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
            "grid",
            "indices",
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
    grid = data.get("grid")
    if grid is not None and (
        not isinstance(grid, list)
        or len(grid) != 2
        or any(type(x) is not int or x < 1 for x in grid)
    ):
        raise ValueError("Expected positive grid columns and rows")
    indices = data.get("indices", {})
    if any(type(x) is not int or x < 0 for x in indices.values()) or len(
        set(indices.values())
    ) != len(indices):
        raise ValueError("Expected distinct non-negative vertex indices")
    return ClothPanel(
        grid=tuple(grid) if grid else None,
        indices=MappingProxyType(indices),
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
    check_fields(data, ("name", "anchors", "corner"))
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
        object_name=name(data["name"]),
        anchors=tuple(map(name, anchors)),
        corner=corner,
    )


def motion(data):
    check_fields(data, ("source", "mode", "stage"))
    if data["mode"] not in ("rigid", "hinge"):
        raise ValueError("Expected rigid or hinge motion")
    return Motion(name(data["source"]), data["mode"], optional(data, "stage"))


def binding(data):
    check_fields(
        data,
        (
            "order",
            "target",
            "mode",
            "source",
            "pattern",
            "exclude",
            "collection",
            "extra",
            "start",
            "offset",
            "top",
        ),
    )
    mode = data["mode"]
    if mode not in ("children", "station", "object", "numbered", "vertex"):
        raise ValueError("Unknown fitting binding mode")
    if (
        any(type(data.get(k, 0)) is not int for k in ("order", "start", "offset"))
        or type(data.get("top", False)) is not bool
    ):
        raise ValueError("Invalid fitting order, range or top flag")
    if mode == "numbered" and (
        "exclude" in data
        or data.get("start", 0) < 0
        or (("start" in data or "offset" in data) and "extra" not in data)
    ):
        raise ValueError("Invalid numbered fitting selector")
    if mode == "vertex" and {"pattern", "source", "exclude"} & data.keys():
        raise ValueError("Vertex bindings follow Blender parents")
    if mode != "numbered" and any(k in data for k in ("extra", "start", "offset")):
        raise ValueError("Only numbered fittings support extra patterns")
    if mode in ("station", "object", "numbered") and not (
        "pattern" in data or "collection" in data and mode != "numbered"
    ):
        raise ValueError("Missing fitting selector")
    return Binding(
        order=data["order"],
        target=name(data["target"]),
        mode=mode,
        source=name(data["source"]) if mode != "vertex" else None,
        pattern=optional(data, "pattern"),
        exclude=optional(data, "exclude"),
        collection=optional(data, "collection"),
        extra=optional(data, "extra"),
        start=data.get("start", 0),
        offset=data.get("offset", 0),
        top=data.get("top", False),
    )


def reference_frame(data):
    check_fields(data, ("mode", "source", "vector"))
    mode = name(data["mode"])
    vector = data.get("vector")
    if mode not in ("translation", "deck", "shaft", "center", "station", "stay"):
        raise ValueError(f"Invalid origin mode {mode}")
    if mode == "stay":
        if (
            "source" in data
            or not isinstance(vector, list)
            or len(vector) != 3
            or any(type(v) not in (float, int) or not math.isfinite(v) for v in vector)
            or vector[1] != 0
            or not vector[0]
        ):
            raise ValueError("Expected a stay vector in the XZ plane")
    elif vector is not None:
        raise ValueError("Only stay frames take a vector")
    return Origin(mode, optional(data, "source"), tuple(vector) if vector else None)


def measurement(data):
    check_fields(data, ("source", "attribute", "axis", "factor"))
    factor = data.get("factor", 1)
    if (
        data["attribute"] not in ("dimensions", "position", "minimum", "maximum")
        or data["axis"] not in ("x", "y", "z")
        or type(factor) not in (int, float)
        or not math.isfinite(factor)
    ):
        raise ValueError("Invalid measurement")
    return Measurement(name(data["source"]), data["attribute"], data["axis"], factor)


def canvas_layout(data):
    check_fields(data, ("width", "height", "regions"))
    width, height = data["width"], data["height"]
    if any(type(x) is not int or x < 1 for x in (width, height)):
        raise ValueError("Invalid canvas dimensions")

    def region(rect):
        if (
            not isinstance(rect, list)
            or len(rect) != 4
            or any(type(x) is not int for x in rect)
            or not 0 <= rect[0] < rect[2] - 8 <= width - 8
            or not 0 <= rect[1] < rect[3] - 8 <= height - 8
        ):
            raise ValueError("Expected canvas bounds with room for a four pixel margin")
        return tuple(rect)

    return Canvas(
        width, height, section("canvas.regions", data.get("regions", {}), region)
    )


def single_field(key, parse):
    def read(fields):
        check_fields(fields, (key,))
        return parse(fields[key])

    return read


class ResourceFactory:
    parsers = {
        "object": object_spec,
        "collection": single_field("name", name),
        "motion": motion,
        "sensor": single_field("origin", name),
        "binding": binding,
        "origin": reference_frame,
        "measurement": measurement,
        "hardware": hardware,
        "attachment": attachment,
        "series": numbered,
        "pattern": single_field("patterns", names),
        "property": single_field("name", name),
        "route": route,
        "fitting": single_field("name", name),
        "spar": single_field("name", name),
    }

    @classmethod
    def index(cls, entries):
        """Index one declaration list before merging, preserving order within each kind."""
        if not isinstance(entries, list):
            raise ValueError("resources must be a list")
        groups = {}
        for index, entry in enumerate(entries):
            if not isinstance(entry, dict):
                raise ValueError(f"resources[{index}] must be a mapping")
            fields = entry.copy()
            try:
                kind = name(fields.pop("kind"))
                role = name(fields.pop("role"))
            except (KeyError, ValueError) as error:
                raise ValueError(
                    f"resources[{index}] {entry}: invalid kind or role ({error})"
                ) from error
            if kind not in cls.parsers:
                raise ValueError(f"Unknown resource kind {kind}.{role}")
            if kind == "spar" and role != "spar":
                raise ValueError(f"spar.{role}: expected role spar")
            group = groups.setdefault(kind, {})
            if role in group:
                raise ValueError(f"Duplicate resource {kind}.{role}")
            group[role] = fields
        return groups

    @classmethod
    def create(cls, groups):
        return {
            key: section(key, groups.get(key, {}), parse)
            for key, parse in cls.parsers.items()
        }
