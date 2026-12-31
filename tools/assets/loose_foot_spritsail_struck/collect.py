"""Collect the bundled canvas and both rope ends in the struck sprit's frame."""

import bpy
from tools.assets.loose_foot_spritsail import rigging

from tools.assets.loose_foot_spritsail.collect import (
    STRUCK_PARTS,
    attachment,
    extract_part,
    object_named,
    require,
)


def collect(*, definition):
    bpy.context.scene.frame_set(0)
    spar = object_named("Sprit.struck", "MESH")
    length = -min(v.co.y for v in spar.data.vertices)
    require(length > 0, "Expected the struck sprit to extend along negative Y")
    return {
        "Fittings": rigging.struck(),
        "Mesh": extract_part("Struck", STRUCK_PARTS),
        "SpritLength": length,
        "ReefLineAttachment": attachment("ReefLineAttachment.struck", spar.name),
        "SheetLineAttachment": attachment("SheetLineAttachment.struck", spar.name),
    }
