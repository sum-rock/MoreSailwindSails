"""Bake rigid groups and preserve Blender hook bindings for moving spritsail lines."""

from tools.assets.extraction.fittings import Fittings, route_points


def collect(data, *, collector):
    definition = collector.definition
    patterns = definition.patterns
    objects = collector.objects
    sail = objects["main"]
    sprit = objects["sprit"]
    yard = objects.get("spar")
    fittings = Fittings(
        collector, [role for role in ("main", "topsail") if role in definition.cloth]
    )
    pending = fittings.pending
    routes = {r.object_name: r for r in definition.rigging.routes.values()}
    missing = routes.keys() - pending.keys()
    if missing:
        raise ValueError(f"Missing rope curves: {sorted(missing)}")

    def route(o):
        spline = o.data.splines[0]
        anchors, pts = zip(*route_points(o, routes.get(o.name)))
        owners = [None] * len(pts)
        # Unhooked points on the authored blocks and fairleads follow those
        # rigid groups. Negative indices encode cloth vertices as -(i + 1).
        n = o.name
        for hook in o.modifiers:
            a = hook.object
            if a.parent_type == "VERTEX":
                owner = -(fittings.vertex(a) + 1)
            elif a == sprit:
                owner = "Sprit"
            elif a == yard:
                owner = "Yard"
            elif a == objects.get("peakControl"):
                owner = -(
                    len(sail.data.vertices)
                    + definition.cloth["topsail"].indices["peak"]
                    + 1
                )
            else:
                raise ValueError(f"{n}: unknown hook {a.name}")
            for i in hook.vertex_indices:
                owners[i] = owner
        if n in routes:
            for i, anchor in enumerate(anchors):
                if anchor == "TopsailClew":
                    owners[i] = -(
                        len(sail.data.vertices)
                        + definition.cloth["topsail"].indices["clew"]
                        + 1
                    )
                elif anchor != "Hooks":
                    owners[i] = anchor
        result = fittings.rope_points(
            o,
            owners,
            pts,
            offset_panel=sail if n.startswith(patterns["brail"]) else None,
        )
        return dict(
            name=n,
            points=result,
            top=n.startswith(patterns["top"]),
            closed=spline.use_cyclic_u,
            width=o.data.bevel_depth * 2,
            material="Hemp"
            if o.active_material.name == definition.materials["Hemp"]
            else "Black",
        )

    data["MastRadius"] = collector.measure("MastRadius")
    data["Fittings"] = fittings.groups
    data["Routes"] = [route(o) for o in pending.values()]
