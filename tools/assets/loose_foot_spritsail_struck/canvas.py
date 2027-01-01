"""Bake the plain bundle on its authored ClothUV map, including split seams."""

import bpy

from tools.assets import canvas


def export(definition, path):
    mesh = bpy.data.objects[definition.cloth["main"].object_name].data.copy()
    mesh.uv_layers.active = mesh.uv_layers[definition.cloth["main"].layer]
    canvas.export(
        [mesh], None, path, base_node=definition.base_node, width=64, height=64
    )
