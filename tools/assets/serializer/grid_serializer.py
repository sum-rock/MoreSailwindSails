"""Map shared grid channels to their stable runtime section names."""

from tools.assets.serializer.base_serializer import BaseSerializer


class GridSerializer(BaseSerializer):
    def grid_channels(self):
        return tuple(
            (name, self.asset.channels[key].frames)
            for name, key in (
                ("Sheet", "sheet"),
                ("ReefIn", "reefIn"),
                ("ReefOut", "reefOut"),
            )
        )
