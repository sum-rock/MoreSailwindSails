"""Collect validated staysail grids and sequential animation samples from Blender."""

import bpy

from tools.assets.sail_grid import (
    COLUMNS,
    require,
    collect_windcenter,
    collect_mesh,
    sample_grid,
)


def samples(*, grid):
    return sample_grid(
        obj=bpy.data.objects[grid.object_name],
        frames=grid.frames,
    )


def collect(*, definition):
    grid = definition.settings
    data = collect_mesh(
        object_name=grid.object_name,
    )
    obj = bpy.data.objects[grid.object_name]
    data.update(collect_windcenter(span=obj.data.vertices[COLUMNS].co.x))
    poses = samples(grid=grid)
    for reef, sheet in (
        (grid.reef_in[0], grid.sheet[0]),
        (grid.reef_out[0], grid.sheet[-1]),
    ):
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
