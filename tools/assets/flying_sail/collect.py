"""Keep the flying sail's mount and animation relative to the undeformed head."""

from tools.assets.sail_grid import GridCollector


class FlyingSailCollector(GridCollector):
    def height(self):
        return self.objects["main"].data.vertices[0].co.z


def collect(*, definition):
    return FlyingSailCollector(definition=definition).collect()
