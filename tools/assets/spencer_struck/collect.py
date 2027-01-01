"""Keep the gathered target grid independent of the roll's folds and hem."""

from tools.assets.collector import BaseCollector
from tools.assets.mesh import local_point
from tools.assets.spencer.collect import CORNERS
from tools.assets.spencer_struck.canvas import roll_uv


class StruckSpencerCollector(BaseCollector):
    def collect_cloth(self):
        panel = self.definition.cloth["main"]
        origin = self.origin(panel.origin)
        sail = self.part([panel.rest], origin, cloth=True)
        sail["UV"] = roll_uv(self.objects["main"].data, panel.layout)
        target = self.panel_vertices(
            "target",
            self.objects["target"],
            self.origin(self.definition.cloth["target"].origin),
            count=272,
            indices=CORNERS,
        )
        return dict(
            sail=sail,
            target=target,
            hanks=[local_point(origin, o) for o in self.series["hanks"]],
        )


def collect(*, definition):
    return StruckSpencerCollector(definition=definition).collect()
