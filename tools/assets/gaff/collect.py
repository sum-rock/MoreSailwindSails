"""Sample the cloth simulations and moving spars in one forward pass."""

import bpy
from tools.assets.gaff import rigging
from mathutils import Matrix, Vector
from tools.assets.gaff.authoring import (
    RINGTAIL_FRAMES,
    has_ringtail,
    reef_samples,
    strike_frames,
    wind_centers,
)

CONVERSION = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))


def simulation_scale():
    # Run the cloth solver in its original units in this unsaved worker.
    # Apply the assembly scale to lengths only, preserving UVs and spar axes.
    root = bpy.data.objects["GaffAssembly"]
    scale = root.scale.x
    root.scale = (1, 1, 1)
    bpy.context.view_layer.update()
    return scale


def scale_parts(data, scale):
    for mesh in data.values():
        if isinstance(mesh, dict) and "Vertices" in mesh:
            mesh["RestTransform"].translation *= scale
            mesh["Vertices"] = [tuple(x * scale for x in v) for v in mesh["Vertices"]]
            for key in ("BoundsMin", "BoundsMax"):
                mesh[key] = [x * scale for x in mesh[key]]
    data["GaffLength"] *= scale


def part(names, origin, cloth=False):
    vertices, normals, uv, groups = [], [], [], {}
    heel_indices = []
    graph = bpy.context.evaluated_depsgraph_get()
    for name in names:
        obj = bpy.data.objects[name].evaluated_get(graph)
        mesh = obj.to_mesh()
        sliding = set(obj.modifiers[0].vertex_indices) if name == "GaffJaws" else None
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
                if name == "RingtailSail":
                    # Panel coordinates keep the raised head and both foot corners pinned during flutter.
                    for loop in mesh.loops:
                        uv[start + loop.vertex_index] = tuple(
                            mesh.uv_layers.active.data[loop.index].uv
                        )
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
                        if sliding is not None and vi not in sliding:
                            heel_indices.append(len(vertices))
                        indices[key] = len(vertices)
                        vertices.append(point)
                        normals.append(direction)
                        uv.append(tex)
                    group.append(indices[key])
        finally:
            obj.to_mesh_clear()
    return dict(
        RestTransform=CONVERSION @ origin @ CONVERSION,
        HeelIndices=heel_indices,
        Vertices=vertices,
        Normals=normals,
        UV=uv,
        Materials=list(groups),
        SubmeshTriangles=list(groups.values()),
        BoundsMin=list(map(min, zip(*vertices))),
        BoundsMax=list(map(max, zip(*vertices))),
    )


def spar_part(spar, *, exclude):
    names = [spar.name]
    names.extend(
        child.name
        for child in spar.children
        if child.type in ("MESH", "CURVE") and child.name not in exclude
    )
    return part(names, spar.matrix_world)


