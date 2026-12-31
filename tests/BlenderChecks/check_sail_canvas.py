"""Prove a new shader node affects the deployed canvas without changing the roll."""

from importlib import import_module
from pathlib import Path
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from tools.assets.catalog import resolve

kind, output = sys.argv[sys.argv.index("--") + 1 :]
definition = resolve(kind, "A")
canvas = import_module(f"tools.assets.{kind}.canvas")
tree = bpy.data.objects[definition.cloth["main"].object_name].active_material.node_tree
color = next(n for n in tree.nodes if n.label == "Canvas").inputs["Base Color"]
tint = tree.nodes.new("ShaderNodeVectorMath")
tint.operation = "MULTIPLY"
tint.inputs[1].default_value = (0.5, 1, 1)
tree.links.new(color.links[0].from_socket, tint.inputs[0])
tree.links.new(tint.outputs[0], color)
uv = (
    canvas.deployed(["MainSail", "TopSail"])
    if kind == "gaff"
    else canvas.deployed(definition)
)
canvas.export(definition, uv, Path(output))
