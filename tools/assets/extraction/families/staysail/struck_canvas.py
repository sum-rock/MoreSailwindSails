"""Bake the overlapping roll and its ties once each in their authored UV space."""

import bpy

from tools.assets.extraction import canvas


def atlas(uv, layout, role):
    x, y, right, top = layout.bounds(role)
    return [
        (
            (x + 4 + u * (right - x - 8)) / layout.width,
            (y + 4 + v * (top - y - 8)) / layout.height,
        )
        for u, v in uv
    ]


def export(definition, path):
    roll = bpy.data.objects[definition.cloth["main"].object_name]
    meshes, uv = [], []
    for material, role in [
        (roll.active_material, "roll"),
        (bpy.data.materials[definition.materials["ties"]], "ties"),
    ]:
        mesh = bpy.data.meshes.new("Struck canvas strip")
        corners = [(0, 0), (1, 0), (1, 1), (0, 1)]
        mesh.from_pydata([(u, v, 0) for u, v in corners], [], [(0, 1, 2, 3)])
        layer = mesh.uv_layers.new(name=definition.cloth["main"].layer)
        for loop in mesh.loops:
            layer.data[loop.index].uv = corners[loop.vertex_index]
        mesh.materials.append(material)
        meshes.append(mesh)
        uv.extend(atlas(corners, definition.canvas, role))
    canvas.export(
        meshes,
        uv,
        path,
        definition=definition,
        base_color=next(
            node
            for node in roll.active_material.node_tree.nodes
            if node.label == definition.base_node
        )
        .inputs[1]
        .default_value[:3],
    )
