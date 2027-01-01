"""Extract the gathered cloth and securing ties in the raised gaff frame."""

import bpy
from mathutils import Matrix, Vector

from tools.assets.spencer_struck.canvas import roll_uv
from tools.assets.mesh import CONVERSION, part


def collect(*, definition):
    objects = bpy.data.objects
    origin = Matrix.Translation(objects["GaffAssembly"].matrix_world.translation)

    def point(name):
        return CONVERSION @ (origin.inverted() @ objects[name].matrix_world.translation)

    # Keep the last animated grid independent of the roll's folds and hem.
    roll = definition.cloth["main"].object_name
    sail = part(names=[roll], origin=origin, cloth=True)
    sail["UV"] = roll_uv(objects[roll].data, definition.cloth["main"].layout)
    target = objects[definition.cloth["target"].object_name]
    transform = CONVERSION @ origin.inverted() @ target.matrix_world
    vertices = [transform @ v.co for v in target.data.vertices]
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
        target=vertices,
        ties=part(names=[f"Tie{i:02}.struck" for i in range(1, 7)], origin=origin),
        hanks=[point(f"Hank{i:02}.struck") for i in range(1, 9)],
    )
