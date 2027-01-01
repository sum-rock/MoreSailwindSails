"""Map the main and optional topsail side by side."""

import bpy
import numpy as np

from tools.assets import canvas
from tools.assets.canvas import SIZE


def panels(definition):
    return [
        bpy.data.objects[definition.cloth[key].object_name]
        for key in ("main", "topsail")
        if key in definition.cloth
    ]


def deployed(definition):
    cloth = panels(definition)
    split = 608 if len(cloth) == 2 else SIZE
    uv = []
    for obj, rect in zip(cloth, [(0, 0, split, SIZE), (split, 0, SIZE, SIZE)]):
        # Mk.D's topsail is authored in XY. The other panels lie in YZ.
        points = np.array([v.co[:] for v in obj.data.vertices])
        plane = np.delete(points, np.ptp(points, axis=0).argmin(), axis=1)
        uv.extend(canvas.project(plane, rect))
    return uv


def export(definition, uv, path):
    canvas.export(
        [obj.data.copy() for obj in panels(definition)],
        uv,
        path,
        base_node=definition.base_node,
    )
