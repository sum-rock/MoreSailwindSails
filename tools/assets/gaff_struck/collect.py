"""Extract one roll and rigid fittings in the struck assembly's local frame."""

import bpy
from tools.assets.gaff import rigging
from tools.assets.gaff_struck import canvas
from mathutils import Matrix
from tools.assets.gaff.collect import CONVERSION, part, scale_parts


def upper_block(name, index, mast):
    # The boat supplies the shaft and truck. Centre each fitting on its own band.
    objects = bpy.data.objects
    band = objects[f"MastBand{index:02d}"]
    origin = mast.copy()
    origin.translation.z = objects[name + "Crane"].matrix_world.translation.z
    # The top band was sized to the tapered Blender masthead. All three
    # bands need the same reference bore before fitting to the boat.
    factor = objects["MastBand00"].dimensions.x / band.dimensions.x
    band.scale.x *= factor
    band.scale.y *= factor
    bpy.context.view_layer.update()
    names = [band.name] + [
        o.name
        for o in bpy.data.collections["Mast fittings"].objects
        if o.name.startswith(name)
    ]
    result = part(names, origin)
    result["RestTransform"] = CONVERSION @ mast.inverted() @ origin @ CONVERSION
    return result


def collect(*, definition):
    root = bpy.data.objects["GaffAssembly"]
    scale = root.scale.x
    root.scale = (1, 1, 1)
    bpy.context.view_layer.update()
    scene = bpy.context.scene
    scene.frame_set(0)
    objects = scene.objects
    origin = objects["StruckOrigin"].matrix_world
    spar = objects["StruckGaff"].matrix_world
    jaws = objects["StruckGaffJaws"].matrix_world

    # The existing boom stays fitted in both states. Only the gaff changes pose.
    # Keep both caps in spar space so only the shaft needs to stretch.
    roll_name = definition.cloth["main"].object_name
    roll = part([o.name for o in objects if o.name.startswith(roll_name)], origin)
    roll["RestTransform"] = Matrix.Identity(4)
    canvas.roll(roll)
    shaft = part(("StruckGaff",), spar)
    jaw_mesh = part(rigging.jaw_parts("Gaff", struck=True), jaws)
    shaft["RestTransform"] = CONVERSION @ origin.inverted() @ spar @ CONVERSION
    jaw_mesh["RestTransform"] = CONVERSION @ origin.inverted() @ jaws @ CONVERSION
    heel = part(("StruckGaffCap01",), spar)
    tip = part(("StruckGaffCap02", "StruckHalyardRout"), spar)
    heel["RestTransform"] = tip["RestTransform"] = Matrix.Identity(4)
    mast = rigging.mast_frame()
    hoop = objects["MastHoop00"]
    center = mast.copy()
    center.translation.z = hoop.matrix_world.translation.z
    # The port and starboard rails live in different Blender collections.
    # Split the lower fittings by mast parent so both sides fit the boom seat.
    rails = [
        o.name
        for o in objects["StruckMast"].children
        if o.name.startswith(
            (
                "PinRail",
                "BelayingPin",
                "PinHead",
                "FallCoil",
                "PortPin",
                "PortBracket",
                "StarboardBracket",
            )
        )
    ]
    data = dict(
        Palette=list(rigging.palette()),
        Routes=list(
            rigging.routes(
                CONVERSION, scale, routes=definition.rigging.routes, struck=True
            )
        ),
        ThroatBlock=upper_block("Throat", 0, mast),
        PeakBlock=upper_block("Peak", 1, mast),
        TopsailBlock=upper_block("Topsail", 2, mast),
        PinRails=part(rails, mast),
        Hoop=part([hoop.name], center),
        StowedHoops=part(
            [
                o.name
                for o in objects
                if o.name.startswith(("MastHoop", "TopmastHoop", "HoopSeizing"))
            ],
            mast,
        ),
        Fittings=part(
            [
                o.name
                for o in objects["StruckGaff"].children
                if o.name.startswith(
                    ("Gaff", "ThroatLowerBlock", "PeakLowerBlock", "TopsailSheet")
                )
            ],
            spar,
        ),
        Roll=roll,
        Shaft=shaft,
        Jaws=jaw_mesh,
        Heel=heel,
        Tip=tip,
        GaffLength=objects["StruckGaff"].dimensions.y,
        HalyardRoute=CONVERSION
        @ spar.inverted()
        @ objects["StruckHalyardRout"].matrix_world.translation,
    )
    scale_parts(data, scale)
    data["HalyardRoute"] *= scale
    return data
