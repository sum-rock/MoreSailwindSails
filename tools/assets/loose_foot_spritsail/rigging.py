"""Bake rigid groups and preserve Blender hook bindings for moving spritsail lines."""

import bpy
from mathutils import Matrix, Vector

from tools.assets.mesh import CONVERSION, part


def center(obj):
    return obj.matrix_world @ (sum(map(Vector, obj.bound_box), Vector()) / 8)


def station(height):
    return Matrix.Translation((0, 0, height))


def canvas(obj):
    # Horizontal UV repeats once per cloth width. The second coordinate
    # measures distance to the nearest reinforced corner in the panel layout.
    uv = obj.data.uv_layers["Canvas layout"]
    result = [None] * len(obj.data.vertices)
    for loop in obj.data.loops:
        point = tuple(uv.data[loop.index].uv)
        i = loop.vertex_index
        if result[i] is not None and result[i] != point:
            raise ValueError(f"{obj.name}: split canvas coordinates at {i}")
        result[i] = point
    return result


def fitting(name, kind, origin, objects, *, vertex=-1, top=False):
    return dict(
        name=name,
        kind=kind,
        vertex=vertex,
        top=top,
        mesh=part([o.name for o in objects], origin),
    )


def struck():
    objects = bpy.data.objects
    spar = objects["Sprit.struck"]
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
            station(center(objects["Struck rail clamp"]).z),
            [o for o in details if o.name.startswith(("Stowed ", "Struck rail"))],
        ),
    ]


def collect(data):
    objects = bpy.data.objects
    sail = objects["Sail"]
    top = objects.get("Topsail")
    sprit = objects["Sprit"]
    yard = objects.get("Spar")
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

    def route(o):
        spline = o.data.splines[0]
        pts = [o.matrix_world @ p.co.xyz for p in spline.points]
        owners = [None] * len(pts)
        # Unhooked points on the authored blocks and fairleads follow those
        # rigid groups. Negative indices encode cloth vertices as -(i + 1).
        n = o.name
        if n.startswith("Brail"):
            level = int(n.split()[1])
            owners[0] = owners[-2] = f"Luff hoop {level + 1:02}"
            owners[-1] = "Rails"
        elif n == "Throat halyard":
            owners = (
                ["Rails", "Leads"]
                + ["Throat"] * 3
                + ["Throat purchase"] * 3
                + ["Throat"]
            )
        elif n == "Sprit lift halyard":
            owners = ["Rails", "Leads"] + ["Sprit lift"] * (len(pts) - 2)
        elif n == "Topsail halyard":
            owners = ["Rails"] + ["Topsail"] * (len(pts) - 1)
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
        # Mk.C pins its top clew without a hook in the cloth simulation.
        if n == "Topsail sheet" and not yard:
            owners[0] = -(len(sail.data.vertices) + 3)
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

    # Preserve the procedural panel material as a dye multiplier. White
    # represents the base canvas, independently of the selected sail color.
    nodes = {n.label: n for n in sail.active_material.node_tree.nodes}
    mix = nodes["Flax canvas"].inputs
    tint = nodes["Shading"].inputs[1].default_value
    data["Panel"] = dict(
        seam=nodes["Felled seam"].inputs[1].default_value,
        doubler=nodes["Corner doubler"].inputs[1].default_value,
        cringle=nodes["Cringle reinforcement"].inputs[1].default_value,
        darkening=[
            tint * (1 - b / a)
            for a, b in zip(
                mix[1].default_value[:3], mix[2].default_value[:3], strict=True
            )
        ],
    )
    data["MastRadius"] = objects["Mast"].dimensions.x / 2
    data["Fittings"] = groups
    data["Palette"] = list(palette())
    data["Routes"] = [route(o) for o in pending.values()]
    data["Canvas"] = canvas(sail) + (canvas(top) if top else [])


def palette():
    for name in ("DarkWood", "Ash", "Metal", "Black cord", "Hemp"):
        inputs = bpy.data.materials[name].node_tree.nodes["Principled BSDF"].inputs
        yield dict(
            name="Black" if name == "Black cord" else name,
            color=inputs["Base Color"].default_value[:3],
            metallic=inputs["Metallic"].default_value,
            smoothness=1 - inputs["Roughness"].default_value,
        )
