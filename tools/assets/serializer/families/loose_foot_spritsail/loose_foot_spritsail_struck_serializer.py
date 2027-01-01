"""Pack the stowed spritsail and its fittings."""

from tools.assets.serializer.base_serializer import BaseSerializer
from tools.assets.serializer.families.loose_foot_spritsail.loose_foot_spritsail_serializer import (
    LooseFootSpritsailAssemblySerializer,
)
from tools.assets.serializer.families.loose_foot_spritsail.validators.spritsail_validator import (
    SpritsailStruckValidator,
)
from tools.assets.serializer.validators.static_validator import StaticValidator


class LooseFootSpritsailStruckSerializer(LooseFootSpritsailAssemblySerializer):
    kind = "loose_foot_spritsail_struck"
    validator_types = BaseSerializer.validator_types + (
        StaticValidator,
        SpritsailStruckValidator,
    )

    def encode(self, w):
        data = self.asset.data
        self.fittings(w, data)
        w.fields(data, floats=("SpritLength",))
        w.part("Mesh", self.asset.meshes["Mesh"])
