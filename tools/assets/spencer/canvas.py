"""Bake the deployed Spencer panel from the authored rest mesh."""

import bpy
import numpy as np

from tools.assets import canvas
from tools.assets.canvas import SIZE


def deployed(definition):
    # Sail.anim drives the simulation. The visible rest mesh owns the cloth layout.
    points = np.array(
        [
            v.co.yz[:]
            for v in bpy.data.objects[definition.cloth["main"].rest].data.vertices
        ]
    )
    return canvas.project(points, (0, 0, SIZE, SIZE))


def export(definition, uv, path):
    canvas.export(
        [bpy.data.objects[definition.cloth["main"].rest].data.copy()],
        uv,
        path,
        base_node=definition.base_node,
    )
