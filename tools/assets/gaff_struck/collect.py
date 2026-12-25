"""Extract one roll and rigid fittings in the struck assembly's local frame."""

import bpy
from mathutils import Matrix
from tools.assets.gaff.collect import CONVERSION, part, scale_parts, simulation_scale


def collect():
    scale = simulation_scale()
    scene = bpy.context.scene
    scene.frame_set(0)
    objects = scene.objects
    origin = objects["StruckOrigin"].matrix_world
    spar = objects["StruckGaff"].matrix_world
    jaws = objects["StruckGaffJaws"].matrix_world

    # The existing boom stays fitted in both states. Only the gaff changes pose.
    # Keep both caps in spar space so only the shaft needs to stretch.
    roll = part([o.name for o in objects if o.name.startswith("StruckSail")], origin)
    roll["RestTransform"] = Matrix.Identity(4)
    shaft = part(("StruckGaff",), spar)
    jaw_mesh = part(("StruckGaffJaws",), jaws)
    shaft["RestTransform"] = CONVERSION @ origin.inverted() @ spar @ CONVERSION
    jaw_mesh["RestTransform"] = CONVERSION @ origin.inverted() @ jaws @ CONVERSION
    heel = part(("StruckGaffCap01",), spar)
    tip = part(("StruckGaffCap02", "StruckHalyardRout"), spar)
    heel["RestTransform"] = tip["RestTransform"] = Matrix.Identity(4)
    data = dict(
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
