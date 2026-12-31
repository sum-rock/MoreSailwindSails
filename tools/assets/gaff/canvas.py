"""Bake the authored cloth colors into a linear dye multiplier without touching solver UVs."""

import bpy
import numpy as np

from tools.assets.catalog import resolve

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


def deployed(cloth):
    # Reserve a strip below the main for the shared roll.
    uv = []
    for name, rect in zip(
        cloth, [(0, STRIP, SIZE, 544), (0, 544, 512, SIZE), (512, 544, SIZE, SIZE)]
    ):
        obj = bpy.data.objects[name]
        yz = np.array([(obj.matrix_world @ v.co).yz[:] for v in obj.data.vertices])
        lo, hi = np.array(rect[:2]) + 4, np.array(rect[2:]) - 4
        xy = lo + (yz - yz.min(axis=0)) / np.ptp(yz, axis=0) * (hi - lo)
        uv.extend((xy / SIZE).tolist())
    return uv


def roll(part):
    z = np.array(part["Vertices"])[:, 2]
    indices = np.unique(part["SubmeshTriangles"][0])
    t = (z[indices] - z[indices].min()) / np.ptp(z[indices])
    for i, x in zip(indices, t, strict=True):
        part["UV"][i] = ((0.5 + x * (SIZE - 1)) / SIZE, STRIP * 0.5 / SIZE)


def roll_strip():
    # The roll samples one row along its length. Unwrap the authored axial
    # profile onto a flat strip so the overlapping folds don't fight for pixels.
    struck = resolve("gaff_struck")
    name = struck.cloth["main"].object_name
    with bpy.data.libraries.load(str(struck.source)) as (_, library):
        library.objects = [name]
    obj = library.objects[0]
    y, indices = np.unique([v.co.y for v in obj.data.vertices], return_index=True)
    layout = coordinates(obj.data, "Canvas layout")[indices]
    x = (y - y.min()) / np.ptp(y)
    mesh = bpy.data.meshes.new("Roll strip")
    mesh.from_pydata(
        [(u, v, 0) for u in x for v in (0, 1)],
        [],
        [(i, i + 2, i + 3, i + 1) for i in range(0, 2 * len(x) - 2, 2)],
    )
    layer = mesh.uv_layers.new(name="Canvas layout")
    for loop in mesh.loops:
        layer.data[loop.index].uv = layout[loop.vertex_index // 2]
    mesh.materials.append(obj.active_material)
    return mesh, [(u, v) for u in x for v in (0, STRIP / SIZE)]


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


def export(definition, uv, path):
    # Extraction is complete. Only the disposable background process sees this scene.
    scene = bpy.data.scenes.new("Canvas")
    bpy.context.window.scene = scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 1
    image = bpy.data.images.new("Canvas", SIZE, SIZE, alpha=False)
    image.colorspace_settings.name = "Non-Color"
    image.generated_color = (1, 1, 1, 1)
    for stage in reversed(definition.animation["reef"].stages):
        obj = bpy.data.objects[definition.cloth[stage.name].object_name]
        target(obj.data.copy(), uv, image)
        uv = uv[len(obj.data.vertices) :]
    target(*roll_strip(), image)
    bpy.ops.object.bake(type="EMIT", margin=3, margin_type="EXTEND", use_clear=False)
    image.file_format = "PNG"
    image.save(filepath=str(path))
