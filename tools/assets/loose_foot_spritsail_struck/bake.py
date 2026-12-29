"""Render the shared spritsail bundle independently of the deployed cuts."""

from pathlib import Path

from tools.assets.loose_foot_spritsail.bake import number, vector
from tools.assets.rendering import render


def bake(*, data, cut):
    return render(
        template=Path(__file__).parents[1] / "loose_foot_spritsail" / "struck.cs.jinja",
        part=data["Mesh"],
        length=number(data["SpritLength"]),
        reef=vector(data["ReefLineAttachment"]),
        sheet=vector(data["SheetLineAttachment"]),
        visuals=data,
        components=lambda v: ", ".join(number(n) for n in v),
        vector=vector,
    )
