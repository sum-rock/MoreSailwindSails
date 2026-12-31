"""Verify the moving fittings against the evaluated support curves throughout the shot."""

import bpy
from mathutils import Vector

scene = bpy.context.scene
objects = bpy.data.objects
layer = bpy.context.view_layer
assert layer.name == "Animation"
# Only the rig is needed. Do not simulate or write the cloth cache.
objects["Sail.anim"].modifiers["Cloth"].show_viewport = False
controls = objects["Spencer Controls"]
stations = {}
for frame in range(scene.frame_start, scene.frame_end + 1):
    scene.frame_set(frame)
    graph = bpy.context.evaluated_depsgraph_get()
    for i in range(2):
        j = f"{i:02}"
        pin = objects[f"SpanPin{j}.anim"].matrix_world.translation
        eye = objects[f"Span splice {j}.anim"].matrix_world
        tail = objects[f"PeakSupportControl{j}.anim"].matrix_world.translation
        assert (pin - eye.translation).length < 0.0001, frame
        axis = controls.matrix_world.inverted() @ pin
        assert (axis - stations.setdefault(j, axis)).length < 0.0001, frame
        assert abs((tail - pin).length - 0.257) < 0.0001, frame
        rope = objects[f"PeakSupport{j}.anim"].evaluated_get(graph)
        mesh = rope.to_mesh()
        try:
            ends = [rope.matrix_world @ v.co for v in mesh.vertices]
            for point in [
                tail,
                objects["Peak pendant eye.anim"].matrix_world.translation,
            ]:
                ring = [v for v in ends if (v - point).length < 0.03]
                assert (
                    ring and (sum(ring, Vector()) / len(ring) - point).length < 0.0001
                ), frame
        finally:
            rope.to_mesh_clear()
    for part, control in [
        ("Clew thimble", "SheetLineAttachment"),
        ("Clew rope cringle", "SheetLineAttachment"),
        ("Tack cringle", "TackControl"),
    ]:
        assert (
            objects[part + ".anim"].matrix_world.translation
            - objects[control + ".anim"].matrix_world.translation
        ).length < 0.0001, frame
    if frame == 1:
        start = pin.copy()
        low = objects["Clew thimble.anim"].matrix_world.translation.copy()
    if frame == 156:
        assert (pin - start).length > 5
        out = pin.copy()
    if frame in (288, 684):
        assert (pin - (out if frame == 288 else start)).length < 0.0001
        assert objects["Clew thimble.anim"].matrix_world.translation.z > low.z + 8
print("PASS: Spencer fittings and support endpoints throughout sheeting and reefing.")
