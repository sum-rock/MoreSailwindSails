"""Pack the shared struck gaff assembly."""

from tools.assets.serializer.base_serializer import BaseSerializer
from tools.assets.serializer.families.topsail_gaff.topsail_gaff_serializer import (
    TopsailGaffAssemblySerializer,
)
from tools.assets.serializer.validators.static_validator import StaticValidator


class TopsailGaffStruckSerializer(TopsailGaffAssemblySerializer):
    kind = "gaff_struck"
    validator_types = BaseSerializer.validator_types + (StaticValidator,)

    def encode(self, w):
        data = self.asset.data
        self.assembly(w, data)
        for name in (
            "Roll",
            "Shaft",
            "Jaws",
            "Heel",
            "Tip",
            "ThroatBlock",
            "PeakBlock",
            "TopsailBlock",
            "PinRails",
            "Hoop",
            "StowedHoops",
            "Fittings",
        ):
            w.part(name, self.asset.meshes[name])
