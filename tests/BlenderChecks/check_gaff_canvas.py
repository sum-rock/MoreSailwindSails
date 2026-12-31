"""Prove a new shader node affects the deployed canvas without changing the roll."""

from pathlib import Path
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from tools.assets.gaff import canvas
from tools.assets.catalog import resolve

definition = resolve("gaff", "A")
tree = bpy.data.materials["Cloth"].node_tree
color = next(n for n in tree.nodes if n.label == "Canvas").inputs["Base Color"]
tint = tree.nodes.new("ShaderNodeVectorMath")
tint.operation = "MULTIPLY"
tint.inputs[1].default_value = (0.5, 1, 1)
tree.links.new(color.links[0].from_socket, tint.inputs[0])
tree.links.new(tint.outputs[0], color)
canvas.export(
    definition,
    canvas.deployed(["MainSail", "TopSail"]),
    Path(sys.argv[sys.argv.index("--") + 1]),
)
