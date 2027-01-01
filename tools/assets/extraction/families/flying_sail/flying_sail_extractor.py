"""Keep the flying sail's mount and animation relative to the undeformed head."""

from tools.assets.extraction.sail_grid import GridExtractor


class FlyingSailExtractor(GridExtractor):
    def height(self):
        return self.objects["main"].data.vertices[0].co.z
