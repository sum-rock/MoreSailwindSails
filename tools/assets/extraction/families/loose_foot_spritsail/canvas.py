"""Map the main and optional topsail side by side."""

import bpy
import numpy as np

from tools.assets.extraction import canvas


def panels(definition):
    return [
        bpy.data.objects[definition.cloth[key].object_name]
        for key in ("main", "topsail")
        if key in definition.cloth
    ]


def deployed(definition):
    cloth = panels(definition)
    uv = []
    for role, obj in zip(("main", "topsail"), cloth):
        # Mk.D's topsail is authored in XY. The other panels lie in YZ.
        points = np.array([v.co[:] for v in obj.data.vertices])
        plane = np.delete(points, np.ptp(points, axis=0).argmin(), axis=1)
        uv.extend(canvas.project(plane, definition.canvas, role))
    return uv


def export(definition, uv, path):
    canvas.export(
        [obj.data.copy() for obj in panels(definition)],
        uv,
        path,
        definition=definition,
    )
