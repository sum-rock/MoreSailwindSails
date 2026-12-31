"""Bake the authored cloth colors into a linear dye multiplier without touching solver UVs."""

import bpy
import numpy as np

from tools.assets import canvas
from tools.assets.canvas import SIZE, STRIP, project
from tools.assets.catalog import resolve


def coordinates(mesh, name):
    layer = mesh.uv_layers[name]
    result = np.full((len(mesh.vertices), 2), np.nan)
    for loop in mesh.loops:
        value = layer.data[loop.index].uv
        old = result[loop.vertex_index]
        if np.isfinite(old[0]) and tuple(old) != tuple(value):
            raise ValueError(f"Split {name} on {mesh.name}")
        old[:] = value
    if not np.isfinite(result).all():
        raise ValueError(f"Missing {name} on {mesh.name}")
    return result


def deployed(cloth):
    # Reserve a strip below the main for the shared roll.
    uv = []
    for name, rect in zip(
        cloth, [(0, STRIP, SIZE, 544), (0, 544, 512, SIZE), (512, 544, SIZE, SIZE)]
    ):
        obj = bpy.data.objects[name]
        yz = np.array([(obj.matrix_world @ v.co).yz[:] for v in obj.data.vertices])
        uv.extend(project(yz, rect))
    return uv


def roll(part):
    z = np.array(part["Vertices"])[:, 2]
    indices = np.unique(part["SubmeshTriangles"][0])
    t = (z[indices] - z[indices].min()) / np.ptp(z[indices])
    for i, x in zip(indices, t, strict=True):
        part["UV"][i] = ((0.5 + x * (SIZE - 1)) / SIZE, STRIP * 0.5 / SIZE)


def roll_strip():
    # The roll samples one row along its length. Unwrap the authored axial
    # profile onto a flat strip so the overlapping folds don't fight for pixels.
    struck = resolve("gaff_struck")
    name = struck.cloth["main"].object_name
    with bpy.data.libraries.load(str(struck.source)) as (_, library):
        library.objects = [name]
    obj = library.objects[0]
    y, indices = np.unique([v.co.y for v in obj.data.vertices], return_index=True)
    layout = coordinates(obj.data, "Canvas layout")[indices]
    x = (y - y.min()) / np.ptp(y)
    mesh = bpy.data.meshes.new("Roll strip")
    mesh.from_pydata(
        [(u, v, 0) for u in x for v in (0, 1)],
        [],
        [(i, i + 2, i + 3, i + 1) for i in range(0, 2 * len(x) - 2, 2)],
    )
    layer = mesh.uv_layers.new(name="Canvas layout")
    for loop in mesh.loops:
        layer.data[loop.index].uv = layout[loop.vertex_index // 2]
    mesh.materials.append(obj.active_material)
    return mesh, [(u, v) for u in x for v in (0, STRIP / SIZE)]


def export(definition, uv, path):
    cloth = [
        bpy.data.objects[definition.cloth[stage.name].object_name]
        for stage in reversed(definition.animation["reef"].stages)
    ]
    canvas.export(cloth, uv, path, roll=roll_strip())
