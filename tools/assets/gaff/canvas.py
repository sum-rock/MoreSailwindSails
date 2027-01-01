"""Bake the authored cloth colors into a linear dye multiplier without touching solver UVs."""

import bpy
import numpy as np

from tools.assets import canvas
from tools.assets.canvas import SIZE, project


def deployed(cloth):
    uv = []
    for name, rect in zip(
        cloth, [(0, 0, SIZE, 512), (0, 512, 512, SIZE), (512, 512, SIZE, SIZE)]
    ):
        obj = bpy.data.objects[name]
        yz = np.array([(obj.matrix_world @ v.co).yz[:] for v in obj.data.vertices])
        uv.extend(project(yz, rect))
    return uv


def export(definition, uv, path):
    cloth = [
        bpy.data.objects[definition.cloth[stage.name].rest]
        for stage in reversed(definition.animation["reef"].stages)
    ]
    canvas.export(
        [obj.data.copy() for obj in cloth], uv, path, base_node=definition.base_node
    )
