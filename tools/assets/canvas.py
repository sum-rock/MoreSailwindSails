"""Bake authored cloth base colors to linear PNG dye multipliers in a disposable scene."""

import bpy
import numpy as np

SIZE = 1024
STRIP = 32


def coordinates(mesh, name):
    layer = mesh.uv_layers[name]
    result = np.full((len(mesh.vertices), 2), np.nan)
    for loop in mesh.loops:
        value = layer.data[loop.index].uv
        old = result[loop.vertex_index]
        if np.isfinite(old[0]) and tuple(old) != tuple(value):
            raise ValueError(f"Split {name} on {mesh.name}")
        old[:] = value
    if not np.isfinite(result).all():
        raise ValueError(f"Missing {name} on {mesh.name}")
    return result


def project(points, rect):
    # Leave a four-pixel gutter for the bake margin around each panel.
    lo, hi = np.array(rect[:2]) + 4, np.array(rect[2:]) - 4
    xy = lo + (points - points.min(axis=0)) / np.ptp(points, axis=0) * (hi - lo)
    return (xy / SIZE).tolist()


def target(mesh, uv, image):
    layer = mesh.uv_layers.new(name="Atlas", do_init=False)
    mesh.uv_layers.active = layer
    for loop in mesh.loops:
        layer.data[loop.index].uv = uv[loop.vertex_index]

    # Follow the actual Base Color link, including any artist-added nodes.
    material = mesh.materials[0].copy()
    mesh.materials[0] = material
    tree = material.node_tree
    nodes = {node.label: node for node in tree.nodes}
    base = nodes["Flax canvas"].inputs[1].default_value[:3]
    color = nodes["Canvas"].inputs["Base Color"].links[0].from_socket
    divide = tree.nodes.new("ShaderNodeVectorMath")
    divide.operation = "DIVIDE"
    divide.inputs[1].default_value = base
    tree.links.new(color, divide.inputs[0])
    emission = tree.nodes.new("ShaderNodeEmission")
    tree.links.new(divide.outputs[0], emission.inputs[0])
    tree.links.new(
        emission.outputs[0], tree.get_output_node("CYCLES").inputs["Surface"]
    )
    texture = tree.nodes.new("ShaderNodeTexImage")
    texture.image = image
    tree.nodes.active = texture

    obj = bpy.data.objects.new("Bake panel", mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def export(objects, uv, path, *, roll=None):
    # Extraction is complete. Only the disposable background process sees this scene.
    scene = bpy.data.scenes.new("Canvas")
    bpy.context.window.scene = scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 1
    image = bpy.data.images.new("Canvas", SIZE, SIZE, alpha=False)
    image.colorspace_settings.name = "Non-Color"
    image.generated_color = (1, 1, 1, 1)
    for obj in objects:
        target(obj.data.copy(), uv, image)
        uv = uv[len(obj.data.vertices) :]
    if roll is not None:
        target(*roll, image)
    bpy.ops.object.bake(type="EMIT", margin=3, margin_type="EXTEND", use_clear=False)
    image.file_format = "PNG"
    image.save(filepath=str(path))
