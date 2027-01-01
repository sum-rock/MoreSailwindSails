"""Select a serializer using the runtime layout identifier."""

from tools.assets.asset_model import Asset
from tools.assets.serializer.base_serializer import BaseSerializer
from tools.assets.serializer.families.flying_sail.flying_sail_serializer import (
    FlyingSailSerializer,
)
from tools.assets.serializer.families.loose_foot_spritsail.loose_foot_spritsail_serializer import (
    LooseFootSpritsailSerializer,
)
from tools.assets.serializer.families.loose_foot_spritsail.loose_foot_spritsail_struck_serializer import (
    LooseFootSpritsailStruckSerializer,
)
from tools.assets.serializer.families.spencer.spencer_serializer import (
    SpencerSerializer,
)
from tools.assets.serializer.families.spencer.spencer_struck_serializer import (
    SpencerStruckSerializer,
)
from tools.assets.serializer.families.staysail.staysail_serializer import (
    StaysailSerializer,
)
from tools.assets.serializer.families.staysail.staysail_struck_serializer import (
    StaysailStruckSerializer,
)
from tools.assets.serializer.families.topsail_gaff.topsail_gaff_serializer import (
    TopsailGaffSerializer,
)
from tools.assets.serializer.families.topsail_gaff.topsail_gaff_struck_serializer import (
    TopsailGaffStruckSerializer,
)


class SerializerFactory:
    serializers = {
        cls.kind: cls
        for cls in (
            TopsailGaffSerializer,
            TopsailGaffStruckSerializer,
            SpencerSerializer,
            SpencerStruckSerializer,
            StaysailSerializer,
            StaysailStruckSerializer,
            LooseFootSpritsailSerializer,
            LooseFootSpritsailStruckSerializer,
            FlyingSailSerializer,
        )
    }

    @classmethod
    def create(cls, *, kind: str, asset: Asset) -> BaseSerializer:
        try:
            serializer = cls.serializers[kind]
        except KeyError:
            raise ValueError(f"Unknown serializer {kind}") from None
        return serializer(asset)
