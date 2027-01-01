"""Pack the struck Spencer and its final hank positions."""

from tools.assets.serializer.base_serializer import BaseSerializer
from tools.assets.serializer.families.spencer.validators.spencer_validator import (
    SpencerStruckValidator,
)
from tools.assets.serializer.validators.static_validator import StaticValidator


class SpencerStruckSerializer(BaseSerializer):
    kind = "spencer_struck"
    validator_types = BaseSerializer.validator_types + (
        StaticValidator,
        SpencerStruckValidator,
    )

    def encode(self, w):
        data = self.asset.data
        w.part("Sail", self.asset.meshes["sail"])
        w.part("Ties", self.asset.meshes["ties"])
        w.array("ReefTarget", "3f", data["target"])
        w.array("Hanks", "3f", data["hanks"])
