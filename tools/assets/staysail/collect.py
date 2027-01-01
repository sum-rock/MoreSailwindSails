"""Align the staysail's deployed reef endpoints with the sheet poses."""

from tools.assets.sail_grid import GridCollector, require


class StaysailCollector(GridCollector):
    def collect(self):
        data = super().collect()
        channels = self.definition.animation
        poses = dict(data["Poses"])
        for reef, sheet in (
            (channels["reefIn"].frames[0], channels["sheet"].frames[0]),
            (channels["reefOut"].frames[0], channels["sheet"].frames[-1]),
        ):
            require(
                max(
                    abs(a - b)
                    for i in self.definition.cloth["main"].grid_corners
                    for a, b in zip(poses[reef][i], poses[sheet][i])
                )
                < 1e-4,
                "deployed reef and sheet attachments disagree",
            )
            poses[reef] = poses[sheet]
        data["Poses"] = [(frame, points) for frame, points in poses.items()]
        return data


def collect(*, definition):
    return StaysailCollector(definition=definition).collect()
