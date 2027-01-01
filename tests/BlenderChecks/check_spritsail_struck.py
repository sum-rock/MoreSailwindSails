"""Validate the standalone struck spritsail with Blender's evaluated geometry."""

from pathlib import Path
import sys

import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
sys.path.insert(0, str(Path(__file__).resolve().parent))
from json_bake_checks import bake
from tools.assets.extraction.families.loose_foot_spritsail.loose_foot_spritsail_extractor import (
    CONVERSION as conversion,
)
from tools.assets.extraction.catalog import Catalog
from tools.assets.extraction.families.loose_foot_spritsail.loose_foot_spritsail_struck_extractor import (
    LooseFootSpritsailStruckExtractor,
)

definition = Catalog.resolve("loose_foot_spritsail_struck")
STRUCK_PARTS = ("Sprit.struck", "Sail.struck", "Tie.01", "Tie.02", "Tie.03", "Tie.04")
assert "Deployed" not in bpy.data.collections
assert bake(asset="loose_foot_spritsail_struck") == definition.output.read_bytes()
data = LooseFootSpritsailStruckExtractor(definition=definition).collect()

# Preserve evaluated corner normals rather than flattening the authored smooth shading.
struck = data["Mesh"]
exported = {
    (tuple(round(v, 5) for v in p), tuple(round(v, 5) for v in n))
    for p, n in zip(struck["Vertices"], struck["Normals"])
}
root = bpy.data.objects["Sprit.struck"]
depsgraph = bpy.context.evaluated_depsgraph_get()
for name in STRUCK_PARTS:
    obj = bpy.data.objects[name]
    relative = (
        conversion
        if obj == root
        else conversion @ root.matrix_world.inverted() @ obj.matrix_world
    )
    normal_matrix = relative.to_3x3().inverted().transposed()
    evaluated = obj.evaluated_get(depsgraph)
    mesh = evaluated.to_mesh()
    try:
        for loop in mesh.loops:
            point = relative @ mesh.vertices[loop.vertex_index].co
            normal = (
                normal_matrix @ mesh.corner_normals[loop.index].vector
            ).normalized()
            assert (
                tuple(round(v, 5) for v in point),
                tuple(round(v, 5) for v in normal),
            ) in exported
    finally:
        evaluated.to_mesh_clear()

assert data["Mesh"]["Materials"] == ["Cloth", "Metal", "DarkWood", "Black"]
assert data["SpritLength"] == -min(v.co.y for v in root.data.vertices)
for field in ("ReefLineAttachment", "SheetLineAttachment"):
    actual = struck["RestTransform"] @ Vector(data[field])
    expected = conversion @ bpy.data.objects[field + ".struck"].matrix_world.translation
    assert (actual - expected).length < 3e-6

for name in (*STRUCK_PARTS, "ReefLineAttachment.struck", "SheetLineAttachment.struck"):
    obj = bpy.data.objects[name]
    obj.name = "Missing"
    try:
        LooseFootSpritsailStruckExtractor(definition=definition).collect()
    except ValueError as error:
        assert name in str(error)
    else:
        raise AssertionError(f"Accepted missing {name}")
    finally:
        obj.name = name

print("PASS: standalone spritsail bundle, materials, normals and rope attachments.")
