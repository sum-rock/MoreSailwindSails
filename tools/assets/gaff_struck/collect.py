"""Fit the gathered roll, jaw and mast blocks in the struck assembly's frames."""

import bpy
from mathutils import Matrix
from tools.assets.collector import BaseCollector
from tools.assets.gaff import rigging
from tools.assets.gaff.collect import scale_parts
from tools.assets.gaff_struck import canvas
from tools.assets.mesh import unity


class StruckGaffCollector(BaseCollector):
    def collect_cloth(self):
        # The roll and its ties are baked as a single rigid group.
        return {}

    def collect(self):
        objects = self.objects
        root = objects["assembly"]
        scale = root.scale.x
        root.scale = (1, 1, 1)
        bpy.context.view_layer.update()
        self.scene.frame_set(self.definition.rest_frame)
        mast = self.origin("mast")
        for role in ("Throat", "Peak", "Topsail"):
            # Fit all three bands to the same bore despite the tapered masthead.
            band = objects[role + "Band"]
            factor = objects["ThroatBand"].dimensions.x / band.dimensions.x
            band.scale.x *= factor
            band.scale.y *= factor
        bpy.context.view_layer.update()
        data = super().collect()
        for role in ("Throat", "Peak", "Topsail"):
            data[role + "Block"]["RestTransform"] = unity(
                mast.inverted() @ self.origin(role)
            )
        for role in ("Roll", "Heel", "Tip"):
            data[role]["RestTransform"] = Matrix.Identity(4)
        canvas.roll(data["Roll"], self.definition.canvas.width)
        for role in ("Shaft", "Jaws"):
            frame = self.origin(self.definition.hardware[role].origin)
            data[role]["RestTransform"] = unity(self.origin("roll").inverted() @ frame)
        data.update(
            Routes=list(rigging.routes(self, scale)),
            GaffLength=self.measure("GaffLength"),
        )
        scale_parts(data, scale)
        data["HalyardRoute"] *= scale
        return data


def collect(*, definition):
    return StruckGaffCollector(definition=definition).collect()
