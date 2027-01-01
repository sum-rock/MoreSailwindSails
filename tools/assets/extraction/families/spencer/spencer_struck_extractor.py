"""Keep the gathered target grid independent of the roll's folds and hem."""

from tools.assets.extraction.base_extractor import BaseExtractor
from tools.assets.extraction.mesh import local_point

from tools.assets.extraction.families.spencer.struck_canvas import roll_uv


class SpencerStruckExtractor(BaseExtractor):
    def collect_cloth(self):
        panel = self.definition.cloth["main"]
        origin = self.origin(panel.origin)
        sail = self.part([panel.rest], origin, cloth=True)
        sail["UV"] = roll_uv(
            self.objects["main"].data, panel.layout, self.definition.canvas
        )
        target = self.panel_vertices(
            "target",
            self.objects["target"],
            self.origin(self.definition.cloth["target"].origin),
        )
        return dict(
            sail=sail,
            target=target,
            hanks=[local_point(origin, o) for o in self.series["hanks"]],
        )
