"""Bake the authored cloth colors into a linear dye multiplier without touching solver UVs."""

import bpy
import numpy as np

from tools.assets.extraction import canvas
from tools.assets.extraction.canvas import project


def deployed(definition):
    uv = []
    for stage in reversed(definition.animation["reef"].stages):
        obj = bpy.data.objects[definition.cloth[stage.name].rest]
        yz = np.array([(obj.matrix_world @ v.co).yz[:] for v in obj.data.vertices])
        uv.extend(project(yz, definition.canvas, stage.name))
    return uv


def export(definition, uv, path):
    cloth = [
        bpy.data.objects[definition.cloth[stage.name].rest]
        for stage in reversed(definition.animation["reef"].stages)
    ]
    canvas.export([obj.data.copy() for obj in cloth], uv, path, definition=definition)
