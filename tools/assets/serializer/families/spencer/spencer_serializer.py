"""Pack Spencer hardware and corresponding reef poses in one MSS2 resource."""

from tools.assets.serializer.base_serializer import BaseSerializer
from tools.assets.serializer.families.spencer.validators.spencer_validator import (
    SpencerValidator,
)
from tools.assets.serializer.validators.animation_validator import AnimationValidator


class SpencerSerializer(BaseSerializer):
    kind = "spencer"
    validator_types = BaseSerializer.validator_types + (
        AnimationValidator,
        SpencerValidator,
    )

    def encode(self, w):
        data = self.asset.data
        w.palette(data)
        w.array("CanvasUV", "2f", data["CanvasUV"])
        for name, part in self.asset.meshes.items():
            w.part(name, part)
        w.fields(
            data,
            floats=(
                "radius",
                "pivot",
                "supportHeight",
                "deckDrop",
                "lineFoot",
                "sheaveRadius",
                "spliceLength",
            ),
            vectors=("reef", "block", "peakEye"),
        )
        w.array("SupportWidths", "f", data["widths"])
        for name in ("wind", "supports"):
            w.array(name, "3f", data[name])
        for prefix, pose in w.records("ReefPoses", data["poses"]):
            for key in ("vertices", "hanks"):
                w.array(prefix + key.capitalize(), "3f", pose[key])
