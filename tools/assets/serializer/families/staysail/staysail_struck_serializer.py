"""Pack the gathered cloth and ties as one textured mesh."""

from tools.assets.serializer.base_serializer import BaseSerializer
from tools.assets.serializer.validators.static_validator import StaticValidator


class StaysailStruckSerializer(BaseSerializer):
    kind = "staysail_struck"
    validator_types = BaseSerializer.validator_types + (StaticValidator,)

    def encode(self, w):
        data = self.asset.data
        for key, kind in [
            ("Vertices", "3f"),
            ("Normals", "3f"),
            ("UV", "2f"),
            ("Triangles", "i"),
        ]:
            w.array(key, kind, data[key])
