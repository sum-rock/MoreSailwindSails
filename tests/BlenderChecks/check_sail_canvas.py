"""Prove a new shader node affects the deployed or struck canvas."""

from importlib import import_module
from pathlib import Path
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from tools.assets.catalog import resolve

kind, output = sys.argv[sys.argv.index("--") + 1 :]
definition = resolve(kind, "A")
tree = bpy.data.objects[definition.cloth["main"].object_name].active_material.node_tree
color = next(n for n in tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"]
tint = tree.nodes.new("ShaderNodeVectorMath")
tint.operation = "MULTIPLY"
tint.inputs[1].default_value = (0.5, 1, 1)
if color.is_linked:
    tree.links.new(color.links[0].from_socket, tint.inputs[0])
else:
    tint.inputs[0].default_value = color.default_value[:3]
tree.links.new(tint.outputs[0], color)
if kind in ("staysail", "flying_sail"):
    from tools.assets.sail_grid import export_canvas
    from tools.assets.canvas import coordinates

    mesh = bpy.data.objects[definition.cloth["main"].object_name].data
    export_canvas(
        definition=definition, uv=coordinates(mesh, "ClothUV"), path=Path(output)
    )
else:
    canvas = import_module(f"tools.assets.{kind}.canvas")
    if kind.endswith("_struck"):
        canvas.export(definition, Path(output))
    else:
        uv = (
            canvas.deployed(["MainSail", "TopSail"])
            if kind == "gaff"
            else canvas.deployed(definition)
        )
        canvas.export(definition, uv, Path(output))
