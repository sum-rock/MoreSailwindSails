"""Collect the bundled canvas and both rope ends in the struck sprit's frame."""

import bpy
from tools.assets.loose_foot_spritsail import rigging

from tools.assets.loose_foot_spritsail.collect import (
    attachment,
    extract_part,
    object_named,
    require,
)


def collect(*, definition):
    bpy.context.scene.frame_set(0)
    spar = object_named(definition.rigging.spar, "MESH", struck=True)
    length = -min(v.co.y for v in spar.data.vertices)
    require(length > 0, "Expected the struck sprit to extend along negative Y")
    cloth = definition.cloth["main"].object_name
    return {
        "Fittings": rigging.struck(spar=spar),
        "Mesh": extract_part(
            "Struck",
            (spar.name, cloth, *definition.rigging.fittings.values()),
            struck_cloth=cloth,
        ),
        "SpritLength": length,
        "ReefLineAttachment": attachment("ReefLineAttachment.struck", spar.name),
        "SheetLineAttachment": attachment("SheetLineAttachment.struck", spar.name),
    }
