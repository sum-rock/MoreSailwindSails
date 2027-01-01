"""Unwrap the gathered gaff along its length for a standalone dye texture."""

import bpy
import numpy as np

from tools.assets.extraction import canvas
from tools.assets.extraction.canvas import coordinates


def roll(part, width):
    z = np.array(part["Vertices"])[:, 2]
    indices = np.unique(part["SubmeshTriangles"][0])
    t = (z[indices] - z[indices].min()) / np.ptp(z[indices])
    for i, x in zip(indices, t, strict=True):
        part["UV"][i] = ((0.5 + x * (width - 1)) / width, 0.5)


def export(definition, path):
    # The roll samples one row along its length. Unwrap the authored axial
    # profile onto a flat strip so the overlapping folds don't fight for pixels.
    obj = bpy.data.objects[definition.cloth["main"].object_name]
    y, indices = np.unique([v.co.y for v in obj.data.vertices], return_index=True)
    layout = coordinates(obj.data, definition.cloth["main"].layout)[indices]
    x = (y - y.min()) / np.ptp(y)
    mesh = bpy.data.meshes.new("Roll strip")
    mesh.from_pydata(
        [(u, v, 0) for u in x for v in (0, 1)],
        [],
        [(i, i + 2, i + 3, i + 1) for i in range(0, 2 * len(x) - 2, 2)],
    )
    layer = mesh.uv_layers.new(name=definition.cloth["main"].layout)
    for loop in mesh.loops:
        layer.data[loop.index].uv = layout[loop.vertex_index // 2]
    mesh.materials.append(obj.active_material)
    uv = [(u, v) for u in x for v in (0, 1)]
    canvas.export([mesh], uv, path, definition=definition)
