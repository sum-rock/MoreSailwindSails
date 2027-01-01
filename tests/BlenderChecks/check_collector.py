"""Rename resources in memory and verify the actual family collector's JSON handoff."""

from dataclasses import replace

from pathlib import Path
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
from tools.assets.extraction.catalog import Catalog
from tools.assets.extraction.extractor_factory import ExtractorFactory
from tools.assets.extraction.base_extractor import BaseExtractor
from tools.assets.extraction.extract import write

kind, output = sys.argv[sys.argv.index("--") + 1 :]
definition = Catalog.resolve(kind)
panel = definition.cloth["main"]
obj = bpy.data.objects[panel.rest]
layer = panel.layout or panel.layer


def reject(role, source):
    try:
        BaseExtractor(definition=definition)
    except ValueError as error:
        for token in (definition.asset, role, source):
            assert token in str(error), str(error)
    else:
        raise AssertionError(f"Accepted incompatible {role}: {source}")


obj.data.uv_layers[layer].name = "New layout"
reject("cloth.main", layer)
obj.name = "New roll"
reject("cloth.main", panel.object_name)
obj.active_material.name = "New canvas"

panel = replace(
    panel,
    object_name=obj.name,
    rest=obj.name,
    **{"layout" if panel.layout else "layer": "New layout"},
)
definition = replace(
    definition,
    cloth={**definition.cloth, "main": panel},
    materials={**definition.materials, panel.material: "New canvas"},
)
collector = BaseExtractor(definition=definition)
tie = bpy.data.objects[collector.groups["ties"][0]]
original = tie.scale.x
tie.scale.x = 0
bpy.context.view_layer.update()
reject("hardware.ties", tie.name)
tie.scale.x = original
bpy.context.view_layer.update()
write(asset=ExtractorFactory.create(definition).extract(), output=Path(output))
