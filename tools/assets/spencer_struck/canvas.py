"""Bake the Spencer roll in the same cloth coordinates used by its overlapping folds."""

import bpy

from tools.assets import canvas
from tools.assets.canvas import SIZE

ROLL_HEIGHT = 192
ROLL_RECT = (0, 0, SIZE, ROLL_HEIGHT)


def roll_uv(mesh, layer):
    return canvas.project(
        canvas.coordinates(mesh, layer), ROLL_RECT, height=ROLL_HEIGHT
    )


def export(definition, path):
    # The folded faces overlap in material space. Bake that space once on a
    # flat quad, using the same coordinate bounds as the struck mesh's UVs.
    obj = bpy.data.objects[definition.cloth["main"].object_name]
    layout = canvas.coordinates(obj.data, definition.cloth["main"].layout)
    u0, v0 = layout.min(axis=0)
    u1, v1 = layout.max(axis=0)
    mesh = bpy.data.meshes.new("Spencer roll strip")
    mesh.from_pydata(
        [(u0, v0, 0), (u1, v0, 0), (u1, v1, 0), (u0, v1, 0)], [], [(0, 1, 2, 3)]
    )
    layer = mesh.uv_layers.new(name=definition.cloth["main"].layout)
    for loop in mesh.loops:
        layer.data[loop.index].uv = mesh.vertices[loop.vertex_index].co.xy
    mesh.materials.append(obj.active_material)
    canvas.export(
        [mesh],
        roll_uv(mesh, definition.cloth["main"].layout),
        path,
        base_node=definition.base_node,
        height=ROLL_HEIGHT,
    )
