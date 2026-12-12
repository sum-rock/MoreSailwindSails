"""Sample the two cloth simulations and the travelling gaff in one forward pass."""

import bpy
from mathutils import Matrix

CONVERSION = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))

FRAMES = (40, 60, 80, 100, 160, 180, 200, 220, 240)


def part(names, origin, cloth=False):
    vertices, normals, uv, groups = [], [], [], {}
    graph = bpy.context.evaluated_depsgraph_get()
    for name in names:
        obj = bpy.data.objects[name].evaluated_get(graph)
        mesh = obj.to_mesh()
        try:
            transform = CONVERSION @ origin.inverted() @ obj.matrix_world
            normal = transform.to_3x3().inverted().transposed()
            start = len(vertices)
            if cloth:
                for v in mesh.vertices:
                    p = transform @ v.co
                    vertices.append(tuple(p))
                    normals.append(tuple((normal @ v.normal).normalized()))
                    uv.append((-p.z / 50, p.y / 50))
            mesh.calc_loop_triangles()
            indices = {}
            for tri in mesh.loop_triangles:
                materials = obj.material_slots
                material = (
                    materials[tri.material_index].name
                    if materials
                    else ("Black" if "Tie" in name else "DarkWood")
                )
                if material == "Black cord":
                    material = "Black"
                group = groups.setdefault(material, [])
                for li in reversed(tri.loops):
                    vi = mesh.loops[li].vertex_index
                    if cloth:
                        group.append(start + vi)
                        continue
                    point = tuple(transform @ mesh.vertices[vi].co)
                    direction = tuple(
                        (normal @ mesh.corner_normals[li].vector).normalized()
                    )
                    tex = (
                        tuple(mesh.uv_layers.active.data[li].uv)
                        if mesh.uv_layers.active
                        else (0, 0)
                    )
                    key = (point, direction, tex)
                    if key not in indices:
                        indices[key] = len(vertices)
                        vertices.append(point)
                        normals.append(direction)
                        uv.append(tex)
                    group.append(indices[key])
        finally:
            obj.to_mesh_clear()
    return dict(
        RestTransform=CONVERSION @ origin @ CONVERSION,
        Vertices=vertices,
        Normals=normals,
        UV=uv,
        Materials=list(groups),
        SubmeshTriangles=list(groups.values()),
        BoundsMin=list(map(min, zip(*vertices))),
        BoundsMax=list(map(max, zip(*vertices))),
    )


def collect():
    scene = bpy.context.scene
    objects = bpy.data.objects
    scene.frame_set(0)
    origin = Matrix.Identity(4)
    cloth = ("MainSail", "TopSail")
    sail = part(cloth, origin, True)
    gaff_rest = objects["Gaff"].matrix_world.copy()
    struck_origin = Matrix.Translation(
        objects["StruckMast"].matrix_world.translation
        - objects["Mast"].matrix_world.translation
    )
    data = dict(
        Sail=sail,
        ReferenceMastRadius=objects["Mast"].dimensions.x / 2,
        Boom=part(
            [
                o.name
                for o in scene.objects
                if (o.name.startswith("Boom") and o.name != "BoomJaws")
                or o.name in {"SheetingControl", "HalyardTie"}
            ],
            origin,
        ),
        GaffSpar=part(
            [
                o.name
                for o in scene.objects
                if (o.name.startswith("Gaff") and o.name != "GaffJaws")
                or o.name == "HalyardRout"
            ],
            gaff_rest,
        ),
        Struck=part(
            [
                o.name
                for o in scene.objects
                if o.name.startswith("Struck")
                and o.name not in {"StruckMast", "StruckBoomJaws", "StruckGaffJaws"}
                and o.type in {"MESH", "CURVE"}
            ],
            struck_origin,
        ),
        BoomJaws=part(("BoomJaws",), origin),
        GaffJaws=part(("GaffJaws",), gaff_rest),
        StruckJaws=part(("StruckBoomJaws", "StruckGaffJaws"), struck_origin),
        TopsailVertexStart=len(objects["MainSail"].data.vertices),
        TopsailTriangleStart=len(objects["MainSail"].data.polygons) * 6,
        Tack=0,
        Throat=1,
        Clew=2,
        Peak=3,
    )
    data["Struck"]["RestTransform"] = origin
    for name in ("WindCenter", "WindCenterMain"):
        m = objects[name].matrix_world
        q = (
            CONVERSION.to_3x3()
            @ m.to_quaternion().to_matrix()
            @ Matrix.Diagonal((1, -1, 1))
        ).to_quaternion()
        data[name] = dict(
            Position=CONVERSION @ m.translation, Rotation=(q.x, q.y, q.z, q.w)
        )
    data["SheetLineAttachment"] = (
        CONVERSION @ objects["SheetingLineAttachment"].matrix_world.translation
    )
    data["StruckSheetLineAttachment"] = CONVERSION @ (
        struck_origin.inverted()
        @ objects["StruckSheetingLineAttachment"].matrix_world.translation
    )
    data["HalyardRoute"] = (
        CONVERSION
        @ gaff_rest.inverted()
        @ objects["HalyardRout"].matrix_world.translation
    )
    data["StruckHalyardRoute"] = CONVERSION @ (
        struck_origin.inverted() @ objects["StruckHalyardRout"].matrix_world.translation
    )
    data["HalyardTie"] = CONVERSION @ objects["HalyardTie"].matrix_world.translation
    data["StruckHalyardTie"] = CONVERSION @ (
        struck_origin.inverted() @ objects["StruckHalyardTie"].matrix_world.translation
    )
    data["ReefPoses"] = []
    for frame in range(1, 241):
        scene.frame_set(frame)
        graph = bpy.context.evaluated_depsgraph_get()
        points = []
        for name in cloth:
            obj = objects[name].evaluated_get(graph)
            mesh = obj.to_mesh()
            try:
                if frame in FRAMES or frame == 140:
                    points.extend(
                        tuple(CONVERSION @ obj.matrix_world @ v.co)
                        for v in mesh.vertices
                    )
            finally:
                obj.to_mesh_clear()
        if frame == 140:
            data["ReefPoses"][-1][0][: data["TopsailVertexStart"]] = points[
                : data["TopsailVertexStart"]
            ]
        if frame in FRAMES:
            data["ReefPoses"].append(
                (
                    points,
                    CONVERSION @ objects["Gaff"].matrix_world @ CONVERSION,
                )
            )
    return data