def collect_cut(*, cut):
    scale = simulation_scale()
    ringtail = has_ringtail(cut=cut)
    scene = bpy.context.scene
    objects = bpy.data.objects
    scene.frame_set(0)
    origin = Matrix.Identity(4)
    cloth = ["MainSail", "TopSail"]
    if ringtail:
        cloth.append("RingtailSail")
    for name in cloth:
        panel = objects[name]
        if panel.data.shape_keys or any(
            m.type == "CLOTH" and m.settings.use_dynamic_mesh for m in panel.modifiers
        ):
            raise ValueError(f"{name}: gather fixed-size cloth with hooked empties")
    sail = part(cloth, origin, True)
    gaff_rest = objects["Gaff"].matrix_world.copy()
    # Jaw origins sit on the mast axis. Both states share the same boom jaws.
    boom_rest = objects["Boom"].matrix_world.copy()
    boom = objects["BoomJaws"].matrix_world.copy()
    gaff = objects["GaffJaws"].matrix_world.copy()
    data = dict(
        Sail=sail,
        GaffLength=objects["Gaff"].dimensions.y,
        BoomLength=objects["Boom"].dimensions.y,
        ReferenceMastRadius=objects["Mast"].dimensions.x / 2,
        Boom=part(["Boom", "BoomCap01", "BoomCap02", "HalyardTie"], boom_rest),
        BoomFittings=part(
            [
                o.name
                for o in objects["Boom"].children
                if o.name.startswith(
                    (
                        "BoomIron",
                        "BoomRivet",
                        "BoomServing",
                        "BoomSheet",
                        "LowerSheetBlock",
                        "BoomGasket",
                        "BoomFootLashing",
                    )
                )
            ],
            boom_rest,
        ),
        GaffSpar=part(
            [
                o.name
                for o in scene.objects
                if (
                    o.name.startswith(("Gaff", "ThroatLowerBlock", "PeakLowerBlock"))
                    and o.name not in ("GaffJaws", "GaffAssembly")
                )
                or o.name == "HalyardRout"
            ],
            gaff_rest,
        ),
        TopBlock=part(
            [
                o.name
                for o in objects["Gaff"].children
                if o.name.startswith("TopsailSheet")
            ],
            gaff_rest,
        ),
        BoomJaws=part(rigging.jaw_parts("Boom"), boom),
        GaffJaws=part(rigging.jaw_parts("Gaff"), gaff),
        Palette=list(rigging.palette()),
        SheetBlock=part(
            [
                o.name
                for o in scene.objects
                if o.name.startswith(("SheetTailBlock", "SheetDeck"))
            ],
            rigging.sheet_frame(),
        ),
        SheetPath=rigging.sheet_path(CONVERSION, scale),
        Routes=list(rigging.routes(CONVERSION, scale)),
        Hems=list(rigging.hems(cloth)),
        HoopVertices=[
            min(
                range(len(sail["Vertices"])),
                key=lambda i: (
                    (
                        CONVERSION @ objects[n].matrix_world.translation
                        - Vector(sail["Vertices"][i])
                    ).length
                ),
            )
            for n in (
                "MainSailLuffControl03",
                "MainSailLuffControl02",
                "MainSailLuffControl01",
                "TopsailLuffControl01",
                "TopsailLuffControl02",
                "TopsailLuffControl03",
            )
        ],
        TopsailVertexStart=len(objects["MainSail"].data.vertices),
        TopsailTriangleStart=len(objects["MainSail"].data.polygons) * 6,
        Tack=0,
        Throat=1,
        Clew=2,
        Peak=3,
    )
    data["GaffJawReach"] = (gaff.translation - gaff_rest.translation).length
    for name in wind_centers(cut=cut):
        m = objects[name].matrix_world
        q = (
            CONVERSION.to_3x3()
            @ m.to_quaternion().to_matrix()
            @ Matrix.Diagonal((1, -1, 1))
        ).to_quaternion()
        data[name] = dict(
            Position=CONVERSION @ m.translation, Rotation=(q.x, q.y, q.z, q.w)
        )
    for name, parent, marker in (
        ("SheetLineAttachment", boom_rest, "SheetingLineAttachment"),
        ("HalyardTie", boom_rest, "HalyardTie"),
        ("HalyardRoute", gaff_rest, "HalyardRout"),
    ):
        data[name] = (
            CONVERSION @ parent.inverted() @ objects[marker].matrix_world.translation
        )
    if ringtail:
        club = objects["RingtailClub"]
        extension = objects["RingtailBoom"]
        ties = [o.name for o in scene.objects if o.name.startswith("RingtailClubTie")]
        data.update(
            RingtailVertexStart=sum(len(objects[n].data.vertices) for n in cloth[:2]),
            RingtailTriangleStart=sum(
                len(objects[n].data.loop_triangles) * 3 for n in cloth[:2]
            ),
            RingtailBoom=spar_part(extension, exclude={"RingtailClewTie"}),
            RingtailClub=spar_part(club, exclude=ties),
            RingtailClubTies=part(ties, club.matrix_world),
            RingtailBoomLashings=part(
                [
                    o.name
                    for o in scene.objects
                    if o.name.startswith("RingtailBoomLashing")
                ],
                boom_rest,
            ),
        )
        # Read the two hooked curves as centre lines in this unsaved worker.
        for name in ("RingtailHalyard", "RingtailClewTie"):
            objects[name].data.bevel_depth = 0
        if "RingtailForwardHalyard" in objects:
            objects["RingtailForwardHalyard"].data.bevel_depth = 0
            start, end = line_points(
                "RingtailForwardHalyard", bpy.context.evaluated_depsgraph_get()
            )
            # Both hooks stay fixed in their respective spar's local space.
            data["ForwardHalyard"] = (
                data["GaffSpar"]["RestTransform"].inverted() @ start,
                data["RingtailClub"]["RestTransform"].inverted() @ end,
            )

    frames = dict(reef_samples(cut=cut))
    strikes = strike_frames(cut=cut)
    holds = {end + 40 for end in strikes.values()}
    data["ReefPoses"] = []
    samples = {}
    for frame in range(1, max(frames) + 1):
        scene.frame_set(frame)
        graph = bpy.context.evaluated_depsgraph_get()
        for name in cloth:
            # Ringtail variants keep the last visible sample for each stowed sail.
            # Topsail-only variants still sample the hidden topsail after the hold.
            if ringtail and name in strikes:
                if objects[name].hide_viewport != (frame > strikes[name]):
                    raise ValueError(f"Unexpected {name} visibility at frame {frame}")
                if frame > strikes[name]:
                    continue
            obj = objects[name].evaluated_get(graph)
            mesh = obj.to_mesh()
            try:
                if frame in frames:
                    samples[name] = [
                        tuple(CONVERSION @ obj.matrix_world @ v.co)
                        for v in mesh.vertices
                    ]
            finally:
                obj.to_mesh_clear()
        if frame not in frames:
            continue
        points = [point for name in cloth for point in samples[name]]
        if len(points) != len(sail["Vertices"]):
            raise ValueError(f"Cloth topology changed at frame {frame}")
        # End each auxiliary strike with the remaining sails already in
        # their settled pose so the hold is exactly stationary.
        if frame in holds:
            previous = data["ReefPoses"][-1]
            if not ringtail:
                start = data["TopsailVertexStart"]
                points[start:] = previous["points"][start:]
            previous["points"] = points
        pose = dict(
            points=points, spar=CONVERSION @ objects["Gaff"].matrix_world @ CONVERSION
        )
        if ringtail and frame in RINGTAIL_FRAMES:
            pose.update(
                ClubTransform=CONVERSION @ club.matrix_world @ CONVERSION,
                BoomTransform=CONVERSION @ extension.matrix_world @ CONVERSION,
                ClubTiesVisible=not objects[ties[0]].hide_viewport,
                Halyard=line_points("RingtailHalyard", graph),
                ClewTie=line_points("RingtailClewTie", graph),
            )
        data["ReefPoses"].append(pose)
    scale_parts(data, scale)
    for key in (
        "BoomLength",
        "ReferenceMastRadius",
        "GaffJawReach",
        "SheetLineAttachment",
        "HalyardTie",
        "HalyardRoute",
    ):
        data[key] *= scale
    for name in wind_centers(cut=cut):
        data[name]["Position"] *= scale
    if "ForwardHalyard" in data:
        data["ForwardHalyard"] = tuple(v * scale for v in data["ForwardHalyard"])
    for pose in data["ReefPoses"]:
        pose["points"] = [tuple(x * scale for x in v) for v in pose["points"]]
        pose["spar"].translation *= scale
        if "ClubTransform" in pose:
            for key in ("ClubTransform", "BoomTransform"):
                pose[key].translation *= scale
            for key in ("Halyard", "ClewTie"):
                pose[key] = [v * scale for v in pose[key]]
    return data


def line_points(name, graph):
    obj = bpy.data.objects[name].evaluated_get(graph)
    mesh = obj.to_mesh()
    try:
        if len(mesh.vertices) != 2:
            raise ValueError(f"{name} needs two endpoints")
        return [CONVERSION @ obj.matrix_world @ v.co for v in mesh.vertices]
    finally:
        obj.to_mesh_clear()
