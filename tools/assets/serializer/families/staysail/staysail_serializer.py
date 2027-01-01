"""Pack the staysail grid, foot measurements and animation channels."""

from tools.assets.serializer.base_serializer import BaseSerializer
from tools.assets.serializer.grid_serializer import GridSerializer
from tools.assets.serializer.validators.animation_validator import AnimationValidator
from tools.assets.serializer.validators.grid_validator import GridValidator


class StaysailSerializer(GridSerializer):
    kind = "staysail"
    validator_types = BaseSerializer.validator_types + (
        AnimationValidator,
        GridValidator,
    )

    def encode(self, w):
        data = self.asset.data
        corners = self.asset.corners
        reef = self.asset.channels["reefIn"]
        w.grid(
            data,
            self.grid_channels(),
            epsilon=1e-10,
        )
        w.array("Vertices", "3f", data["Vertices"])
        w.array("FootFore", "f", [data["Vertices"][corners[2]][0]])
        w.array("FootAft", "f", [data["Vertices"][corners[3]][0]])
        w.array("CornerIndices", "i", corners)
        w.array(
            "ReefFractions",
            "f",
            reef.fractions,
        )
