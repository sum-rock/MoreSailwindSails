"""Validate the staysail runtime contract without loading Blender."""

from tools.assets.validation import grid, layers


def validate(item):
    if item.kind.endswith("_struck"):
        if set(item.canvas.regions) != {"roll", "ties"}:
            raise ValueError("Expected canvas regions for roll and ties")
        layers(item)
        item.require("hardware", "ties")
        item.require("materials", "ties")
    else:
        grid(item, sheet_count=3)
