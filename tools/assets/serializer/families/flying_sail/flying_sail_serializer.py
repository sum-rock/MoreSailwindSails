"""Pack the Flying Sail grid with the first sheet pose as the rest surface."""

from tools.assets.serializer.base_serializer import BaseSerializer
from tools.assets.serializer.grid_serializer import GridSerializer
from tools.assets.serializer.validators.animation_validator import AnimationValidator
from tools.assets.serializer.validators.grid_validator import FlyingGridValidator


class FlyingSailSerializer(GridSerializer):
    kind = "flying_sail"
    validator_types = BaseSerializer.validator_types + (
        AnimationValidator,
        FlyingGridValidator,
    )

    def encode(self, w):
        data = self.asset.data
        w.grid(data, self.grid_channels())
        w.array(
            "Corners",
            "3f",
            [data["Vertices"][i] for i in self.asset.corners],
        )
