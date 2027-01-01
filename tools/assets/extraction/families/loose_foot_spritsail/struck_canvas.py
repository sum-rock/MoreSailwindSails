"""Bake the plain bundle on its authored ClothUV map, including split seams."""

import bpy

from tools.assets.extraction import canvas


def export(definition, path):
    mesh = bpy.data.objects[definition.cloth["main"].object_name].data.copy()
    mesh.uv_layers.active = mesh.uv_layers[definition.cloth["main"].layer]
    canvas.export([mesh], None, path, definition=definition)
