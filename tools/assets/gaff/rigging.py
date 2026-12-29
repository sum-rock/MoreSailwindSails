"""Collect gaff fittings and the moving anchors of the Blender rope paths."""

import bpy
from mathutils import Matrix, Vector


def jaw_parts(spar, *, struck=False):
    prefix = "Struck" if struck else ""
    return [prefix + spar + "Jaws"] + [
        o.name
        for o in bpy.data.collections["Jaws and parrels"].objects
        if spar in o.name and o.name.startswith(("JawBolt", "Parrel"))
    ]


def mast_frame():
    mast = bpy.data.objects.get("Mast") or bpy.data.objects["StruckMast"]
    center = mast.matrix_world.translation.copy()
    center.z = 0
    return Matrix.Translation(center)


def routes(conversion, scale, *, struck=False):
    objects = bpy.data.objects
    spar = objects["StruckGaff" if struck else "Gaff"]
    mast = mast_frame()
    frames = {"M": mast, "P": mast, "G": spar.matrix_world}
    # P follows the pinrails and stowed hoops at the lower mast radius.
    # M follows the upper mast, G the gaff and C a cloth corner.
    for name, path, corner in (
        ("ThroatHalyard", "MGGGMMMP", None),
        ("PeakHalyard", "MGGGMMMP", None),
        ("TopsailHalyard", "PMMMP" if struck else "CMMMP", 1),
        ("TopsailSheet", "GGGGGP" if struck else "CGGGGP", 0),
        ("TopsailDownhaul", "PP" if struck else "CP", 2),
    ):
        curve = objects[name]
        points = []
        for point, anchor in zip(curve.data.splines[0].points, path, strict=True):
            if anchor == "C":
                points.append((0, 0, 0))
            else:
                world = curve.matrix_world @ point.co.xyz
                points.append((conversion @ frames[anchor].inverted() @ world) * scale)
        yield dict(
            name=name,
            path=path,
            points=points,
            corner=corner,
            width=curve.data.bevel_depth * 2,
        )


def hems(panels):
    offset = 0
    for panel in panels:
        curve = bpy.data.objects[panel + "BoltRope"]
        hooks = sorted(curve.modifiers, key=lambda hook: hook.vertex_indices[0])
        indices = [offset + hook.object.parent_vertices[0] for hook in hooks]
        if len(indices) != len(curve.data.splines[0].points):
            raise ValueError(f"Incomplete hem for {panel}")
        yield indices
        offset += len(bpy.data.objects[panel].data.vertices)


def palette():
    for material in bpy.data.materials:
        inputs = material.node_tree.nodes["Principled BSDF"].inputs
        yield dict(
            name="Black" if material.name == "Black cord" else material.name,
            color=inputs["Base Color"].default_value[:3],
            metallic=inputs["Metallic"].default_value,
            smoothness=1 - inputs["Roughness"].default_value,
        )


def sheet_frame():
    pin = bpy.data.objects["SheetTailBlockPin"]
    return Matrix.Translation(
        pin.matrix_world
        @ (sum((v.co for v in pin.data.vertices), Vector()) / len(pin.data.vertices))
    )


def sheet_path(conversion, scale):
    # The native winch replaces the example deck cleat at the last point.
    sheet = bpy.data.objects["MainSheet"]
    deck = sheet_frame().inverted()
    boom = bpy.data.objects["Boom"].matrix_world.inverted()
    return [
        (conversion @ (boom if 1 <= i <= 3 else deck) @ sheet.matrix_world @ p.co.xyz)
        * scale
        for i, p in enumerate(sheet.data.splines[0].points[:-1])
    ]
