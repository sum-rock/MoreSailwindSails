"""Express the roll in a unit-length stay frame, preserving its transverse dimensions."""

import bpy
from mathutils import Matrix, Vector

from tools.assets.mesh import part
from tools.assets.staysail_struck.canvas import atlas, CLOTH, TIES


def collect(*, definition):
    roll = bpy.data.objects[definition.cloth["main"].object_name]
    ties = sorted(child.name for child in roll.children if child.type == "MESH")
    if (
        not ties
        or len({bpy.data.objects[name].active_material.name for name in ties}) != 1
    ):
        raise ValueError("Expected ties sharing one canvas material")
    # Local Z follows the head. Y is the mast direction projected off the stay.
    head = Vector((13.8, 0, 5.022789))
    up = Vector((-head.z, 0, head.x)).normalized()
    origin = Matrix(((0, -1, 0), head, up)).transposed().to_4x4()
    data = dict(Vertices=[], Normals=[], UV=[], Triangles=[])
    for names, span in [([roll.name], CLOTH), (ties, TIES)]:
        mesh = part(names=names, origin=origin)
        start = len(data["Vertices"])
        data["Vertices"].extend(mesh["Vertices"])
        data["Normals"].extend(mesh["Normals"])
        data["UV"].extend(atlas(mesh["UV"], span))
        (indices,) = mesh["SubmeshTriangles"]
        data["Triangles"].extend(start + i for i in indices)
    return data
