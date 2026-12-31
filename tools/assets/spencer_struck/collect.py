"""Extract the gathered cloth and securing ties in the raised gaff frame."""

import bpy
from mathutils import Matrix, Vector

from tools.assets.cloth import canvas
from tools.assets.mesh import CONVERSION, part


def collect():
    objects = bpy.data.objects
    origin = Matrix.Translation(objects["GaffAssembly"].matrix_world.translation)

    def point(name):
        return CONVERSION @ (origin.inverted() @ objects[name].matrix_world.translation)

    sail = part(names=["Sail.struck"], origin=origin, cloth=True)
    sail["UV"] = canvas(objects["Sail.struck"])
    vertices = sail["Vertices"]
    if len(vertices) != 272:
        raise ValueError("Expected a 17 by 16 gathered Spencer panel")
    for index, marker in [
        (0, "ThroatControl"),
        (16, "PeakControl"),
        (255, "TackControl.struck"),
        (271, "SheetLineAttachment.struck"),
    ]:
        if (Vector(vertices[index]) - point(marker)).length > 0.01:
            raise ValueError(f"Struck corner {index} misses {marker}")
    return dict(
        sail=sail,
        ties=part(names=[f"Tie{i:02}.struck" for i in range(1, 6)], origin=origin),
        hanks=[point(f"Hank{i:02}.struck") for i in range(1, 9)],
    )
