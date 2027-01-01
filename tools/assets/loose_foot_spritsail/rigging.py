"""Bake rigid groups and preserve Blender hook bindings for moving spritsail lines."""

from mathutils import Matrix, Vector

from tools.assets.mesh import CONVERSION


def center(obj):
    return obj.matrix_world @ (sum(map(Vector, obj.bound_box), Vector()) / 8)


def station(height):
    return Matrix.Translation((0, 0, height))


def fitting(collector, name, kind, origin, objects, *, vertex=-1, top=False):
    return dict(
        name=name,
        kind=kind,
        vertex=vertex,
        top=top,
        mesh=collector.part([o.name for o in objects], origin),
    )


def struck(collector, spar):
    patterns = collector.definition.patterns
    details = collector.collections["fittings"].objects
    # Use the fitted collar and masthead from the set rig. Only the spar
    # fittings, lashings and stowed rail change when the bundle appears.
    return [
        fitting(
            collector,
            "Stowed sprit",
            "Bundle",
            spar.matrix_world,
            [
                o
                for o in details
                if o.parent == spar or o.name.startswith(patterns["gasket"])
            ],
        ),
        fitting(
            collector,
            "Stowed rail",
            "Rail",
            station(center(collector.objects["rail"]).z),
            [o for o in details if o.name.startswith(patterns["rail"])],
        ),
    ]


def collect(data, *, collector):
    definition = collector.definition
    patterns = definition.patterns
    objects = collector.objects
    sail = objects["main"]
    top = objects.get("topsail")
    sprit = objects["sprit"]
    yard = objects.get("spar")
    groups = []
    ids = {}
    frames = {}
    pending = {}

    def add(name, kind, origin, items, **kwargs):
        items = list(items)
        if not items:
            raise ValueError(f"Empty spritsail fitting: {name}")
        ids[name] = len(groups)
        frames[name] = origin.copy()
        groups.append(fitting(collector, name, kind, origin, items, **kwargs))
        for o in items:
            del pending[o.name]

    for collection in collector.collections.values():
        pending.update(collection.objects.items())

    def matching(*prefix):
        return [o for n, o in pending.items() if n.startswith(prefix)]

    def vertex(a):
        index = a.parent_vertices[0]
        if a.parent not in (sail, top) or index >= len(a.parent.data.vertices):
            raise ValueError(f"{a.name}: invalid cloth anchor {index}")
        return index + (len(sail.data.vertices) if a.parent == top else 0)

    add(
        "Sprit",
        "Sprit",
        sprit.matrix_world,
        [
            o
            for o in pending.values()
            if o.parent == sprit and not o.name.startswith(patterns["top"])
        ],
    )
    if top:
        add(
            "Top sheet",
            "Sprit",
            sprit.matrix_world,
            [o for o in pending.values() if o.parent == sprit],
            top=True,
        )
    if yard:
        add(
            "Yard",
            "Yard",
            yard.matrix_world,
            [o for o in pending.values() if o.parent == yard],
            top=True,
        )
    add("Heel", "Collar", objects["collar"].matrix_world, matching(*patterns["heel"]))
    add(
        "Rails",
        "Rail",
        station(center(objects["rail"]).z),
        [
            o
            for o in collector.collections["mast"].objects
            if o.name not in patterns["truck"]
        ],
    )
    for name, kind, role in (
        ("Truck", "Truck", "truck"),
        ("Leads", "Lead", "lead"),
        ("Throat purchase", "Hoop", "purchase"),
        ("Throat", "Block", "throatBlock"),
        ("Sprit lift", "Block", "liftBlock"),
        ("Topsail", "Block", "topBlock"),
    ):
        if role in objects:
            add(name, kind, station(center(objects[role]).z), matching(*patterns[role]))

    def numbered(role, i):
        return matching(*(p.format(i) for p in patterns[role]))

    for i, hoop in enumerate(collector.series["hoops"]):
        items = numbered("hoop", i)
        if i >= 2:
            items += numbered("fairlead", i - 1)
        add(f"Luff hoop {i:02}", "Hoop", station(center(hoop).z), items)
    for i, hoop in enumerate(collector.series.get("topHoops", ())):
        add(
            f"Topsail hoop {i}",
            "TopHoop",
            station(center(hoop).z),
            numbered("topHoop", i),
            top=True,
        )

    for obj in list(pending.values()):
        a = obj.parent
        if a and a.parent_type == "VERTEX" and obj.name in pending:
            add(
                obj.name,
                "Corner",
                Matrix.Translation(a.matrix_world.translation),
                [x for x in pending.values() if x.parent == a],
                vertex=vertex(a),
            )

    routes = {r.object_name: r for r in definition.rigging.routes.values()}
    missing = routes.keys() - pending.keys()
    if missing:
        raise ValueError(f"Missing rope curves: {sorted(missing)}")

    def route(o):
        spline = o.data.splines[0]
        pts = [o.matrix_world @ p.co.xyz for p in spline.points]
        owners = [None] * len(pts)
        # Unhooked points on the authored blocks and fairleads follow those
        # rigid groups. Negative indices encode cloth vertices as -(i + 1).
        n = o.name
        for hook in o.modifiers:
            a = hook.object
            if a.parent_type == "VERTEX":
                owner = -(vertex(a) + 1)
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
            for i, anchor in enumerate(routes[n].expand(len(pts))):
                if anchor == "TopsailClew":
                    owners[i] = -(
                        len(sail.data.vertices)
                        + definition.cloth["topsail"].indices["clew"]
                        + 1
                    )
                elif anchor != "Hooks":
                    owners[i] = anchor
        result = []
        for owner, point in zip(owners, pts, strict=True):
            if isinstance(owner, int):
                local = Vector()
                if n.startswith(patterns["brail"]):
                    local = (
                        point - sail.matrix_world @ sail.data.vertices[-owner - 1].co
                    )
                index = owner
            elif owner not in frames:
                raise ValueError(f"{n}: unbound rope point {len(result)}")
            else:
                local = frames[owner].inverted() @ point
                index = ids[owner]
            result.append((index, CONVERSION @ local))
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

    data["MastRadius"] = objects["mast"].dimensions.x / 2
    data["Fittings"] = groups
    data["Routes"] = [route(o) for o in pending.values()]
