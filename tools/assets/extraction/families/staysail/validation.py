"""Validate the staysail runtime contract without loading Blender."""

from tools.assets.extraction.validation import DefinitionValidator


class Validator(DefinitionValidator):
    def validated(self):
        item = self.definition

        if item.kind.endswith("_struck"):
            if set(item.canvas.regions) != {"roll", "ties"}:
                raise ValueError("Expected canvas regions for roll and ties")
            self.layers()
            item.require("hardware", "ties")
            item.require("materials", "ties")
        else:
            self.grid(sheet_count=3)
