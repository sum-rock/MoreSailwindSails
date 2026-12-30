"""Render the shared gaff meshes independently of the deployed cuts."""

from pathlib import Path
from tools.assets.gaff.bake import components, number, vector
from tools.assets.rendering import render


def bake(*, data, cut):
    return render(
        template=Path(__file__).parents[1] / "gaff" / "topsail_gaff.cs.jinja",
        struck=True,
        canvas=data["Canvas"],
        palette=data["Palette"],
        routes=data["Routes"],
        number=number,
        mark="Struck",
        parts={
            name: data[name]
            for name in (
                "Roll",
                "Shaft",
                "Jaws",
                "Heel",
                "Tip",
                "ThroatBlock",
                "PeakBlock",
                "TopsailBlock",
                "PinRails",
                "Hoop",
                "StowedHoops",
                "Fittings",
            )
        },
        gaff_length=number(data["GaffLength"]),
        halyard_route=vector(data["HalyardRoute"]),
        vector=vector,
        components=components,
    )
