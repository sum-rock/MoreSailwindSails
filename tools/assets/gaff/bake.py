"""Render the gaff with the common mast-mounted mesh format."""

from pathlib import Path
from tools.assets.rendering import render

ATTACHMENTS = (
    "HalyardRoute",
    "HalyardTie",
    "SheetLineAttachment",
    "StruckHalyardRoute",
)
CORNERS = ("Tack", "Throat", "Peak", "Clew")


def number(value):
    return ("0" if value == 0 else format(value, ".9g")) + "f"


def components(values):
    return ", ".join(number(n) for n in values)


def vector(values, kind="Vector3"):
    return f"new {kind}({components(values)})"


def bake(*, data, cut):
    poses = [
        dict(
            points=points,
            spar=", ".join(vector(column, "Vector4") for column in transform),
        )
        for points, transform in data["ReefPoses"]
    ]
    # Hold the topsail-struck pose for five percentage points before lowering the gaff.
    poses.insert(4, poses[3])
    return render(
        template=Path(__file__).with_name("gaff.cs.jinja"),
        reef_fractions=(0, 1 / 15, 2 / 15, 0.2, 0.25, 0.4, 0.55, 0.7, 0.85, 1),
        parts={
            name: data[name]
            for name in (
                "Sail",
                "Boom",
                "GaffSpar",
                "Struck",
                "StruckGaffSpar",
                "BoomJaws",
                "GaffJaws",
                "StruckGaffJaws",
            )
        },
        poses=poses,
        radius=number(data["ReferenceMastRadius"]),
        gaff_jaw_reach=number(data["GaffJawReach"]),
        attachments={name: vector(data[name]) for name in ATTACHMENTS},
        corners={name: data[name] for name in CORNERS},
        windcenters={name: data[name] for name in ("WindCenter", "WindCenterMain")},
        topsail=data,
        vector=vector,
        components=components,
        number=number,
    )
