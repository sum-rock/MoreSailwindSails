"""Pack the Spencer rest panel and its gathered roll into one dye texture."""

import bpy
import numpy as np

from tools.assets import canvas
from tools.assets.canvas import SIZE
from tools.assets.catalog import resolve

ROLL_HEIGHT = 192
ROLL_RECT = (0, 0, SIZE, ROLL_HEIGHT)


def deployed(definition):
    # Sail.anim drives the simulation. The visible rest mesh owns the cloth layout.
    points = np.array([v.co.yz[:] for v in bpy.data.objects["Sail"].data.vertices])
    return canvas.project(points, (0, ROLL_HEIGHT, SIZE, SIZE))


def roll_uv(mesh):
    return canvas.project(canvas.coordinates(mesh, "Canvas layout"), ROLL_RECT)


def roll_strip():
    # The folded faces overlap in material space. Bake that space once on a
    # flat quad, using the same coordinate bounds as the struck mesh's UVs.
    struck = resolve("spencer_struck")
    with bpy.data.libraries.load(str(struck.source)) as (_, library):
        library.objects = [struck.cloth["main"].object_name]
    obj = library.objects[0]
    layout = canvas.coordinates(obj.data, "Canvas layout")
    u0, v0 = layout.min(axis=0)
    u1, v1 = layout.max(axis=0)
    mesh = bpy.data.meshes.new("Spencer roll strip")
    mesh.from_pydata(
        [(u0, v0, 0), (u1, v0, 0), (u1, v1, 0), (u0, v1, 0)], [], [(0, 1, 2, 3)]
    )
    layer = mesh.uv_layers.new(name="Canvas layout")
    for loop in mesh.loops:
        layer.data[loop.index].uv = mesh.vertices[loop.vertex_index].co.xy
    mesh.materials.append(obj.active_material)
    return mesh, roll_uv(mesh)


def export(definition, uv, path):
    canvas.export([bpy.data.objects["Sail"]], uv, path, roll=roll_strip())
