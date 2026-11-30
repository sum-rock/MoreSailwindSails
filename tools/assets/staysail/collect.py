"""Collect validated staysail grids and sequential animation samples from Blender."""

import bpy
from tools.assets.staysail.authoring import SHEET_FRAMES, REEF_FRAMES, EASED_FRAMES

from tools.assets.sail_grid import (
    COLUMNS,
    require,
    collect_windcenter,
    collect_mesh,
    sample_grid,
)


def samples(*, cut="A"):
    return sample_grid(
        obj=bpy.data.objects[f"Fishermans Staysail Mk.{cut}"],
        frames=set(SHEET_FRAMES + REEF_FRAMES + EASED_FRAMES),
    )


def collect_cut(*, cut="A"):
    data = collect_mesh(
        object_name=f"Fishermans Staysail Mk.{cut}",
    )
    obj = bpy.data.objects[f"Fishermans Staysail Mk.{cut}"]
    data.update(collect_windcenter(span=obj.data.vertices[COLUMNS].co.x))
    poses = samples(cut=cut)
    for reef, sheet in ((200, 60), (500, 120)):
        require(
            max(
                abs(a - b)
                for i in (0, 24, 800, 824)
                for a, b in zip(poses[reef][i], poses[sheet][i])
            )
            < 1e-4,
            "deployed reef and sheet attachments disagree",
        )
        poses[reef] = poses[sheet]
    data["Poses"] = [(frame, points) for frame, points in poses.items()]
    return data
