"""Validate the flying_sail runtime contract without loading Blender."""

from tools.assets.extraction.validation import DefinitionValidator


class Validator(DefinitionValidator):
    def validated(self):

        self.grid(sheet_count=6, reef_count=6)
