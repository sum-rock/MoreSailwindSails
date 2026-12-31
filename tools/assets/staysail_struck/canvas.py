"""Bake the overlapping roll and its ties once each in their authored UV space."""

import bpy

from tools.assets import canvas

HEIGHT = 128
CLOTH = (4, 988)
TIES = (996, 1020)


def atlas(uv, span):
    left, right = span
    return [
        ((left + u * (right - left)) / canvas.SIZE, (4 + v * (HEIGHT - 8)) / HEIGHT)
        for u, v in uv
    ]


def export(definition, path):
    roll = bpy.data.objects[definition.cloth["main"].object_name]
    meshes, uv = [], []
    for obj, span in [(roll, CLOTH), (roll.children[0], TIES)]:
        mesh = bpy.data.meshes.new("Struck canvas strip")
        corners = [(0, 0), (1, 0), (1, 1), (0, 1)]
        mesh.from_pydata([(u, v, 0) for u, v in corners], [], [(0, 1, 2, 3)])
        layer = mesh.uv_layers.new(name="ClothUV")
        for loop in mesh.loops:
            layer.data[loop.index].uv = corners[loop.vertex_index]
        mesh.materials.append(obj.active_material)
        meshes.append(mesh)
        uv.extend(atlas(corners, span))
    canvas.export(
        meshes,
        uv,
        path,
        height=HEIGHT,
        base_color=roll.active_material.node_tree.nodes["Flax canvas"]
        .inputs[1]
        .default_value[:3],
    )
