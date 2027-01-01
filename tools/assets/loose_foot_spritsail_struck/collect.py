"""Collect the bundled canvas and both rope ends in the struck sprit's frame."""

from tools.assets.loose_foot_spritsail import rigging
from tools.assets.loose_foot_spritsail.collect import (
    extract_part,
    object_named,
    require,
)
from tools.assets.collector import BaseCollector


class StruckSpritsailCollector(BaseCollector):
    animated = ()

    def collect_cloth(self):
        d = self.definition
        cloth = d.cloth["main"].rest
        spar = self.objects["spar"]
        length = self.measure("SpritLength")
        require(length > 0, "Expected the struck sprit to extend along negative Y")
        return dict(
            Fittings=rigging.struck(self, spar),
            Mesh=extract_part(
                "Struck",
                (spar.name, cloth, *d.rigging.fittings.values()),
                collector=self,
                struck_cloth=cloth,
            ),
            SpritLength=length,
        )

    def collect(self):
        self.scene.frame_set(self.definition.rest_frame)
        for role, point in self.definition.attachments.items():
            name = point.object_name
            with self.resource("attachments." + role, name):
                object_named(name, "EMPTY")
        return super().collect()


def collect(*, definition):
    return StruckSpritsailCollector(definition=definition).collect()
