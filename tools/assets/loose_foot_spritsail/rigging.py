"""Bake rigid groups and preserve Blender hook bindings for moving spritsail lines."""

import bpy
from mathutils import Matrix, Vector

from tools.assets.cloth import canvas, palette, panel
from tools.assets.mesh import CONVERSION, part


def center(obj):
    return obj.matrix_world @ (sum(map(Vector, obj.bound_box), Vector()) / 8)


def station(height):
    return Matrix.Translation((0, 0, height))


def fitting(name, kind, origin, objects, *, vertex=-1, top=False):
    return dict(
        name=name,
        kind=kind,
        vertex=vertex,
        top=top,
        mesh=part([o.name for o in objects], origin),
    )


def struck(*, spar):
    details = bpy.data.collections["Struck fittings"].objects
    # Use the fitted collar and masthead from the set rig. Only the spar
    # fittings, lashings and stowed rail change when the bundle appears.
    return [
        fitting(
            "Stowed sprit",
            "Bundle",
            spar.matrix_world,
            [o for o in details if o.parent == spar or o.name.startswith("Gasket")],
        ),
        fitting(
            "Stowed rail",
            "Rail",
            station(center(bpy.data.objects["Struck rail clamp"]).z),
            [o for o in details if o.name.startswith(("Stowed ", "Struck rail"))],
        ),
    ]


def collect(data, *, definition):
    objects = bpy.data.objects
    sail = objects[definition.cloth["main"].object_name]
    top = (
        objects[definition.cloth["topsail"].object_name]
        if "topsail" in definition.cloth
        else None
    )
    sprit = objects["Sprit"]
    yard = objects[definition.rigging.spar] if definition.rigging.spar else None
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
        groups.append(fitting(name, kind, origin, items, **kwargs))
        for o in items:
            del pending[o.name]

    for name in (
        "Mast fittings",
        "Sprit irons and servings",
        "Running rigging",
        "Sail lashings",
        "Brails and fairleads",
    ):
        pending.update(bpy.data.collections[name].objects.items())
    if top:
        pending.update(bpy.data.collections["Topsail rigging"].objects.items())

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
            if o.parent == sprit and not o.name.startswith("Topsail")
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
    add(
        "Heel",
        "Collar",
        objects["Snotter"].matrix_world,
        matching("Snotter", "Collar", "Heel strop", "Pivot"),
    )
    add(
        "Rails",
        "Rail",
        station(center(objects["Rail clamp"]).z),
        [
            o
            for o in bpy.data.collections["Mast fittings"].objects
            if o.name not in ("Mast truck", "Head iron")
        ],
    )
    add(
        "Truck",
        "Truck",
        station(center(objects["Head iron"]).z),
        matching("Head iron", "Mast truck"),
    )
    add(
        "Leads",
        "Lead",
        station(center(objects["Sprit lift lead"]).z),
        matching("Sprit lift lead", "Throat lead"),
    )
    add(
        "Throat purchase",
        "Hoop",
        station(center(objects["Luff hoop 01"]).z),
        matching("Throat lower", "Throat strop"),
    )
    for name in ("Throat", "Sprit lift", "Topsail"):
        if name + " hounds" in objects:
            add(
                name,
                "Block",
                station(center(objects[name + " hounds"]).z),
                matching(
                    *(
                        name + " " + suffix
                        for suffix in ("hounds", "crane", "brace", "pendant", "upper")
                    )
                ),
            )
    for i in range(len(matching("Luff hoop "))):
        name = f"Luff hoop {i:02}"
        items = matching(name, f"Luff seizing {i:02}")
        if i >= 2:
            items += matching(
                f"Brail {i - 1:02} fairlead", f"Brail {i - 1:02} bullseye"
            )
        add(name, "Hoop", station(center(objects[name]).z), items)
    if top:
        for i in range(3):
            name = f"Topsail hoop {i}"
            add(
                name,
                "TopHoop",
                station(center(objects[name]).z),
                matching(name, f"Topsail lashing {i}"),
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
            elif a.name == "TopsailPeakControl":
                owner = -(len(sail.data.vertices) + 1)
            else:
                raise ValueError(f"{n}: unknown hook {a.name}")
            for i in hook.vertex_indices:
                owners[i] = owner
        if n in routes:
            for i, anchor in enumerate(routes[n].expand(len(pts))):
                if anchor == "TopsailClew":
                    owners[i] = -(len(sail.data.vertices) + 3)
                elif anchor != "Hooks":
                    owners[i] = anchor
        result = []
        for owner, point in zip(owners, pts, strict=True):
            if isinstance(owner, int):
                local = Vector()
                if n.startswith("Brail"):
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
            top=n.startswith("Topsail"),
            closed=spline.use_cyclic_u,
            width=o.data.bevel_depth * 2,
            material="Hemp" if o.active_material.name == "Hemp" else "Black",
        )

    data["Panel"] = panel(sail)
    data["MastRadius"] = objects["Mast"].dimensions.x / 2
    data["Fittings"] = groups
    data["Palette"] = list(palette(definition.palette))
    data["Routes"] = [route(o) for o in pending.values()]
    data["Canvas"] = canvas(sail) + (canvas(top) if top else [])
