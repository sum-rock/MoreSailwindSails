"""Check references across the merged resources before opening Blender."""

from tools.assets.extraction.validation import DefinitionValidator
from tools.assets.extraction.resource_factory import numbered_pattern


class ManifestValidator(DefinitionValidator):
    def validated(self):
        item = self.definition
        if (
            item.objects.keys() & item.cloth.keys()
            or item.hardware.keys() & item.attachments.keys()
        ):
            raise ValueError("Duplicate scene or output role")
        roles = set(item.objects) | set(item.cloth)
        if item.rigging.spar:
            roles.add("spar")
        if set(item.sensors) & (
            item.hardware.keys() | item.attachments.keys() | item.cloth.keys()
        ):
            raise ValueError("Duplicate sensor output role")
        if type(item.rest_frame) is not int or item.rest_frame < 0:
            raise ValueError("Invalid restFrame")
        for role, frame in item.origins.items():
            if frame.mode != "stay" and (
                (frame.source or role) not in roles
                or (frame.mode == "station" and role not in roles)
            ):
                raise ValueError(f"origin.{role}: missing object for {frame.mode}")
        for role, m in item.measurements.items():
            if m.source not in roles:
                raise ValueError(f"measurement.{role}: unknown source {m.source}")

        def origin(key, role):
            if role != "world" and role not in roles and role not in item.origins:
                raise ValueError(f"{key}: unknown origin {role}")

        for role, p in item.cloth.items():
            origin(f"cloth.{role}", p.origin)
            origin(f"cloth.{role}", p.animation_origin)
            if p.material is not None and p.material not in item.materials:
                raise ValueError(f"cloth.{role}: unknown material {p.material}")
        stages = {
            stage.name
            for channel in item.animation.values()
            for stage in channel.stages
        }
        for role, m in item.motions.items():
            if m.source not in roles or (m.stage and m.stage not in stages):
                raise ValueError(f"motion.{role}: unknown source or stage")
        for role, frame in item.sensors.items():
            item.require("objects", role)
            origin("sensor." + role, frame)
        orders = set()
        for role, b in item.bindings.items():
            if b.order in orders:
                raise ValueError(f"binding.{role}: duplicate fitting order {b.order}")
            orders.add(b.order)
            if b.collection:
                item.require("collections", b.collection)
            if b.mode == "numbered":
                numbered_pattern(role)
                item.require("series", b.source)
            elif b.source and b.source not in roles:
                raise ValueError(f"binding.{role}: unknown source {b.source}")
            for pattern in (b.pattern, b.exclude, b.extra):
                if pattern:
                    item.require("patterns", pattern)
            if b.mode == "numbered":
                for key in (b.pattern, b.extra):
                    if key:
                        for value in item.patterns[key]:
                            numbered_pattern(value)
        for role, point in item.attachments.items():
            origin(f"attachment.{role} ({point.object_name})", point.origin)
        for role, h in item.hardware.items():
            origin(f"hardware.{role}", h.origin)
            if h.relative_to:
                origin(f"hardware.{role}", h.relative_to)
            if (
                h.collection
                and h.collection not in item.collections
                or h.children
                and h.children not in roles
            ):
                raise ValueError(
                    f"hardware.{role}: unknown collection or parent {h.collection or h.children}"
                )
        if (
            set(item.aliases.values()) | set(item.palette)
        ) - item.materials.keys() or len(set(item.materials.values())) != len(
            item.materials
        ):
            raise ValueError(f"Invalid material mapping {item.materials}")
        if "main" not in item.cloth:
            raise ValueError("Missing main cloth")
        if item.kind.endswith("_struck") and item.animation:
            raise ValueError("Static assets cannot have animation")
