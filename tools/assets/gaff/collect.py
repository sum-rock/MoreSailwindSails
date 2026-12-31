"""Sample the cloth simulations and moving spars in one forward pass."""

import bpy
from tools.assets.gaff import canvas, reef, rigging
from tools.assets.mesh import CONVERSION, part
from mathutils import Matrix, Vector


def scale_parts(data, scale):
    for mesh in data.values():
        if isinstance(mesh, dict) and "Vertices" in mesh:
            mesh["RestTransform"].translation *= scale
            mesh["Vertices"] = [tuple(x * scale for x in v) for v in mesh["Vertices"]]
            for key in ("BoundsMin", "BoundsMax"):
                mesh[key] = [x * scale for x in mesh[key]]
    data["GaffLength"] *= scale


def spar_part(spar, *, exclude):
    names = [spar.name]
    names.extend(
        child.name
        for child in spar.children
        if child.type in ("MESH", "CURVE") and child.name not in exclude
    )
    return part(names, spar.matrix_world)


def collect(*, definition):
    reef_channel = definition.animation["reef"]
    ringtail = "ringtail" in definition.cloth
    scene = bpy.context.scene
    objects = bpy.data.objects
    # Scaling the parent breaks cloth pins during Blender playback. Keep the
    # solver in authored units and convert lengths to metres only on export.
    if tuple(objects["GaffAssembly"].scale) != (1, 1, 1):
        raise ValueError("Keep GaffAssembly at unit scale and set the scene unit scale")
    scale = scene.unit_settings.scale_length
    scene.frame_set(0)
    origin = Matrix.Identity(4)
    cloth = [
        definition.cloth[stage.name].object_name
        for stage in reversed(reef_channel.stages)
    ]
    for name in cloth:
        panel = objects[name]
        if panel.data.shape_keys or any(
            m.type == "CLOTH" and m.settings.use_dynamic_mesh for m in panel.modifiers
        ):
            raise ValueError(f"{name}: gather fixed-size cloth with hooked empties")
    sail = part(cloth, origin, cloth=True, panel_uv=cloth[-1] if ringtail else None)
    gaff_rest = objects["Gaff"].matrix_world.copy()
    # Jaw origins sit on the mast axis. Both states share the same boom jaws.
    boom_rest = objects["Boom"].matrix_world.copy()
    boom = objects["BoomJaws"].matrix_world.copy()
    gaff = objects["GaffJaws"].matrix_world.copy()
    data = dict(
        Sail=sail,
        CanvasUV=canvas.deployed(cloth),
        ReefLines=reef.collect(scale),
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
        Routes=list(
            rigging.routes(CONVERSION, scale, routes=definition.rigging.routes)
        ),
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
        TopsailVertexStart=len(objects[cloth[0]].data.vertices),
        TopsailTriangleStart=len(objects[cloth[0]].data.polygons) * 6,
        Tack=0,
        Throat=1,
        Clew=2,
        Peak=3,
    )
    data["GaffJawReach"] = (gaff.translation - gaff_rest.translation).length
    for name in definition.wind_centers:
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
        start = sum(len(objects[n].data.vertices) for n in cloth[:2])
        data.update(
            RingtailVertexStart=start,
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

    frames = set(reef_channel.frames)
    strikes = {
        definition.cloth[s.name].object_name: s.frames[-1]
        for s in reef_channel.stages[:-1]
    }
    holds = {s.frames[0] for s in reef_channel.stages[1:]}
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
        if ringtail and frame in reef_channel.stages[0].frames:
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
    for name in definition.wind_centers:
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
