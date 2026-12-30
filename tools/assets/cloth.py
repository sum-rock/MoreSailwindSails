"""Read loose-footed cloth layouts and Blender material finishes."""

import bpy


def canvas(obj):
    # Horizontal UV repeats once per cloth width. The second coordinate
    # measures distance to the nearest reinforced corner in the panel layout.
    uv = obj.data.uv_layers["Canvas layout"]
    result = [None] * len(obj.data.vertices)
    for loop in obj.data.loops:
        point = tuple(uv.data[loop.index].uv)
        i = loop.vertex_index
        if result[i] is not None and result[i] != point:
            raise ValueError(f"{obj.name}: split canvas coordinates at {i}")
        result[i] = point
    return result


def panel(sail):
    # Preserve the procedural panel material as a dye multiplier. White
    # represents the base canvas, independently of the selected sail color.
    nodes = {n.label: n for n in sail.active_material.node_tree.nodes}
    mix = nodes["Flax canvas"].inputs
    tint = nodes["Shading"].inputs[1].default_value
    return dict(
        seam=nodes["Felled seam"].inputs[1].default_value,
        doubler=nodes["Corner doubler"].inputs[1].default_value,
        cringle=nodes["Cringle reinforcement"].inputs[1].default_value,
        darkening=[
            tint * (1 - b / a)
            for a, b in zip(
                mix[1].default_value[:3], mix[2].default_value[:3], strict=True
            )
        ],
    )


def palette(names):
    for name in names:
        inputs = bpy.data.materials[name].node_tree.nodes["Principled BSDF"].inputs
        yield dict(
            name="Black" if name == "Black cord" else name,
            color=inputs["Base Color"].default_value[:3],
            metallic=inputs["Metallic"].default_value,
            smoothness=1 - inputs["Roughness"].default_value,
        )
