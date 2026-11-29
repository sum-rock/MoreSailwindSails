"""Render the extracted Flying Sail mesh as C# outside Blender."""

from pathlib import Path
from tools.assets.flying_sail.authoring import CHANNELS
from tools.assets.rendering import render


def bake(*, data, cut="A"):
    def number(value):
        return ("0" if value == 0 else format(value, ".9g")) + "f"

    def vector(point, kind):
        return f"new {kind}({', '.join(number(n) for n in point)})"

    return render(
        template=Path(__file__).with_name("flying_sail.cs.jinja"),
        center=vector(data["Center"], "Vector3"),
        rotation=vector(data["WindRotation"], "Quaternion"),
        channels=CHANNELS,
        poses={
            frame: [vector(p, "Vector3") for p in points]
            for frame, points in data["Poses"]
        },
        arrays=(
            (
                "Corners",
                "Vector3",
                [vector(data["Vertices"][i], "Vector3") for i in (0, 24, 800, 824)],
            ),
            ("UV", "Vector2", [vector(p, "Vector2") for p in data["UV"]]),
            ("Triangles", "int", data["Triangles"]),
        ),
    )
