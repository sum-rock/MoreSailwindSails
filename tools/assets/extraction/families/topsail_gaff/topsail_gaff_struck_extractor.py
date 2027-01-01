"""Fit the gathered roll, jaw and mast blocks in the struck assembly's frames."""

import bpy

from tools.assets.extraction.base_extractor import BaseExtractor
from tools.assets.extraction.families.topsail_gaff import rigging
from tools.assets.extraction.families.topsail_gaff.topsail_gaff_extractor import (
    scale_parts,
)
from tools.assets.extraction.families.topsail_gaff import struck_canvas as canvas


class TopsailGaffStruckExtractor(BaseExtractor):
    def collect_cloth(self):
        # The roll and its ties are baked as a single rigid group.
        return {}

    def collect(self):
        objects = self.objects
        root = objects["assembly"]
        scale = root.scale.x
        root.scale = (1, 1, 1)
        bpy.context.view_layer.update()

        for role in ("Throat", "Peak", "Topsail"):
            # Fit all three bands to the same bore despite the tapered masthead.
            band = objects[role + "Band"]
            factor = objects["ThroatBand"].dimensions.x / band.dimensions.x
            band.scale.x *= factor
            band.scale.y *= factor
        bpy.context.view_layer.update()
        data = super().collect()
        canvas.roll(data["Roll"], self.definition.canvas.width)
        data.update(
            Routes=list(rigging.routes(self, scale)),
            GaffLength=self.measure("GaffLength"),
        )
        scale_parts(data, scale)
        data["HalyardRoute"] *= scale
        return data
