"""Collect gaff fittings and the moving anchors of the Blender rope paths."""

import json

import bpy
from mathutils import Matrix, Vector

from tools.assets.catalog import GAFF_ROUTES
from tools.settings import ROOT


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


def routes(conversion, scale, *, routes, struck=False):
    objects = bpy.data.objects
    spar = objects["StruckGaff" if struck else "Gaff"]
    mast = mast_frame()
    frames = {"M": mast, "P": mast, "G": spar.matrix_world}
    # P follows the pinrails and stowed hoops at the lower mast radius.
    # M follows the upper mast, G the gaff and C a cloth corner.
    codes = {"Mast": "M", "Pinrail": "P", "Gaff": "G", "Cloth": "C"}
    # The first three route positions also index the runtime mast blocks.
    for key in GAFF_ROUTES:
        route = routes[key]
        name = route.object_name
        path = "".join(codes[anchor] for anchor in route.anchors)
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
            corner=route.corner,
            width=curve.data.bevel_depth * 2,
        )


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
    config = ROOT / "src/Sails/TopsailGaff/Configuration/TopsailGaff.family.json"
    anchors = json.loads(config.read_text())["rig"]["sheet"]["anchors"]
    if not anchors or anchors[-1] != "AngleController":
        raise ValueError(
            f"{config.name}: rig.sheet.anchors must end with AngleController"
        )
    frames = {"Boom": boom, "SheetBlock": deck}
    return [
        (conversion @ frames[anchor] @ sheet.matrix_world @ point.co.xyz) * scale
        for anchor, point in zip(
            anchors[:-1], sheet.data.splines[0].points[:-1], strict=True
        )
    ]
